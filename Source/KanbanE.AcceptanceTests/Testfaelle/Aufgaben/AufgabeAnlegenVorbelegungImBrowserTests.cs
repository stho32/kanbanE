using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit zu I0094 nach dem Code-Review: Vorbelegung der Zuständigen, wenn der Wer-Weg verzögert, scheitert oder wieder antwortet.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AufgabeAnlegenVorbelegungImBrowserTests
{
    private const string ZuErledigen = "Zu erledigen";

    [TestCase(503)]
    [TestCase(0)]
    public async Task Wenn_die_Vorbelegung_scheitert_dann_geht_nie_still_eine_leere_Liste_hinaus_und_nach_dem_Erfolg_geht_mi_hinaus(int werStatus)
    {
        await using var fall = await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.LenkeWerUmAsync(werStatus);
        await dialog.OeffneMitNAsync();
        await dialog.ZustaendigeSindImmerNochLeerAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        await dialog.LegeAnAsync();

        await dialog.ZeigtKuerzelfehlerAsync();
        await dialog.TitelIstAsync("Login reparieren");
        Assert.That(dialog.Anlegeanfragen, Is.Zero, "ohne bekanntes Kürzel geht nichts hinaus");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
        await dialog.LenkeWerNichtMehrUmAsync();
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(1));
        Assert.That(dialog.ZustaendigeDerAnfrage(0), Is.EqualTo(new[] { "mi" }));
    }

    [Test]
    public async Task Wenn_die_Vorbelegung_scheitert_und_mi_das_Feld_bewusst_leert_dann_geht_eine_leere_Liste_hinaus()
    {
        await using var fall = await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.LenkeWerUmAsync(503);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");
        await dialog.LeereZustaendigeBewusstAsync();

        await dialog.LegeAnAsync();

        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", ""));
        Assert.That(dialog.ZustaendigeDerAnfrage(0), Is.Empty, "bewusst niemand");
    }

    [Test]
    public async Task Wenn_die_Vorbelegung_verzoegert_antwortet_dann_wartet_das_Anlegen_auf_sie_und_sendet_mi()
    {
        await using var fall = await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.LenkeWerUmAsync(200, freigabe);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        await dialog.LegeAnAsync();

        await dialog.ZeigtSendenAsync("Login reparieren");
        await Task.Delay(500);
        Assert.That(dialog.Anlegeanfragen, Is.Zero, "solange das Kürzel fehlt, geht nichts hinaus");
        freigabe.SetResult();
        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
        Assert.That(dialog.ZustaendigeDerAnfrage(0), Is.EqualTo(new[] { "mi" }));
    }
}
