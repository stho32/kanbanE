using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

[TestFixture]
public class AnmeldungMitBremseTests
{
    private const string PasswortVonMi = "mi-passwort-0815";
    private const string Falsch = "mi-passwort-0816";
    private static readonly DateTimeOffset Zehn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_mi_fuenf_fehlversuche_hat_dann_ist_der_versuch_mit_dem_richtigen_passwort_gesperrt_ohne_hashpruefung_und_ohne_sitzung()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);
        await FuehreFehlversucheAus(aufbau, "mi", 5);

        aufbau.Uhr.Jetzt = Zehn.AddSeconds(12);
        var gesperrt = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(29.4);
        var kurzVorDemEnde = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(30);
        var amEnde = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(gesperrt.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
        Assert.That(Wartezeit.GanzeSekunden(gesperrt.Wartezeit!.Value), Is.EqualTo(18));
        Assert.That(gesperrt.Sitzung, Is.Null);
        Assert.That(Wartezeit.GanzeSekunden(kurzVorDemEnde.Wartezeit!.Value), Is.EqualTo(1));
        Assert.That(aufbau.Verfahren.AnzahlPruefungen, Is.EqualTo(6), "fünf Fehlversuche und die Anmeldung um 10:00:30; die gesperrten Versuche prüften kein Passwort");
        Assert.That(amEnde.IstAngemeldet, Is.True, "Positivkontrolle: um 10:00:30 gelingt das richtige Passwort");
    }

    [Test]
    public async Task Wenn_in_der_sperre_zwanzig_versuche_kommen_dann_ist_die_wartezeit_nach_dem_naechsten_fehlversuch_60_und_nicht_mehr()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);
        var fuenfter = await FuehreFehlversucheAus(aufbau, "mi", 5);
        for (var versuch = 1; versuch <= 20; versuch++)
        {
            await aufbau.AnmeldenAsync("mi", Falsch, null);
        }

        aufbau.Uhr.Jetzt = Zehn.AddSeconds(30);
        var sechster = await aufbau.AnmeldenAsync("mi", Falsch, null);

        Assert.That(fuenfter.Begonnen, Is.EqualTo(new BegonneneWartezeit(5, TimeSpan.FromSeconds(30))));
        Assert.That(sechster.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        Assert.That(sechster.Begonnen, Is.EqualTo(new BegonneneWartezeit(6, TimeSpan.FromSeconds(60))));
    }

    [Test]
    public async Task Wenn_mi_vier_fehlversuche_hat_und_sich_richtig_anmeldet_dann_kann_er_wieder_vier_mal_fehlgehen_ohne_gesperrt_zu_werden()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);
        await FuehreFehlversucheAus(aufbau, "mi", 4);

        var erfolg = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);
        var nochmalVier = await FuehreFehlversucheAus(aufbau, "mi", 4);
        var danach = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(erfolg.IstAngemeldet, Is.True);
        Assert.That(nochmalVier.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        Assert.That(danach.IstAngemeldet, Is.True);
    }

    [TestCase("MI")]
    [TestCase("Mi")]
    [TestCase("mi ")]
    [TestCase("MI  ")]
    [TestCase("\uFF4D\uFF49")]
    public async Task Wenn_mi_in_anderer_schreibweise_fuenfmal_fehlgeht_dann_ist_mi_gesperrt(string schreibweise)
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);

        await FuehreFehlversucheAus(aufbau, schreibweise, 5);
        var alsMi = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(alsMi.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
    }

    [Test]
    public async Task Wenn_je_ein_fehlversuch_als_mi_MI_Mi_mi_und_MI_leerzeichen_kommt_dann_ist_der_sechste_als_mi_gesperrt()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);

        foreach (var schreibweise in new[] { "mi", "MI", "Mi", "mi ", "MI " })
        {
            await aufbau.AnmeldenAsync(schreibweise, Falsch, null);
        }

        var sechster = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(sechster.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
    }

    [Test]
    public async Task Wenn_mi_gesperrt_ist_dann_ist_mi_mit_geschuetztem_leerzeichen_am_ende_ein_anderer_unbekannter_name_ohne_sperre()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);
        await FuehreFehlversucheAus(aufbau, "mi", 5);

        var andererName = await aufbau.AnmeldenAsync("mi\u00A0", PasswortVonMi, null);

        Assert.That(andererName.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen), "ein anderer, unbekannter Name hat eigene fünf Versuche");
    }

    [Test]
    public async Task Wenn_xy_den_es_nicht_gibt_fuenfmal_fehlgeht_dann_wird_der_sechste_abgewiesen_wie_bei_mi_mit_gleicher_wartezeit()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var aufbau = Aufbau.Neu(datenbank, 8);
        await FuehreFehlversucheAus(aufbau, "mi", 5);
        foreach (var schreibweise in new[] { "xy", "XY", "xy ", "Xy", "xy" })
        {
            await aufbau.AnmeldenAsync(schreibweise, Falsch, null);
        }

        var fuerMi = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);
        var fuerXy = await aufbau.AnmeldenAsync("xy", PasswortVonMi, null);

        Assert.That(fuerXy.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
        Assert.That(fuerXy, Is.EqualTo(fuerMi));
    }

    [Test]
    public async Task Wenn_zehn_falsche_anmeldungen_gleichzeitig_fuer_mi_kommen_dann_prueft_kanbanE_genau_fuenf_und_weist_fuenf_ab()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var haltend = new HaltendesPasswortverfahren();
        var aufbau = Aufbau.Neu(datenbank, 20, haltend);

        var versuche = Enumerable.Range(1, 10).Select(_ => Task.Run(() => aufbau.AnmeldenAsync("mi", Falsch, null))).ToArray();
        await haltend.WarteBisAngehaltenAsync(5);
        await WarteBisAbgeschlossenAsync(versuche, 5);
        var pruefungenVorDerFreigabe = haltend.AnzahlPruefungen;
        haltend.Gib();
        var ergebnisse = await Task.WhenAll(versuche).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.That(pruefungenVorDerFreigabe, Is.EqualTo(5), "alle zehn waren entschieden oder angehalten, bevor die Naht freigegeben wurde");
        Assert.That(haltend.AnzahlPruefungen, Is.EqualTo(5));
        Assert.That(ergebnisse.Count(ergebnis => ergebnis.Ausgang == Anmeldeausgang.Fehlgeschlagen), Is.EqualTo(5));
        Assert.That(ergebnisse.Count(ergebnis => ergebnis.Ausgang == Anmeldeausgang.Gesperrt), Is.EqualTo(5));
    }

    [Test]
    public async Task Wenn_beide_plaetze_belegt_sind_und_drei_weitere_anmeldungen_kommen_dann_sind_sie_nach_einer_sekunde_ueberlastet_und_zaehlen_nicht()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var haltend = new HaltendesPasswortverfahren();
        var aufbau = Aufbau.Neu(datenbank, 4, haltend);
        var halter = new[] { "halter-1", "halter-2" }.Select(name => Task.Run(() => aufbau.AnmeldenAsync(name, Falsch, null))).ToArray();
        await haltend.WarteBisAngehaltenAsync(2);

        var wartende = new[] { "ab", "cd", "xy" }.Select(name => Task.Run(() => aufbau.AnmeldenAsync(name, Falsch, null))).ToArray();
        await WarteBisZeitgeberAsync(aufbau.Uhr, 3);
        var vorDerFrist = wartende.Count(versuch => versuch.IsCompleted);
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(1);
        var ueberlastet = await Task.WhenAll(wartende).WaitAsync(TimeSpan.FromSeconds(30));
        haltend.Gib();
        await Task.WhenAll(halter).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.That(vorDerFrist, Is.EqualTo(0));
        Assert.That(ueberlastet.Select(ergebnis => ergebnis.Ausgang), Is.All.EqualTo(Anmeldeausgang.Ueberlastet));
        Assert.That(haltend.AnzahlPruefungen, Is.EqualTo(2), "nur die beiden Halter prüften ein Passwort");
        foreach (var name in new[] { "ab", "cd", "xy" })
        {
            var funfVersuche = await FuehreFehlversucheAus(aufbau, name, 5);
            var sechster = await aufbau.AnmeldenAsync(name, Falsch, null);
            Assert.That(funfVersuche.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen), $"{name}: fünf Versuche vor der Sperre");
            Assert.That(sechster.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt), name);
        }
    }

    [Test]
    public async Task Wenn_mi_nach_abgelaufener_sperre_bei_vollem_platz_ueberlastet_wird_dann_gelingt_das_richtige_passwort_danach()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var haltend = new HaltendesPasswortverfahren();
        var aufbau = Aufbau.Neu(datenbank, 2, haltend);
        haltend.Gib();
        await FuehreFehlversucheAus(aufbau, "mi", 5);
        haltend.Halte();
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(30);
        var halter = Task.Run(() => aufbau.AnmeldenAsync("halter", Falsch, null));
        await haltend.WarteBisAngehaltenAsync(1);
        var wartender = Task.Run(() => aufbau.AnmeldenAsync("mi", Falsch, null));
        await WarteBisZeitgeberAsync(aufbau.Uhr, 1);
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(31);
        var ueberlastet = await wartender.WaitAsync(TimeSpan.FromSeconds(30));
        haltend.Gib();
        await halter.WaitAsync(TimeSpan.FromSeconds(30));

        var danach = await aufbau.AnmeldenAsync("mi", PasswortVonMi, null);

        Assert.That(ueberlastet.Ausgang, Is.EqualTo(Anmeldeausgang.Ueberlastet));
        Assert.That(danach.IstAngemeldet, Is.True, "der überlastete Versuch darf keine neue Sperre beginnen");
    }

    [Test]
    public async Task Wenn_der_aufrufer_beim_warten_auf_einen_platz_abbricht_dann_zaehlt_sein_versuch_nicht()
    {
        await using var datenbank = await LegeDatenbankMitMiAnAsync();
        var haltend = new HaltendesPasswortverfahren();
        var aufbau = Aufbau.Neu(datenbank, 2, haltend);
        var halter = Task.Run(() => aufbau.AnmeldenAsync("halter", Falsch, null));
        await haltend.WarteBisAngehaltenAsync(1);
        using var abbruch = new CancellationTokenSource();
        var wartender = Task.Run(() => aufbau.AnmeldenAsync("ab", Falsch, null, abbruch.Token));
        await WarteBisZeitgeberAsync(aufbau.Uhr, 1);

        await abbruch.CancelAsync();

        Assert.That(async () => await wartender.WaitAsync(TimeSpan.FromSeconds(30)), Throws.InstanceOf<OperationCanceledException>());
        haltend.Gib();
        await halter.WaitAsync(TimeSpan.FromSeconds(30));
        var fuenfVersuche = await FuehreFehlversucheAus(aufbau, "ab", 5);
        Assert.That(fuenfVersuche.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        Assert.That((await aufbau.AnmeldenAsync("ab", Falsch, null)).Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
    }

    private static async Task<Anmeldeergebnis> FuehreFehlversucheAus(Aufbau aufbau, string anmeldename, int anzahl)
    {
        var letztes = Anmeldeergebnis.Ueberlastet();
        for (var versuch = 1; versuch <= anzahl; versuch++)
        {
            letztes = await aufbau.AnmeldenAsync(anmeldename, Falsch, null);
            Assert.That(letztes.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen), $"Fehlversuch {versuch} von {anmeldename}");
        }

        return letztes;
    }

    private static async Task WarteBisAbgeschlossenAsync(IReadOnlyList<Task<Anmeldeergebnis>> versuche, int anzahl)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (versuche.Count(versuch => versuch.IsCompleted) < anzahl)
        {
            var offene = versuche.Where(versuch => !versuch.IsCompleted).ToArray();
            await Task.WhenAny(offene).WaitAsync(frist - DateTime.UtcNow);
        }
    }

    private static async Task WarteBisZeitgeberAsync(GestellteUhr uhr, int anzahl)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (uhr.AnzahlOffenerZeitgeber < anzahl)
        {
            Assert.That(DateTime.UtcNow, Is.LessThan(frist), $"nur {uhr.AnzahlOffenerZeitgeber} von {anzahl} Versuchen warten auf einen Platz");
            await Task.Delay(10);
        }
    }

    private static async Task<Testdatenbank> LegeDatenbankMitMiAnAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var hash = new Passwort(new Zufall()).Hashe(PasswortVonMi);
        await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
        return datenbank;
    }

    private sealed record Aufbau(Anmeldung Anmeldung, GestellteUhr Uhr, ZaehlendesPasswortverfahren Verfahren)
    {
        public async Task<Anmeldeergebnis> AnmeldenAsync(string anmeldename, string passwort, string? alterWert, CancellationToken ct = default)
        {
            return await Anmeldung.AnmeldenAsync(anmeldename, passwort, alterWert, ct).WaitAsync(TimeSpan.FromSeconds(30));
        }

        public static Aufbau Neu(Testdatenbank datenbank, int kerne, ZaehlendesPasswortverfahren? verfahren = null)
        {
            var uhr = new GestellteUhr(Zehn);
            var zaehlend = verfahren ?? new ZaehlendesPasswortverfahren();
            var scheinhash = new Passwort(new Zufall()).ErzeugeScheinhash();
            var anmeldung = new Anmeldung(
                new BenutzerRepository(datenbank.Verbindungszeichenfolge), zaehlend, scheinhash, new Zufall(), uhr,
                new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(kerne, uhr));
            return new Aufbau(anmeldung, uhr, zaehlend);
        }
    }
}
