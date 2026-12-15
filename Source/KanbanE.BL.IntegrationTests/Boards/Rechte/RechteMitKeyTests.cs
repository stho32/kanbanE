using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

// B1508 und B1512 (I0046, PO #46 (1)): der Key als eigene Person setzt und entzieht Rechte wie die Sitzung — die handelnde Person im Ereignis ist die eigene.
[TestFixture]
public sealed class RechteMitKeyTests
{
    [Test]
    public async Task Wenn_mi_mit_ihrem_Key_ohne_Kopf_Rechte_setzt_und_entzieht_dann_wirkt_es_wie_mit_Sitzung_und_das_Ereignis_nennt_mi()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var mitKey = welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var gesetzt = await setzen.AusfuehrenAsync(mitKey, "entwicklung", "jb", Koerper("bearbeiten"), default);
        Assert.That(gesetzt, Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("jb=2,mi=3"));

        var entzogen = await entziehen.AusfuehrenAsync(mitKey, "entwicklung", "jb", default);
        Assert.That(entzogen, Is.TypeOf<Entzugsergebnis.Entzogen>());
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("mi=3"));

        var ereignisse = await welt.RechtereignisseAsync(board);
        Assert.That(ereignisse.Select(e => e.Art), Is.EqualTo(new[] { "recht.gewaehrt", "recht.entzogen" }));
        Assert.That(ereignisse.All(e => e.BenutzerId == welt.Mi.Id && e.PersonId == welt.Mi.EigenePersonId), Is.True, "die handelnde Person ist mi selbst");
    }

    [Test]
    public async Task Wenn_ein_Key_als_eigene_Person_den_letzten_Administrator_trifft_oder_den_Superadmin_oder_Unbekannte_dann_gelten_die_Regeln_der_Rechtevergabe()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var mitKey = welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var vorher = await welt.ZustandAsync();

        Assert.That(await entziehen.AusfuehrenAsync(mitKey, "entwicklung", "mi", default), Is.TypeOf<Entzugsergebnis.LetzterAdministrator>());
        Assert.That(await setzen.AusfuehrenAsync(mitKey, "entwicklung", "mi", Koerper("bearbeiten"), default), Is.TypeOf<Rechtergebnis.LetzterAdministrator>());
        Assert.That(await setzen.AusfuehrenAsync(mitKey, "entwicklung", "sa", Koerper("bearbeiten"), default), Is.TypeOf<Rechtergebnis.ZielSuperadmin>());
        Assert.That(await setzen.AusfuehrenAsync(mitKey, "entwicklung", "nix", Koerper("bearbeiten"), default), Is.TypeOf<Rechtergebnis.ZielUnbekannt>());
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "nichts geschrieben, kein Benutzer entstanden");
        Assert.That(board.Id, Is.Positive);
    }
}
