using KanbanE.BL.Aufgaben;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben;

// B0853 (R00088, ADR-0056 Festlegung 4): der Schreibkern des Anlegens läuft in einer fremden Transaktion; die Nummer kommt als eigener, letzter Schritt.
[TestFixture]
public sealed class AufgabenanlegeschrittTests
{
    [Test]
    public async Task Wenn_die_fremde_Transaktion_nach_dem_Schritt_zurueckrollt_dann_gibt_es_keine_Aufgabe_keinen_Platz_kein_Ereignis_und_die_naechste_Anlage_bekommt_die_Nummer_1()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var vorher = await BestandAsync(welt);

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => InFremderTransaktionAsync(welt, board.Id, Guid.NewGuid(), wirft: true));

        Assert.That(fehler!.Message, Is.EqualTo("Abbruch nach dem Schritt"));
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher), "Aufgabe, Platz, Ereignis, Zugang und Zähler unverändert");
        var danach = await new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), Guid.NewGuid)
            .AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("Login reparieren", "entwicklung", ["mi"], null));
        Assert.That(((Aufgabenanlageergebnis.AufgabeAngelegt)danach).Aufgabe.Nummer, Is.EqualTo(1), "keine Nummer verbraucht, keine Lücke");
    }

    [Test]
    public async Task Wenn_die_fremde_Transaktion_festgeschrieben_wird_dann_steht_die_Aufgabe_oben_mit_Titel_Ereignis_Zugang_und_Nummer_zuletzt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var id = Guid.NewGuid();

        await InFremderTransaktionAsync(welt, board.Id, id, wirft: false);

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(a.Titel, '|', k.Kennung, '|', a.Nummer, '|', a.Version)
              FROM dbo.Aufgabe a
              JOIN dbo.Nummernkreis k ON k.Id = a.NummernkreisId
             WHERE a.Id = '{id}';
            """), Is.EqualTo("Schrittprobe|entwicklung|1|1"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId = '{id}';"), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT STRING_AGG(Art, ',') FROM dbo.AufgabeEreignis WHERE AufgabeId = '{id}';"),
            Is.EqualTo("aufgabe.angelegt"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spaltenwechsel WHERE AufgabeId = '{id}';"), Is.EqualTo(1));
    }

    private static async Task InFremderTransaktionAsync(Boardwelt welt, int boardId, Guid id, bool wirft)
    {
        var plaetze = new KanbanE.BL.Boards.Platzierung.PlatzRepository();
        var schritt = new Aufgabenanlegeschritt();
        await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var ort = (await plaetze.LiesAnlageortAsync(tx, boardId, null, CancellationToken.None))!;
            await schritt.LegeAnAsync(tx, ort, id, welt.Mi, "Schrittprobe", [], Zeitangabe.Jetzt(welt.Uhr.GetUtcNow()), CancellationToken.None);
            await schritt.NummeriereAsync(tx, ort, id, CancellationToken.None);
            if (wirft)
            {
                throw new InvalidOperationException("Abbruch nach dem Schritt");
            }

            return 0;
        }, CancellationToken.None), CancellationToken.None);
    }

    private static async Task<long[]> BestandAsync(Boardwelt welt)
    {
        string[] abfragen =
        [
            "SELECT COUNT_BIG(*) FROM dbo.Aufgabe", "SELECT COUNT_BIG(*) FROM dbo.Platz", "SELECT COUNT_BIG(*) FROM dbo.AufgabeEreignis",
            "SELECT COUNT_BIG(*) FROM dbo.Spaltenwechsel", "SELECT CAST(ISNULL(SUM(Letzte), 0) AS BIGINT) FROM dbo.Nummernkreis"
        ];
        var bestand = new long[abfragen.Length];
        for (var index = 0; index < abfragen.Length; index++)
        {
            bestand[index] = (long)(await Datenbank.LiesWertAsync(welt.Verbindung, abfragen[index]))!;
        }

        return bestand;
    }
}
