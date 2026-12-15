using System.Text.Json;
using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Eingeladener;

internal sealed record Schreibweg(string Methode, string Pfad, string Zugangsgrenze, string Wirkung, string? Mindeststufe)
{
    public string Name => $"{Methode} {Pfad}";
}

// R00133 US-1 und US-2 (ADR-0088): jb ist auf dem Board nur eingeladen. Die Menge der Wege liest der Test aus GET /api/endpunkte; je Weg
// bekommt jb mit Sitzung und mit Key 403, der Fachstand bleibt gleich, und derselbe Aufruf von mi gelingt (Positivkontrolle).
internal sealed class EingeladenerSchreibtNie(Eingeladenenwelt welt)
{
    private const string RechtFehlt = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";

    // Ein archiviertes Board ist für jeden Nicht-Administrator verborgen (Boardarchivierung.AendereVerwaltetesBoardAsync): auch der Eingeladene bekommt 404,
    // nicht 403 — er erfährt nichts über das Board und schreibt nichts. Bestehender Vertrag von F0091, hier nur benannt.
    private static readonly IReadOnlyDictionary<string, (int Status, string Code)> VerborgenesBoard = new Dictionary<string, (int, string)>
    {
        ["DELETE /api/boards/{slug}/archivierung"] = (404, "board.nicht-gefunden")
    };

    public static async Task<IReadOnlyList<Schreibweg>> LiesSchreibwegeAsync(Eingeladenenwelt welt)
    {
        var liste = await welt.RufeAsync("GET", "/api/endpunkte", null, null, null);
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var wege = new List<Schreibweg>();
        foreach (var eintrag in dokument.RootElement.GetProperty("endpunkte").EnumerateArray())
        {
            var methode = eintrag.GetProperty("methode").GetString()!;
            var istLesend = methode == "GET";
            if (istLesend)
            {
                continue;
            }

            var hatWirkung = eintrag.TryGetProperty("wirkung", out var wirkung);
            if (!hatWirkung)
            {
                continue;
            }

            string? mindeststufe = null;
            if (eintrag.TryGetProperty("mindeststufe", out var stufe))
            {
                mindeststufe = stufe.GetString();
            }

            wege.Add(new Schreibweg(methode, BeschreibungApi.OhneRoutenbedingung(eintrag.GetProperty("pfad").GetString()!),
                eintrag.GetProperty("zugangsgrenze").GetString()!, wirkung.GetString()!, mindeststufe));
        }

        return wege;
    }

