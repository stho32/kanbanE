using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung.Passwortsetzen;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer;

// B0436: Wechsel unter der Passwortpflicht gegen SQL Server (R00039, Angriffsmatrix I0017 F1, F3, F4, G1–G8, H1, H2).
[TestFixture]
public class PasswortpflichtWechselTests
{
    private const string Vergebenes = "Startpasswort-2026";
    private const string Eigenes = "jb-eigenes-passwort-4711";
    private static readonly DateTimeOffset Beginn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_jb_unter_der_pflicht_wechselt_dann_setzt_eine_transaktion_hash_pflicht_ereignis_und_beendet_andere_sitzungen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        var hasher = new ZaehlendesPasswortverfahren();

        var ergebnis = await Neu(fall.Repository, hasher).AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, Eigenes);

        Assert.That(ergebnis, Is.EqualTo(new Passwortaenderungsergebnis(Passwortaenderungsausgang.Geaendert, 1)));
        Assert.That(hasher.AnzahlPruefungen, Is.EqualTo(1));
        Assert.That(hasher.AnzahlGebildeterHashes, Is.EqualTo(1));
        Assert.That(await PflichtAsync(datenbank, fall.Id), Is.Zero);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EqualTo(new[] { fall.W1.IdHash }));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, $"""
            SELECT COUNT(*)
              FROM dbo.BenutzerEreignis
             WHERE Art = 'benutzer.passwort-ersetzt'
               AND BetroffenerBenutzerId = {fall.Id}
               AND BenutzerId = {fall.Id}
               AND Zeitpunkt = '2026-12-02T10:00:00+00:00'
               AND AlterWert IS NULL
               AND NeuerWert NOT LIKE '%pbkdf2%'
               AND NeuerWert NOT LIKE '%{Eigenes}%'
            """), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.BenutzerEreignis"), Is.EqualTo(1));
    }

    [TestCase(Vergebenes, Vergebenes)]
    [TestCase("Falsch-1234567", "Falsch-1234567")]
    public async Task Wenn_unter_der_pflicht_neues_gleich_bisherigem_ist_dann_unveraendert_ohne_hash_ohne_bremse_und_ohne_aenderung(string bisheriges, string neues)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        var hasher = new ZaehlendesPasswortverfahren();
        var uhr = new GestellteUhr(Beginn);
        var aenderung = new Passwortaenderung(fall.Repository, hasher, new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(2, uhr), uhr);

        for (var versuch = 0; versuch < 1000; versuch++)
        {
            var ergebnis = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, true, bisheriges, neues);
            Assert.That(ergebnis, Is.EqualTo(new Passwortaenderungsergebnis(Passwortaenderungsausgang.Unveraendert)));
        }

        Assert.That(hasher.AnzahlPruefungen, Is.Zero);
        Assert.That(hasher.AnzahlGebildeterHashes, Is.Zero);
        await PruefeUnveraendertAsync(datenbank, fall, fall.Hash.Wert);
        var erster = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, true, "Falsch-0000000", Eigenes);
        Assert.That(erster.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch));
        Assert.That(erster.Begonnen, Is.Null, "Die Bremse zählte keinen der 1000 gleichen Versuche.");
        Assert.That((await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, Eigenes)).Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
    }

    [TestCase(Vergebenes + " ")]
    [TestCase("startpasswort-2026")]
    [TestCase("STARTPASSWORT-2026")]
    public async Task Wenn_neues_nur_aehnlich_dem_vergebenen_ist_dann_gelingt_der_wechsel(string neues)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);

        var ergebnis = await Neu(fall.Repository, new ZaehlendesPasswortverfahren()).AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, neues);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
    }

    [Test]
    public async Task Wenn_unicode_anders_normalisiert_ist_dann_ist_es_ein_anderes_passwort()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        const string zusammengesetzt = "Café-Startpasswort";
        const string getrennt = "Café-Startpasswort";
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank, zusammengesetzt);

        var ergebnis = await Neu(fall.Repository, new ZaehlendesPasswortverfahren()).AendernAsync(fall.Id, fall.W1.IdHash, true, zusammengesetzt, getrennt);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
    }

    [TestCase(11, Passwortaenderungsausgang.ZuKurz)]
    [TestCase(129, Passwortaenderungsausgang.ZuLang)]
    public async Task Wenn_gleich_und_regelwidrig_dann_entscheidet_die_passwortregel_zuerst(int laenge, Passwortaenderungsausgang erwartet)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        var gleich = new string('g', laenge);

        var ergebnis = await Neu(fall.Repository, new ZaehlendesPasswortverfahren()).AendernAsync(fall.Id, fall.W1.IdHash, true, gleich, gleich);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(erwartet));
    }

    // Angriffsmatrix I0017 G7: die Bremse gilt unter der Pflicht (R00039) — ein Dieb des Cookies rät das vergebene Passwort nicht ohne Wartezeit.
    [Test]
    public async Task Wenn_jb_unter_der_pflicht_fuenfmal_das_bisherige_falsch_nennt_dann_ist_der_sechste_versuch_gesperrt_ohne_hash_und_ohne_aenderung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        var nachbar = await LegeNachbarnAnAsync(datenbank);
        var hasher = new ZaehlendesPasswortverfahren();
        var uhr = new GestellteUhr(Beginn);
        var aenderung = new Passwortaenderung(fall.Repository, hasher, new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(2, uhr), uhr);

        for (var versuch = 1; versuch <= 5; versuch++)
        {
            var fehl = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, true, "Falsch-" + versuch + "-123456", Eigenes);
            Assert.That(fehl.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch), $"Fehlversuch {versuch}");
        }

        var geprueftVorSperre = hasher.AnzahlPruefungen;
        var gesperrt = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, Eigenes);

        Assert.That(geprueftVorSperre, Is.EqualTo(5), "Positivkontrolle: die fünf Fehlversuche prüften je ein Passwort");
        Assert.That(gesperrt.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Gesperrt), "auch das richtige bisherige Passwort gilt in der Sperre nicht");
        Assert.That(Wartezeit.GanzeSekunden(gesperrt.Wartezeit!.Value), Is.EqualTo(30));
        Assert.That(hasher.AnzahlPruefungen, Is.EqualTo(geprueftVorSperre), "der gesperrte Versuch prüfte kein Passwort");
        Assert.That(hasher.AnzahlGebildeterHashes, Is.Zero);
        await PruefeUnveraendertAsync(datenbank, fall, fall.Hash.Wert);
        Assert.That(await HashVonAsync(datenbank, nachbar), Is.EqualTo(NachbarHash), "ein anderer Benutzer bleibt unberührt");
        var nachbarVersuch = await aenderung.AendernAsync(nachbar, "ohne-sitzung", false, "Falsch-nachbar-1234", Eigenes);
        Assert.That(nachbarVersuch.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch), "die Sperre gilt nur für jb");
        uhr.Jetzt = Beginn.AddSeconds(30);
        var amEnde = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, Eigenes);
        Assert.That(amEnde.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert), "Positivkontrolle: nach der Wartezeit gelingt der Wechsel");
    }

    [Test]
    public async Task Wenn_ohne_pflicht_auf_dasselbe_geaendert_wird_dann_gelingt_es_ohne_ereignis_und_die_spalte_bleibt_unberuehrt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);

        var ergebnis = await Neu(fall.Repository, new ZaehlendesPasswortverfahren()).AendernAsync(fall.Id, fall.W1.IdHash, false, Vergebenes, Vergebenes);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
        Assert.That(await PflichtAsync(datenbank, fall.Id), Is.EqualTo(1), "Das gewöhnliche Ändern schreibt die Spalte nicht (F3).");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.BenutzerEreignis"), Is.Zero);
    }

    [Test]
    public async Task Wenn_das_schreiben_der_ereigniszeile_scheitert_dann_bleiben_hash_pflicht_und_sitzungen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.TestFehlerBeimErsetzt ON dbo.BenutzerEreignis AFTER INSERT AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE Art = 'benutzer.passwort-ersetzt')
                    THROW 51018, 'Absichtlicher Fehler beim Ereignis', 1;
            END
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() =>
            Neu(fall.Repository, new ZaehlendesPasswortverfahren()).AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, Eigenes));

        Assert.That(fehler?.Number, Is.EqualTo(51018));
        await PruefeUnveraendertAsync(datenbank, fall, fall.Hash.Wert);
    }

    [Test]
    public async Task Wenn_zwischen_lesen_und_schreiben_neu_gesetzt_wird_dann_endet_der_wechsel_als_bisheriges_falsch_und_die_pflicht_bleibt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        var superadmin = await LegeSuperadminAnAsync(datenbank);
        var verfahren = new Passwort(new Zufall());
        var uhr = new GestellteUhr(Beginn);
        var neusetzen = new PasswortSetzen(fall.Repository, verfahren, new Fehlversuchsbremse(uhr), uhr);
        Passwortsetzergebnis? dazwischen = null;
        var repository = new RepositoryMitPflichthaken(fall.Repository, async () =>
        {
            dazwischen ??= await neusetzen.SetzeAsync(superadmin, "mi", "Neugesetzt-vom-Superadmin");
        });

        var ergebnis = await Neu(repository, verfahren).AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, Eigenes);

        Assert.That(dazwischen, Is.EqualTo(new Passwortsetzergebnis(Passwortsetzausgang.Gesetzt, 2)), "Positivkontrolle: das Neusetzen lief im Haken");
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch));
        Assert.That(await PflichtAsync(datenbank, fall.Id), Is.EqualTo(1));
        Assert.That(verfahren.Stimmt(new Passworthash(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank)), "Neugesetzt-vom-Superadmin"), Is.True);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.Empty, "Die Sitzungen des Neusetzens bleiben weg.");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.BenutzerEreignis"), Is.EqualTo(1),
            "nur die Zeile des Neusetzens, keine des Wechsels");
    }

    [Test]
    public async Task Wenn_zwei_wechsel_denselben_hash_gelesen_haben_dann_gewinnt_genau_einer_mit_einer_ereigniszeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeJbMitPflichtUndZweiSitzungenAnAsync(datenbank);
        var verfahren = new Passwort(new Zufall());
        Passwortaenderungsergebnis? erster = null;
        var repository = new RepositoryMitPflichthaken(fall.Repository, async () =>
        {
            erster ??= await Neu(fall.Repository, verfahren).AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, "erster-gewinner-0001");
        });

        var zweiter = await Neu(repository, verfahren).AendernAsync(fall.Id, fall.W1.IdHash, true, Vergebenes, "zweiter-verlierer-02");

        Assert.That(erster?.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
        Assert.That(zweiter.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch));
        Assert.That(verfahren.Stimmt(new Passworthash(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank)), "erster-gewinner-0001"), Is.True);
        Assert.That(await PflichtAsync(datenbank, fall.Id), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge,
            "SELECT COUNT(*) FROM dbo.BenutzerEreignis WHERE Art = 'benutzer.passwort-ersetzt'"), Is.EqualTo(1));
    }

    private static Passwortaenderung Neu(IPasswortaenderungsRepository repository, IPasswortverfahren passwort)
    {
        var uhr = new GestellteUhr(Beginn);
        return new Passwortaenderung(repository, passwort, new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(2, uhr), uhr);
    }

    private static async Task<JbMitPflicht> LegeJbMitPflichtUndZweiSitzungenAnAsync(Testdatenbank datenbank, string vergebenes = Vergebenes)
    {
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var zufall = new Zufall();
        var hash = new Passwort(zufall).Hashe(vergebenes);
        var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Benutzer SET MussPasswortAendern = 1 WHERE Id = {id};");
        var w1 = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        var w2 = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        await repository.TauscheSitzungAsync(id, hash, w1, null, default);
        await repository.TauscheSitzungAsync(id, hash, w2, null, default);
        return new JbMitPflicht(repository, id, hash, w1, w2);
    }

    private static async Task<AngemeldeterBenutzer> LegeSuperadminAnAsync(Testdatenbank datenbank)
    {
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'superadmin', 'sa-hash', 1, 0, SYSDATETIMEOFFSET());
            """);
        var id = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1"))!;
        return new AngemeldeterBenutzer(id, "superadmin", "sa", true, "idhash-sa", false, null, Zugangsart.Sitzung);
    }

    private const string NachbarHash = "nachbar-hash-bleibt";

    private static async Task<int> LegeNachbarnAnAsync(Testdatenbank datenbank)
    {
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'ni', N'Nachbarin', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'ni', '{NachbarHash}', 0, 0, SYSDATETIMEOFFSET());
            """);
        return (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'ni'"))!;
    }

    private static async Task<string> HashVonAsync(Testdatenbank datenbank, int id) =>
        (string)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, $"SELECT PasswortHash FROM dbo.Benutzer WHERE Id = {id}"))!;

    private static Task<int> PflichtAsync(Testdatenbank datenbank, int id) =>
        Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, $"SELECT CAST(MussPasswortAendern AS INT) FROM dbo.Benutzer WHERE Id = {id}");

    private static async Task PruefeUnveraendertAsync(Testdatenbank datenbank, JbMitPflicht fall, string erwarteterHash)
    {
        Assert.That(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank), Is.EqualTo(erwarteterHash));
        Assert.That(await PflichtAsync(datenbank, fall.Id), Is.EqualTo(1));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EquivalentTo(new[] { fall.W1.IdHash, fall.W2.IdHash }));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.BenutzerEreignis"), Is.Zero);
    }

    private sealed record JbMitPflicht(BenutzerRepository Repository, int Id, Passworthash Hash, NeueSitzung W1, NeueSitzung W2);

    // Haken zwischen dem Lesen des Hashs (und seiner Prüfung) und dem UPDATE des Wechsels — deterministisch, keine Threads.
    private sealed class RepositoryMitPflichthaken(IPasswortaenderungsRepository repository, Func<Task> vorDemSchreiben) : IPasswortaenderungsRepository
    {
        public Task<Passworthash?> LiesPasswortHashAsync(int benutzerId, CancellationToken ct) => repository.LiesPasswortHashAsync(benutzerId, ct);

        public async Task<int?> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu, string aktuellerIdHash,
            Pflichtwechsel pflichtwechsel, CancellationToken ct)
        {
            await vorDemSchreiben();
            return await repository.AendereHashUndBeendeAndereSitzungenAsync(benutzerId, alt, neu, aktuellerIdHash, pflichtwechsel, ct);
        }
    }
}
