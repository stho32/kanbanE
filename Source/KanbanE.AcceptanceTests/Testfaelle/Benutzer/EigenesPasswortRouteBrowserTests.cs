using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortRouteBrowserTests
{
    [Test]
    public async Task Wenn_mi_von_der_passwortseite_zu_einem_board_zurueckkehrt_dann_liest_die_sicht_es_einmal_und_der_fokus_liegt_auf_der_flaeche()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var sicht = seite.Boardsicht;
        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await seite.OeffnePasswortaenderungAsync();
        var vorher = seite.Leseanfragen;

        await sicht.WechsleZurAdresseAsync("#/board/entwicklung");

        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        Assert.That(seite.Leseanfragen - vorher, Is.EqualTo(1), "eine Leseanfrage je Rückkehr, nicht zwei");
        await seite.PruefeFokusAufAsync("#board-bereich");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }
}
