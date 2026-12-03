using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00052 K6 (I0200, B0626): der Superadmin heißt root, jb heißt jbx; Liste, Schutz, Verlauf und Anmeldung folgen der Id.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelInDerBenutzerverwaltungApiTests
{
    [Test]
    public async Task K6_Wenn_sa_root_und_jb_jbx_heisst_dann_erkennt_die_Liste_den_Superadmin_am_Feld_und_der_Verlauf_nennt_jb_jbx()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        Assert.That((await welt.LegeBenutzerAnAsync("ab", "ab")).Status, Is.EqualTo(201));

        await welt.WennDerSuperadminAendertUndBestaetigtAsync("sa", "root", "Superadmin");
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("jb", "jbx", "Testbenutzer");

        var liste = await welt.BenutzerlisteAsync();
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        var superadmin = BenutzerverwaltungApi.Eintraege(liste).ToDictionary(eintrag => eintrag["kuerzel"], eintrag => eintrag["istSuperadmin"]);
        Assert.That(superadmin, Is.EquivalentTo(new Dictionary<string, string>
        {
            ["root"] = "True", ["mi"] = "False", ["jbx"] = "False", ["ab"] = "False"
        }));
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(BenutzerverwaltungApi.Loeschen("root", welt.Superadmin)), 409,
            "benutzer.superadmin-nicht-loeschbar");
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(BenutzerverwaltungApi.Loeschen("sa", welt.Superadmin)), 404, "benutzer.unbekannt");
        KuerzelAendern.PruefeAbgewiesen(await welt.VerlaufAsync("jb"), 404, "benutzer.unbekannt");

        var verlauf = await welt.VerlaufAsync("jbx");
        Assert.That(verlauf.Status, Is.EqualTo(200), verlauf.Inhalt);
        using var dokument = JsonDocument.Parse(verlauf.Inhalt);
        var wechsel = dokument.RootElement.GetProperty("eintraege").EnumerateArray()
            .Single(eintrag => eintrag.GetProperty("art").GetString() == "benutzer.kuerzel-geaendert");
        Assert.That((wechsel.GetProperty("kuerzel").GetProperty("alt").GetString(), wechsel.GetProperty("kuerzel").GetProperty("neu").GetString()),
            Is.EqualTo(("jb", "jbx")));
        Assert.That(wechsel.GetProperty("durch").GetProperty("kuerzel").GetString(), Is.EqualTo("root"));
        Assert.That(wechsel.GetProperty("zusatz").EnumerateObject().Count(), Is.Zero, "keine Zahl im Verlauf des Wechsels");

        var jb = await welt.MeldeAnAsync("jb");
        var wer = await welt.WerAsync(jb);
        Assert.That(KuerzelApi.Felder(wer)["kuerzel"].GetString(), Is.EqualTo("jbx"));
        var werSuperadmin = await welt.WerAsync(welt.Superadmin);
        Assert.That(KuerzelApi.Felder(werSuperadmin)["kuerzel"].GetString(), Is.EqualTo("root"), "Sitzung des Superadmin läuft weiter");
        KuerzelAendern.PruefeAbgewiesen(await welt.LegePersonAnAsync(welt.Mi, "sa", "Neuer sa"), 409, "person.kuerzel-vergeben");
    }
}
