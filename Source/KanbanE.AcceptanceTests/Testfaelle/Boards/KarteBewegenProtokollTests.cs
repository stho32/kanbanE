using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// Nacharbeit 1 zu I0062 nach dem Observability-Review: Jede Abweisung des Bewegens nennt ihr Board über die Board-Id, nie über die Adresse,
// und die Debug-Zeile der Anfrage trägt statt des Pfades die Vorlage der Route (ADR-0017: Debug heißt mehr Ereignisse, nicht mehr Inhalte).
[TestFixture]
[Category("Akzeptanz")]
public sealed class KarteBewegenProtokollTests
{
    private const string Vorlage = "/api/boards/{slug}/bewegen";

    [Test]
    public async Task Wenn_ein_Zug_abgewiesen_wird_dann_nennt_jede_Abweisungszeile_die_Board_Id_und_nie_die_Adresse()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var zweiteAdresse = await fall.GegebenMiHatBoardAngelegtAsync("Fertigungen");
        Assert.That(zweiteAdresse, Has.Length.EqualTo(AufgabeAnlegen.Board.Length), "zwei gleich lange Adressen");
        string[] adressen = [AufgabeAnlegen.Board, zweiteAdresse];
        var ids = new Dictionary<string, int>();
        foreach (var adresse in adressen)
        {
            ids[adresse] = await fall.BoardIdAsync(adresse);
        }

        Assert.That(ids.Values.Distinct().Count(), Is.EqualTo(2));
        var gut = $$"""{"aufgabe":"{{Guid.NewGuid()}}","spalte":1}""";
        (string Rumpf, string Typ, int Status, string Grund)[] zuege =
        [
            ("{\"aufgabe\":\"keine GUID\"}", "application/json", 400, "aufgabe.ungueltig"),
            (gut[..^1] + ",\"index\":-1}", "application/json", 400, "index.ungueltig"),
            (gut, "text/plain", 415, "anfrage.kein-json"),
            ("{", "application/json", 400, "anfrage.ungueltig"),
            (gut.PadRight(16385), "application/json", 413, "anfrage.zu-gross")
        ];

        var erwartet = new List<(string Adresse, string Grund)>();
        foreach (var adresse in adressen)
        {
            foreach (var zug in zuege)
            {
                var antwort = await fall.WennEinClientDenZugAnBoardSendetAsync(mi, adresse, zug.Rumpf, zug.Typ);
                AufgabeAnlegen.DannWurdeAbgewiesen(antwort, zug.Status, zug.Grund);
                erwartet.Add((adresse, zug.Grund));
            }
        }

        Assert.That(await fall.ProtokollEnthaeltAsync(_ => Abweisungen(fall).Count >= erwartet.Count), Is.True,
            string.Join(" | ", fall.Konsolenausgabe().TakeLast(12)));
        var zeilen = Abweisungen(fall);
        Assert.That(zeilen, Has.Count.EqualTo(erwartet.Count));
        for (var index = 0; index < erwartet.Count; index++)
        {
            var (adresse, grund) = erwartet[index];
            Assert.That(zeilen[index].Text("grund"), Is.EqualTo(grund));
            Assert.That(zeilen[index].Zahl("boardid"), Is.EqualTo(ids[adresse]), $"{grund} auf {adresse}");
            Assert.That(zeilen[index].Roh, Does.Not.Contain(AufgabeAnlegen.Board).And.Not.Contain(zweiteAdresse), grund);
            var zurAnfrage = fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Anfrage == zeilen[index].Anfrage).ToList();
            Assert.That(zurAnfrage, Has.Count.EqualTo(1), "dieselbe Anfrage-Kennung verbindet beide Zeilen");
            Assert.That(zurAnfrage[0].Text("grund"), Is.EqualTo(grund));
            Assert.That(zurAnfrage[0].Text("pfad"), Is.EqualTo(Vorlage));
        }
    }

    [Test]
    public async Task Wenn_ein_Zug_ein_Board_ohne_Sicht_trifft_dann_nennt_die_Abweisungszeile_keine_Board_Id()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var jb = await fall.JbAsync();

        var antwort = await fall.WennEinClientDenZugAnBoardSendetAsync(jb, AufgabeAnlegen.Board, "{\"aufgabe\":\"keine GUID\"}");

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "aufgabe.ungueltig");
        Assert.That(await fall.ProtokollEnthaeltAsync(_ => Abweisungen(fall).Count == 1), Is.True);
        Assert.That(Abweisungen(fall).Single().Zahl("boardid"), Is.Null, "ein Board, das der Benutzer nicht sieht, wird nicht genannt");
    }

    [Test]
    public async Task Wenn_die_Stufe_Debug_ist_dann_steht_die_Titelmarke_auch_als_Adresse_weder_in_Datei_noch_in_Konsole()
    {
        const string marke = "zebraquokka";
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync("Debug");
        var adresse = await fall.GegebenMiHatBoardAngelegtAsync("Zebraquokka Marke");
        Assert.That(adresse, Does.Contain(marke));

        var antwort = await fall.WennEinClientDenZugAnBoardSendetAsync(await fall.MiAsync(), adresse, "{\"aufgabe\":\"keine GUID\"}");

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "aufgabe.ungueltig");
        Assert.That(await fall.ProtokollEnthaeltAsync(IstDebugzeileDesZuges), Is.True,
            "Positivkontrolle: die Debug-Zeile der abgewiesenen Anfrage steht da");
        var debugzeile = fall.Konsolenprotokoll().Single(IstDebugzeileDesZuges);
        Assert.That(debugzeile.Text("pfad"), Is.EqualTo(Vorlage));
        Assert.That(debugzeile.Zahl("dauer_ms"), Is.Not.Null);
        Assert.That(fall.Dateiprotokoll().Where(zeile => zeile.Ereignis == "anfrage.beantwortet"), Is.Not.Empty, "Positivkontrolle: die Datei hat Debug-Zeilen");
        Assert.That(fall.Konsolenausgabe(), Has.None.Contains(marke).IgnoreCase);
        Assert.That(fall.Dateiprotokoll().Select(zeile => zeile.Roh), Has.None.Contains(marke).IgnoreCase);
    }

    private static bool IstDebugzeileDesZuges(Protokollzeile zeile) =>
        zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") == 400 && zeile.Text("pfad")?.Contains("bewegen", StringComparison.Ordinal) == true;

    private static List<Protokollzeile> Abweisungen(AufgabeAnlegen fall) =>
        fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.bewegen-abgewiesen").ToList();
}
