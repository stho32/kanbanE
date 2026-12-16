using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Nutzung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class GeloeschteBoardteileTests
{
    [Test]
    public async Task Wenn_ein_Board_geloescht_ist_dann_sind_seine_Teile_verborgen_und_das_Nachbarboard_unveraendert()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var alt = await welt.MiLegtAnAsync("Altsystem");
        var bau = await welt.MiLegtAnAsync("Bau");
        await BefuelleAsync(welt, alt, "Alte Info", true);
        await BefuelleAsync(welt, bau, "Info in Bau", false);
        var vorherAlt = await LiesTeileAsync(welt, alt);
        var vorherBau = await LiesTeileAsync(welt, bau);
        Assert.That(vorherAlt, Is.EqualTo(new Teilestand(3, 1, true, "Alte Info", true, true)));
        Assert.That(vorherBau, Is.EqualTo(new Teilestand(3, 1, true, "Info in Bau", false, true)));

        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            UPDATE dbo.Board
               SET GeloeschtAm = SYSDATETIMEOFFSET()
             WHERE Slug = 'altsystem';
            """);

        var nachherAlt = await LiesTeileAsync(welt, alt);
        var nachherBau = await LiesTeileAsync(welt, bau);
        var gespeichertePlaetze = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;");
        Assert.Multiple(() =>
        {
            Assert.That(nachherAlt, Is.EqualTo(new Teilestand(0, 0, false, "", null, false)));
            Assert.That(nachherBau, Is.EqualTo(vorherBau));
            Assert.That(gespeichertePlaetze, Is.EqualTo(2), "Die Plätze werden verborgen, nicht entfernt.");
        });
    }

    [Test]
    public async Task Wenn_die_Rechte_eines_Benutzers_entzogen_werden_dann_bleiben_die_des_geloeschten_Boards_erhalten()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Altsystem");
        var bau = await welt.MiLegtAnAsync("Bau");
        const string zaehleRechte = "SELECT COUNT(*) FROM dbo.BoardRecht;";
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, zaehleRechte), Is.EqualTo(2));
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            UPDATE dbo.Board
               SET GeloeschtAm = SYSDATETIMEOFFSET()
             WHERE Slug = 'altsystem';
            """);

        var entzogen = await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            await RechteRepository.SperreBoardsMitRechtAsync(tx, welt.Mi.Id, default);
            return await RechteRepository.LoescheAlleAsync(tx, welt.Mi.Id, default);
        }, default));
        var verblieben = await Datenbank.ZaehleAsync(welt.Verbindung, zaehleRechte);

        Assert.Multiple(() =>
        {
            Assert.That(entzogen.Select(recht => recht.BoardId), Is.EqualTo(new[] { bau.Id }));
            Assert.That(verblieben, Is.EqualTo(1));
        });
    }

    private static async Task BefuelleAsync(Boardwelt welt, Board board, string text, bool erfassen)
    {
        await welt.PlatziereAsync(board, "Zu erledigen", 1024, Guid.NewGuid());
        var info = new BoardInfoRepository(welt.Verbindung);
        await info.SchreibeAsync(board.Id, welt.Mi, text, 0, Boardwelt.Zehn, default);
        var nutzung = new BoardAlsBenutztMerken(welt.Verbindung, welt.Uhr);
        await nutzung.AusfuehrenAsync(welt.Mi, board.Slug);
        var wert = Convert.ToInt32(erfassen);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({board.Id}, {wert}, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);
    }

    private static async Task<Teilestand> LiesTeileAsync(Boardwelt welt, Board board)
    {
        var (spalten, _, _) = await new BoardleseRepository(welt.Verbindung).LiesSpaltenAsync(welt.Mi, board.Id, new(5), default);
        var karten = 0;
        foreach (var spalte in spalten)
        {
            karten += spalte.Anzahl;
        }

        var darf = await new RechteRepository(welt.Verbindung).DarfAsync(welt.Mi, board.Id, Boardstufe.Administrator);
        var info = await new BoardInfoRepository(welt.Verbindung).LiesAsync(board.Id, default);
        var werte = await new TranskripterfassungRepository(welt.Verbindung).LiesBoardwerteAsync([board.Id], default);
        bool? erfassen = null;
        var hatWert = werte.TryGetValue(board.Id, out var wert);
        if (hatWert)
        {
            erfassen = wert;
        }

        var nutzung = await new BoardnutzungRepository(welt.Verbindung).ZuletztBenutzteAsync(welt.Mi, 1, 10, default);
        var istVorhanden = nutzung.Zeilen.Any(zeile => zeile.Slug == board.Slug);
        return new(spalten.Spaltenanzahl, karten, darf, info.Text, erfassen, istVorhanden);
    }

    private sealed record Teilestand(int Spalten, int Karten, bool Darf, string Info, bool? Transkripte, bool ZuletztBenutzt);
}
