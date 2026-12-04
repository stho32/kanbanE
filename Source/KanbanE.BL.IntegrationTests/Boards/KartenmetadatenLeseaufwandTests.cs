using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class KartenmetadatenLeseaufwandTests
{
    [TestCase(1)]
    [TestCase(50)]
    public async Task Wenn_Karten_je_zwanzig_Labels_und_Herkuenfte_tragen_dann_liefert_jeder_Leseweg_eine_Abfrage(int anzahl)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.PlatziereVieleAsync(board, "Zu erledigen", anzahl);
        await BelegeMetadatenAsync(welt.Verbindung);
        var spalte = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var repository = new BoardleseRepository(welt.Verbindung);
        const int seitengroesse = 50;

        var sicht = await repository.LiesSpaltenAsync(board.Id, new Boardleseform(seitengroesse), default);
        var erste = await repository.LiesSeiteAsync(board.Id, spalte, new Kartenseitenform(null, seitengroesse), default);
        var cursorVorAllenKarten = new Kartencursor(spalte, long.MinValue);
        var folge = await repository.LiesSeiteAsync(board.Id, spalte, new Kartenseitenform(cursorVorAllenKarten, seitengroesse), default);

        Assert.That((sicht.Abfragen, erste.Abfragen, folge.Abfragen), Is.EqualTo((1L, 1L, 1L)));
        Assert.That((erste.GelieferteZeilen, folge.GelieferteZeilen), Is.EqualTo(((long)anzahl, (long)anzahl)));
        Assert.That(sicht.Spalten.Erste.Id, Is.EqualTo(spalte));
        PruefeKarten(sicht.Spalten.Erste.Seite, anzahl);
        PruefeKarten(erste.Seite!, anzahl);
        PruefeKarten(folge.Seite!, anzahl);
    }

    private static void PruefeKarten(Kartenseite seite, int anzahl)
    {
        Assert.That(seite.Karten.Kartenanzahl, Is.EqualTo(anzahl));
        foreach (var karte in seite.Karten)
        {
            Assert.That((karte.Labels.Labelanzahl, karte.Herkunft.Herkunftsanzahl), Is.EqualTo((20, 20)));
        }
    }

    private static Task BelegeMetadatenAsync(string verbindung) =>
        Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'kd', N'kanbanD', SYSDATETIMEOFFSET(), MIN(b.Id)
                   FROM dbo.Benutzer b;

            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT a.Id, n.value, CONCAT(N'Label,', n.value), CONCAT(N'LABEL,', n.value)
                   FROM dbo.Aufgabe a
                  CROSS JOIN GENERATE_SERIES(1, 20) n;

            INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
                 SELECT a.Id, an.Id, CONCAT(N'Verweis,', n.value)
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Anwendung an
                  CROSS JOIN GENERATE_SERIES(1, 20) n;
            """);
}
