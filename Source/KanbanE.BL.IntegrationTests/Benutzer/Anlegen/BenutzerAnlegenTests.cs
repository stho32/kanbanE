using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anlegen;

[TestFixture]
public class BenutzerAnlegenTests
{
    private const string Passwort = "Startpasswort-2026";
    private const int AnzahlGleichzeitigerAufrufe = 20;

    [Test]
    public async Task Wenn_der_superadmin_jb_anlegt_dann_angelegt_mit_einer_person_einem_benutzer_und_genau_einem_hash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var verfahren = new GestelltesPasswortverfahren();
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), verfahren, new GestellteUhr(Anlegebestand.Jetzt));

        var ergebnis = await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "jb", " Jonas Bauer ", Passwort));

        Assert.That(ergebnis, Is.EqualTo(Anlegeergebnis.ErfolgMit(new Benutzerangaben("jb", "jb", "Jonas Bauer"))));
        Assert.That(verfahren.AnzahlHashes, Is.EqualTo(1));
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "jb"), Is.EqualTo(1));
        Assert.That(await Anlegebestand.AnzahlBenutzerAsync(datenbank, "jb"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_jb_anlegen_will_dann_kein_recht_ohne_hash_und_ohne_zeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var miId = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank);
        var verfahren = new GestelltesPasswortverfahren();
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), verfahren, new GestellteUhr(Anlegebestand.Jetzt));

        var ergebnis = await anlegen.AnlegenAsync(new AngemeldeterBenutzer(miId, "mi", "mi", false, Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung), new Benutzerrohangaben("jb", "jb", "Jonas Bauer", Passwort));

        Assert.That(ergebnis, Is.EqualTo(Anlegeergebnis.KeinRecht));
        Assert.That(verfahren.AnzahlHashes, Is.EqualTo(0));
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "jb"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_eine_angabe_der_form_nach_falsch_ist_dann_ungueltig_mit_dem_code_ohne_hash_und_ohne_zeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var verfahren = new GestelltesPasswortverfahren();
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), verfahren, new GestellteUhr(Anlegebestand.Jetzt));

        var ergebnis = await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "JB", "Jonas Bauer", Passwort));

        Assert.That(ergebnis, Is.EqualTo(Anlegeergebnis.Ungueltig("kuerzel.ungueltig")));
        Assert.That(verfahren.AnzahlHashes, Is.EqualTo(0));
        Assert.That(await Anlegebestand.AnzahlBenutzerAsync(datenbank, "jb"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_das_kuerzel_vergeben_ist_dann_je_konfliktaufruf_genau_ein_hash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new GestelltesPasswortverfahren(), new GestellteUhr(Anlegebestand.Jetzt));
        await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "jb", "Jonas Bauer", Passwort));
        var verfahren = new GestelltesPasswortverfahren();
        var zweites = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), verfahren, new GestellteUhr(Anlegebestand.Jetzt));

        var gleichesKuerzel = await zweites.AnlegenAsync(superadmin, new Benutzerrohangaben("jonas", "jb", "Jonas Berger", Passwort));
        var hashesNachDemErstenKonflikt = verfahren.AnzahlHashes;
        var gleicherAnmeldename = await zweites.AnlegenAsync(superadmin, new Benutzerrohangaben("JB", "jb2", "Jonas Berger", Passwort));
        var hashesNachDemZweitenKonflikt = verfahren.AnzahlHashes;

        Assert.That(gleichesKuerzel, Is.EqualTo(Anlegeergebnis.KuerzelVergeben));
        Assert.That(gleicherAnmeldename, Is.EqualTo(Anlegeergebnis.AnmeldenameVergeben));
        Assert.That(hashesNachDemErstenKonflikt, Is.EqualTo(1), "genau ein Hash je Konfliktaufruf");
        Assert.That(hashesNachDemZweitenKonflikt - hashesNachDemErstenKonflikt, Is.EqualTo(1), "genau ein Hash je Konfliktaufruf");
    }

    [Test]
    public async Task Wenn_20_aufrufe_gleichzeitig_dasselbe_kuerzel_c1_anlegen_dann_ist_genau_einer_angelegt_und_19_kuerzel_vergeben_ohne_waise()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);

        var ausgaenge = await LegeGleichzeitigAnAsync(datenbank, superadmin, nummer => new Benutzerrohangaben($"c1n{nummer}", "c1", "Wettlauf", Passwort));

        Assert.That(ausgaenge.Count(ausgang => ausgang == Anlegeausgang.BenutzerAngelegt), Is.EqualTo(1));
        Assert.That(ausgaenge.Count(ausgang => ausgang == Anlegeausgang.KuerzelVergeben), Is.EqualTo(AnzahlGleichzeitigerAufrufe - 1));
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "c1"), Is.EqualTo(1));
        Assert.That(await Anlegebestand.AnzahlPersonenOhneBenutzerAsync(datenbank), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_20_aufrufe_gleichzeitig_denselben_anmeldenamen_c2_anlegen_dann_ist_genau_einer_angelegt_und_19_anmeldename_vergeben_ohne_waise()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);

        var ausgaenge = await LegeGleichzeitigAnAsync(datenbank, superadmin, nummer => new Benutzerrohangaben("c2", $"c2k{nummer}", "Wettlauf", Passwort));

        Assert.That(ausgaenge.Count(ausgang => ausgang == Anlegeausgang.BenutzerAngelegt), Is.EqualTo(1));
        Assert.That(ausgaenge.Count(ausgang => ausgang == Anlegeausgang.AnmeldenameVergeben), Is.EqualTo(AnzahlGleichzeitigerAufrufe - 1));
        Assert.That(await Anlegebestand.AnzahlBenutzerAsync(datenbank, "c2"), Is.EqualTo(1));
        Assert.That(await Anlegebestand.AnzahlPersonenOhneBenutzerAsync(datenbank), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_20_aufrufe_gleichzeitig_lauter_verschiedene_schluessel_anlegen_dann_sind_alle_20_angelegt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);

        var ausgaenge = await LegeGleichzeitigAnAsync(datenbank, superadmin, nummer => new Benutzerrohangaben($"c3n{nummer}", $"c3k{nummer}", "Wettlauf", Passwort));

        Assert.That(ausgaenge.Count(ausgang => ausgang == Anlegeausgang.BenutzerAngelegt), Is.EqualTo(AnzahlGleichzeitigerAufrufe));
        Assert.That(await Anlegebestand.AnzahlPersonenOhneBenutzerAsync(datenbank), Is.EqualTo(0));
    }

    private static async Task<List<Anlegeausgang>> LegeGleichzeitigAnAsync(Testhilfen.Testdatenbank datenbank, AngemeldeterBenutzer superadmin, Func<int, Benutzerrohangaben> angabenFuer)
    {
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new GestelltesPasswortverfahren(), new GestellteUhr(Anlegebestand.Jetzt));
        var startsignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aufrufe = new List<Task<Anlegeergebnis>>();
        for (var nummer = 0; nummer < AnzahlGleichzeitigerAufrufe; nummer++)
        {
            var angaben = angabenFuer(nummer);
            aufrufe.Add(Task.Run(async () =>
            {
                await startsignal.Task;
                return await anlegen.AnlegenAsync(superadmin, angaben);
            }));
        }

        startsignal.SetResult();
        var ergebnisse = await Task.WhenAll(aufrufe);
        return ergebnisse.Select(ergebnis => ergebnis.Ausgang).ToList();
    }
}
