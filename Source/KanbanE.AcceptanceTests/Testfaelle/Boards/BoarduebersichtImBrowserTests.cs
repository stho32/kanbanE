using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoarduebersichtImBrowserTests
{
    [Test]
    public async Task Mira_blaettert_durch_ihre_27_Boards_sucht_und_oeffnet_das_Archiv()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await GegebenMirasBoardsAsync(welt);
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/board/bau");
        await seite.Boardsicht.ZeigtTitelAsync("Bau");
        await seite.Boardwechsel.OeffneAsync();
        seite.VergissApiAnfragen();
        await seite.Uebersicht.OeffneAlleAsync(1);
        await seite.Uebersicht.PruefeListeUndSucheAsync();
        Assert.That(seite.SchreibendeApiAnfragen(), Is.Empty);
        await seite.Uebersicht.PruefeArchivUndVerlaufAsync();
    }

    private static async Task GegebenMirasBoardsAsync(Rechtevergabe welt)
    {
        await welt.LegeBoardAnAsync("tk", "Geheim");
        await welt.LegeBoardAnAsync("tk", "Bau");
        await welt.LegeBoardAnAsync("tk", "Planung");
        Assert.That((await welt.WennGibtAsync("tk", "mi", "bearbeiten", "bau")).Status, Is.EqualTo(200));
        Assert.That((await welt.WennGibtAsync("tk", "mi", "eingeladen", "planung")).Status, Is.EqualTo(200));
        for (var nummer = 1; nummer <= 23; nummer++)
        {
            await welt.LegeBoardAnAsync("mi", $"Zusatz {nummer}");
        }
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await welt.LegeBoardAnAsync("mi", "Akte");
        var boards = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        await boards.LegeDreiKartenAnAsync("altsystem", "akte", welt.Verbindung);
        await boards.ArchiviereAsync("akte", "Akte");
        await boards.MerkeBenutzungAsync("altsystem");
        await boards.MerkeBenutzungAsync("bau");
    }

    [Test]
    public async Task Ohne_Boards_ist_Alle_auch_ohne_Treffer_per_Pfeil_erreichbar()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("ab");
        await seite.Boardwechsel.OeffneAsync();
        seite.VergissApiAnfragen();
        await seite.Boardwechsel.SucheAsync("xyz");
        await seite.Boardwechsel.ZeigtHinweisAsync("Keine Treffer");
        await seite.Uebersicht.OeffneAlleAsync(0);
        await seite.Uebersicht.PruefeLeerAsync();
    }

    [Test]
    public async Task Direkte_Adresse_zeigt_die_Reiter_und_erlaubt_den_Rueckweg()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeEinstiegAsync();
        await seite.Uebersicht.PruefeArchivUndVerlaufAsync(0);
    }

    [TestCase(0)]
    [TestCase(500)]
    public async Task Nachladen_wiederholt_nur_die_fehlende_Seite_und_beachtet_die_Sitzung(int verzoegerung)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", dunkel: true, breite: 360);
        await seite.Uebersicht.PruefeLadezustaendeAsync(verzoegerung);
    }

    [Test]
    public async Task Spaete_Treffer_ersetzen_die_neuere_Suche_nicht()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeSuchwechselAsync();
    }
}
