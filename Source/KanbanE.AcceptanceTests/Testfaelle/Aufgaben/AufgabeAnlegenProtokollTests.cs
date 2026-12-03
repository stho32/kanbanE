using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit 3 zu I0094 nach dem Observability-Review: das Protokoll des Schreibwegs ist überwachbar (p95 unter 300 ms aus R00009),
// jede Zeile nennt den Benutzer, und ein Abbruch durch den Client ist kein Serverfehler.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeAnlegenProtokollTests
{
    private static string[] Mi => ["mi"];
    private const string Marke = "Prüfmarke-Zebra-4711";
    private const int LangsamAbMillisekunden = 1000;

    [Test]
    public async Task Wenn_eine_Anlage_eine_Sekunde_oder_laenger_dauert_dann_steht_anfrage_langsam_fuer_POST_ohne_Titel_und_Rohpfad_und_eine_schnelle_nicht()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();
        await fall.WennEinClientAnlegtAsync(mi, "Eins", zustaendige: Mi);
        await fall.WennEinClientAnlegtAsync(mi, "Zwei", zustaendige: Mi);

        Task<Apiantwort> langsam;
        await using (await fall.HalteDieBoardtabelleGesperrtAsync())
        {
            langsam = fall.WennEinClientAnlegtAsync(mi, Marke, zustaendige: Mi);
            // Erzeugt eine langsame Anfrage; das Urteil nutzt ausschließlich die gemessene Serverdauer.
            await Task.Delay(1500);
        }

        var antwort = await langsam;
        AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#3", Marke, "Zu erledigen", "mi");
        await fall.WennDerServerGeordnetBeendetWirdAsync();

        var protokoll = fall.Konsolenprotokoll();
        var anlagen = protokoll.Where(zeile => zeile.Ereignis == "aufgabe.angelegt").ToArray();
        Assert.That(anlagen.Select(zeile => zeile.Zahl("nummer")), Is.EqualTo(new[] { 1, 2, 3 }));
        var warnungen = protokoll.Where(zeile => IstPostEreignis(zeile, "anfrage.langsam")).ToLookup(zeile => zeile.Anfrage);
        PruefeWarnungJePost(protokoll, anlagen, warnungen);

        var gesperrteAnlage = anlagen.Single(zeile => zeile.Zahl("nummer") == 3);
        Assert.That(warnungen[gesperrteAnlage.Anfrage], Has.Exactly(1).Items, "Die gesperrte Anlage hat genau eine Warnung");
        var zeile = warnungen[gesperrteAnlage.Anfrage].Single();
        Assert.Multiple(() =>
        {
            Assert.That(zeile.Stufe, Is.EqualTo("Warning"));
            Assert.That(zeile.Zahl("status"), Is.EqualTo(201));
            Assert.That(zeile.Text("route"), Is.EqualTo("/api/aufgaben"), "die Vorlage der Route");
            Assert.That(zeile.Zahl("dauer_ms"), Is.GreaterThanOrEqualTo(LangsamAbMillisekunden));
            Assert.That(zeile.Hat("pfad"), Is.False, "kein Rohpfad");
            Assert.That(zeile.Roh, Does.Not.Contain(Marke), "kein Titel");
        });
    }

    private static void PruefeWarnungJePost(IReadOnlyList<Protokollzeile> protokoll, Protokollzeile[] anlagen, ILookup<string, Protokollzeile> warnungen)
    {
        var antworten = protokoll.Where(zeile => IstPostEreignis(zeile, "anfrage.beantwortet")).ToArray();
        var anfragen = antworten.Select(zeile => zeile.Anfrage).ToArray();
        Assert.That(anfragen, Is.All.Not.Empty);
        Assert.That(anfragen, Is.Unique);
        Assert.That(anfragen, Is.SupersetOf(anlagen.Select(zeile => zeile.Anfrage)), "Antwortzeile je Anlage");
        Assert.That(anfragen, Is.SupersetOf(warnungen.Select(gruppe => gruppe.Key)), "Keine Warnung ohne Antwortzeile");
        foreach (var antwort in antworten)
        {
            var dauer = antwort.Zahl("dauer_ms");
            Assert.That(dauer, Is.Not.Null, "Gemessene Dauer der Antwort");
            var erwartet = Convert.ToInt32(dauer >= LangsamAbMillisekunden);
            Assert.That(warnungen[antwort.Anfrage], Has.Exactly(erwartet).Items, $"{antwort.Anfrage}: POST mit {dauer} ms");
        }
    }

    private static bool IstPostEreignis(Protokollzeile zeile, string ereignis) =>
        zeile.Ereignis == ereignis && zeile.Text("methode") == "POST";

    [Test]
    public async Task Wenn_angelegt_oder_abgewiesen_wird_dann_nennt_jede_aufgabe_Zeile_den_Benutzer_und_nur_die_413_ist_eine_Warnung()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var miId = await fall.BenutzerIdAsync("mi");
        var jbId = await fall.BenutzerIdAsync("jb");
        const string gut = """{"titel":"Login reparieren","board":"entwicklung","zustaendige":["mi"]}""";

        await fall.WennEinClientAnlegtAsync(mi, Marke, zustaendige: Mi);
        await fall.WennEinClientAnlegtAsync(mi, "", zustaendige: Mi);
        await fall.WennEinClientAnlegtAsync(jb, Marke, zustaendige: ["jb"]);
        await fall.WennEinClientDenRumpfSendetAsync(mi, gut, inhaltstyp: "text/plain");
        await fall.WennEinClientDenRumpfSendetAsync(mi, "{");
        await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"x","board":"entwicklung","zustaendige":[1]}""");
        await fall.WennEinClientDenRumpfSendetAsync(mi, gut.PadRight(16 * 1024 + 1));
        await fall.ProtokollEnthaeltAsync(_ => Aufgabenzeilen(fall).Count >= 7);

        var zeilen = Aufgabenzeilen(fall);
        Assert.That(zeilen.Select(zeile => (zeile.Ereignis, Grund: zeile.Text("grund"), Benutzer: zeile.Zahl("benutzerid"))), Is.EqualTo(new (string, string?, int?)[]
        {
            ("aufgabe.angelegt", null, miId),
            ("aufgabe.abgewiesen", "titel.ungueltig", miId),
            ("aufgabe.abgewiesen", "board.nicht-gefunden", jbId),
            ("aufgabe.abgewiesen", "anfrage.kein-json", miId),
            ("aufgabe.abgewiesen", "anfrage.ungueltig", miId),
            ("aufgabe.abgewiesen", "zustaendige.ungueltig", miId),
            ("aufgabe.abgewiesen", "anfrage.zu-gross", miId)
        }));
        Assert.That(zeilen.Where(zeile => zeile.Stufe == "Warning").Select(zeile => zeile.Text("grund")), Is.EqualTo(new[] { "anfrage.zu-gross" }),
            "die übergroße Anfrage ist wie bei den anderen Endpunkten eine Warnung, die übrigen Abweisungen sind Information");
        Assert.That(fall.Konsolenausgabe(), Has.None.Contains(Marke), "der Titel steht auf keiner Stufe im Protokoll");
    }

    [Test]
    public async Task Wenn_der_Client_waehrend_des_Wartens_auf_die_Datenbank_aufgibt_dann_steht_kein_anfrage_fehlgeschlagen_im_Protokoll()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        await fall.WennEinClientAnlegtAsync(mi, "Eins", zustaendige: Mi);

        Apiantwort aufgegeben;
        await using (await fall.HalteDieBoardtabelleGesperrtAsync())
        {
            aufgegeben = await fall.WennEinClientAnlegtUndAufgibtAsync(mi, Marke, 700);
            await Task.Delay(1500);
        }

        Assert.That(aufgegeben.Status, Is.Zero, "Positivkontrolle: der Client hat die Antwort nie bekommen");
        var kontrolle = await fall.WennEinClientAnlegtAsync(mi, "Danach", zustaendige: Mi);
        AufgabeAnlegen.DannIstAngelegt(kontrolle, "entwicklung#2", "Danach", "Zu erledigen", "mi");
        Assert.That(await fall.ProtokollEnthaeltAsync(_ => fall.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "aufgabe.angelegt") == 2), Is.True,
            "Positivkontrolle: nur die erste und die Kontroll-Anlage sind angelegt");
        Assert.That(fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen").Select(zeile => zeile.Roh), Is.Empty,
            "ein Abbruch durch den Client ist kein Fehler des Servers");
        Assert.That(fall.Konsolenprotokoll().Where(zeile => zeile.Stufe == "Error"), Is.Empty);
    }

    private static List<Protokollzeile> Aufgabenzeilen(AufgabeAnlegen fall) =>
        fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("aufgabe.", StringComparison.Ordinal)).ToList();
}
