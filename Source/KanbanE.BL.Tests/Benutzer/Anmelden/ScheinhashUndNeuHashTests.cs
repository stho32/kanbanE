using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer.Anmelden;

[TestFixture]
public class ScheinhashUndNeuHashTests
{
    [Test]
    public void Wenn_der_scheinhash_mit_gestelltem_zufall_entsteht_dann_hat_er_die_form_mit_aktuellen_runden_und_dem_gezogenen_salz()
    {
        var passwort = new Passwort(new GestellterZufall(GestellterZufall.Aufsteigend(100, 32), GestellterZufall.Aufsteigend(0, 16)));

        var scheinhash = passwort.ErzeugeScheinhash();

        Assert.That(scheinhash.Wert, Does.Match("^pbkdf2-sha512\\$210000\\$AAECAwQFBgcICQoLDA0ODw==\\$[A-Za-z0-9+/]{43}=$"));
    }

    [Test]
    public void Wenn_zweimal_gestartet_wird_dann_haben_die_scheinhashes_verschiedene_salze()
    {
        var erster = new Passwort(new Zufall()).ErzeugeScheinhash();
        var zweiter = new Passwort(new Zufall()).ErzeugeScheinhash();

        Assert.That(erster.Wert.Split('$')[2], Is.Not.EqualTo(zweiter.Wert.Split('$')[2]));
    }

    [TestCase("")]
    [TestCase("superadmin")]
    [TestCase("mi-passwort-0815")]
    [TestCase("korrekt-pferd-42")]
    public void Wenn_ein_naheliegendes_passwort_gegen_den_scheinhash_geprueft_wird_dann_stimmt_es_nicht(string naheliegend)
    {
        var passwort = new Passwort(new Zufall());
        var scheinhash = passwort.ErzeugeScheinhash();

        Assert.That(passwort.Stimmt(scheinhash, naheliegend), Is.False);
    }

    [Test]
    public void Wenn_der_scheinhash_aus_null_bytes_entsteht_dann_stimmt_auch_das_passwort_aus_diesen_bytes_nicht_als_leeres_passwort()
    {
        var passwort = new Passwort(new GestellterZufall(new byte[32], GestellterZufall.Aufsteigend(0, 16)));

        var scheinhash = passwort.ErzeugeScheinhash();

        Assert.That(passwort.Stimmt(scheinhash, ""), Is.False);
        Assert.That(passwort.Stimmt(scheinhash, "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="), Is.True, "Positivkontrolle: der Scheinhash ist ein echter Hash des gezogenen Zufalls");
    }

    [TestCase("pbkdf2-sha512$100000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=", true)]
    [TestCase("pbkdf2-sha512$209999$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=", true)]
    [TestCase("pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=", false)]
    [TestCase("pbkdf2-sha512$600000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=", false)]
    [TestCase("bcrypt$100000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=", false)]
    [TestCase("", false)]
    public void Wenn_der_abgelegte_hash_weniger_als_die_aktuellen_runden_hat_dann_braucht_er_einen_neu_hash(string abgelegt, bool erwartet)
    {
        var passwort = new Passwort(new GestellterZufall());

        var brauchtNeuHash = passwort.BrauchtNeuHash(new Passworthash(abgelegt));

        Assert.That(brauchtNeuHash, Is.EqualTo(erwartet));
    }
}
