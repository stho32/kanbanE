using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Personen;

[TestFixture]
public sealed class PersonAnlegenTests
{
    private const string ZaehlePersonen = "SELECT COUNT(*) FROM dbo.Person";

    [Test]
    public async Task Wenn_Mi_eine_Person_anlegt_dann_speichert_der_Interactor_keinen_Benutzer_und_weist_falsche_Angaben_ab()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (mi, _, _) = await RichteBenutzerEinAsync(datenbank);
        var interactor = InteractorFuer(datenbank);
        var vorher = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen);

        var ungueltig = await interactor.AnlegenAsync(mi.Id, new("ENTW", "Entwickler", "agent"), CancellationToken.None);
        Assert.That(ungueltig, Is.EqualTo(new Personenanlage.Ungueltig("kuerzel.ungueltig")));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen), Is.EqualTo(vorher));

        var angelegt = await interactor.AnlegenAsync(mi.Id, new("entw", " Entwickler ", "agent"), CancellationToken.None);
        Assert.That(angelegt, Is.EqualTo(new Personenanlage.PersonAngelegt(new("entw", "Entwickler", Personenart.Agent))));
        Assert.That(await Anlegebestand.AnzahlPersonenOhneBenutzerAsync(datenbank), Is.EqualTo(1));
        var zeile = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT CONCAT(Kuerzel, '|', AngelegtVonBenutzerId, '|', FORMAT(AngelegtAm, 'yyyy-MM-ddTHH:mm:sszzz'))
              FROM dbo.Person
             WHERE Kuerzel = N'entw';
            """);
        Assert.That(zeile, Is.EqualTo($"entw|{mi.Id}|2026-11-28T10:00:00+00:00"));
    }

    [Test]
    public async Task Wenn_zwanzig_Aufrufe_dasselbe_Kuerzel_anlegen_dann_gewinnt_einer_und_das_Kuerzel_gilt_auch_fuer_Benutzer()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (mi, sa, benutzer) = await RichteBenutzerEinAsync(datenbank);
        var interactor = InteractorFuer(datenbank);
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "c1"), Is.Zero);

        var ergebnisse = await StarteZwanzigAsync(_ => interactor.AnlegenAsync(mi.Id, new("c1", "Probe", "agent"), CancellationToken.None));

        Assert.That(ergebnisse.OfType<Personenanlage.PersonAngelegt>().Count(), Is.EqualTo(1));
        Assert.That(ergebnisse.OfType<Personenanlage.KuerzelVergeben>().Count(), Is.EqualTo(19));
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "c1"), Is.EqualTo(1));
        var konflikt = await benutzer.AnlegenAsync(sa, new("neu", "c1", "Testbenutzer", "test-passwort-0815"));
        Assert.That(konflikt.Ausgang, Is.EqualTo(Anlegeausgang.KuerzelVergeben));
        Assert.That(await Anlegebestand.AnzahlBenutzerAsync(datenbank, "neu"), Is.Zero);
    }

    [TestCase(0, 20)]
    [TestCase(996, 1)]
    public async Task Wenn_zwanzig_unterschiedliche_Personen_kommen_dann_zaehlt_der_Bestand_und_nur_Benutzer_duerfen_darueber(
        int fuellpersonen, int erlaubteAnlagen)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (mi, sa, benutzer) = await RichteBenutzerEinAsync(datenbank);
        if (fuellpersonen > 0)
        {
            await PersonenRepositoryTests.FuellbestandAsync(datenbank, fuellpersonen);
        }
        var vorher = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen);
        Assert.That(vorher, Is.EqualTo(3 + fuellpersonen));

        var interactor = InteractorFuer(datenbank);
        var ergebnisse = await StarteZwanzigAsync(i => interactor.AnlegenAsync(mi.Id, new($"neu{i}", "Probe", "human"), CancellationToken.None));

        Assert.That(ergebnisse.OfType<Personenanlage.PersonAngelegt>().Count(), Is.EqualTo(erlaubteAnlagen));
        Assert.That(ergebnisse.OfType<Personenanlage.ZuViele>().Count(), Is.EqualTo(20 - erlaubteAnlagen));
        var nachPersonen = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen);
        Assert.That(nachPersonen, Is.EqualTo(vorher + erlaubteAnlagen));
        var tk = await benutzer.AnlegenAsync(sa, new("tk", "tk", "Testbenutzer", "test-passwort-0815"));
        Assert.That(tk.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen), Is.EqualTo(nachPersonen + 1));
    }

    private static PersonAnlegen InteractorFuer(Testdatenbank datenbank) =>
        new(datenbank.Verbindungszeichenfolge, new GestellteUhr(Anlegebestand.Jetzt));

    private static async Task<(AngemeldeterBenutzer Mi, AngemeldeterBenutzer Sa, BenutzerAnlegen Benutzer)> RichteBenutzerEinAsync(
        Testdatenbank datenbank)
    {
        var sa = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var benutzer = new BenutzerAnlegen(repository, new GestelltesPasswortverfahren(), new GestellteUhr(Anlegebestand.Jetzt));
        foreach (var kuerzel in new[] { "mi", "jb" })
        {
            var angelegt = await benutzer.AnlegenAsync(sa, new(kuerzel, kuerzel, "Testbenutzer", "test-passwort-0815"));
            Assert.That(angelegt.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        }
        var miId = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi'");
        return (new AngemeldeterBenutzer((int)miId!, "mi", "mi", false, "sitzung", false, null, Zugangsart.Sitzung), sa, benutzer);
    }

    private static async Task<Personenanlage[]> StarteZwanzigAsync(Func<int, Task<Personenanlage>> anlegen)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aufrufe = Enumerable.Range(1, 20).Select(async i =>
        {
            await start.Task;
            return await anlegen(i);
        }).ToArray();
        start.SetResult();
        return await Task.WhenAll(aufrufe);
    }
}