    public async Task PruefeJedenBoardUndAufgabenwegAsync()
    {
        var wege = await LiesSchreibwegeAsync(welt);
        var menge = wege.Where(weg => weg.Wirkung is "board" or "aufgabe").ToList();
        Assert.That(menge, Has.Count.GreaterThanOrEqualTo(40), "Positivkontrolle: die Beschreibung nennt mindestens 40 Board- und Aufgabenwege");
        var ohneFall = menge.Where(weg => !Wegfaelle.Alle.ContainsKey(weg.Name)).Select(weg => weg.Name);
        Assert.That(ohneFall, Is.Empty, "diese Wege der Beschreibung haben keinen Fall in Wegfaelle");
        var ohneWeg = Wegfaelle.Alle.Keys.Except(menge.Select(weg => weg.Name));
        Assert.That(ohneWeg, Is.Empty, "diese Fälle gehören zu keinem Board- oder Aufgabenweg der Beschreibung");

        var befunde = new List<string>();
        foreach (var weg in menge)
        {
            befunde.AddRange(await PruefeWegAsync(weg));
        }

        TestContext.Out.WriteLine($"Board- und Aufgabenwege als jb geprüft: {menge.Count} ({menge.Count(weg => weg.Wirkung == "board")} Board, {menge.Count(weg => weg.Wirkung == "aufgabe")} Aufgabe), " +
            $"{menge.Count(weg => weg.Zugangsgrenze == "auch-key")} mit Key.");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    public async Task PruefeJedenInstanzwegAsync()
    {
        var wege = (await LiesSchreibwegeAsync(welt)).Where(weg => weg.Wirkung == "instanz").ToList();
        Assert.That(wege, Has.Count.GreaterThanOrEqualTo(20), "Positivkontrolle: die Beschreibung nennt Instanzwege");
        var befunde = new List<string>();
        foreach (var weg in wege)
        {
            var pfad = Beispielpfad(weg.Pfad);
            var koerper = KoerperDesInstanzwegs(weg.Name);
            var mitSitzung = await welt.RufeAlsJbMitSitzungAsync(weg.Methode, pfad, koerper);
            PruefeAbweisung(befunde, weg, "Sitzung", mitSitzung, RechtFehlt, 403);
            var mitKey = await welt.RufeAlsJbMitKeyAsync(weg.Methode, pfad, koerper);
            var codeMitKey = RechtFehlt;
            if (weg.Zugangsgrenze == "sitzung")
            {
                codeMitKey = SitzungErforderlich;
            }

            PruefeAbweisung(befunde, weg, "Key", mitKey, codeMitKey, 403);
            var alsSuperadmin = await welt.RufeAsync(weg.Methode, pfad, koerper, welt.Welt.Superadmin, null);
            if (alsSuperadmin.Status == 403)
            {
                befunde.Add($"{weg.Name}: die Gegenprobe als Superadmin bekommt 403 {alsSuperadmin.Inhalt}");
            }
        }

        TestContext.Out.WriteLine($"Instanzwege als jb geprüft: {wege.Count}.");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    // Die Ablage prüft zuerst die Form des Körpers und dann das Recht; mit gültiger Form bekommt jb 403. Der Pfad existiert nicht, die Gegenprobe legt nichts fest.
    internal static string KoerperDesInstanzwegs(string weg)
    {
        var istAblage = weg == "POST /api/einrichtung/ablage";
        if (istAblage)
        {
            return Koerper(new { pfad = "/nicht/vorhanden/i0089" });
        }

        return "{}";
    }

    internal static string Beispielpfad(string muster) => muster
        .Replace("{slug}", "entwicklung").Replace("{kuerzel}", "mi").Replace("{schluessel}", "probe").Replace("{id}", "1")
        .Replace("{guid}", Guid.Empty.ToString()).Replace("{element}", "kd:probe").Replace("{kennung}", "1");

    private async Task<IReadOnlyList<string>> PruefeWegAsync(Schreibweg weg)
    {
        var befunde = new List<string>();
        var ziel = await welt.NeuesZielAsync();
        var aufruf = await Wegfaelle.Alle[weg.Name](ziel);
        var vorher = await Datenbankstand.LiesAsync(welt.Verbindung);

        var mitSitzung = await welt.RufeAlsJbMitSitzungAsync(weg.Methode, aufruf.Pfad, aufruf.Koerper);
        var sitzungsantwort = (403, RechtFehlt);
        if (VerborgenesBoard.TryGetValue(weg.Name, out var verborgen))
        {
            sitzungsantwort = verborgen;
        }

        PruefeAbweisung(befunde, weg, "Sitzung", mitSitzung, sitzungsantwort.Item2, sitzungsantwort.Item1);
        var mitKey = await welt.RufeAlsJbMitKeyAsync(weg.Methode, aufruf.Pfad, aufruf.Koerper);
        var erwarteterCode = RechtFehlt;
        if (weg.Zugangsgrenze == "sitzung")
        {
            erwarteterCode = SitzungErforderlich;
        }

        PruefeAbweisung(befunde, weg, "Key", mitKey, erwarteterCode, 403);

        var nachher = await Datenbankstand.LiesAsync(welt.Verbindung);
        var verandert = vorher.Abweichungen(nachher);
        if (verandert.Count > 0)
        {
            befunde.Add($"{weg.Name}: der Fachstand hat sich geändert ({string.Join(", ", verandert)}).");
        }

        var alsMi = await welt.RufeAlsMiAsync(weg.Methode, aufruf.Pfad, aufruf.Koerper);
        var gelingt = alsMi.Status is >= 200 and < 300 || (alsMi.Status == 409 && alsMi.Inhalt.Contains("\"fehler\":\"", StringComparison.Ordinal));
        if (!gelingt)
        {
            befunde.Add($"{weg.Name}: die Gegenprobe als mi (Administratorin) gelingt nicht: {alsMi.Status} {alsMi.Inhalt}");
        }

        return befunde;
    }

    private static void PruefeAbweisung(List<string> befunde, Schreibweg weg, string zugang, Apiantwort antwort, string erwarteterCode, int erwarteterStatus)
    {
        var code = Fehlercode(antwort);
        var istAbgewiesen = antwort.Status == erwarteterStatus && code == erwarteterCode;
        if (!istAbgewiesen)
        {
            befunde.Add($"{weg.Name} mit {zugang}: erwartet {erwarteterStatus} {erwarteterCode}, war {antwort.Status} {antwort.Inhalt}");
        }
    }

    internal static string Fehlercode(Apiantwort antwort)
    {
        var istJson = antwort.Inhalt.StartsWith('{');
        if (!istJson)
        {
            return "";
        }

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var hatFehler = dokument.RootElement.TryGetProperty("fehler", out var fehler);
        // Die Vorschau der Schnelleingabe (I0095) trägt in ihrer 200-Antwort eine Liste `fehler`: das sind Befunde im Bild, kein Fehlercode.
        var istCode = hatFehler && fehler.ValueKind == JsonValueKind.String;
        if (!istCode)
        {
            return "";
        }

        var code = fehler.GetString();
        if (code is null)
        {
            return "";
        }

        return code;
    }
}
