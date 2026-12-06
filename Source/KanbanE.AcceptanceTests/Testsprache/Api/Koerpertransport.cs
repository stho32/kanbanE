using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal enum Koerperweg
{
    // Anonym, nur solange die Einrichtung offen ist.
    Einrichtung,
    // Anonym, nach der Einrichtung.
    Anmeldung,
    // mi mit Sitzung.
    Boards,
    // mi am eigenen Board; der Weg liest den Körper erst nach der Rechteprüfung.
    Rechte
}

// Die Lieferung des Körpers (Tempo, Rahmen, Abbruch) an jedem Weg, an dem der Server ihn liest (R00075).
// Alles hier läuft über eine rohe TLS-Verbindung: HttpClient normalisiert Rahmen und Abbruch selbst und mäße sonst den Client.
internal sealed class Koerpertransport : IAsyncDisposable
{
    public const string ZuLangsam = "anfrage.zu-langsam";
    public const string Ungueltig = "anfrage.ungueltig";
    public const string Boardweg = "/api/boards";
    public const string Anmeldeweg = "/api/sitzung";
    public const string Einrichtungsweg = SuperadminFestlegen.Einrichtungspfad;
    public const string Getroepfelt = "Getröpfelt";
    public const int FuenfBytesJeSekunde = 5;
    public const int TausendBytesJeSekunde = 1000;

    private const int ErlaubterTakt = 200;
    private const int Leerzeichen = 8000;
    private readonly Func<ValueTask> _aufraeumen;

    private Koerpertransport(Testinstanz instanz, string? cookie, Func<ValueTask> aufraeumen, string? superadmin = null)
    {
        Instanz = instanz;
        Cookie = cookie;
        _aufraeumen = aufraeumen;
        Superadmin = superadmin;
    }

    // Die Sitzung des Superadmins, wo die Instanz eine hat: er legt Boards an, auf die mi kein Recht hat.
    public string? Superadmin { get; }

    public Testinstanz Instanz { get; }

    public string? Cookie { get; }

    // mi mit Sitzung und einem Board (Entwicklung).
    public static async Task<Koerpertransport> GegebenMiMitEinemBoardAsync()
    {
        var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync("Debug");
        var cookie = await fall.MiAsync();
        return new Koerpertransport(fall.Instanz, cookie, fall.DisposeAsync, fall.Superadmin);
    }

    // Eine Instanz, deren Einrichtung noch offen ist: anonym erreichbar ist nur `POST /api/einrichtung/superadmin`.
    public static async Task<Koerpertransport> GegebenOffeneEinrichtungAsync()
    {
        var fall = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync("Debug");
        return new Koerpertransport(fall.Instanz, null, fall.DisposeAsync);
    }

    // Die Einrichtung ist abgeschlossen: anonym erreichbar ist `POST /api/sitzung`.
    public static async Task<Koerpertransport> GegebenEingerichteteInstanzAsync()
    {
        var fall = await SuperadminFestlegen.GegebenEinSuperadminMitBeispielpasswortAsync("Debug");
        return new Koerpertransport(fall.Instanz, null, fall.DisposeAsync);
    }

    public static Task<Koerpertransport> GegebenAmWegAsync(Koerperweg weg) => weg switch
    {
        Koerperweg.Einrichtung => GegebenOffeneEinrichtungAsync(),
        Koerperweg.Anmeldung => GegebenEingerichteteInstanzAsync(),
        _ => GegebenMiMitEinemBoardAsync()
    };

    public static string PfadVon(Koerperweg weg) => weg switch
    {
        Koerperweg.Einrichtung => Einrichtungsweg,
        Koerperweg.Anmeldung => Anmeldeweg,
        Koerperweg.Boards => Boardweg,
        _ => "/api/boards/entwicklung/rechte/niemand"
    };

    public static string MethodeVon(Koerperweg weg) => weg == Koerperweg.Rechte ? "PUT" : "POST";

    // Nach einer Abweisung ist nichts geschrieben: die Einrichtung bleibt offen, kein Board kommt dazu.
    public async Task DannIstNichtsGeschriebenAsync(Koerperweg weg)
    {
        if (weg == Koerperweg.Einrichtung)
        {
            Assert.That(await Instanz.RufeEinrichtungszustandAsync(), Is.EqualTo("offen"));
        }

        if (weg == Koerperweg.Boards || weg == Koerperweg.Rechte)
        {
            Assert.That(await BoardzahlAsync(), Is.EqualTo(1));
        }
    }

