using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer;

[TestFixture]
public class PasswortaenderungTests
{
    private const string Alt = "mi-passwort-0815";
    private const string Neu = "mi-neues-passwort-2026";
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [TestCase(16, 12, "bisheriges falsch", 1)]
    [TestCase(129, 12, "bisheriges falsch", 0)]
    [TestCase(16, 11, "zu kurz", 0)]
    [TestCase(129, 129, "zu lang", 0)]
    public async Task Wenn_eine_pruefung_ablehnt_dann_hoechstens_ein_hash_und_nichts_gespeichert(int bisherigeLaenge, int neueLaenge, string ausgang, int pruefungen)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitZweiSitzungenAnAsync(datenbank);
        var hasher = new ZaehlendesPasswortverfahren();
        var aenderung = EinePasswortaenderung.Neu(fall.Repository, hasher);

        var ergebnis = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, false, new string('x', bisherigeLaenge), new string('n', neueLaenge));

        Assert.That(ergebnis.Ausgang, Is.EqualTo(ausgang switch
        {
            "zu kurz" => Passwortaenderungsausgang.ZuKurz,
            "zu lang" => Passwortaenderungsausgang.ZuLang,
            _ => Passwortaenderungsausgang.BisherigesFalsch
        }));
        Assert.That(hasher.AnzahlPruefungen, Is.EqualTo(pruefungen));
        Assert.That(hasher.AnzahlGebildeterHashes, Is.Zero);
        await PruefeUnveraendertAsync(datenbank, fall, fall.Hash.Wert);
    }

    [Test]
    public async Task Wenn_mi_aendert_dann_genau_eine_pruefung_ein_neuer_hash_und_nur_die_andere_sitzung_endet()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitZweiSitzungenAnAsync(datenbank);
        var hasher = new ZaehlendesPasswortverfahren();
        var aenderung = EinePasswortaenderung.Neu(fall.Repository, hasher);

        var ergebnis = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, false, Alt, Neu);

        Assert.That(ergebnis, Is.EqualTo(new Passwortaenderungsergebnis(Passwortaenderungsausgang.Geaendert, 1)));
        Assert.That(hasher.GepruefteHashes, Is.EqualTo(new[] { fall.Hash }));
        Assert.That(hasher.AnzahlGebildeterHashes, Is.EqualTo(1));
        var abgelegt = await AnmeldeRepositoryTests.HashVonMiAsync(datenbank);
        var passwort = new Passwort(new Zufall());
        Assert.That(passwort.Stimmt(new Passworthash(abgelegt), Neu), Is.True);
        Assert.That(passwort.Stimmt(new Passworthash(abgelegt), Alt), Is.False);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EqualTo(new[] { fall.W1.IdHash }));
    }

    [TestCase(false), TestCase(true)]
    public async Task Wenn_der_hash_vor_dem_schreiben_anders_wird_dann_bleiben_der_fremde_hash_und_beide_sitzungen(bool nurGrossschreibung)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitZweiSitzungenAnAsync(datenbank);
        var andererHash = new Passwort(new Zufall()).Hashe("das-andere-passwort");
        if (nurGrossschreibung)
        {
            andererHash = new Passworthash(fall.Hash.Wert.ToUpperInvariant());
        }
        var repository = new RepositoryVorErsetzung(fall.Repository,
            () => fall.Repository.ErsetzePasswortHashAsync(fall.Id, fall.Hash, andererHash, default));
        var aenderung = EinePasswortaenderung.Neu(repository, new Passwort(new Zufall()));

        var ergebnis = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, false, Alt, Neu);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch));
        await PruefeUnveraendertAsync(datenbank, fall, andererHash.Wert);
    }

    [Test]
    public async Task Wenn_das_sitzungsloeschen_scheitert_dann_werden_hash_und_sitzungen_zurueckgerollt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitZweiSitzungenAnAsync(datenbank);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            SELECT Id, PasswortHash
              INTO dbo.TestPasswortVorAenderung
              FROM dbo.Benutzer;
            """);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.TestFehlerBeimLoeschen ON dbo.Sitzung AFTER DELETE AS
            BEGIN
                IF NOT EXISTS
                (
                    SELECT 1
                      FROM deleted d
                      JOIN dbo.Benutzer b ON b.Id = d.BenutzerId
                      JOIN dbo.TestPasswortVorAenderung alt ON alt.Id = b.Id
                     WHERE b.PasswortHash <> alt.PasswortHash
                )
                    THROW 51016, 'Der neue Hash war beim Löschen nicht geschrieben', 1;

                THROW 51017, 'Absichtlicher Fehler beim Löschen', 1;
            END
            """);
        var aenderung = EinePasswortaenderung.Neu(fall.Repository, new Passwort(new Zufall()));

        var fehler = Assert.ThrowsAsync<SqlException>(() => aenderung.AendernAsync(fall.Id, fall.W1.IdHash, false, Alt, Neu));

        Assert.That(fehler?.Number, Is.EqualTo(51017));
        await PruefeUnveraendertAsync(datenbank, fall, fall.Hash.Wert);
    }

    private static async Task<MiMitSitzungen> LegeMiMitZweiSitzungenAnAsync(Testdatenbank datenbank)
    {
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var zufall = new Zufall();
        var hash = new Passwort(zufall).Hashe(Alt);
        var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
        var w1 = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        var w2 = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        await repository.TauscheSitzungAsync(id, hash, w1, null, default);
        await repository.TauscheSitzungAsync(id, hash, w2, null, default);
        return new MiMitSitzungen(repository, id, hash, w1, w2);
    }

    private static async Task PruefeUnveraendertAsync(Testdatenbank datenbank, MiMitSitzungen fall, string erwarteterHash)
    {
        Assert.That(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank), Is.EqualTo(erwarteterHash));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EquivalentTo(new[] { fall.W1.IdHash, fall.W2.IdHash }));
    }

    private sealed record MiMitSitzungen(BenutzerRepository Repository, int Id, Passworthash Hash, NeueSitzung W1, NeueSitzung W2);

    private sealed class RepositoryVorErsetzung(IPasswortaenderungsRepository repository, Func<Task> vorher) : IPasswortaenderungsRepository
    {
        public Task<Passworthash?> LiesPasswortHashAsync(int benutzerId, CancellationToken ct) => repository.LiesPasswortHashAsync(benutzerId, ct);

        public async Task<int?> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu, string aktuellerIdHash, Pflichtwechsel pflichtwechsel, CancellationToken ct)
        {
            await vorher();
            return await repository.AendereHashUndBeendeAndereSitzungenAsync(benutzerId, alt, neu, aktuellerIdHash, pflichtwechsel, ct);
        }
    }
}
