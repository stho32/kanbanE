using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public class PasswortTests
{
    [Test]
    public void Wenn_mit_festem_salz_gehasht_wird_dann_entsteht_pbkdf2_sha512_mit_210000_runden_16_byte_salz_und_32_byte_hash()
    {
        var passwort = new Passwort(new GestellterZufall(GestellterZufall.Aufsteigend(0, 16)));

        var hash = passwort.Hashe("korrekt-pferd-42");

        Assert.That(hash.Wert, Is.EqualTo("pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40="));
    }

    [Test]
    public void Wenn_ein_anderes_salz_gezogen_wird_dann_ist_der_hash_ein_anderer()
    {
        var passwort = new Passwort(new GestellterZufall(GestellterZufall.Aufsteigend(0, 16), GestellterZufall.Aufsteigend(1, 16)));

        var erster = passwort.Hashe("korrekt-pferd-42");
        var zweiter = passwort.Hashe("korrekt-pferd-42");

        Assert.That(zweiter.Wert, Is.Not.EqualTo(erster.Wert));
        Assert.That(zweiter.Wert, Does.StartWith("pbkdf2-sha512$210000$AQIDBAUGBwgJCgsMDQ4PEA==$"));
    }

    [Test]
    public void Wenn_das_richtige_passwort_geprueft_wird_dann_stimmt_es_und_ein_um_ein_zeichen_abweichendes_nicht()
    {
        var passwort = new Passwort(new GestellterZufall(GestellterZufall.Aufsteigend(0, 16)));
        var hash = passwort.Hashe("korrekt-pferd-42");

        Assert.That(passwort.Stimmt(hash, "korrekt-pferd-42"), Is.True);
        Assert.That(passwort.Stimmt(hash, "korrekt-pferd-43"), Is.False);
        Assert.That(passwort.Stimmt(hash, "korrekt-pferd-4"), Is.False);
        Assert.That(passwort.Stimmt(hash, ""), Is.False);
    }

    [TestCase("bcrypt$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=")]
    [TestCase("pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==")]
    [TestCase("pbkdf2-sha512$zwei$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=")]
    [TestCase("pbkdf2-sha512$210000$kein-base64$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=")]
    [TestCase("")]
    public void Wenn_der_abgelegte_wert_kein_bekanntes_format_hat_dann_stimmt_kein_passwort(string abgelegt)
    {
        var passwort = new Passwort(new GestellterZufall());

        var stimmt = passwort.Stimmt(new Passworthash(abgelegt), "korrekt-pferd-42");

        Assert.That(stimmt, Is.False);
    }
}
