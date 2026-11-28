using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public class EinrichtungTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_kein_superadmin_besteht_dann_ist_die_einrichtung_offen_und_wird_jedes_mal_neu_gefragt()
    {
        var repository = new TestBenutzerRepository();
        var einrichtung = new Einrichtung(repository, new Zufall(), new GestellteUhr(Jetzt));

        var erster = await einrichtung.ZustandAsync();
        var zweiter = await einrichtung.ZustandAsync();

        Assert.That(erster, Is.EqualTo(Einrichtungszustand.Offen));
        Assert.That(zweiter, Is.EqualTo(Einrichtungszustand.Offen));
        Assert.That(repository.AnzahlZustandsabfragen, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_ein_superadmin_besteht_dann_ist_die_einrichtung_abgeschlossen_und_das_wird_gemerkt()
    {
        var repository = new TestBenutzerRepository { SuperadminIstVorhanden = true };
        var einrichtung = new Einrichtung(repository, new Zufall(), new GestellteUhr(Jetzt));

        var erster = await einrichtung.ZustandAsync();
        repository.SuperadminIstVorhanden = false;
        var zweiter = await einrichtung.ZustandAsync();

        Assert.That(erster, Is.EqualTo(Einrichtungszustand.Abgeschlossen));
        Assert.That(zweiter, Is.EqualTo(Einrichtungszustand.Abgeschlossen));
        Assert.That(repository.AnzahlZustandsabfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_einrichtung_abgeschlossen_ist_dann_wird_auch_ein_zu_kurzes_passwort_als_abgeschlossen_abgewiesen_ohne_anlegeversuch()
    {
        var repository = new TestBenutzerRepository { SuperadminIstVorhanden = true };
        var einrichtung = new Einrichtung(repository, new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await einrichtung.SuperadminFestlegenAsync("kurz");

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.Abgeschlossen));
        Assert.That(ergebnis.Sitzung, Is.Null);
        Assert.That(repository.AnzahlAnlegeversuche, Is.EqualTo(0));
    }

    [TestCase("kurz-pferd1", Einrichtungsausgang.PasswortZuKurz)]
    [TestCase("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx", Einrichtungsausgang.PasswortZuLang)]
    public async Task Wenn_das_passwort_die_regel_verletzt_dann_wird_nichts_angelegt(string passwort, Einrichtungsausgang erwartet)
    {
        var repository = new TestBenutzerRepository();
        var einrichtung = new Einrichtung(repository, new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await einrichtung.SuperadminFestlegenAsync(passwort);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(erwartet));
        Assert.That(repository.AnzahlAnlegeversuche, Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_das_anlegen_abgeschlossen_meldet_dann_ist_das_ergebnis_abgeschlossen_ohne_sitzung_und_der_zustand_gemerkt()
    {
        var repository = new TestBenutzerRepository { AntwortBeimAnlegen = Festlegeergebnis.Abgeschlossen };
        var einrichtung = new Einrichtung(repository, new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await einrichtung.SuperadminFestlegenAsync("korrekt-pferd-42");
        var zustand = await einrichtung.ZustandAsync();

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.Abgeschlossen));
        Assert.That(ergebnis.Sitzung, Is.Null);
        Assert.That(zustand, Is.EqualTo(Einrichtungszustand.Abgeschlossen));
        Assert.That(repository.AnzahlZustandsabfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_festgelegt_wird_dann_traegt_das_ergebnis_eine_sitzung_ab_jetzt()
    {
        var repository = new TestBenutzerRepository();
        var einrichtung = new Einrichtung(repository, new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await einrichtung.SuperadminFestlegenAsync("korrekt-pferd-42");

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.Festgelegt));
        Assert.That(ergebnis.Sitzung?.Beginn, Is.EqualTo(Jetzt));
        Assert.That(ergebnis.Sitzung?.Wert, Has.Length.EqualTo(43));
        Assert.That(repository.AnzahlAnlegeversuche, Is.EqualTo(1));
    }
}
