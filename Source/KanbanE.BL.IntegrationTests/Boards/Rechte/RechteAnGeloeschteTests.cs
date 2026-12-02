using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

// F7 der Angriffsmatrix I0087 (vorgemerkt #21): ein gelöschter Benutzer ist für Vergeben und Entziehen so unbekannt wie ein erfundenes Kürzel.
[TestFixture]
public sealed class RechteAnGeloeschteTests
{
    [Test]
    public async Task Wenn_mi_dem_geloeschten_tk_ein_Recht_gibt_dann_ist_das_Ziel_unbekannt_wie_ein_erfundenes_Kuerzel_und_nichts_entsteht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var vorLoeschen = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Tk.Id};");
        var vorher = await welt.ZustandAsync();

        var geloescht = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("bearbeiten"), default);
        var erfunden = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "zz", Koerper("bearbeiten"), default);

        Assert.That(vorLoeschen, Is.TypeOf<Rechtergebnis.RechtGesetzt>(), "Positivkontrolle: einem Bestehenden gelingt die Vergabe");
        Assert.That(geloescht, Is.EqualTo(new Rechtergebnis.ZielUnbekannt(board.Id)));
        Assert.That(geloescht, Is.EqualTo(erfunden));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_mi_dem_geloeschten_tk_ein_Recht_entzieht_dann_ist_das_Ziel_unbekannt()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Tk.Id};");
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var vorher = await welt.ZustandAsync();

        var ergebnis = await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default);

        Assert.That(ergebnis, Is.EqualTo(new Entzugsergebnis.ZielUnbekannt(board.Id)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }
}
