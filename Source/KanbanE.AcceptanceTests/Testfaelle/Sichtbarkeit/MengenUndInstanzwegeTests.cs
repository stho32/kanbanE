using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0103 (R00136, Angriffsmatrix I0090 Z1–Z18, Z12): Suche, Übersicht, Archiv und Instanzwege ohne Recht auf „Personal“.
[TestFixture]
[Category("Akzeptanz")]
public class MengenUndInstanzwegeTests
{
    [Test]
    public async Task Wenn_jb_nach_dem_Marker_sucht_oder_die_Boardliste_blaettert_dann_gleicht_jede_Antwort_der_Welt_ohne_Personal_und_mi_findet_das_Board()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        Assert.That(await new Mengenprobe(mit, ohne).PruefeSucheAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_Personal_archiviert_ist_dann_zeigen_Uebersicht_und_Archiv_jb_nichts_davon_und_mi_sieht_es_im_Archiv()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        Assert.That(await new Mengenprobe(mit, ohne).PruefeUebersichtUndArchivAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_jb_oder_sein_Key_einen_Instanzweg_ruft_dann_bekommt_er_403_und_der_Superadmin_200()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Mengenprobe(mit, mit).PruefeInstanzwegeAsync(), Is.Empty);
    }
}
