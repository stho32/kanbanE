using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00161 (I0047, F0137): der Takt je Key über das echte Programm. Die Grenze kommt als Einstellung der Instanz (Testkonfiguration gibt den Tests sonst 1000);
// jeder Aufruf geht mit einem Key über den API-Treiber. Angriffsmatrix-I0047 T1, T5–T13, T21, T22.
internal sealed partial class KeyAufrufe
{
    public const string FlutKoerper = """{"fehler":"anfrage.zu-viele"}""";
    private const string Wer = "X-KanbanE-Wer";

    public static IReadOnlyDictionary<string, string> MitKeytakt(int grenze, int? herzschlag = null)
    {
        var umgebung = new Dictionary<string, string> { ["KANBANE_key-anfragen-je-sekunde"] = grenze.ToString(CultureInfo.InvariantCulture) };
        if (herzschlag is int sekunden)
        {
            umgebung["KANBANE_HERZSCHLAG"] = sekunden.ToString(CultureInfo.InvariantCulture);
        }

        return umgebung;
    }

    public static IReadOnlyDictionary<string, string> MitStromgrenzen(int gesamt, int keys, int herzschlag = 2) =>
        new Dictionary<string, string>
        {
            ["KANBANE_benutzer-stroeme"] = gesamt.ToString(CultureInfo.InvariantCulture),
            ["KANBANE_benutzer-key-stroeme"] = keys.ToString(CultureInfo.InvariantCulture),
            ["KANBANE_HERZSCHLAG"] = herzschlag.ToString(CultureInfo.InvariantCulture)
        };

    public async Task<string> LegeBearerAnAsync(string name, string cookie) =>
        "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync(name, cookie), "schluessel");

    public Task<string> LegeBearerEinesFremdenAnAsync(string anmeldename) => LegeBenutzerOhneRechtMitKeyAnAsync(anmeldename);

    public async Task LegeAgentAnAsync(string kuerzel)
    {
        var angelegt = await new PersonenApi(Instanz, Superadmin).SendeAsync(JsonSerializer.Serialize(new { kuerzel, name = "Agent " + kuerzel, art = "agent" }), Superadmin);
        PersonenApi.PruefeAngelegt(angelegt, kuerzel, "Agent " + kuerzel, "agent");
    }

    // Die Grenze erreichen: genau so viele Aufrufe, wie erlaubt sind, alle angenommen.
    public async Task ErschoepfeAsync(string bearer, int grenze, string pfad = "/api/boards")
    {
        for (var nummer = 1; nummer <= grenze; nummer++)
        {
            var antwort = await RufeAsync("GET", pfad, bearer);
            Assert.That(antwort.Status, Is.EqualTo(200), $"Aufruf {nummer} von {grenze} liegt in der Grenze: {antwort.Inhalt}");
        }
    }

