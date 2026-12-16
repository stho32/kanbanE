using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.OhneBoard;

// B1596 und B1597 (R00154, ADR-0108 Festlegungen 3 bis 5, Angriffsmatrix I0098 K1, V3 bis V7): die zwei Schritte des Anlegens ohne Board.
// Der Aufrufer des zweiten Schrittes ist das Auflegen auf ein Board (I0129); bis es das gibt, setzt der Test den Platz selbst und ruft den Schritt danach,
// wie es I0129 tun wird (Aufgabenzeile, Platz, Zähler zuletzt).
[TestFixture]
public sealed class AufgabenanlegeschrittOhneBoardTests
{
    private const string Titel = "Login reparieren";

    [Test]
    public async Task Wenn_ohne_Platz_angelegt_wird_dann_gibt_es_Aufgabe_Zustaendige_und_ein_Ereignis_ohne_Board_und_keinen_Platz_keine_Nummer_keinen_Zaehlerschritt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        await LegeZaehlerprobeAnAsync(welt);
        var id = Guid.NewGuid();
        var mi = await PersonIdAsync(welt, "mi");

        await InTransaktionAsync(welt, tx => new Aufgabenanlegeschritt().LegeOhnePlatzAnAsync(tx, id, welt.Mi, Titel, [mi], Zeitangabe.Jetzt(welt.Uhr.GetUtcNow()),
            CancellationToken.None));

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(a.Titel, '|', ISNULL(CAST(a.NummernkreisId AS VARCHAR(10)), 'null'), '|', ISNULL(CAST(a.Nummer AS VARCHAR(10)), 'null'), '|', a.Version)
              FROM dbo.Aufgabe a
             WHERE a.Id = '{id}';
            """), Is.EqualTo("Login reparieren|null|null|1"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{id}' AND PersonId = {mi};"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId = '{id}';"), Is.EqualTo(0), "kein Platz");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spaltenwechsel WHERE AufgabeId = '{id}';"), Is.EqualTo(0), "kein Zugang");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(0), "kein Zählerschritt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(COUNT(*), '|', MAX(Art), '|', MAX(ISNULL(CAST(BoardId AS VARCHAR(10)), 'null')), '|', MAX(PersonId), '|', MAX(BenutzerId))
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{id}';
            """), Is.EqualTo($"1|aufgabe.angelegt|null|{mi}|{welt.Mi.Id}"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(JSON_VALUE(NeuerWert, '$.titel'), '|', JSON_VALUE(NeuerWert, '$.zustaendigeIds[0]'), '|', ISNULL(JSON_VALUE(NeuerWert, '$.boardId'), 'ohne'),
                          '|', ISNULL(JSON_VALUE(NeuerWert, '$.spalteId'), 'ohne'), '|', ISNULL(JSON_VALUE(NeuerWert, '$.key'), 'ohne'))
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{id}';
            """), Is.EqualTo($"{Titel}|{mi}|ohne|ohne|ohne"), "der Wert nennt weder Board noch Spalte noch Schlüssel");
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_dem_Anlegen_ohne_Platz_zurueckrollt_dann_steht_nichts()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var id = Guid.NewGuid();

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => InTransaktionAsync(welt, async tx =>
        {
            await new Aufgabenanlegeschritt().LegeOhnePlatzAnAsync(tx, id, welt.Mi, Titel, [], Zeitangabe.Jetzt(welt.Uhr.GetUtcNow()), CancellationToken.None);
            throw new InvalidOperationException("Abbruch nach dem Schritt");
        }));

        Assert.That(fehler!.Message, Is.EqualTo("Abbruch nach dem Schritt"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Aufgabe WHERE Id = '{id}';"), Is.EqualTo(0));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{id}';"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_eine_boardlose_Aufgabe_zum_ersten_Mal_auf_ein_Board_kommt_dann_traegt_sie_die_naechste_Nummer_des_Kreises_des_Zielboards_mit_einem_Zaehlerschritt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        await welt.MiLegtAnAsync("Bau");
        await LegeAufgabenAnAsync(welt, "entwicklung", 2);
        await LegeZaehlerprobeAnAsync(welt);
        var id = await LegeBoardloseAufgabeAnAsync(welt);

        var nummer = await LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, id);

        Assert.That(nummer, Is.EqualTo(3));
        Assert.That(await NummerUndKreisAsync(welt, id), Is.EqualTo("entwicklung#3"));
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(3));
        Assert.That(await LetzteAsync(welt, "bau"), Is.EqualTo(0), "der Kreis des anderen Boards zählt nicht");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(1), "genau ein Zählerschritt");
    }

    [Test]
    public async Task Wenn_die_Aufgabe_schon_eine_Nummer_hat_dann_bleibt_sie_in_jedem_Zustand_und_kein_Kreis_zaehlt_weiter()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var bau = await welt.MiLegtAnAsync("Bau");
        await LegeAufgabenAnAsync(welt, "entwicklung", 2);
        var id = await LegeBoardloseAufgabeAnAsync(welt);
        await LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, id);
        await LegeZaehlerprobeAnAsync(welt);
        var letzteEntwicklung = await LetzteAsync(welt, "entwicklung");

        var aufBau = await LegeAufAsync(welt, new Aufgabenanlegeschritt(), bau, id);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            UPDATE dbo.Board
               SET StandardNummernkreisId = (SELECT Id FROM dbo.Nummernkreis WHERE Kennung = N'bau')
             WHERE Id = {entwicklung.Id};
            """);
        await welt.EntferneAsync(id);
        var nachUmstellen = await LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, id);
        await welt.LoescheBoardAsync(entwicklung);
        await welt.EntferneAsync(id);
        var wiederAufgelegt = await LegeAufAsync(welt, new Aufgabenanlegeschritt(), bau, id);

        Assert.That(new[] { aufBau, nachUmstellen, wiederAufgelegt }, Is.EqualTo(new long[] { 3, 3, 3 }));
        Assert.That(await NummerUndKreisAsync(welt, id), Is.EqualTo("entwicklung#3"), "Kreis und Nummer bleiben, auch nach Umstellen, Löschen und erneutem Auflegen");
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(letzteEntwicklung));
        Assert.That(await LetzteAsync(welt, "bau"), Is.EqualTo(0), "der Kreis von Bau zählt nie");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(0), "kein Zählerschritt nach dem ersten Platz");
    }

    [Test]
    public async Task Wenn_die_Aufgabe_mit_Nummer_aus_einem_fremden_Kreis_auf_ein_Board_kommt_dann_wird_nichts_geschrieben_und_die_Nummer_bleibt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var bau = await welt.MiLegtAnAsync("Bau");
        await LegeAufgabenAnAsync(welt, "bau", 4);
        var id = await LegeBoardloseAufgabeAnAsync(welt);
        await LegeAufAsync(welt, new Aufgabenanlegeschritt(), bau, id);
        await LegeZaehlerprobeAnAsync(welt);
        var vorher = await StandAsync(welt);

        var nummer = await LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, id);

        Assert.That(nummer, Is.EqualTo(5), "die Nummer von Bau bleibt, das Ziel Entwicklung zählt nicht");
        Assert.That(await NummerUndKreisAsync(welt, id), Is.EqualTo("bau#5"));
        Assert.That(await StandAsync(welt), Is.EqualTo(vorher), "Zähler aller Kreise unverändert");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(0), "0 UPDATE am Zähler");
    }

    [Test]
    public async Task Wenn_zwei_erste_Plaetze_gleichzeitig_kommen_dann_gibt_es_genau_eine_Nummer_einen_Zaehlerschritt_und_der_zweite_sieht_die_Nummer_des_ersten()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var bau = await welt.MiLegtAnAsync("Bau");
        await LegeAufgabenAnAsync(welt, "entwicklung", 2);
        await LegeZaehlerprobeAnAsync(welt);
        var id = await LegeBoardloseAufgabeAnAsync(welt);
        var erreicht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = new Aufgabenanlegeschritt { NachDerSperre = async _ => { erreicht.SetResult(); await frei.Task; } };

        var ersterPlatz = LegeAufAsync(welt, erster, entwicklung, id);
        await erreicht.Task;
        var zweiterPlatz = LegeAufAsync(welt, new Aufgabenanlegeschritt(), bau, id);
        var wartet = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiterPlatz);
        frei.SetResult();
        var ersteNummer = await ersterPlatz;
        var zweiteNummer = await zweiterPlatz;

        Assert.That(wartet, Is.True, "der zweite Aufruf wartet an der Zeile der Aufgabe");
        Assert.That(new[] { ersteNummer, zweiteNummer }, Is.EqualTo(new long[] { 3, 3 }), "der zweite sieht die Nummer des ersten");
        Assert.That(await NummerUndKreisAsync(welt, id), Is.EqualTo("entwicklung#3"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(1), "ein Zählerschritt");
        Assert.That(await LetzteAsync(welt, "bau"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_zwei_verschiedene_boardlose_Aufgaben_gleichzeitig_auf_einen_Kreis_kommen_dann_tragen_sie_verschiedene_lueckenlose_Nummern()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var erste = await LegeBoardloseAufgabeAnAsync(welt);
        var zweite = await LegeBoardloseAufgabeAnAsync(welt);
        var erreicht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haltender = new Aufgabenanlegeschritt { NachDerSperre = async _ => { erreicht.SetResult(); await frei.Task; } };

        var ersterPlatz = LegeAufAsync(welt, haltender, entwicklung, erste);
        await erreicht.Task;
        var zweiterPlatz = LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, zweite);
        var zweiteNummer = await zweiterPlatz;
        frei.SetResult();
        var nummern = new[] { await ersterPlatz, zweiteNummer };

        Assert.That(nummern.Order(), Is.EqualTo(new long[] { 1, 2 }), "verschiedene Nummern ohne Lücke, der erste hielt nur die Zeile seiner Aufgabe");
        Assert.That(await NummerUndKreisAsync(welt, erste), Is.Not.EqualTo(await NummerUndKreisAsync(welt, zweite)));
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_der_erste_Platz_nach_der_Nummer_abbricht_dann_hat_die_Aufgabe_keinen_Platz_keine_Nummer_und_die_naechste_Anlage_bekommt_die_Nummer_1()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var id = await LegeBoardloseAufgabeAnAsync(welt);
        var abbrechend = new Aufgabenanlegeschritt { NachDerNummer = _ => throw new InvalidOperationException("Abbruch nach der Nummer") };

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => LegeAufAsync(welt, abbrechend, entwicklung, id));

        Assert.That(fehler!.Message, Is.EqualTo("Abbruch nach der Nummer"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId = '{id}';"), Is.EqualTo(0), "kein Platz");
        Assert.That(await NummerUndKreisAsync(welt, id), Is.EqualTo("ohne"), "keine Nummer");
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(0), "der Zähler ist mit zurückgerollt");
        var danach = await Anlegen(welt).AusfuehrenAsync(welt.Mi, new Aufgabenanfrage(Titel, "entwicklung", ["mi"], null));
        Assert.That(((Aufgabenanlageergebnis.AufgabeAngelegt)danach).Aufgabe.Nummer, Is.EqualTo(1), "lückenlos");
    }

    [Test]
    public async Task Wenn_das_Eintragen_die_Zeile_nicht_trifft_weil_die_Aufgabe_schon_eine_Nummer_traegt_dann_bricht_die_Transaktion_samt_Zaehler_ab_und_die_Nummer_bleibt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        await LegeAufgabenAnAsync(welt, "entwicklung", 1);
        var id = await LegeBoardloseAufgabeAnAsync(welt);
        await LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, id);
        var kreis = (int)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Id FROM dbo.Nummernkreis WHERE Kennung = N'entwicklung';"))!;

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => InTransaktionAsync(welt, async tx =>
        {
            var nummer = await new NummernkreisRepository().NaechsteAsync(tx, kreis, CancellationToken.None);
            await new AufgabenRepository().NummerEintragenAsync(tx, id, kreis, nummer, CancellationToken.None);
        }));

        Assert.That(fehler!.Message, Does.Contain("Nummer"));
        Assert.That(await NummerUndKreisAsync(welt, id), Is.EqualTo("entwicklung#2"), "die vorhandene Nummer wird nie überschrieben");
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(2), "der Zähler ging mit zurück");
    }

    // B1601 (Angriffsmatrix I0098 V2): zehn Anlagen mit Board, fünf erste Plätze boardloser Aufgaben und fünf weitere boardlose Anlagen laufen gleichzeitig; der Kreis vergibt
    // genau die Nummern 1 bis 15, ohne Lücke und ohne Doppel — nur das Anlegen mit Board und der erste Platz zählen.
    [Test]
    public async Task Wenn_zehn_Anlagen_fuenf_erste_Plaetze_und_fuenf_boardlose_Anlagen_gleichzeitig_laufen_dann_tragen_die_15_Nummern_1_bis_15_und_der_Zaehler_steht_auf_15()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var boardlose = new List<Guid>();
        for (var index = 0; index < 5; index++)
        {
            boardlose.Add(await LegeBoardloseAufgabeAnAsync(welt));
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anlegen = Anlegen(welt);
        var aufgaben = new List<Task>();
        for (var index = 0; index < 10; index++)
        {
            var titel = $"mit Board {index}";
            aufgaben.Add(Task.Run(async () =>
            {
                await start.Task;
                await anlegen.AusfuehrenAsync(welt.Mi, new Aufgabenanfrage(titel, "entwicklung", ["mi"], null));
            }));
        }

        foreach (var id in boardlose)
        {
            aufgaben.Add(Task.Run(async () =>
            {
                await start.Task;
                await LegeAufAsync(welt, new Aufgabenanlegeschritt(), entwicklung, id);
            }));
        }

        for (var index = 0; index < 5; index++)
        {
            aufgaben.Add(Task.Run(async () =>
            {
                await start.Task;
                await LegeBoardloseAufgabeAnAsync(welt);
            }));
        }

        start.SetResult();
        await Task.WhenAll(aufgaben);

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Nummer IS NOT NULL;"), Is.EqualTo(15));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT CAST(MIN(Nummer) AS INT) FROM dbo.Aufgabe;"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(DISTINCT Nummer) FROM dbo.Aufgabe WHERE Nummer IS NOT NULL;"), Is.EqualTo(15));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT CAST(MAX(Nummer) AS INT) FROM dbo.Aufgabe;"), Is.EqualTo(15));
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(15));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Nummer IS NULL;"), Is.EqualTo(5), "die fünf neuen boardlosen Aufgaben haben keine Nummer");
    }

    // B1601 (Angriffsmatrix I0098 V8): eine gelöschte Nummer wird nie wieder vergeben — der Zähler steht in einer eigenen Zeile und kennt keine Aufgaben, nie MAX+1.
    [Test]
    public async Task Wenn_die_Aufgabe_mit_der_hoechsten_Nummer_geloescht_wird_dann_bekommt_die_naechste_Anlage_die_Nummer_danach_und_nicht_die_geloeschte()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        Guid hoechste = default;
        for (var index = 1; index <= 3; index++)
        {
            var ergebnis = (Aufgabenanlageergebnis.AufgabeAngelegt)await anlegen.AusfuehrenAsync(welt.Mi, new Aufgabenanfrage($"Aufgabe {index}", "entwicklung", ["mi"], null));
            hoechste = ergebnis.Aufgabe.Id;
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, "ALTER TABLE dbo.AufgabeEreignis DISABLE TRIGGER ALL; ALTER TABLE dbo.Spaltenwechsel DISABLE TRIGGER ALL;");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            DELETE FROM dbo.Spaltenwechsel WHERE AufgabeId = '{hoechste}';
            DELETE FROM dbo.AufgabeEreignis WHERE AufgabeId = '{hoechste}';
            DELETE FROM dbo.Platz WHERE AufgabeId = '{hoechste}';
            DELETE FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{hoechste}';
            DELETE FROM dbo.Aufgabe WHERE Id = '{hoechste}';
            """);
        await Datenbank.FuehreAusAsync(welt.Verbindung, "ALTER TABLE dbo.AufgabeEreignis ENABLE TRIGGER ALL; ALTER TABLE dbo.Spaltenwechsel ENABLE TRIGGER ALL;");
        var vierte = (Aufgabenanlageergebnis.AufgabeAngelegt)await anlegen.AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("Aufgabe 4", "entwicklung", ["mi"], null));

        Assert.That(vierte.Aufgabe.Nummer, Is.EqualTo(4), "MAX+1 hätte 3 vergeben");
        Assert.That(await LetzteAsync(welt, "entwicklung"), Is.EqualTo(4));
    }

    private static AufgabeAnlegen Anlegen(Boardwelt welt) => new(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), Guid.NewGuid);

    private static async Task<IReadOnlyList<Guid>> LegeAufgabenAnAsync(Boardwelt welt, string board, int anzahl)
    {
        var ids = new List<Guid>();
        for (var index = 0; index < anzahl; index++)
        {
            var ergebnis = await Anlegen(welt).AusfuehrenAsync(welt.Mi, new Aufgabenanfrage($"Aufgabe {index}", board, ["mi"], null));
            ids.Add(((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id);
        }

        return ids;
    }

    private static async Task<Guid> LegeBoardloseAufgabeAnAsync(Boardwelt welt)
    {
        var id = Guid.NewGuid();
        await InTransaktionAsync(welt, tx => new Aufgabenanlegeschritt().LegeOhnePlatzAnAsync(tx, id, welt.Mi, Titel, [], Zeitangabe.Jetzt(welt.Uhr.GetUtcNow()),
            CancellationToken.None));
        return id;
    }

    // Wie das Auflegen (I0129): Platz oben auf dem Zielboard, danach der Nummernschritt als letzter Schreibvorgang.
    private static Task<long> LegeAufAsync(Boardwelt welt, Aufgabenanlegeschritt schritt, Board ziel, Guid id) => InTransaktionAsync(welt, async tx =>
    {
        var ort = (await new PlatzRepository().LiesAnlageortAsync(tx, ziel.Id, null, CancellationToken.None))!;
        await new PlatzRepository().PlatziereObenAsync(tx, ort, id, CancellationToken.None);
        return await schritt.NummeriereWennNochKeineAsync(tx, ort, id, CancellationToken.None);
    });

    private static Task InTransaktionAsync(Boardwelt welt, Func<SqlTransaktion, Task> aktion) => InTransaktionAsync(welt, async tx =>
    {
        await aktion(tx);
        return 0;
    });

    private static Task<T> InTransaktionAsync<T>(Boardwelt welt, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(aktion, CancellationToken.None), CancellationToken.None);

    private static async Task<int> PersonIdAsync(Boardwelt welt, string kuerzel) =>
        (int)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Id FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';"))!;

    private static async Task<string> NummerUndKreisAsync(Boardwelt welt, Guid id) => (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
        SELECT CASE
                   WHEN a.Nummer IS NULL
                   THEN 'ohne'
                   ELSE CONCAT(k.Kennung, '#', a.Nummer)
               END
          FROM dbo.Aufgabe a
          LEFT JOIN dbo.Nummernkreis k ON k.Id = a.NummernkreisId
         WHERE a.Id = '{id}';
        """))!;

    private static async Task<long> LetzteAsync(Boardwelt welt, string kennung) =>
        (long)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Letzte FROM dbo.Nummernkreis WHERE Kennung = N'{kennung}';"))!;

    private static async Task<string> StandAsync(Boardwelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(Kennung, '=', Letzte), ',') WITHIN GROUP (ORDER BY Kennung) FROM dbo.Nummernkreis;"))!;

    private static Task LegeZaehlerprobeAnAsync(Boardwelt welt) => LegeZaehlerprobeAnAsync(welt.Verbindung);

    private static async Task LegeZaehlerprobeAnAsync(string verbindung)
    {
        await Datenbank.FuehreAusAsync(verbindung, "CREATE TABLE dbo.ZaehlerProbe (Nr INT IDENTITY(1, 1) NOT NULL PRIMARY KEY);");
        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TRIGGER dbo.TR_ZaehlerProbe ON dbo.Nummernkreis AFTER UPDATE
            AS
            BEGIN
                SET NOCOUNT ON;
                INSERT INTO dbo.ZaehlerProbe DEFAULT VALUES;
            END;
            """);
    }
}
