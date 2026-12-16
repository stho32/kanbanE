using KanbanE.BL.Aufgaben;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Ereignisse.Nachtragen;

// F0071 B1145/B1146 und F0070 B1142, Angriffsmatrix I0041 K1, K2, A1–A8, B1, B4, B6, D1, D3, E2, F8, H2: Anlegen mit früherem Zeitpunkt gegen SQL Server.
[TestFixture]
public sealed class NachtragenAnlegenTests
{
    private static readonly DateTimeOffset T = Boardwelt.Zehn;

    [Test]
    public async Task Wenn_die_Administratorin_mit_frueherem_Zeitpunkt_anlegt_dann_tragen_Ereignis_und_Zugang_den_Nachtrag_und_die_Aufgabe_ist_heute_angelegt()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var verteiler = new AufzeichnenderVerteiler(welt.Welt.Verbindung);

        var ergebnis = await welt.LegeAnAsync(welt.Welt.Mi, "Altlast übernehmen", Nachtragswelt.Fruehjahr, verteiler);

        var angelegt = ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe;
        Assert.That(angelegt.Nachgetragen, Is.True);
        Assert.That(angelegt.Nummer, Is.EqualTo(1));
        var person = $"BenutzerId = {welt.Welt.Mi.Id} AND PersonId = {welt.Welt.Mi.EigenePersonId}";
        Assert.That(await welt.ZaehleHistorieAsync("dbo.AufgabeEreignis", angelegt.Id, Nachtragswelt.Fruehjahr, T, true, $"Art = 'aufgabe.angelegt' AND {person}"),
            Is.EqualTo(1), "aufgabe.angelegt trägt den fachlichen Zeitpunkt, die Schreibzeit, das Kennzeichen und die Handelnden");
        Assert.That(await welt.ZaehleHistorieAsync("dbo.Spaltenwechsel", angelegt.Id, Nachtragswelt.Fruehjahr, T, true, $"VonSpalteId IS NULL AND {person}"),
            Is.EqualTo(1), "der Zugang trägt dieselben Werte");
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung,
            $"SELECT COUNT(*) FROM dbo.Aufgabe WHERE Id = '{angelegt.Id}' AND AngelegtAm = '{T:O}' AND GeaendertAm = '{T:O}'"), Is.EqualTo(1),
            "der Anlegezeitpunkt der Aufgabe bleibt die Schreibzeit");
    }

    [Test]
    public async Task Wenn_ohne_Zeitpunkt_angelegt_wird_dann_tragen_beide_Zeitpunkte_die_Schreibzeit_ohne_Nachtrag()
    {
        await using var welt = await Nachtragswelt.StarteAsync();

        var aufgabe = await welt.LegeAnOhneNachtragAsync("Heute");

        Assert.That(await welt.ZaehleHistorieAsync("dbo.AufgabeEreignis", aufgabe, T, T, false), Is.EqualTo(1));
        Assert.That(await welt.ZaehleHistorieAsync("dbo.Spaltenwechsel", aufgabe, T, T, false), Is.EqualTo(1));
    }

    [TestCase(1)]
    [TestCase(30)]
    [TestCase(60)]
    public async Task Wenn_die_Uhr_des_Absenders_bis_60_Sekunden_vorgeht_dann_gilt_die_Schreibzeit_ohne_Nachtrag(int sekunden)
    {
        await using var welt = await Nachtragswelt.StarteAsync();

        var aufgabe = await welt.LegeAnOhneNachtragAsync("Uhr geht vor", T.AddSeconds(sekunden));

        Assert.That(await welt.ZaehleHistorieAsync("dbo.AufgabeEreignis", aufgabe, T, T, false), Is.EqualTo(1));
        Assert.That(await welt.ZaehleHistorieAsync("dbo.Spaltenwechsel", aufgabe, T, T, false), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Superadministration_nachtraegt_dann_ist_sie_der_Benutzer_der_Zeilen()
    {
        await using var welt = await Nachtragswelt.StarteAsync();

        var ergebnis = await welt.LegeAnAsync(welt.Welt.Superadmin, "Übernommen", Nachtragswelt.Fruehjahr);

        var aufgabe = ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id;
        Assert.That(await welt.ZaehleHistorieAsync("dbo.Spaltenwechsel", aufgabe, Nachtragswelt.Fruehjahr, T, true,
            $"BenutzerId = {welt.Welt.Superadmin.Id}"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Bearbeiter_einen_Zeitpunkt_schickt_dann_ist_das_Recht_fehlt_fuer_jeden_Wert_und_nichts_entsteht()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        DateTimeOffset[] werte =
        [
            Nachtragswelt.Fruehjahr, T, T.AddSeconds(30), T.AddSeconds(60), T.AddTicks(-1), T.AddHours(1), new(1999, 12, 31, 23, 59, 59, TimeSpan.Zero)
        ];
        var vorher = await BestandAsync(welt);

        foreach (var wert in werte)
        {
            var ergebnis = await welt.LegeAnAsync(welt.Welt.Jb, "Nachtrag", wert);
            Assert.That(ergebnis, Is.EqualTo(new Aufgabenanlageergebnis.OhneNachtragsrecht(welt.Board.Id)), wert.ToString("O"));
        }

        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher));
        var heute = await welt.LegeAnAsync(welt.Welt.Jb, "Ohne Zeitpunkt", null);
        Assert.That(((Aufgabenanlageergebnis.AufgabeAngelegt)heute).Aufgabe.Nummer, Is.EqualTo(1), "kein Nummernkreis verbraucht");
    }

    [Test]
    public async Task Wenn_die_Prueffolge_durchlaufen_wird_dann_antwortet_jede_Stufe_ohne_den_Zustand_der_naechsten()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var vorher = await BestandAsync(welt);

        var eingeladen = await EingeladenAsync(welt, 1, T.AddHours(1));
        await welt.Welt.EntziehAsync(welt.Board, welt.Welt.Jb);
        var ohneSicht = await welt.LegeAnAsync(welt.Welt.Jb, "x", Nachtragswelt.Fruehjahr);
        var unbekannt = await welt.LegeAnAsync(welt.Welt.Jb, "x", Nachtragswelt.Fruehjahr, board: "gibt-es-nicht");
        var zukunft = await welt.LegeAnAsync(welt.Welt.Mi, "x", T.AddHours(1));
        var zuFrueh = await welt.LegeAnAsync(welt.Welt.Mi, "x", new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero));

        Assert.That(eingeladen, Is.EqualTo(new Aufgabenanlageergebnis.OhneBearbeitungsrecht(welt.Board.Id)), "Bearbeitungsrecht vor Nachtragsrecht");
        Assert.That(ohneSicht, Is.EqualTo(new Aufgabenanlageergebnis.OhneSichtbaresBoard()));
        Assert.That(unbekannt, Is.EqualTo(ohneSicht), "unsichtbar und unbekannt sind nicht zu unterscheiden");
        Assert.That(zukunft, Is.EqualTo(new Aufgabenanlageergebnis.ZeitpunktAbgewiesen("zeitpunkt.zukunft", welt.Board.Id)));
        Assert.That(zuFrueh, Is.EqualTo(new Aufgabenanlageergebnis.ZeitpunktAbgewiesen("zeitpunkt.zu-frueh", welt.Board.Id)));
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Nachtrag_gelingt_dann_meldet_der_Strom_die_Schreibzeit_und_die_Felderliste_bleibt_dieselbe()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var verteiler = new AufzeichnenderVerteiler(welt.Welt.Verbindung);

        await welt.LegeAnAsync(welt.Welt.Mi, "Altlast", Nachtragswelt.Fruehjahr, verteiler);
        await welt.LegeAnAsync(welt.Welt.Mi, "Heute", null, verteiler);

        var meldungen = verteiler.Meldungen.Select(eintrag => eintrag.Ereignis).ToList();
        Assert.That(meldungen, Has.Count.EqualTo(2));
        var nachgetragen = Strommeldung.Bilde(meldungen[0], "entwicklung")!;
        var heute = Strommeldung.Bilde(meldungen[1], "entwicklung")!;
        Assert.That(nachgetragen, Does.Contain($"\"zeit\":\"{T:yyyy-MM-ddTHH:mm:ss}"), "zeit ist die Schreibzeit");
        Assert.That(nachgetragen, Does.Not.Contain("2026-03-01"));
        Assert.That(nachgetragen, Does.Contain($"id: {meldungen[0].Nr}\n"));
        Assert.That(Feldnamen(nachgetragen), Is.EqualTo(Feldnamen(heute)), "kein zeitpunkt, kein nachgetragen im Rahmen");
        Assert.That(meldungen.Select(m => m.Zeitpunkt), Is.EqualTo(new[] { Nachtragswelt.Fruehjahr, T }));
        Assert.That(meldungen.Select(m => m.Schreibzeit), Is.All.EqualTo(T));
    }

    [Test]
    public async Task Wenn_eine_Aktion_laeuft_dann_fragt_sie_die_Uhr_genau_einmal()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var uhr = new ZaehlendeUhr(T);
        var anlegen = new AufgabeAnlegen(welt.Welt.Verbindung, uhr, new LeererEreignisverteiler(), Guid.NewGuid);

        await anlegen.AusfuehrenAsync(welt.Welt.Mi, new Aufgabenanfrage("Einmal", "entwicklung", [], null, new Nachtragswunsch(Nachtragswelt.Fruehjahr)));

        Assert.That(uhr.Aufrufe, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Nachtrag_nach_dem_Schreiben_zurueckrollt_dann_steht_keine_Zeile_in_der_Historie()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var vorher = await BestandAsync(welt);

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => LegeNachgetragenAnUndWirfAsync(welt));

        Assert.That(fehler!.Message, Is.EqualTo("Abbruch nach dem Nachtrag"));
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher));
    }

    private static async Task LegeNachgetragenAnUndWirfAsync(Nachtragswelt welt)
    {
        var plaetze = new KanbanE.BL.Boards.Platzierung.PlatzRepository();
        var schritt = new Aufgabenanlegeschritt();
        var zeit = new Zeitangabe(Nachtragswelt.Fruehjahr, T, true);
        await new SqlZugriff().MitVerbindungAsync(welt.Welt.Verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var ort = (await plaetze.LiesAnlageortAsync(tx, welt.Board.Id, null, CancellationToken.None))!;
            // Dieselbe Kennung: das Eintragen der Nummer trifft genau die Zeile, die eben entstand (I0098 zählt die getroffenen Zeilen).
            var id = Guid.NewGuid();
            await schritt.LegeAnAsync(tx, ort, id, welt.Welt.Mi, "Nachtrag", [], zeit, CancellationToken.None);
            await schritt.NummeriereAsync(tx, ort, id, CancellationToken.None);
            return await Task.FromException<int>(new InvalidOperationException("Abbruch nach dem Nachtrag"));
        }, CancellationToken.None), CancellationToken.None);
    }

    private static async Task<Aufgabenanlageergebnis> EingeladenAsync(Nachtragswelt welt, byte stufe, DateTimeOffset wert)
    {
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, stufe);
        return await welt.LegeAnAsync(welt.Welt.Jb, "x", wert);
    }

    private static string[] Feldnamen(string meldung)
    {
        var daten = meldung.Split("data: ")[1].Split('\n')[0];
        using var dokument = System.Text.Json.JsonDocument.Parse(daten);
        return dokument.RootElement.EnumerateObject().Select(eigenschaft => eigenschaft.Name).ToArray();
    }

    private static async Task<long[]> BestandAsync(Nachtragswelt welt)
    {
        string[] tabellen = ["dbo.Aufgabe", "dbo.Platz", "dbo.AufgabeEreignis", "dbo.Spaltenwechsel"];
        var bestand = new List<long>();
        foreach (var tabelle in tabellen)
        {
            bestand.Add(await welt.ZaehleAsync(tabelle));
        }

        bestand.Add((long)(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, "SELECT CAST(ISNULL(SUM(Letzte), 0) AS BIGINT) FROM dbo.Nummernkreis"))!);
        return [.. bestand];
    }
}
