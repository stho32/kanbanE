using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00043 K3 über den API-Treiber: die Leseantwort nennt Beschreibung, Stand und Bearbeitungsrecht (Angriffsmatrix I0102 B7).
[TestFixture]
[Category("Akzeptanz")]
public sealed class BeschreibungLesenTests
{
    [Test]
    public async Task K3_B7_Wenn_mi_jb_und_der_Superadmin_lesen_dann_steht_die_leere_Beschreibung_in_Stand_1_und_darfBearbeiten_folgt_der_Regel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();

        var rechnungBeiMi = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString()));
        var loginBeiJb = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(jb, fall.Login.ToString()));
        var gehaltBeimSuperadmin = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(fall.Superadmin, fall.Gehalt.ToString()));

        Assert.That(rechnungBeiMi.GetProperty("beschreibung").GetString(), Is.EqualTo(""));
        Assert.That(rechnungBeiMi.GetProperty("version").GetInt32(), Is.EqualTo(1));
        Assert.That(rechnungBeiMi.GetProperty("darfBearbeiten").GetBoolean(), Is.True, "mi bearbeitet Entwicklung, obwohl die Aufgabe auch auf Personal liegt");
        Assert.That(loginBeiJb.GetProperty("darfBearbeiten").GetBoolean(), Is.False, "jb ist nur eingeladen");
        Assert.That(gehaltBeimSuperadmin.GetProperty("darfBearbeiten").GetBoolean(), Is.True);
    }
}