    public static string BoardKoerper() => new string(' ', Leerzeichen) + $$"""{"titel":"{{Getroepfelt}}"}""";

    public static Koerperlieferung MitInhaltslaenge(string pfad, string? cookie, string rumpf, int inhaltslaenge, int bytesJeSekunde,
        string methode = "POST", params string[] weitereKopfzeilen) =>
        Lieferung(methode, pfad, cookie, Koerperlieferung.Text(rumpf), [$"Content-Length: {inhaltslaenge}", .. weitereKopfzeilen]) with
        {
            BytesJeTakt = JeTakt(bytesJeSekunde)
        };

    // Der Rumpf steht wörtlich da, samt Chunk-Rahmen: „2\r\n{}\r\n0\r\n\r\n“.
    public static Koerperlieferung Gestueckelt(string pfad, string? cookie, string rohRumpf, int bytesJeSekunde = 0,
        string methode = "POST", params string[] weitereKopfzeilen) =>
        Lieferung(methode, pfad, cookie, Koerperlieferung.Text(rohRumpf), ["Transfer-Encoding: chunked", .. weitereKopfzeilen]) with
        {
            BytesJeTakt = JeTakt(bytesJeSekunde)
        };

    public static Koerperlieferung Abgebrochen(string pfad, string? cookie, Lieferende ende, string methode = "POST") =>
        Lieferung(methode, pfad, cookie, Koerperlieferung.Text("""{"titel":"""), ["Content-Length: 100", "Expect: 100-continue"]) with
        {
            Ende = ende,
            // „100 Continue“ kommt erst, wenn der Weg den Körper zu lesen beginnt: so bricht der Client ab, während der Server liest.
            ErwartetFortsetzung = true
        };

    public static int JeTakt(int bytesJeSekunde)
    {
        if (bytesJeSekunde <= 0)
        {
            return 0;
        }

        return Math.Max(1, bytesJeSekunde * ErlaubterTakt / 1000);
    }

