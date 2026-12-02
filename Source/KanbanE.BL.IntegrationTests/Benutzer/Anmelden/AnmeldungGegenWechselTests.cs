using System.Security.Cryptography;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

[TestFixture]
public class AnmeldungGegenWechselTests
{
    private const string Alt = "mi-passwort-0815";
    private const string Neu = "mi-neues-passwort-2026";
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    public enum Anmeldeweg
    {
        OhneAltenWert,
        NeuanmeldungUeberZweiteSitzung,
        VeralteteRunden
    }

    [TestCase(Anmeldeweg.OhneAltenWert)]
    [TestCase(Anmeldeweg.NeuanmeldungUeberZweiteSitzung)]
    [TestCase(Anmeldeweg.VeralteteRunden)]
    public async Task Wenn_der_wechsel_zwischen_hashpruefung_und_sitzung_faellt_dann_entsteht_keine_sitzung_mit_dem_alten_passwort(Anmeldeweg weg)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitZweiSitzungenAnAsync(datenbank, weg);
        var haken = new RepositoryMitHaken(fall.Repository, () => Task.CompletedTask, () => WechselvonW1Async(fall));
        var anmeldung = ErzeugeAnmeldung(haken);

        var ergebnis = await anmeldung.AnmeldenAsync("mi", Alt, fall.AlterWert(weg));

        Assert.That(ergebnis.IstAngemeldet, Is.False);
        Assert.That(ergebnis.Sitzung, Is.Null);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EqualTo(new[] { fall.W1.IdHash }));
        var sitzung = new Sitzung(fall.Repository, new GestellteUhr(Beginn));
        Assert.That(await sitzung.AufloesenAsync(fall.W1.Wert), Is.Not.Null);
        Assert.That(await sitzung.AufloesenAsync(fall.W2.Wert), Is.Null);
    }

    [TestCase(Anmeldeweg.OhneAltenWert)]
    [TestCase(Anmeldeweg.NeuanmeldungUeberZweiteSitzung)]
    [TestCase(Anmeldeweg.VeralteteRunden)]
    public async Task Wenn_zwischen_hashpruefung_und_sitzung_nichts_geaendert_wird_dann_lebt_die_neue_sitzung_wie_bisher(Anmeldeweg weg)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitZweiSitzungenAnAsync(datenbank, weg);
        var haken = new RepositoryMitHaken(fall.Repository, () => Task.CompletedTask, () => Task.CompletedTask);
        var anmeldung = ErzeugeAnmeldung(haken);

        var ergebnis = await anmeldung.AnmeldenAsync("mi", Alt, fall.AlterWert(weg));

        Assert.That(ergebnis.IstAngemeldet, Is.True);
        var sitzung = new Sitzung(fall.Repository, new GestellteUhr(Beginn));
        Assert.That(await sitzung.AufloesenAsync(ergebnis.Sitzung!.Wert), Is.Not.Null);
        var erwartet = new List<string> { fall.W1.IdHash, ergebnis.Sitzung.IdHash };
        if (weg != Anmeldeweg.NeuanmeldungUeberZweiteSitzung)
        {
            erwartet.Add(fall.W2.IdHash);
        }

        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EquivalentTo(erwartet));
    }

    private static async Task WechselvonW1Async(Fall fall)
    {
        var aenderung = EinePasswortaenderung.Neu(fall.Repository, new Passwort(new Zufall()));
        var ergebnis = await aenderung.AendernAsync(fall.Id, fall.W1.IdHash, false, Alt, Neu);
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
    }

    private static Anmeldung ErzeugeAnmeldung(IBenutzerRepository repository)
    {
        var scheinhash = new Passwort(new Zufall()).ErzeugeScheinhash();
        var uhr = new GestellteUhr(Beginn);
        return new Anmeldung(repository, new ZaehlendesPasswortverfahren(), scheinhash, new Zufall(), uhr, new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(Environment.ProcessorCount, uhr));
    }

    private static async Task<Fall> LegeMiMitZweiSitzungenAnAsync(Testdatenbank datenbank, Anmeldeweg weg)
    {
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var zufall = new Zufall();
        var hash = new Passwort(zufall).Hashe(Alt);
        if (weg == Anmeldeweg.VeralteteRunden)
        {
            hash = new Passworthash(HashMitRunden(Alt, 100_000));
        }

        var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
        var w1 = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        var w2 = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        await repository.TauscheSitzungAsync(id, hash, w1, null, default);
        await repository.TauscheSitzungAsync(id, hash, w2, null, default);
        return new Fall(repository, id, w1, w2);
    }

    private static string HashMitRunden(string passwort, int runden)
    {
        var salz = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(passwort, salz, runden, HashAlgorithmName.SHA512, 32);
        return $"pbkdf2-sha512${runden}${Convert.ToBase64String(salz)}${Convert.ToBase64String(hash)}";
    }

    private sealed record Fall(BenutzerRepository Repository, int Id, NeueSitzung W1, NeueSitzung W2)
    {
        public string? AlterWert(Anmeldeweg weg)
        {
            if (weg == Anmeldeweg.NeuanmeldungUeberZweiteSitzung)
            {
                return W2.Wert;
            }

            return null;
        }
    }
}
