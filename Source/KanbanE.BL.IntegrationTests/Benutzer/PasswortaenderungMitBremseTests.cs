using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer;

[TestFixture]
public class PasswortaenderungMitBremseTests
{
    private const string Alt = "mi-passwort-0815";
    private const string Falsch = "mi-passwort-0816";
    private const string Neu = "mi-neues-passwort-2026";
    private static readonly DateTimeOffset Zehn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_mi_fuenfmal_das_bisherige_falsch_nennt_dann_ist_der_sechste_versuch_gesperrt_ohne_hash_und_ohne_aenderung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);

        var fuenfter = await aufbau.FehlversucheAusAenderungAsync(5);
        var gesperrt = await aufbau.AendernAsync(Alt, Neu);

        Assert.That(fuenfter.Begonnen, Is.EqualTo(new BegonneneWartezeit(5, TimeSpan.FromSeconds(30))));
        Assert.That(gesperrt.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Gesperrt));
        Assert.That(Wartezeit.GanzeSekunden(gesperrt.Wartezeit!.Value), Is.EqualTo(30));
        Assert.That(aufbau.Verfahren.AnzahlPruefungen, Is.EqualTo(5), "die fünf Fehlversuche prüften je ein Passwort, der gesperrte keines");
        Assert.That(aufbau.Verfahren.AnzahlGebildeterHashes, Is.Zero);
        Assert.That(await AnmeldeRepositoryTests.HashVonMiAsync(datenbank), Is.EqualTo(aufbau.Hash.Wert));
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(30);
        var amEnde = await aufbau.AendernAsync(Alt, Neu);
        Assert.That(amEnde.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert), "Positivkontrolle: nach der Wartezeit gelingt das richtige bisherige Passwort");
    }

    [Test]
    public async Task Wenn_fehlversuche_der_anmeldung_und_der_aenderung_zusammen_fuenf_sind_dann_sind_beide_wege_gesperrt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);

        foreach (var schreibweise in new[] { "mi", "MI", "mi " })
        {
            var anmeldefehler = await aufbau.Anmeldung.AnmeldenAsync(schreibweise, Falsch, null);
            Assert.That(anmeldefehler.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        }

        await aufbau.FehlversucheAusAenderungAsync(2);
        var aenderung = await aufbau.AendernAsync(Alt, Neu);
        var anmeldung = await aufbau.Anmeldung.AnmeldenAsync("mi", Alt, null);

        Assert.That(aenderung.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Gesperrt));
        Assert.That(anmeldung.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
        Assert.That(aufbau.Verfahren.AnzahlPruefungen, Is.EqualTo(5), "nur die fünf Fehlversuche wurden geprüft");
    }

    [Test]
    public async Task Wenn_die_aenderung_fuenfmal_fehlgeht_dann_ist_auch_die_anmeldung_gesperrt_ohne_hash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);
        await aufbau.FehlversucheAusAenderungAsync(5);

        var anmeldung = await aufbau.Anmeldung.AnmeldenAsync("mi", Alt, null);

        Assert.That(anmeldung.Ausgang, Is.EqualTo(Anmeldeausgang.Gesperrt));
        Assert.That(aufbau.Verfahren.AnzahlPruefungen, Is.EqualTo(5));
    }

    [Test]
    public async Task Wenn_mi_vier_fehlversuche_hat_und_sein_passwort_aendert_dann_kann_er_wieder_vier_mal_fehlgehen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);
        await aufbau.FehlversucheAusAenderungAsync(4);

        var geaendert = await aufbau.AendernAsync(Alt, Neu);
        foreach (var versuch in Enumerable.Range(1, 4))
        {
            var fehl = await aufbau.AendernAsync(Falsch, Neu);
            Assert.That(fehl.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch), $"Fehlversuch {versuch} nach der Änderung");
        }

        var danach = await aufbau.AendernAsync(Neu, Alt);

        Assert.That(geaendert.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
        Assert.That(danach.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert), "der Erfolg hat den Zähler zurückgesetzt");
    }

    [Test]
    public async Task Wenn_das_neue_passwort_zu_kurz_oder_zu_lang_ist_dann_zaehlt_das_nicht_als_fehlversuch()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);

        foreach (var versuch in Enumerable.Range(1, 6))
        {
            var zuKurz = await aufbau.AendernAsync(Falsch, new string('n', 11));
            var zuLang = await aufbau.AendernAsync(Falsch, new string('n', 129));
            Assert.That((zuKurz.Ausgang, zuLang.Ausgang), Is.EqualTo((Passwortaenderungsausgang.ZuKurz, Passwortaenderungsausgang.ZuLang)), $"Durchgang {versuch}");
        }

        var danach = await aufbau.AendernAsync(Alt, Neu);

        Assert.That(danach.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert));
    }

    [Test]
    public async Task Wenn_das_bisherige_passwort_zu_lang_ist_dann_zaehlt_es_als_fehlversuch_ohne_hash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);

        foreach (var versuch in Enumerable.Range(1, 5))
        {
            var ergebnis = await aufbau.AendernAsync(new string('x', 129), Neu);
            Assert.That(ergebnis.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch), $"Versuch {versuch}");
        }

        var gesperrt = await aufbau.AendernAsync(Alt, Neu);

        Assert.That(gesperrt.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Gesperrt));
        Assert.That(aufbau.Verfahren.AnzahlPruefungen, Is.Zero, "zu lange bisherige Passwörter kosten keinen Hash");
    }

    [Test]
    public async Task Wenn_zehn_falsche_aenderungen_gleichzeitig_kommen_dann_prueft_kanbanE_genau_fuenf_und_weist_fuenf_ab()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var haltend = new HaltendesPasswortverfahren();
        var aufbau = await Aufbau.NeuAsync(datenbank, 20, haltend);

        var versuche = Enumerable.Range(1, 10).Select(_ => Task.Run(() => aufbau.Aenderung.AendernAsync(aufbau.Id, aufbau.IdHash, false, Falsch, Neu))).ToArray();
        await haltend.WarteBisAngehaltenAsync(5);
        await WarteBisAbgeschlossenAsync(versuche, 5);
        var pruefungenVorDerFreigabe = haltend.AnzahlPruefungen;
        haltend.Gib();
        var ergebnisse = await Task.WhenAll(versuche).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.That(pruefungenVorDerFreigabe, Is.EqualTo(5), "alle zehn waren entschieden oder angehalten, bevor die Naht freigegeben wurde");
        Assert.That(haltend.AnzahlPruefungen, Is.EqualTo(5));
        Assert.That(ergebnisse.Count(ergebnis => ergebnis.Ausgang == Passwortaenderungsausgang.BisherigesFalsch), Is.EqualTo(5));
        Assert.That(ergebnisse.Count(ergebnis => ergebnis.Ausgang == Passwortaenderungsausgang.Gesperrt), Is.EqualTo(5));
    }

    [Test]
    public async Task Wenn_der_pruefplatz_belegt_ist_dann_ist_die_aenderung_nach_einer_sekunde_ueberlastet_und_zaehlt_nicht()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var haltend = new HaltendesPasswortverfahren();
        var aufbau = await Aufbau.NeuAsync(datenbank, 2, haltend);
        var halter = Task.Run(() => aufbau.Aenderung.AendernAsync(aufbau.Id, aufbau.IdHash, false, Falsch, Neu));
        await haltend.WarteBisAngehaltenAsync(1);

        var wartender = Task.Run(() => aufbau.Aenderung.AendernAsync(aufbau.Id, aufbau.IdHash, false, Alt, Neu));
        await WarteBisZeitgeberAsync(aufbau.Uhr, 1);
        var vorDerFrist = wartender.IsCompleted;
        aufbau.Uhr.Jetzt = Zehn.AddSeconds(1);
        var ueberlastet = await wartender.WaitAsync(TimeSpan.FromSeconds(30));
        haltend.Gib();
        await halter.WaitAsync(TimeSpan.FromSeconds(30));
        await aufbau.FehlversucheAusAenderungAsync(3);
        var danach = await aufbau.AendernAsync(Alt, Neu);

        Assert.That(vorDerFrist, Is.False);
        Assert.That(ueberlastet.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Ueberlastet));
        Assert.That(haltend.AnzahlPruefungen, Is.EqualTo(5), "der Halter und die drei weiteren Fehlversuche prüften, der überlastete nicht, die letzte Änderung prüfte ihr richtiges Passwort");
        Assert.That(danach.Ausgang, Is.EqualTo(Passwortaenderungsausgang.Geaendert), "mit dem Halter sind es vier Fehlversuche; der überlastete zählte nicht");
    }

    [Test]
    public async Task Wenn_mi_gesperrt_ist_dann_prueft_kein_weg_mit_passwort_einen_hash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var aufbau = await Aufbau.NeuAsync(datenbank, 8);
        await aufbau.FehlversucheAusAenderungAsync(5);
        var vorher = aufbau.Verfahren.AnzahlPruefungen;

        var wege = new Dictionary<string, Func<Task<bool>>>
        {
            ["POST /api/sitzung"] = async () => (await aufbau.Anmeldung.AnmeldenAsync("mi", Alt, null)).Ausgang == Anmeldeausgang.Gesperrt,
            ["PUT /api/wer/passwort"] = async () => (await aufbau.AendernAsync(Alt, Neu)).Ausgang == Passwortaenderungsausgang.Gesperrt
        };

        foreach (var (weg, versuch) in wege)
        {
            Assert.That(await versuch(), Is.True, weg);
        }

        Assert.That(vorher, Is.EqualTo(5), "Positivkontrolle: die Fehlversuche wurden geprüft");
        Assert.That(aufbau.Verfahren.AnzahlPruefungen, Is.EqualTo(vorher), "kein gesperrter Weg prüfte ein Passwort");
    }

    private static async Task WarteBisAbgeschlossenAsync(IReadOnlyList<Task<Passwortaenderungsergebnis>> versuche, int anzahl)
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

    private sealed record Aufbau(
        Anmeldung Anmeldung,
        Passwortaenderung Aenderung,
        GestellteUhr Uhr,
        ZaehlendesPasswortverfahren Verfahren,
        int Id,
        string IdHash,
        Passworthash Hash)
    {
        public async Task<Passwortaenderungsergebnis> AendernAsync(string bisheriges, string neues)
        {
            return await Aenderung.AendernAsync(Id, IdHash, false, bisheriges, neues).WaitAsync(TimeSpan.FromSeconds(30));
        }

        public async Task<Passwortaenderungsergebnis> FehlversucheAusAenderungAsync(int anzahl)
        {
            var letztes = new Passwortaenderungsergebnis(Passwortaenderungsausgang.Geaendert);
            for (var versuch = 1; versuch <= anzahl; versuch++)
            {
                letztes = await AendernAsync(Falsch, Neu);
                Assert.That(letztes.Ausgang, Is.EqualTo(Passwortaenderungsausgang.BisherigesFalsch), $"Fehlversuch {versuch}");
            }

            return letztes;
        }

        public static async Task<Aufbau> NeuAsync(Testdatenbank datenbank, int kerne, ZaehlendesPasswortverfahren? verfahren = null)
        {
            var zufall = new Zufall();
            var hash = new Passwort(zufall).Hashe(Alt);
            var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
            var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
            var sitzung = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Zehn);
            await repository.TauscheSitzungAsync(id, hash, sitzung, null, default);

            var uhr = new GestellteUhr(Zehn);
            var zaehlend = verfahren ?? new ZaehlendesPasswortverfahren();
            var bremse = new Fehlversuchsbremse(uhr);
            var platz = new BL.Benutzer.Pruefplatz.Pruefplatz(kerne, uhr);
            var anmeldung = new Anmeldung(repository, zaehlend, new Passwort(zufall).ErzeugeScheinhash(), zufall, uhr, bremse, platz);
            var aenderung = new Passwortaenderung(repository, zaehlend, bremse, platz, uhr);
            return new Aufbau(anmeldung, aenderung, uhr, zaehlend, id, sitzung.IdHash, hash);
        }
    }
}