    // Ein Board, das mi nicht sieht: es gehört dem Superadmin.
    public async Task GegebenEinFremdesBoardAsync(string titel)
    {
        var angelegt = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Boardweg, $$"""{"titel":"{{titel}}"}""", "application/json", Superadmin));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    public async Task<Apiantwort> WennMiSichAnmeldetAsync()
    {
        var inhalt = $$"""{"anmeldename":"{{AnmeldenUndAbmelden.Mi}}","passwort":"{{AnmeldenUndAbmelden.PasswortVonMi}}"}""";
        return await Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Anmeldeweg, inhalt, "application/json"));
    }

    public IReadOnlyList<Protokollzeile> Protokoll() => Instanz.Konsolenprotokoll();

    public async Task<int> BoardzahlAsync()
    {
        var antwort = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Boardweg + "?q=e&proSeite=40", Cookie: Cookie));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("boards").GetArrayLength();
    }

    // Liefert und wartet, bis der Server die Anfrage beendet hat (Zeile `anfrage.beantwortet`): erst dann ist das Protokoll vollständig.
    public async Task<Lieferergebnis> WennGeliefertWirdAsync(Koerperlieferung lieferung)
    {
        var vorher = ZaehleBeantwortete(lieferung);
        var ergebnis = await Instanz.LiefereKoerperAsync(lieferung);
        var istBeendet = await WarteBisAsync(() => ZaehleBeantwortete(lieferung) > vorher);
        Assert.That(istBeendet, Is.True, $"Der Server hat die Anfrage an {lieferung.Pfad} nicht beendet.");
        return ergebnis;
    }

    // Führt eine Aktion aus (etwa HTTP/2) und wartet, bis der Server die Anfrage an diesem Weg beendet hat.
    public async Task<T> WennBeendetWirdAsync<T>(string methode, string pfad, Func<Task<T>> aktion)
    {
        var vorlage = new Koerperlieferung(methode, pfad, [], []);
        var vorher = ZaehleBeantwortete(vorlage);
        var ergebnis = await aktion();
        var istBeendet = await WarteBisAsync(() => ZaehleBeantwortete(vorlage) > vorher);
        Assert.That(istBeendet, Is.True, $"Der Server hat die Anfrage {methode} {pfad} nicht beendet. Ergebnis: {ergebnis}. Zuletzt: " +
            string.Join('\n', Protokoll().TakeLast(6).Select(zeile => zeile.Roh)));
        return ergebnis;
    }

    // Der Client gibt auf: es kommt keine Antwort, der Server beendet die Anfrage still.
    public async Task WennAbgebrochenWirdAsync(Koerperlieferung lieferung)
    {
        var vorher = ZaehleBeantwortete(lieferung);
        var ergebnis = await Instanz.LiefereKoerperAsync(lieferung);
        var istBeendet = await WarteBisAsync(() => ZaehleBeantwortete(lieferung) > vorher);
        Assert.That(istBeendet, Is.True, $"Der Server hat die abgebrochene Anfrage an {lieferung.Pfad} ({lieferung.Ende}) nicht beendet.");
        Assert.That(ergebnis.AnzahlAntworten, Is.LessThanOrEqualTo(1));
    }

    public void DannIstAbgewiesen(Lieferergebnis ergebnis, int status, string code, bool verbindungIstZu = true)
    {
        Assert.That(ergebnis.Status, Is.EqualTo(status), ergebnis.RohAntwort);
        Assert.That(ergebnis.Koerper.Trim(), Is.EqualTo($$"""{"fehler":"{{code}}"}"""));
        if (verbindungIstZu)
        {
            Assert.That(ergebnis.HatKopfzeile("Connection: close"), Is.True, "Nach der Abweisung ist die Verbindung zu.");
        }

        Assert.That(ergebnis.AnzahlAntworten, Is.EqualTo(1));
    }

    public void DannSteht_je_Abweisung_genau_eine_Zeile_und_kein_Fehler(int abweisungen, int status, string grund)
    {
        var zeilen = Protokoll();
        var abgewiesen = zeilen.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == grund).ToList();
        Assert.That(abgewiesen, Has.Count.EqualTo(abweisungen), string.Join('\n', zeilen.Select(zeile => zeile.Roh)));
        Assert.That(abgewiesen.All(zeile => zeile.Zahl("status") == status), Is.True);
        DannSteht_keine_Fehlerzeile();
    }

    public void DannSteht_keine_Fehlerzeile()
    {
        var zeilen = Protokoll();
        Assert.That(zeilen.Where(zeile => zeile.Stufe == "Error").Select(zeile => zeile.Roh), Is.Empty);
        Assert.That(zeilen.Any(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.False);
    }

    // Der Körper steht nie in einer Zeile; die Positivkontrolle sichert, dass die Probe das Wort überhaupt gesendet hat.
    public void DannStehtKeinWortAusDemKoerperImProtokoll(Koerperlieferung lieferung, string wort)
    {
        Assert.That(Encoding.UTF8.GetString(lieferung.Rumpf), Does.Contain(wort), "Positivkontrolle: das Wort steht im gesendeten Körper.");
        Assert.That(Instanz.Konsolenausgabe().Any(zeile => zeile.Contains(wort, StringComparison.Ordinal)), Is.False);
    }

    public async ValueTask DisposeAsync() => await _aufraeumen();

    private static Koerperlieferung Lieferung(string methode, string pfad, string? cookie, byte[] rumpf, IEnumerable<string> laenge)
    {
        var kopfzeilen = new List<string> { "Content-Type: application/json" };
        if (cookie is not null)
        {
            kopfzeilen.Add($"Cookie: {cookie}");
        }

        kopfzeilen.AddRange(laenge);
        return new Koerperlieferung(methode, pfad, kopfzeilen, rumpf);
    }

    // Die Zeile nennt bei Wegen mit Platzhalter die Vorlage, nicht den Pfad: Methode und Länge des Pfads genügen als Zuordnung.
    private int ZaehleBeantwortete(Koerperlieferung lieferung) =>
        Protokoll().Count(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("methode") == lieferung.Methode
            && zeile.Zahl("pfad_laenge") == lieferung.Pfad.Length);

    private static async Task<bool> WarteBisAsync(Func<bool> bedingung)
    {
        var ende = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < ende)
        {
            if (bedingung())
            {
                return true;
            }

            await Task.Delay(50);
        }

        return false;
    }
}
