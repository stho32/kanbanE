using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using static KanbanE.AcceptanceTests.Testsprache.Aufgaben.Nachtragen;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00113 (I0041): Nachtragen über die API, ohne Browser. Die Uhr des echten Programms lässt sich nicht stellen; die genauen Grenzen (Toleranz,
// Untergrenze, Gleichheit) prüfen Einheitstest und Integrationstest mit gestellter Uhr, hier gelten Werte mit Abstand zur Uhr des Tests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class NachtragenTests
{
    private const string Maerz1 = "2026-03-01T09:00:00+01:00";
    private const string Maerz2 = "2026-03-02T10:00:00+01:00";
    private static readonly DateTimeOffset Maerz1Utc = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Maerz2Utc = new(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_die_Administratorin_anlegt_und_bewegt_dann_tragen_Ereignis_Zugang_und_Wechsel_den_Nachtrag_und_die_Serverfelder()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var benutzer = await board.BenutzerIdAsync("mi");
        var person = await board.PersonIdAsync("mi");
        var inArbeit = await board.SpalteAsync(Entwicklung, "In Arbeit");
        var beginn = DateTimeOffset.UtcNow;

        var anlage = await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Altlast übernehmen", Text(Maerz1),
            ",\"geschriebenAm\":\"2020-01-01T00:00:00Z\",\"nachgetragen\":false,\"benutzerId\":999,\"personId\":999,\"Nachgetragen\":0"));

        var aufgabe = IdAus(anlage);
        var ereignis = await LiesAsync(board.Testdatenbank, "dbo.AufgabeEreignis", aufgabe);
        var zugang = await LiesAsync(board.Testdatenbank, "dbo.Spaltenwechsel", aufgabe);
        DannIstNachgetragen(ereignis, 0, Maerz1Utc, beginn, benutzer, person);
        DannIstNachgetragen(zugang, 0, Maerz1Utc, beginn, benutzer, person);
        Assert.That(await AngelegtAmAsync(board.Testdatenbank, aufgabe), Is.InRange(beginn, DateTimeOffset.UtcNow), "angelegt ist die Aufgabe heute");
        Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Nummer), Is.EqualTo(new[] { "#1" }));

        var zug = await board.WennEinClientDenZugSendetAsync(mi, Zug(aufgabe, inArbeit, Text(Maerz2)));

        Assert.That(zug.Status, Is.EqualTo(200), zug.Inhalt);
        var wechsel = await LiesAsync(board.Testdatenbank, "dbo.Spaltenwechsel", aufgabe);
        Assert.That(wechsel, Has.Count.EqualTo(2));
        DannIstNachgetragen(wechsel, 1, Maerz2Utc, beginn, benutzer, person);
        Assert.That((await board.KartenAsync("In Arbeit")).Select(karte => karte.Titel), Is.EqualTo(new[] { "Altlast übernehmen" }));
    }

    [Test]
    public async Task Wenn_ohne_Zeitpunkt_mit_null_oder_mit_Uhr_bis_30_Sekunden_vor_gesendet_wird_dann_gilt_die_Schreibzeit_ohne_Nachtrag()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var beginn = DateTimeOffset.UtcNow;

        var ohne = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Ohne", null)));
        var leer = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Leer", "null")));
        var vor = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Uhr geht vor", Text(Iso(DateTimeOffset.UtcNow.AddSeconds(20))))));

        foreach (var aufgabe in new[] { ohne, leer, vor })
        {
            DannIstNichtNachgetragen((await LiesAsync(board.Testdatenbank, "dbo.AufgabeEreignis", aufgabe)).Single(), beginn);
            DannIstNichtNachgetragen((await LiesAsync(board.Testdatenbank, "dbo.Spaltenwechsel", aufgabe)).Single(), beginn);
        }
    }

    [Test]
    public async Task Wenn_ein_Bewegen_vor_dem_Verlauf_liegt_dann_409_und_bei_Gleichheit_wird_es_angenommen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var inArbeit = await board.SpalteAsync(Entwicklung, "In Arbeit");
        var erledigt = await board.SpalteAsync(Entwicklung, "Erledigt");
        var aufgabe = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Altlast", Text(Maerz1))));
        var vorher = await board.BestandAsync();

        var davor = await board.WennEinClientDenZugSendetAsync(mi, Zug(aufgabe, inArbeit, Text("2026-03-01T07:59:59Z")));

        AufgabeAnlegen.DannWurdeAbgewiesen(davor, 409, "zeitpunkt.vor-verlauf");
        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That(await board.KartenAsync("In Arbeit"), Is.Empty, "die Karte bleibt");

        var gleich = await board.WennEinClientDenZugSendetAsync(mi, Zug(aufgabe, erledigt, Text("2026-03-01T08:00:00Z")));

        Assert.That(gleich.Status, Is.EqualTo(200), gleich.Inhalt);
        Assert.That((await LiesAsync(board.Testdatenbank, "dbo.Spaltenwechsel", aufgabe)).Select(zeile => zeile.Zeitpunkt),
            Is.EqualTo(new[] { Maerz1Utc, Maerz1Utc }));
    }

    [Test]
    public async Task Wenn_ein_Agent_ohne_Recht_mit_Zeitpunkt_schreibt_dann_403_fuer_jeden_Wert_und_nichts_entsteht()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenTkMitBearbeitungsrechtAsync();
        var tk = await board.TkAsync();
        var mi = await board.MiAsync();
        var aufgabe = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Karte", null)));
        var inArbeit = await board.SpalteAsync(Entwicklung, "In Arbeit");
        var vorher = await board.BestandAsync();
        var jetzt = Text(Iso(DateTimeOffset.UtcNow));

        foreach (var wert in new[] { Text(Maerz1), jetzt, Text(Iso(DateTimeOffset.UtcNow.AddHours(1))), Text("1999-12-31T23:59:59Z") })
        {
            AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenRumpfSendetAsync(tk, Rumpf("Nachtrag", wert)), 403, RechtFehlt);
            AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(tk, Zug(aufgabe, inArbeit, wert)), 403, RechtFehlt);
        }

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher), "keine Aufgabe, kein Wechsel, Nummernkreis unverändert");
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "aufgabe.abgewiesen" && zeile.Text("grund") == RechtFehlt), Is.True,
            "die Abweisung steht mit ihrem Grund im Protokoll");
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "aufgabe.bewegen-abgewiesen" && zeile.Text("grund") == RechtFehlt), Is.True);
        Assert.That(board.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.All.Not.Contain("2026-03-01T09").And.All.Not.Contain("1999-12-31"),
            "der gesendete Zeitwert steht nicht im Protokoll");
        var ohneFeld = await board.WennEinClientDenRumpfSendetAsync(tk, Rumpf("Heute", null));
        var mitNull = await board.WennEinClientDenRumpfSendetAsync(tk, Rumpf("Heute mit null", "null"));
        Assert.That((ohneFeld.Status, mitNull.Status), Is.EqualTo((201, 201)), "ohne Zeitpunkt bleibt alles wie bisher");
        Assert.That((await board.WennEinClientDenZugSendetAsync(tk, Zug(aufgabe, inArbeit, "null"))).Status, Is.EqualTo(200));
    }

    [Test]
    public async Task Wenn_der_Superadmin_nachtraegt_dann_ist_er_der_Benutzer_der_Zeilen_und_ohne_Ausweis_gilt_401()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var beginn = DateTimeOffset.UtcNow;

        var angelegt = await board.WennEinClientDenRumpfSendetAsync(board.Superadmin, Rumpf("Übernommen", Text(Maerz1)));
        var ohneAusweis = await board.WennEinClientDenRumpfSendetAsync(null, Rumpf("Anonym", Text(Maerz1)));

        var aufgabe = IdAus(angelegt);
        var zeilen = await LiesAsync(board.Testdatenbank, "dbo.Spaltenwechsel", aufgabe);
        Assert.That(zeilen.Single().BenutzerId, Is.EqualTo(await board.BenutzerIdAsync("superadmin")));
        Assert.That(zeilen.Single().Nachgetragen, Is.True);
        Assert.That(zeilen.Single().GeschriebenAm, Is.GreaterThanOrEqualTo(beginn));
        AufgabeAnlegen.DannWurdeAbgewiesen(ohneAusweis, 401, "anmeldung.erforderlich");
    }

    [Test]
    public async Task Wenn_Sicht_oder_Bearbeitungsrecht_fehlen_dann_antwortet_der_Weg_wie_ohne_Feld_und_Formfehler_hängen_nie_am_Board()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();
        var aufgabe = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Karte", null)));
        var inArbeit = await board.SpalteAsync(Entwicklung, "In Arbeit");
        var ohneSicht = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", Text(Maerz1)));
        var ohneSichtOhneFeld = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", null));
        var unbekannt = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", Text(Maerz1)).Replace(Entwicklung, "gibt-es-nicht", StringComparison.Ordinal));
        var formOhneSicht = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", Text("2026-03-01T09:00:00")));
        var formUnbekannt = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", Text("2026-03-01T09:00:00")).Replace(Entwicklung, "gibt-es-nicht", StringComparison.Ordinal));
        var zugOhneSicht = await board.WennEinClientDenZugSendetAsync(jb, Zug(aufgabe, inArbeit, Text(Maerz1)));
        var zugUnbekannt = await board.WennEinClientDenZugAnBoardSendetAsync(jb, "gibt-es-nicht", Zug(aufgabe, inArbeit, Text(Maerz1)));
        var zugFormOhneSicht = await board.WennEinClientDenZugSendetAsync(jb, Zug(aufgabe, inArbeit, Text("2026-03-01T09:00:00")));
        var zugFormUnbekannt = await board.WennEinClientDenZugAnBoardSendetAsync(jb, "gibt-es-nicht", Zug(aufgabe, inArbeit, Text("2026-03-01T09:00:00")));

        AufgabeAnlegen.DannWurdeAbgewiesen(ohneSicht, 404, "board.nicht-gefunden");
        Assert.That(ohneSicht.Inhalt, Is.EqualTo(ohneSichtOhneFeld.Inhalt));
        Assert.That(unbekannt.Inhalt, Is.EqualTo(ohneSicht.Inhalt), "unsichtbar und unbekannt: byte-gleich");
        AufgabeAnlegen.DannWurdeAbgewiesen(formOhneSicht, 400, Ungueltig);
        Assert.That(formUnbekannt.Inhalt, Is.EqualTo(formOhneSicht.Inhalt));
        AufgabeAnlegen.DannWurdeAbgewiesen(zugOhneSicht, 404, "board.nicht-gefunden");
        Assert.That(zugUnbekannt.Inhalt, Is.EqualTo(zugOhneSicht.Inhalt));
        AufgabeAnlegen.DannWurdeAbgewiesen(zugFormOhneSicht, 400, Ungueltig);
        Assert.That(zugFormUnbekannt.Inhalt, Is.EqualTo(zugFormOhneSicht.Inhalt));

        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var eingeladen = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", Text(Maerz1)));
        var eingeladenOhneFeld = await board.WennEinClientDenRumpfSendetAsync(jb, Rumpf("x", null));
        AufgabeAnlegen.DannWurdeAbgewiesen(eingeladen, 403, "recht.fehlt");
        Assert.That(eingeladen.Inhalt, Is.EqualTo(eingeladenOhneFeld.Inhalt), "Bearbeitungsrecht vor Nachtragsrecht");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(jb, Zug(aufgabe, inArbeit, Text(Maerz1))), 403, "recht.fehlt");
    }

    [TestCase("\"2026-03-01T09:00:00\"")]
    [TestCase("\"2026-03-01\"")]
    [TestCase("\" 2026-03-01T08:00:00Z\"")]
    [TestCase("\"2026-03-01T08:59:60Z\"")]
    [TestCase("\"2026-03-01T08:00:00+14:01\"")]
    [TestCase("\"2026-03-01T08:00:00.12345678Z\"")]
    [TestCase("\"2026-03-01t08:00:00z\"")]
    [TestCase("\"2026-03-01 08:00:00Z\"")]
    [TestCase("5")]
    [TestCase("true")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("\"\"")]
    public async Task Wenn_der_Zeitpunkt_ungueltig_ist_dann_400_ohne_Wirkung_und_ohne_den_Wert_in_Antwort_und_Protokoll(string wert)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var aufgabe = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Karte", null)));
        var vorher = await board.BestandAsync();
        var markiert = wert.Replace("2026", "markenwort-41", StringComparison.Ordinal);

        var anlage = await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("x", markiert));
        var zug = await board.WennEinClientDenZugSendetAsync(mi, Zug(aufgabe, await board.SpalteAsync(Entwicklung, "In Arbeit"), markiert));

        AufgabeAnlegen.DannWurdeAbgewiesen(anlage, 400, Ungueltig);
        AufgabeAnlegen.DannWurdeAbgewiesen(zug, 400, Ungueltig);
        Assert.That(anlage.Inhalt, Is.EqualTo("{\"fehler\":\"zeitpunkt.ungueltig\"}"));
        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Roh.Contains("zeitpunkt.ungueltig", StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Abweisung steht im Protokoll");
        Assert.That(board.Konsolenausgabe(), Has.None.Contain("markenwort-41"));
        Assert.That(board.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("markenwort-41"));
        Assert.That(board.Dateiprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("markenwort-41"));
    }

    [Test]
    public async Task Wenn_der_Schluessel_doppelt_oder_der_Name_anders_geschrieben_ist_dann_400_und_nie_letzter_gewinnt()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var tk = await ErzeugeTkAsync(board);
        var aufgabe = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Karte", null)));
        var inArbeit = await board.SpalteAsync(Entwicklung, "In Arbeit");
        var vorher = await board.BestandAsync();
        var gut = Text("2026-03-01T08:00:00Z");
        string[] koerper =
        [
            $$"""{"titel":"x","board":"entwicklung","zeitpunkt":{{gut}},"zeitpunkt":null}""",
            $$"""{"titel":"x","board":"entwicklung","zeitpunkt":null,"zeitpunkt":{{gut}}}""",
            $$"""{"titel":"x","board":"entwicklung","zeitpunkt":{{gut}},"zeitpunkt":{{gut}}}""",
            $$"""{"titel":"x","board":"entwicklung","Zeitpunkt":{{gut}}}""",
            $$"""{"titel":"x","board":"entwicklung","ZEITPUNKT":{{gut}}}""",
            $$"""{"titel":"x","board":"entwicklung","zeitPunkt":null}"""
        ];

        foreach (var rumpf in koerper)
        {
            foreach (var cookie in new[] { mi, tk })
            {
                AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenRumpfSendetAsync(cookie, rumpf), 400, Ungueltig);
                var zug = rumpf.Replace("\"titel\":\"x\",\"board\":\"entwicklung\"", $"\"aufgabe\":\"{aufgabe}\",\"spalte\":{inArbeit}", StringComparison.Ordinal);
                AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(cookie, zug), 400, Ungueltig);
            }
        }

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        var escaped = await board.WennEinClientDenRumpfSendetAsync(mi, $$"""{"titel":"x","board":"entwicklung","zeitpunkt":{{gut}}}""");
        Assert.That(IdAus(escaped), Is.Not.EqualTo(Guid.Empty), "Positivkontrolle: einmal und maskiert gilt der Name wie geschrieben");
        AufgabeAnlegen.DannWurdeAbgewiesen(
            await board.WennEinClientDenRumpfSendetAsync(tk, $$"""{"titel":"x","board":"entwicklung","zeitpunkt":{{gut}}}"""), 403, RechtFehlt);
    }

    [Test]
    public async Task Wenn_der_Zeitpunkt_in_der_Zukunft_oder_vor_2000_liegt_dann_400_und_ein_Bearbeiter_erfaehrt_nichts_davon()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var tk = await ErzeugeTkAsync(board);
        var zukunft = Text(Iso(DateTimeOffset.UtcNow.AddHours(1)));
        var vorher = await board.BestandAsync();

        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("x", zukunft)), 400, "zeitpunkt.zukunft");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("x", Text("1999-12-31T23:59:59Z"))), 400, "zeitpunkt.zu-frueh");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenRumpfSendetAsync(tk, Rumpf("x", zukunft)), 403, RechtFehlt);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_nachgetragen_wird_dann_steht_eine_Protokollzeile_ohne_Zeitwert_und_ohne_Nachtrag_keine()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var benutzer = await board.BenutzerIdAsync("mi");
        var boardId = await board.BoardIdAsync(Entwicklung);
        await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Heute", null));
        var aufgabe = IdAus(await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("Altlast", Text(Maerz1))));
        await board.WennEinClientDenZugSendetAsync(mi, Zug(aufgabe, await board.SpalteAsync(Entwicklung, "In Arbeit"), Text(Maerz2)));
        const string gesendet = "2031-07-08T09:10:11Z";
        await board.WennEinClientDenRumpfSendetAsync(mi, Rumpf("x", Text(gesendet)));

        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "aufgabe.nachgetragen" && zeile.Text("art") == "aufgabe.bewegt"), Is.True);

        var zeilen = board.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.nachgetragen").ToList();
        Assert.That(zeilen.Select(zeile => zeile.Text("art")), Is.EqualTo(new[] { "aufgabe.angelegt", "aufgabe.bewegt" }), "genau eine je Nachtrag, keine für das heutige Anlegen");
        Assert.That(zeilen.Select(zeile => zeile.Zahl("benutzerid")), Is.All.EqualTo(benutzer));
        Assert.That(zeilen.Select(zeile => zeile.Zahl("boardid")), Is.All.EqualTo(boardId));
        Assert.That(zeilen.Select(zeile => zeile.Text("aufgabeid")), Is.All.EqualTo(aufgabe.ToString()));
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.All.Not.Contain("2026-03").And.All.Not.Contain("T09:00:00").And.All.Not.Contain("T10:00:00"),
            "der gesendete Zeitwert steht nicht im Protokoll");
        var abweisung = board.Konsolenprotokoll().Single(zeile => zeile.Ereignis == "aufgabe.abgewiesen" && zeile.Text("grund") == "zeitpunkt.zukunft");
        Assert.That(abweisung.Roh, Does.Not.Contain("2031-07-08"), "der gesendete Zeitwert steht nicht im Protokoll");
    }

    private static async Task<string> ErzeugeTkAsync(AufgabeAnlegen board)
    {
        await board.GegebenTkMitBearbeitungsrechtAsync();
        return await board.TkAsync();
    }
}
