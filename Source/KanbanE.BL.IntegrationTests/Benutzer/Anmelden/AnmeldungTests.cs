using System.Security.Cryptography;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

[TestFixture]
public class AnmeldungTests
{
    private const string PasswortVonMi = "mi-passwort-0815";
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_mi_mit_richtigem_passwort_anmeldet_dann_angemeldet_mit_neuer_sitzung_die_sich_aufloesen_laesst()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await LegeMiMitPasswortAnAsync(datenbank);
        var verfahren = new ZaehlendesPasswortverfahren();
        var anmeldung = ErzeugeAnmeldung(repository, verfahren);

        var ergebnis = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(ergebnis.IstAngemeldet, Is.True);
        Assert.That(ergebnis.Anmeldename, Is.EqualTo("mi"));
        Assert.That(verfahren.AnzahlPruefungen, Is.EqualTo(1));
        var aufgeloest = await new Sitzung(repository, new GestellteUhr(Beginn)).AufloesenAsync(ergebnis.Sitzung!.Wert);
        Assert.That(aufgeloest, Is.EqualTo(await ErwarteteSitzungVonMiAsync(datenbank, ergebnis.Sitzung.Wert)));
    }

    [TestCase("mi", "mi-passwort-0816")]
    [TestCase("xy", "mi-passwort-0815")]
    [TestCase("xy", "")]
    [TestCase("", "")]
    [TestCase("mi", "")]
    public async Task Wenn_passwort_falsch_oder_name_unbekannt_dann_fehlgeschlagen_nach_genau_einer_hashpruefung_ohne_geschriebene_zeile(string anmeldename, string passwort)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await LegeMiMitPasswortAnAsync(datenbank);
        var hashVorher = await AnmeldeRepositoryTests.HashVonMiAsync(datenbank);
        var verfahren = new ZaehlendesPasswortverfahren();
        var anmeldung = ErzeugeAnmeldung(repository, verfahren);

        var ergebnis = await anmeldung.AnmeldenAsync(anmeldename, passwort, null);

        Assert.That(ergebnis.IstAngemeldet, Is.False);
        Assert.That(ergebnis.Sitzung, Is.Null);
        Assert.That(verfahren.AnzahlPruefungen, Is.EqualTo(1));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.Empty);
        Assert.That(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank), Is.EqualTo(hashVorher));
    }

    [Test]
    public async Task Wenn_der_name_unbekannt_ist_dann_prueft_die_anmeldung_gegen_den_scheinhash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var verfahren = new ZaehlendesPasswortverfahren();
        var scheinhash = new Passwort(new Zufall()).ErzeugeScheinhash();
        var anmeldung = ErzeugeAnmeldung(repository, verfahren, scheinhash);

        await anmeldung.AnmeldenAsync("xy", PasswortVonMi, null);

        Assert.That(verfahren.GepruefteHashes, Is.EqualTo(new[] { scheinhash }));
    }

    [Test]
    public async Task Wenn_mi_mit_altem_cookie_anmeldet_dann_wird_der_alte_wert_nie_uebernommen_und_seine_sitzung_beendet_das_zweite_geraet_bleibt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await LegeMiMitPasswortAnAsync(datenbank);
        var anmeldung = ErzeugeAnmeldung(repository, new ZaehlendesPasswortverfahren());
        var browserA = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);
        var geraetB = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);

        var erneut = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, browserA.Sitzung!.Wert);
        var fremderWert = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, "vom-angreifer-gesetzter-wert");

        Assert.That(erneut.Sitzung!.Wert, Is.Not.EqualTo(browserA.Sitzung.Wert));
        Assert.That(fremderWert.Sitzung!.Wert, Is.Not.EqualTo("vom-angreifer-gesetzter-wert"));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank),
            Is.EquivalentTo(new[] { geraetB.Sitzung!.IdHash, erneut.Sitzung.IdHash, fremderWert.Sitzung.IdHash }));
    }

    [Test]
    public async Task Wenn_der_hash_von_mi_veraltete_runden_hat_dann_wird_er_bei_richtiger_anmeldung_neu_gehasht_und_die_anmeldung_gelingt_weiter()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, HashMitRunden(PasswortVonMi, 100_000));
        var anmeldung = ErzeugeAnmeldung(repository, new ZaehlendesPasswortverfahren());

        var falsch = await anmeldung.AnmeldenAsync("mi", "mi-passwort-0816", null);
        var nachFalsch = await AnmeldeRepositoryTests.HashVonMiAsync(datenbank);
        var erste = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);
        var nachErster = await AnmeldeRepositoryTests.HashVonMiAsync(datenbank);
        var zweite = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(falsch.IstAngemeldet, Is.False);
        Assert.That(nachFalsch, Does.StartWith("pbkdf2-sha512$100000$"));
        Assert.That(erste.IstAngemeldet, Is.True);
        Assert.That(nachErster, Does.StartWith("pbkdf2-sha512$210000$"));
        Assert.That(zweite.IstAngemeldet, Is.True);
        Assert.That(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank), Is.EqualTo(nachErster));
    }

    [Test]
    public async Task Wenn_die_sitzung_beendet_wird_dann_loest_sie_nicht_mehr_auf_und_die_des_zweiten_geraets_bleibt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await LegeMiMitPasswortAnAsync(datenbank);
        var anmeldung = ErzeugeAnmeldung(repository, new ZaehlendesPasswortverfahren());
        var erste = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);
        var zweite = await anmeldung.AnmeldenAsync("mi", PasswortVonMi, null);
        var sitzung = new Sitzung(repository, new GestellteUhr(Beginn));

        var warBeendet = await sitzung.BeendenAsync(erste.Sitzung!.Wert);
        var zweitesMalBeendet = await sitzung.BeendenAsync(erste.Sitzung.Wert);

        Assert.That(warBeendet, Is.True);
        Assert.That(zweitesMalBeendet, Is.False);
        Assert.That(await sitzung.AufloesenAsync(erste.Sitzung.Wert), Is.Null);
        Assert.That(await sitzung.AufloesenAsync(zweite.Sitzung!.Wert), Is.EqualTo(await ErwarteteSitzungVonMiAsync(datenbank, zweite.Sitzung.Wert)));
    }

    private static async Task<AngemeldeterBenutzer> ErwarteteSitzungVonMiAsync(Testdatenbank datenbank, string sitzungswert)
    {
        var person = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'mi'");
        return new(await IdVonMiAsync(datenbank), "mi", "mi", false, Sitzungswert.IdHashVon(sitzungswert), false, person, Zugangsart.Sitzung);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("unbekannter-wert")]
    public async Task Wenn_ein_unbekannter_oder_leerer_wert_beendet_wird_dann_kein_fehler_und_keine_zeile_geaendert(string? wert)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await LegeMiMitPasswortAnAsync(datenbank);
        var angemeldet = await ErzeugeAnmeldung(repository, new ZaehlendesPasswortverfahren()).AnmeldenAsync("mi", PasswortVonMi, null);

        var warBeendet = await new Sitzung(repository, new GestellteUhr(Beginn)).BeendenAsync(wert);

        Assert.That(warBeendet, Is.False);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EqualTo(new[] { angemeldet.Sitzung!.IdHash }));
    }

    private static Anmeldung ErzeugeAnmeldung(IBenutzerRepository repository, ZaehlendesPasswortverfahren verfahren)
    {
        return ErzeugeAnmeldung(repository, verfahren, new Passwort(new Zufall()).ErzeugeScheinhash());
    }

    private static Anmeldung ErzeugeAnmeldung(IBenutzerRepository repository, ZaehlendesPasswortverfahren verfahren, Passworthash scheinhash)
    {
        var uhr = new GestellteUhr(Beginn);
        return new Anmeldung(repository, verfahren, scheinhash, new Zufall(), uhr, new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(Environment.ProcessorCount, uhr));
    }

    private static async Task LegeMiMitPasswortAnAsync(Testdatenbank datenbank)
    {
        var hash = new Passwort(new Zufall()).Hashe(PasswortVonMi);
        await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
    }

    private static async Task<int> IdVonMiAsync(Testdatenbank datenbank)
    {
        return (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi'"))!;
    }

    private static string HashMitRunden(string passwort, int runden)
    {
        var salz = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(passwort, salz, runden, HashAlgorithmName.SHA512, 32);
        return $"pbkdf2-sha512${runden}${Convert.ToBase64String(salz)}${Convert.ToBase64String(hash)}";
    }
}
