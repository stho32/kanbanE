using System.Security.Cryptography;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Pruefplatz;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Notweg;

[TestFixture]
public sealed class NotwegWettlaufTests
{
    private const string Alt = NotwegRepositoryTests.Alt;
    private const string Zwischenpasswort = "anderes-passwort-2026";
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Notweg_nach_der_Pruefung_des_alten_Passworts_laeuft_dann_entsteht_keine_Sitzung(bool veralteteRunden)
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        Passworthash? alterHash = null;
        if (veralteteRunden)
        {
            alterHash = ErzeugeHashMitVeraltetenRunden();
        }

        var fall = await NotwegRepositoryTests.LegeSuperadminAnAsync(db, alterHash);
        Func<Task>? vorNeuHash = null;
        Func<Task>? vorTausch = () => FahreNotwegAsync(fall, 2);
        if (veralteteRunden)
        {
            vorNeuHash = vorTausch;
            vorTausch = null;
        }

        var repository = new RepositoryMitHaken(fall.Repository, () => Task.CompletedTask, vorTausch, vorNeuHash);
        var uhr = new GestellteUhr(Jetzt);
        var zufall = new Zufall();
        var passwort = new Passwort(zufall);
        var anmeldung = new Anmeldung(repository, passwort, fall.AlterHash, zufall, uhr, new Fehlversuchsbremse(uhr),
            new Pruefplatz(1, uhr));

        var ergebnis = await anmeldung.AnmeldenAsync("superadmin", Alt, null);

        Assert.That(ergebnis.IstAngemeldet, Is.False);
        Assert.That(ergebnis.Sitzung, Is.Null);
        await PruefeNurNotwegHashOhneSitzungenAsync(db, fall);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_Notweg_und_Passwortaenderung_aufeinandertreffen_dann_gewinnt_der_Notweg(bool notwegVorAenderung)
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await NotwegRepositoryTests.LegeSuperadminAnAsync(db);
        IPasswortaenderungsRepository repository = fall.Repository;
        if (notwegVorAenderung)
        {
            repository = new AenderungMitHaken(fall.Repository, () => FahreNotwegAsync(fall, 2));
        }

        var aenderung = EinePasswortaenderung.Neu(repository, new Passwort(new Zufall()));
        var ergebnis = await aenderung.AendernAsync(fall.Id, fall.Erste.IdHash, false, Alt, Zwischenpasswort);

        if (notwegVorAenderung)
        {
            Assert.That(ergebnis.Ausgang, Is.Not.EqualTo(Passwortaenderungsausgang.Geaendert));
        }
        else
        {
            Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
            Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(db), Is.EqualTo(new[] { fall.Erste.IdHash }));
            await FahreNotwegAsync(fall, 1);
        }

        await PruefeNurNotwegHashOhneSitzungenAsync(db, fall);
    }

    private static async Task FahreNotwegAsync(NotwegRepositoryTests.Fall fall, int erwartet)
    {
        var beendet = await fall.Repository.ErsetzeSuperadminPasswortAsync(fall.NeuerHash, "betrieb", Jetzt, default);
        Assert.That(beendet, Is.EqualTo(erwartet));
    }

    private static async Task PruefeNurNotwegHashOhneSitzungenAsync(Testdatenbank db, NotwegRepositoryTests.Fall fall)
    {
        Assert.That(await fall.Repository.LiesPasswortHashAsync(fall.Id, default), Is.EqualTo(fall.NeuerHash));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(db), Is.Empty);
    }

    private static Passworthash ErzeugeHashMitVeraltetenRunden()
    {
        const int runden = 100_000;
        var salz = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Alt, salz, runden, HashAlgorithmName.SHA512, 32);
        return new Passworthash($"pbkdf2-sha512${runden}${Convert.ToBase64String(salz)}${Convert.ToBase64String(hash)}");
    }

    private sealed class AenderungMitHaken(IPasswortaenderungsRepository repository, Func<Task> vorDemErsetzen)
        : IPasswortaenderungsRepository
    {
        public Task<Passworthash?> LiesPasswortHashAsync(int benutzerId, CancellationToken ct) =>
            repository.LiesPasswortHashAsync(benutzerId, ct);

        public async Task<int?> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu,
            string aktuellerIdHash, Pflichtwechsel pflichtwechsel, CancellationToken ct)
        {
            await vorDemErsetzen();
            return await repository.AendereHashUndBeendeAndereSitzungenAsync(benutzerId, alt, neu, aktuellerIdHash, pflichtwechsel, ct);
        }
    }
}
