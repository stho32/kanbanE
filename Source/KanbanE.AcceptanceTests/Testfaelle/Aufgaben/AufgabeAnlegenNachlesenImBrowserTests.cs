using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit zu I0094 nach dem Code-Review: Nachlesen der Spalte nach dem Anlegen (Reihenfolge der Antworten, Lesefehler).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AufgabeAnlegenNachlesenImBrowserTests
{
    private const string ZuErledigen = "Zu erledigen";
    private const string Spalte = "Die Spalte „Zu erledigen“ konnte nicht neu geladen werden.";

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_Antworten_zweier_Anlagen_in_derselben_Spalte_in_jeder_Reihenfolge_ankommen_dann_bleibt_die_Sicht_bei_2_und_1(bool juengereZuerst)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var lesungen = await seite.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");
        await dialog.LegeAnUndLasseOffenAsync();
        await lesungen.WarteAufAsync(1);
        await dialog.TippeTitelAsync("Logout reparieren");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();
        await lesungen.WarteAufAsync(2);

        var reihenfolge = new[] { 0, 1 };
        if (juengereZuerst)
        {
            reihenfolge = [1, 0];
        }

        foreach (var nummer in reihenfolge)
        {
            await lesungen.GibFreiAsync(nummer);
        }

        await seite.Boardsicht.ZeigtSpaltenAsync((ZuErledigen, "2"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#2", "Logout reparieren", "mi"), ("#1", "Login reparieren", "mi"));
        await seite.Boardsicht.ZeigtKeinenSpaltenfehlerAsync();
        lesungen.GibAllesFrei();
        await seite.Boardsicht.HebeAbfangenAufAsync();
    }

    [TestCase(Ladeausfall.Serverfehler, false)]
    [TestCase(Ladeausfall.Serverfehler, true)]
    [TestCase(Ladeausfall.KeineAntwort, false)]
    [TestCase(Ladeausfall.KeineAntwort, true)]
    public async Task Wenn_das_Nachlesen_der_Spalte_nach_der_bestaetigten_Anlage_scheitert_dann_zeigt_die_Sicht_den_Fehler_und_Neu_laden_holt_die_Karte_ohne_zweite_Anlage(
        Ladeausfall ausfall, bool offenLassen)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var sicht = seite.Boardsicht;
        await dialog.ZaehleAnlegeanfragenAsync();
        await sicht.LasseSpaltenlesenScheiternAsync("entwicklung", ausfall);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        if (offenLassen)
        {
            await dialog.LegeAnUndLasseOffenAsync();
            await dialog.WarteAufAnsageAsync("Die Spalte konnte nicht neu geladen werden. Nach dem Schließen kannst du die Spalte neu laden.");
            await dialog.SchliesseMitEscapeAsync();
        }
        else
        {
            await dialog.LegeAnAsync();
            await dialog.IstZuAsync();
        }

        await sicht.ZeigtSpaltenfehlerAsync(Spalte);
        await sicht.ZeigtSpaltenAsync((ZuErledigen, "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.EqualTo(1), "die Anlage ist bestätigt und steht auf dem Server");
        await sicht.HebeAbfangenAufAsync();
        await dialog.ZaehleAnlegeanfragenAsync();
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(1), "bis hierher genau die eine bestätigte Anlage");
        await sicht.LadeDieSpalteNeuAsync();

        await sicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
        await sicht.ZeigtSpaltenAsync((ZuErledigen, "1"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await sicht.ZeigtKeinenSpaltenfehlerAsync();
        await sicht.FokusLiegtAufDemBoardtitelAsync();
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(1), "das Nachlesen legt nichts neu an");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.EqualTo(1));
    }
}
