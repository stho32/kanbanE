using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung.Passwortsetzen;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// B0402: Passwort neu setzen gegen SQL Server (R00036, Angriffsmatrix I0019–I0021 H1, H3, H7, H9, H11, H12; I0017 F7).
[TestFixture]
public class PasswortSetzenTests
{
    private const string Neues = "Neues-Passwort-2026";

    [Test]
    public async Task Wenn_der_superadmin_jb_neu_setzt_dann_gilt_in_einer_transaktion_neuer_hash_pflicht_keine_sitzung_und_eine_ereigniszeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        var hasher = new ZaehlendesPasswortverfahren();
        var sitzungVonMi = await fall.SitzungenVonAsync(fall.Mi);

        var ergebnis = await fall.PasswortSetzen(hasher, new Fehlversuchsbremse(fall.Uhr)).SetzeAsync(fall.AlsSuperadmin, "jb", Neues);

        Assert.That(ergebnis, Is.EqualTo(new Passwortsetzergebnis(Passwortsetzausgang.Gesetzt, 2)));
        Assert.That(hasher.AnzahlGebildeterHashes, Is.EqualTo(1));
        Assert.That(fall.Verfahren.Stimmt(new Passworthash(await fall.HashVonAsync(fall.Jb)), Neues), Is.True);
        Assert.That(fall.Verfahren.Stimmt(new Passworthash(await fall.HashVonAsync(fall.Jb)), Passwortsetzfall.EigenesVonJb), Is.False);
        Assert.That(await fall.PflichtVonAsync(fall.Jb), Is.EqualTo(1));
        Assert.That(await fall.SitzungenVonAsync(fall.Jb), Is.Zero);
        Assert.That(sitzungVonMi, Is.EqualTo(1), "Positivkontrolle: mi hatte eine Sitzung");
        Assert.That(await fall.SitzungenVonAsync(fall.Mi), Is.EqualTo(1), "die Sitzung von mi bleibt");
        Assert.That(await fall.PflichtVonAsync(fall.Mi), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, $"""
            SELECT COUNT(*)
              FROM dbo.BenutzerEreignis
             WHERE Art                   = 'benutzer.passwort-gesetzt'
               AND BetroffenerBenutzerId = {fall.Jb}
               AND BenutzerId            = {fall.Sa}
               AND Zeitpunkt             = '2026-12-02T10:00:00+00:00'
               AND AlterWert IS NULL
               AND NeuerWert             = N'{"{"}"beendeteSitzungen":2{"}"}'
            """), Is.EqualTo(1));
        Assert.That(await fall.EreigniszeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_jb_nach_fuenf_fehlversuchen_gesperrt_ist_dann_meldet_er_sich_nach_dem_neusetzen_sofort_an()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        var bremse = new Fehlversuchsbremse(fall.Uhr);
        var anmeldung = fall.Anmeldung(bremse);
        for (var versuch = 1; versuch <= 5; versuch++)
        {
            await anmeldung.AnmeldenAsync("jb", "Falsch-" + versuch + "-0000000", null);
        }

        var gesperrt = await anmeldung.AnmeldenAsync("jb", Passwortsetzfall.EigenesVonJb, null);

        var ergebnis = await fall.PasswortSetzen(fall.Verfahren, bremse).SetzeAsync(fall.AlsSuperadmin, "jb", Neues);

        Assert.That(gesperrt.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt), "Positivkontrolle: jb ist vor dem Neusetzen gesperrt");
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortsetzausgang.Gesetzt));
        Assert.That((await anmeldung.AnmeldenAsync("jb", Passwortsetzfall.EigenesVonJb, null)).Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        Assert.That((await anmeldung.AnmeldenAsync("jb", Neues, null)).Ausgang, Is.EqualTo(Anmeldeausgang.Angemeldet));
    }

    [Test]
    public async Task Wenn_das_loeschen_der_sitzungen_scheitert_dann_bleiben_hash_pflicht_sitzungen_verlauf_und_sperre()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.TestFehlerBeimSitzungsende ON dbo.Sitzung AFTER DELETE AS
            BEGIN
                THROW 51020, 'Absichtlicher Fehler beim Löschen der Sitzungen', 1;
            END
            """);

        await PruefeUnteilbarAsync(fall, 51020);
    }

    [Test]
    public async Task Wenn_das_schreiben_der_verlaufszeile_scheitert_dann_bleiben_hash_pflicht_sitzungen_verlauf_und_sperre()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.TestFehlerBeimGesetzt ON dbo.BenutzerEreignis AFTER INSERT AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE Art = 'benutzer.passwort-gesetzt')
                    THROW 51021, 'Absichtlicher Fehler beim Ereignis', 1;
            END
            """);

        await PruefeUnteilbarAsync(fall, 51021);
    }

    // Angriffsmatrix I0019–I0021 H9: die Anmeldung mit dem alten Passwort hat geprüft, bevor das Neusetzen schreibt; die Sitzung entsteht danach nicht.
    [Test]
    public async Task Wenn_zwischen_passwortpruefung_und_sitzungsanlage_einer_anmeldung_neu_gesetzt_wird_dann_entsteht_keine_sitzung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        var bremse = new Fehlversuchsbremse(fall.Uhr);
        Passwortsetzergebnis? dazwischen = null;
        var haken = new RepositoryMitHaken(fall.Repository, () => Task.CompletedTask, vorDemTausch: async () =>
        {
            dazwischen ??= await fall.PasswortSetzen(fall.Verfahren, bremse).SetzeAsync(fall.AlsSuperadmin, "jb", Neues);
        });

        var anmeldung = await fall.Anmeldung(bremse, haken).AnmeldenAsync("jb", Passwortsetzfall.EigenesVonJb, null);

        Assert.That(dazwischen?.Ausgang, Is.EqualTo(Passwortsetzausgang.Gesetzt), "Positivkontrolle: der Haken lief");
        Assert.That(anmeldung.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        Assert.That(await fall.SitzungenVonAsync(fall.Jb), Is.Zero);
    }

    [TestCase("sa", Passwortsetzausgang.SuperadminNurNotweg)]
    [TestCase("SA", Passwortsetzausgang.SuperadminNurNotweg)]
    [TestCase("zz", Passwortsetzausgang.Unbekannt)]
    [TestCase("suche", Passwortsetzausgang.Unbekannt)]
    [TestCase("jb\0", Passwortsetzausgang.Unbekannt)]
    [TestCase("jb ", Passwortsetzausgang.Unbekannt)]
    [TestCase("jb/", Passwortsetzausgang.Unbekannt)]
    [TestCase("../sa", Passwortsetzausgang.Unbekannt)]
    [TestCase("Kb", Passwortsetzausgang.Unbekannt)]
    [TestCase("", Passwortsetzausgang.Unbekannt)]
    public async Task Wenn_das_ziel_kein_gewoehnlicher_benutzer_ist_dann_wird_kein_hash_berechnet_und_nichts_geaendert(string kuerzel,
        Passwortsetzausgang erwartet)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await PruefeAbweisungOhneHashAsync(fall, fall.AlsSuperadmin, kuerzel, Neues, erwartet);
    }

    // ADR-0043 „Passwort“: gelöscht ⇒ 409 benutzer.geloescht, ohne Hash und ohne Änderung (Abgleich nach dem Rebase auf #20).
    [TestCase("jb")]
    [TestCase("JB")]
    public async Task Wenn_das_ziel_geloescht_ist_dann_meldet_das_neusetzen_geloescht_ohne_hash_und_ohne_aenderung(string kuerzel)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await fall.LoescheAsync(fall.Jb);

        await PruefeAbweisungOhneHashAsync(fall, fall.AlsSuperadmin, kuerzel, Neues, Passwortsetzausgang.Geloescht);
    }

    // Prüfen-dann-Handeln: wird jb zwischen dem Lesen des Ziels und dem Schreiben gelöscht (Haken), schreibt das Neusetzen nichts.
    [Test]
    public async Task Wenn_jb_zwischen_lesen_und_schreiben_geloescht_wird_dann_bleibt_der_hash_und_das_neusetzen_meldet_geloescht()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        var hashVorher = await fall.HashVonAsync(fall.Jb);
        var haken = new PasswortsetzRepositoryMitHaken(fall.Repository, () => fall.LoescheAsync(fall.Jb));

        var ergebnis = await fall.PasswortSetzen(fall.Verfahren, new Fehlversuchsbremse(fall.Uhr), haken).SetzeAsync(fall.AlsSuperadmin, "jb", Neues);

        Assert.That(haken.Gelaufen, Is.True, "Positivkontrolle: der Haken lief zwischen Lesen und Schreiben");
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortsetzausgang.Geloescht));
        Assert.That(await fall.HashVonAsync(fall.Jb), Is.EqualTo(hashVorher));
        Assert.That(await fall.PflichtVonAsync(fall.Jb), Is.Zero);
        Assert.That(await fall.EreigniszeilenAsync(), Is.Zero);
    }

    [TestCase(11, Passwortsetzausgang.PasswortZuKurz)]
    [TestCase(129, Passwortsetzausgang.PasswortZuLang)]
    public async Task Wenn_das_neue_passwort_die_regel_verletzt_dann_wird_kein_hash_berechnet_und_nichts_geaendert(int laenge, Passwortsetzausgang erwartet)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await PruefeAbweisungOhneHashAsync(fall, fall.AlsSuperadmin, "jb", new string('p', laenge), erwartet);
    }

    [TestCase("jb")]
    [TestCase("mi")]
    public async Task Wenn_mi_ein_passwort_setzen_will_dann_kein_recht_ohne_hash_und_ohne_aenderung(string kuerzel)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await PruefeAbweisungOhneHashAsync(fall, fall.AlsMi, kuerzel, Neues, Passwortsetzausgang.KeinRecht);
    }

    [TestCase(12)]
    [TestCase(128)]
    public async Task Wenn_das_neue_passwort_an_der_grenze_der_regel_liegt_dann_gilt_es(int laenge)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        var neues = new string('p', laenge);

        var ergebnis = await fall.PasswortSetzen(fall.Verfahren, new Fehlversuchsbremse(fall.Uhr)).SetzeAsync(fall.AlsSuperadmin, "JB", neues);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortsetzausgang.Gesetzt), "JB trifft den benannten Benutzer jb");
        Assert.That(fall.Verfahren.Stimmt(new Passworthash(await fall.HashVonAsync(fall.Jb)), neues), Is.True);
    }

    [Test]
    public async Task Wenn_das_neue_passwort_randleerzeichen_hat_dann_gilt_es_ungetrimmt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        const string mitRand = "  Neues-Passwort  ";

        await fall.PasswortSetzen(fall.Verfahren, new Fehlversuchsbremse(fall.Uhr)).SetzeAsync(fall.AlsSuperadmin, "jb", mitRand);

        var hash = new Passworthash(await fall.HashVonAsync(fall.Jb));
        Assert.That(fall.Verfahren.Stimmt(hash, mitRand), Is.True);
        Assert.That(fall.Verfahren.Stimmt(hash, mitRand.Trim()), Is.False);
    }

    [Test]
    public async Task Wenn_zwanzig_neusetzungen_gleichzeitig_laufen_dann_gelingen_alle_und_genau_eines_der_passwoerter_gilt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        var bremse = new Fehlversuchsbremse(fall.Uhr);
        var passwoerter = Enumerable.Range(1, 20).Select(nummer => $"Gleichzeitig-{nummer:00}-2026").ToList();

        var ergebnisse = await Task.WhenAll(passwoerter.Select(neues =>
            Task.Run(() => fall.PasswortSetzen(fall.Verfahren, bremse).SetzeAsync(fall.AlsSuperadmin, "jb", neues))));

        Assert.That(ergebnisse.Select(ergebnis => ergebnis.Ausgang), Is.All.EqualTo(Passwortsetzausgang.Gesetzt));
        Assert.That(await fall.EreigniszeilenAsync(), Is.EqualTo(20));
        var hash = new Passworthash(await fall.HashVonAsync(fall.Jb));
        Assert.That(passwoerter.Count(neues => fall.Verfahren.Stimmt(hash, neues)), Is.EqualTo(1));
        Assert.That(await fall.PflichtVonAsync(fall.Jb), Is.EqualTo(1));
    }

    private static async Task PruefeUnteilbarAsync(Passwortsetzfall fall, int fehlernummer)
    {
        var bremse = new Fehlversuchsbremse(fall.Uhr);
        var anmeldung = fall.Anmeldung(bremse);
        for (var versuch = 1; versuch <= 5; versuch++)
        {
            await anmeldung.AnmeldenAsync("jb", "Falsch-" + versuch + "-0000000", null);
        }

        var hashesVorher = await fall.AlleHashesAsync();
        var sitzungenVorher = await fall.AlleSitzungenAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() =>
            fall.PasswortSetzen(fall.Verfahren, bremse).SetzeAsync(fall.AlsSuperadmin, "jb", Neues));

        Assert.That(fehler?.Number, Is.EqualTo(fehlernummer));
        Assert.That(await fall.AlleHashesAsync(), Is.EqualTo(hashesVorher), "Hash und Pflicht aller Benutzer unverändert");
        Assert.That(await fall.AlleSitzungenAsync(), Is.EqualTo(sitzungenVorher));
        Assert.That(await fall.SitzungenVonAsync(fall.Jb), Is.EqualTo(2), "Positivkontrolle: jb hatte zwei Sitzungen");
        Assert.That(await fall.EreigniszeilenAsync(), Is.Zero);
        Assert.That((await anmeldung.AnmeldenAsync("jb", Passwortsetzfall.EigenesVonJb, null)).Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt),
            "die Fehlversuche bleiben");
    }

    private static async Task PruefeAbweisungOhneHashAsync(Passwortsetzfall fall, AngemeldeterBenutzer aufrufer, string kuerzel, string neues,
        Passwortsetzausgang erwartet)
    {
        var hasher = new ZaehlendesPasswortverfahren();
        var hashesVorher = await fall.AlleHashesAsync();
        var sitzungenVorher = await fall.AlleSitzungenAsync();

        var ergebnis = await fall.PasswortSetzen(hasher, new Fehlversuchsbremse(fall.Uhr)).SetzeAsync(aufrufer, kuerzel, neues);

        Assert.That(ergebnis, Is.EqualTo(new Passwortsetzergebnis(erwartet)));
        Assert.That(hasher.AnzahlGebildeterHashes, Is.Zero);
        Assert.That(await fall.AlleHashesAsync(), Is.EqualTo(hashesVorher));
        Assert.That(await fall.AlleSitzungenAsync(), Is.EqualTo(sitzungenVorher));
        Assert.That(await fall.EreigniszeilenAsync(), Is.Zero);
    }
}