    public static void PruefeFlut(Apiantwort antwort, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(503), wofuer + " " + antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo(FlutKoerper), wofuer);
        Assert.That(antwort.Kopfzeilen, Does.Contain("retry-after: 1"), wofuer + ": fest 1, nie die Restzeit");
        Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"), wofuer);
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("www-authenticate"), wofuer);
        Assert.That(antwort.GesetzteCookies, Is.Empty, wofuer);
    }

    public static bool IstFlut(Apiantwort antwort) => antwort.Status == 503 && antwort.Inhalt == FlutKoerper;

    // Eine Antwort auf HEAD trägt keinen Körper: dort zählt der Status allein.
    private static bool IstFlutAn(Apiantwort antwort, string methode) => methode == "HEAD" ? antwort.Status == 503 : IstFlut(antwort);

    private static IReadOnlyList<KeyValuePair<string, string>> MitWer(string wert) => [new(Wer, wert)];

    // T1, T10, T11, T12, T22: der Key über seiner Grenze bekommt 503, der Nachbar, der Fremde und die Sitzung nicht; alle Abweisungen sind Byte für Byte gleich
    // und das Protokoll nennt je Abweisung genau eine Zeile mit der Kennung, nie den Key.
    public async Task DannWeistNurDerKeyUeberSeinerGrenzeAbAsync(int grenze)
    {
        await LegeAgentAnAsync("entw");
        var mi = await MiAsync();
        var a = await LegeBearerAnAsync("a", mi);
        var b = await LegeBearerAnAsync("b", mi);
        var c = await LegeBearerEinesFremdenAnAsync("st");
        var keys = new Dictionary<string, string> { ["a"] = a, ["st-key"] = c, ["admin"] = Admin };
        foreach (var bearer in keys.Values)
        {
            await ErschoepfeAsync(bearer, grenze);
        }

        var abweisungen = new List<(string Name, Apiantwort Antwort)>();
        foreach (var (name, bearer) in keys)
        {
            var ohneKopf = await RufeAsync("GET", "/api/boards", bearer);
            PruefeFlut(ohneKopf, $"{name} ohne Wer-Kopf");
            abweisungen.Add((name, ohneKopf));
            foreach (var wer in new[] { "entw", "xx", "XX!" })
            {
                var mitKopf = await RufeAsync("GET", "/api/boards", bearer, zusatzkoepfe: MitWer(wer));
                PruefeGleich(mitKopf, ohneKopf, $"{name} mit Wer-Kopf {wer}");
                abweisungen.Add((name, mitKopf));
            }
        }

        Assert.That(abweisungen.Select(eintrag => eintrag.Antwort.Inhalt + string.Join('|', Kopfzeilenohnedatum(eintrag.Antwort))).Distinct().Count(), Is.EqualTo(1),
            "alle zwölf Abweisungen sind Byte für Byte gleich");
        foreach (var name in keys.Keys)
        {
            Assert.That(abweisungen[0].Antwort.Inhalt, Does.Not.Contain((await KeyIdAsync(name)).ToString()), "keine Kennung im Körper");
        }

        Assert.That(abweisungen[0].Antwort.Inhalt, Does.Not.Contain(grenze.ToString(CultureInfo.InvariantCulture)), "weder Zähler noch Grenze");
        Assert.That((await RufeAsync("GET", "/api/boards", b)).Status, Is.EqualTo(200), "der zweite Key desselben Benutzers wird bedient");
        Assert.That((await RufeAsync("GET", "/api/boards", cookie: mi)).Status, Is.EqualTo(200), "die Sitzung wird bedient");
        Assert.That((await RufeAsync("GET", "/api/boards", Factory)).Status, Is.EqualTo(200), "ein weiterer Key desselben Benutzers wird bedient");

        await PruefeProtokollDerAbweisungenAsync(keys, abweisungen.Count / keys.Count);
    }

    private async Task PruefeProtokollDerAbweisungenAsync(IReadOnlyDictionary<string, string> keys, int jeKey)
    {
        var kennungen = new Dictionary<string, Guid>();
        foreach (var name in keys.Keys)
        {
            kennungen[name] = await KeyIdAsync(name);
        }

        var erwartet = jeKey * keys.Count;
        var deadline = Stopwatch.StartNew();
        IReadOnlyList<Testumgebung.Protokollzeile> zeilen = [];
        while (deadline.Elapsed < TimeSpan.FromSeconds(10))
        {
            zeilen = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == "anfrage.zu-viele").ToList();
            if (zeilen.Count >= erwartet)
            {
                break;
            }

            await Task.Delay(100);
        }

        Assert.That(zeilen.Count, Is.EqualTo(erwartet), "je Abweisung genau eine Zeile anfrage.abgewiesen");
        Assert.That(zeilen.Select(zeile => zeile.Zahl("status")), Is.All.EqualTo(503));
        foreach (var (name, kennung) in kennungen)
        {
            Assert.That(zeilen.Count(zeile => string.Equals(zeile.Text("keyid"), kennung.ToString(), StringComparison.OrdinalIgnoreCase)), Is.EqualTo(jeKey),
                $"die Zeilen von {name} tragen seine keyId");
        }

        foreach (var bearer in keys.Values)
        {
            var text = Schluessel(bearer);
            Assert.That(Instanz.Konsolenprotokoll().Count(zeile => zeile.Roh.Contains(text, StringComparison.Ordinal)), Is.EqualTo(0), "der Key im Wortlaut steht nie im Protokoll");
        }
    }

    // T9: die Abweisung kommt vor dem Wer-Kopf, vor den Rechten, vor dem Körper und vor jedem Weg — an jedem Weg und bei jeder Form.
    public async Task DannKommtDieFlutabweisungVorWerKopfRechtenKoerperUndWegAsync(int grenze)
    {
        var mi = await MiAsync();
        var a = await LegeBearerAnAsync("a", mi);
        await ErschoepfeAsync(a, grenze);
        var boardsVorher = await ZaehleAsync("dbo.Board");
        var fall = new (string Beschreibung, string Methode, string Pfad, string? Inhalt, IReadOnlyList<KeyValuePair<string, string>>? Koepfe)[]
        {
            ("(a) Wer-Kopf xx, den es nicht gibt", "GET", "/api/boards", null, MitWer("xx")),
            ("(b) Wer-Kopf XX! in falscher Form", "GET", "/api/boards", null, MitWer("XX!")),
            ("(c) Müllkörper an einen Schreibweg mit Wer-Kopf xx", "POST", "/api/boards", "{muell", MitWer("xx")),
            ("(c2) gültiger Körper an einen Schreibweg: der Weg läuft nicht", "POST", "/api/boards", """{"titel":"Flutprobe"}""", null),
            ("(d) Weg nur mit Sitzung", "GET", "/api/benutzer", null, null),
            ("(e) unbekannter Weg", "GET", "/api/gibt-es-nicht", null, null),
            ("(f) Board ohne Sicht", "GET", "/api/boards/personal", null, null)
        };
        foreach (var (beschreibung, methode, pfad, inhalt, koepfe) in fall)
        {
            PruefeFlut(await RufeAsync(methode, pfad, a, inhalt: inhalt, zusatzkoepfe: koepfe), beschreibung);
        }

        Assert.That(await ZaehleAsync("dbo.Board"), Is.EqualTo(boardsVorher), "der abgewiesene Schreibweg hat nichts angelegt");
        var deadline = Stopwatch.StartNew();
        IReadOnlyList<Testumgebung.Protokollzeile> beantwortet = [];
        while (deadline.Elapsed < TimeSpan.FromSeconds(10) && beantwortet.Count < fall.Length)
        {
            beantwortet = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") == 503).ToList();
            await Task.Delay(100);
        }

        Assert.That(beantwortet.Count, Is.EqualTo(fall.Length));
        Assert.That(beantwortet.Select(zeile => zeile.Zahl("koerper_gelesen")), Is.All.EqualTo(0), "kein Körperbyte gelesen");
    }

    // T21: die abgewiesene Anfrage vermerkt die Nutzung des Keys.
    public async Task DannVermerktDieAbweisungDieNutzungDesKeysAsync(int grenze)
    {
        var a = await LegeBearerAnAsync("a", await MiAsync());
        await ErschoepfeAsync(a, grenze);
        await SetzeNutzungAsync("a", DateTimeOffset.UtcNow.AddDays(-2));

        PruefeFlut(await RufeAsync("GET", "/api/boards", a), "über der Grenze");

        var genutzt = await LiesNutzungAsync("a");
        Assert.That(genutzt, Is.Not.Null);
        Assert.That(genutzt!.Value, Is.GreaterThan(DateTimeOffset.UtcNow.AddMinutes(-5)), "die Abweisung hat die Nutzung vermerkt");
    }

    // T5: dieselbe Schlüsselkennung unter jeder Schreibweise des Kopfes — Schema ohne Rücksicht auf Groß und Klein, Randleerraum geschnitten.
    public async Task DannZaehlenAlleSchreibweisenDesselbenKeysGleichAsync(int grenze)
    {
        var a = await LegeBearerAnAsync("a", await MiAsync());
        var schluessel = Schluessel(a);
        string[] schreibweisen = [$"Bearer {schluessel}", $"bearer {schluessel}", $"BEARER {schluessel}", $"Bearer {schluessel} "];
        Assert.That(schreibweisen.Length, Is.EqualTo(grenze + 1));
        var status = new List<int>();
        foreach (var kopf in schreibweisen)
        {
            var roh = await RufeRohAsync("GET", "/api/boards", kopf);
            status.Add(roh.Status);
        }

        Assert.That(status, Is.EqualTo(new[] { 200, 200, 200, 503 }), "die vierte Schreibweise desselben Keys trifft die Grenze 3");
    }

    // T6, T7, T8: nur ein gültiger, aufgelöster Key zählt. Alles andere bleibt 401 — nie 503 —, und die Sitzung zählt nie.
    public async Task DannBleibenUnaufloesbareFormenUndDieSitzungUnbegrenztAsync()
    {
        var mi = await MiAsync();
        var a = await LegeBearerAnAsync("a", mi);
        var schluessel = Schluessel(a);
        string[][] formen =
        [
            [$"Authorization: Bearer  {schluessel}"],
            [$"Authorization: Bearer\t{schluessel}"],
            [$"Authorization: {schluessel}"],
            [$"Authorization: Basic {schluessel}"],
            ["Authorization: Bearer "],
            [$"Authorization: {a}", $"Authorization: {a}"],
            [$"Authorization: {ErfundenerKey}"],
            [$"Authorization: {ErfundenerKey}", $"Cookie: __Host-kanbanE-sitzung={mi}"]
        ];
        foreach (var kopfzeilen in formen)
        {
            for (var nummer = 1; nummer <= 30; nummer++)
            {
                var roh = await Instanz.SendeRohMitMethodeAsync("GET", "/api/boards", kopfzeilen, null);
                Assert.That(roh.Status, Is.EqualTo(401), $"{kopfzeilen[0]} Aufruf {nummer}");
            }
        }

        for (var nummer = 1; nummer <= 40; nummer++)
        {
            Assert.That((await RufeAsync("GET", "/api/boards", cookie: mi)).Status, Is.EqualTo(200), $"Sitzung, Aufruf {nummer}");
        }

        await ErschoepfeAsync(a, 3);
        PruefeFlut(await RufeAsync("GET", "/api/boards", a), "Kontrolle: der echte Key hat von allem davor nichts verbraucht");
    }

    private static readonly TimeSpan Taktfenster = TimeSpan.FromSeconds(1);
    private const int MaxMessungen = 5;

    // Nur wenn die ganze HTTP-Folge in eine Sekunde passt, liegen auch alle Prüfungen des Servers darin.
    public async Task DannIstDerKeyNachEinerSekundeWiederFreiAsync(int grenze)
    {
        var mi = await MiAsync();
        for (var messung = 1; messung <= MaxMessungen; messung++)
        {
            var bearer = await LegeBearerAnAsync($"a{messung}", mi);
            var fenster = Stopwatch.StartNew();
            await ErschoepfeAsync(bearer, 1);
            var seitErsterAntwort = Stopwatch.StartNew();
            await ErschoepfeAsync(bearer, grenze - 1);
            var abweisung = await RufeAsync("GET", "/api/boards", bearer);
            var ersteMessungGueltig = PruefeAbweisungImFenster(abweisung, fenster.Elapsed, $"Aufruf {grenze + 1}");
            if (!ersteMessungGueltig)
            {
                continue;
            }

            await Task.Delay(500);
            var nachHalberSekunde = await RufeAsync("GET", "/api/boards", bearer);
            var zweiteMessungGueltig = PruefeAbweisungImFenster(nachHalberSekunde, fenster.Elapsed, "nach der halben Sekunde ist Retry-After weiter fest 1");
            if (!zweiteMessungGueltig)
            {
                continue;
            }

            var rest = Taktfenster - seitErsterAntwort.Elapsed;
            await Task.Delay(Math.Max(0, (int)Math.Ceiling(rest.TotalMilliseconds)));
            var frei = await RufeAsync("GET", "/api/boards", bearer);
            Assert.That(frei.Status, Is.EqualTo(200), "eine Sekunde nach der ersten Antwort ist der Key wieder frei");
            return;
        }

        Assert.Fail($"Keine der {MaxMessungen} Messungen bis zur zweiten Abweisung passte in eine Sekunde.");
    }

    private static bool PruefeAbweisungImFenster(Apiantwort antwort, TimeSpan dauer, string wofuer)
    {
        var imFenster = dauer < Taktfenster;
        var abweisungPflichtOderErhalten = imFenster || antwort.Status != 200;
        if (abweisungPflichtOderErhalten)
        {
            PruefeFlut(antwort, wofuer);
        }

        return imFenster;
    }

    // T13, T14: über die Routentabelle der Instanz. Grenze 2: der erste und der zweite Aufruf an einem Weg werden angenommen (genau eine Prüfung je Aufruf —
    // eine doppelte Zählung träfe schon den zweiten), der dritte ist 503; anonyme Wege zählen nie. Ein eigener Key je Weg schließt Restbelegung durch den vorherigen Weg aus.
    public async Task DannZaehltDerTaktJedenWegMitKeyGenauEinmalAsync()
    {
        var mi = await MiAsync();
        var wege = Wege().Where(weg => weg.Text("methode") != "*")
            .Select(weg => (Methode: weg.Text("methode")!, Pfad: Api.FalscheMethode.Beispielpfad(weg.Text("pfad")!), Anonym: weg.Text("anonym") == "immer",
                Vorlage: weg.Text("pfad")!))
            .ToList();
        var zusatz = new[] { ("HEAD", "/api/wer"), ("OPTIONS", "/api/boards"), ("GET", "/API/WER"), ("GET", "/api/gibt-es-nicht"), ("GET", "/api/boards/personal/gibt-es-nicht") };
        var alle = wege.Select(weg => (weg.Methode, weg.Pfad, weg.Anonym && !(weg.Methode == "DELETE" && weg.Vorlage == "/api/sitzung")))
            .Concat(zusatz.Select(eintrag => (eintrag.Item1, eintrag.Item2, false))).ToList();
        Assert.That(alle.Count, Is.GreaterThan(100), "Positivkontrolle: die Abtastung hat die Wege der Instanz");
        var gezaehlt = 0;
        var anonymGesehen = 0;
        for (var index = 0; index < alle.Count; index++)
        {
            var (methode, pfad, zaehltNicht) = alle[index];
            await PruefeWegtaktAsync(mi, index, methode, pfad, zaehltNicht);
            if (zaehltNicht)
            {
                anonymGesehen++;
            }
            else
            {
                gezaehlt++;
            }
        }

        Assert.That(anonymGesehen, Is.GreaterThanOrEqualTo(6), "Positivkontrolle: die anonymen Wege sind dabei");
        Assert.That(gezaehlt, Is.GreaterThan(100), "Positivkontrolle: die Wege mit Key und die Wege nur mit Sitzung sind dabei");
    }

    private async Task PruefeWegtaktAsync(string mi, int index, string methode, string pfad, bool zaehltNicht)
    {
        var weg = $"{methode} {pfad}";
        for (var messung = 1; messung <= MaxMessungen; messung++)
        {
            var key = await LegeKeyAnAsync($"t{index}m{messung}", mi);
            var bearer = "Bearer " + BenutzerAnlegen.TextfeldAus(key, "schluessel");
            var fenster = Stopwatch.StartNew();
            var erste = await RufeAsync(methode, pfad, bearer);
            var zweite = await RufeAsync(methode, pfad, bearer);
            var dritte = await RufeAsync(methode, pfad, bearer);
            var fensterAbgelaufen = fenster.Elapsed >= Taktfenster;
            var widerruf = await _keys.WiderrufeAsync(BenutzerAnlegen.TextfeldAus(key, "id"), cookie: mi);
            Assert.That(widerruf.Status, Is.EqualTo(204), widerruf.Inhalt);

            Assert.That(IstFlutAn(erste, methode), Is.False, $"{weg}: der erste Aufruf wird angenommen");
            Assert.That(IstFlutAn(zweite, methode), Is.False, $"{weg}: der zweite Aufruf wird angenommen (genau eine Prüfung je Aufruf)");
            if (fensterAbgelaufen)
            {
                continue;
            }

            if (zaehltNicht)
            {
                Assert.That(dritte.Status, Is.Not.EqualTo(503), $"{weg}: ein anonymer Weg zählt nie");
                return;
            }

            Assert.That(IstFlutAn(dritte, methode), Is.True, $"{weg}: der dritte Aufruf ist 503 (Status {dritte.Status})");
            return;
        }

        Assert.Fail($"{weg}: Keine der {MaxMessungen} Dreierfolgen passte in eine Sekunde.");
    }
}
