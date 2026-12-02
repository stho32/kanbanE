using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe;

// B0512 (R00045 K3; Angriffsmatrix I0101 KL1, KL5): die Vorgabe pflegt Identitäten, die nie verschwinden; die Frage nach einer
// Klasse vergleicht den Schlüssel binär und ganz.
[TestFixture]
public sealed class KlassenidentitaetTests
{
    [Test]
    public async Task Wenn_bug_entfernt_und_neu_angelegt_wird_dann_bleibt_die_Identitaet_und_bekommt_dieselbe_Id()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new KlassenRepository(verbindung);

        Assert.That(await repository.AnlegenAsync(Bug, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        var angelegt = await KlasseIdAsync(verbindung, "bug");
        Assert.That(await repository.EntfernenAsync(Bug.Schluessel), Is.EqualTo(Klassenausgang.Erfolg));
        var nachDemEntfernen = await KlasseIdAsync(verbindung, "bug");
        Assert.That(await repository.AnlegenAsync(Bug with { Farbe = "amber" }, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        var neuAngelegt = await KlasseIdAsync(verbindung, "bug");

        Assert.That(angelegt, Is.Not.Null);
        Assert.That(nachDemEntfernen, Is.EqualTo(angelegt), "Entfernen aus der Vorgabe lässt die Identität stehen");
        Assert.That(neuAngelegt, Is.EqualTo(angelegt));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Klasse;"), Is.EqualTo(1));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Bug with { Farbe = "amber" } }));
        Assert.That(await repository.AnlegenAsync(Bug, 1, Jetzt), Is.EqualTo(Klassenausgang.SchluesselVergeben));
    }

    [Test]
    public async Task Wenn_nach_einer_Klasse_fuer_die_Boards_einer_Aufgabe_gefragt_wird_dann_nur_mit_dem_genauen_Schluessel_einer_gefuehrten_Klasse()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new KlassenRepository(verbindung);
        Assert.That(await repository.AnlegenAsync(Bug, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        var bugId = await KlasseIdAsync(verbindung, "bug");

        var gefuehrt = await FrageAsync(verbindung, "bug", [7]);
        var ohneBoard = await FrageAsync(verbindung, "bug", []);
        string[] fremdeSchreibungen = ["BUG", "Bug", "bug ", " bug", "bug\0", "\uff42\uff55\uff47", "bu", "bugs", "bug%", "b_g", "none", "", new string('b', 25), "xyz"];
        var fremde = new List<int?>();
        foreach (var schluessel in fremdeSchreibungen)
        {
            fremde.Add(await FrageAsync(verbindung, schluessel, [7]));
        }

        Assert.That(await repository.EntfernenAsync(Bug.Schluessel), Is.EqualTo(Klassenausgang.Erfolg));
        var nachDemEntfernen = await FrageAsync(verbindung, "bug", [7]);

        Assert.That(gefuehrt, Is.EqualTo(bugId));
        Assert.That(ohneBoard, Is.EqualTo(bugId), "eine Aufgabe ohne Board (nur Superadmin) folgt der instanzweiten Vorgabe (F4)");
        Assert.That(fremde, Is.All.Null, "binär und ganz verglichen, kein Trimmen, keine Faltung, kein LIKE (KL1)");
        Assert.That(nachDemEntfernen, Is.Null);
    }

    private static Task<int?> FrageAsync(string verbindung, string schluessel, int[] boards) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx =>
            new KlassenwahlRepository().KlasseFuerBoardsAsync(tx, schluessel, boards, default), default));

    private static async Task<int?> KlasseIdAsync(string verbindung, string schluessel)
    {
        var wert = await Datenbank.LiesWertAsync(verbindung, $"SELECT Id FROM dbo.Klasse WHERE Schluessel = '{schluessel}';");
        if (wert is int id)
        {
            return id;
        }

        return null;
    }
}
