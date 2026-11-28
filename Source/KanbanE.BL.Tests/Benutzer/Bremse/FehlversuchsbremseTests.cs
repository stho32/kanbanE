using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Tests.Benutzer.Bremse;

[TestFixture]
public class FehlversuchsbremseTests
{
    private static readonly DateTimeOffset Zehn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private static readonly Zaehlschluessel Mi = Zaehlschluessel.Aus(new Anmeldekandidat(7, "mi", new Passworthash("h")), "mi");
    private static readonly Zaehlschluessel Ab = Zaehlschluessel.Aus(new Anmeldekandidat(8, "ab", new Passworthash("h")), "ab");

    [Test]
    public void Wenn_fuenfmal_gebucht_wird_dann_sind_vier_frei_die_fuenfte_beginnt_30_sekunden_und_die_naechste_ist_gesperrt()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);

        var buchungen = Enumerable.Range(1, 5).Select(_ => bremse.Buche(Mi)).ToArray();
        var sechste = bremse.Buche(Mi);

        Assert.That(buchungen.Select(entscheid => entscheid.IstGesperrt), Is.All.False);
        Assert.That(buchungen.Select(entscheid => entscheid.Buchung!.Fehlversuche), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        Assert.That(buchungen[3].Buchung!.WartezeitNachFehlversuch, Is.Null);
        Assert.That(buchungen[4].Buchung!.WartezeitNachFehlversuch, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(sechste.IstGesperrt, Is.True);
        Assert.That(sechste.Wartezeit, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(sechste.Buchung, Is.Null);
    }

    [Test]
    public void Wenn_zwanzig_versuche_in_der_sperre_kommen_dann_bleibt_die_zahl_und_die_naechste_wartezeit_ist_60_sekunden()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);
        uhr.Jetzt = Zehn.AddSeconds(10);

        var abweisungen = Enumerable.Range(1, 20).Select(_ => bremse.Buche(Mi)).ToArray();
        uhr.Jetzt = Zehn.AddSeconds(30);
        var danach = bremse.Buche(Mi);

        Assert.That(abweisungen.Select(entscheid => entscheid.IstGesperrt), Is.All.True);
        Assert.That(abweisungen.Select(entscheid => entscheid.Wartezeit), Is.All.EqualTo(TimeSpan.FromSeconds(20)));
        Assert.That(danach.IstGesperrt, Is.False);
        Assert.That(danach.Buchung!.Fehlversuche, Is.EqualTo(6));
        Assert.That(danach.Buchung.WartezeitNachFehlversuch, Is.EqualTo(TimeSpan.FromSeconds(60)));
    }

    [Test]
    public void Wenn_nach_jeder_sperre_ein_weiterer_fehlversuch_kommt_dann_wachsen_die_wartezeiten_30_60_120_240_480_900_900()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);
        var wartezeiten = new List<int> { 30 };

        for (var weiterer = 6; weiterer <= 11; weiterer++)
        {
            uhr.Jetzt += TimeSpan.FromSeconds(wartezeiten[^1]);
            var buchung = bremse.Buche(Mi).Buchung!;
            Assert.That(buchung.Fehlversuche, Is.EqualTo(weiterer));
            wartezeiten.Add((int)buchung.WartezeitNachFehlversuch!.Value.TotalSeconds);
        }

        Assert.That(wartezeiten, Is.EqualTo(new[] { 30, 60, 120, 240, 480, 900, 900 }));
    }

    [Test]
    public void Wenn_die_sperre_genau_endet_dann_ist_der_versuch_frei_und_eine_halbe_sekunde_davor_noch_gesperrt()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);

        uhr.Jetzt = Zehn.AddSeconds(29.4);
        var kurzDavor = bremse.Buche(Mi);
        uhr.Jetzt = Zehn.AddSeconds(30);
        var amEnde = bremse.Buche(Mi);

        Assert.That(kurzDavor.IstGesperrt, Is.True);
        Assert.That(Wartezeit.GanzeSekunden(kurzDavor.Wartezeit!.Value), Is.EqualTo(1));
        Assert.That(amEnde.IstGesperrt, Is.False);
    }

    [Test]
    public void Wenn_ein_anderer_schluessel_gebucht_wird_dann_bleibt_er_unberuehrt()
    {
        var bremse = new Fehlversuchsbremse(new GestellteUhr(Zehn));
        BucheFuenfmal(bremse, Mi);

        var fuerAb = bremse.Buche(Ab);

        Assert.That(fuerAb.IstGesperrt, Is.False);
        Assert.That(fuerAb.Buchung!.Fehlversuche, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_die_buchung_erfolgreich_ist_dann_beginnt_die_zaehlung_neu_und_der_eintrag_ist_weg()
    {
        var bremse = new Fehlversuchsbremse(new GestellteUhr(Zehn));
        for (var versuch = 1; versuch <= 4; versuch++)
        {
            bremse.Buche(Mi);
        }

        bremse.Buche(Mi).Buchung!.Erfolg();
        var danach = bremse.Buche(Mi);

        Assert.That(danach.Buchung!.Fehlversuche, Is.EqualTo(1));
        Assert.That(bremse.AnzahlEintraege, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_eine_buchung_zurueckgenommen_wird_dann_steht_die_zahl_wie_vorher_und_der_letzte_eintrag_verschwindet()
    {
        var bremse = new Fehlversuchsbremse(new GestellteUhr(Zehn));
        for (var versuch = 1; versuch <= 4; versuch++)
        {
            bremse.Buche(Mi);
        }

        bremse.Buche(Mi).Buchung!.Zuruecknehmen();
        var neuAnDerSchwelle = bremse.Buche(Mi);
        bremse.Buche(Ab).Buchung!.Zuruecknehmen();

        Assert.That(neuAnDerSchwelle.Buchung!.Fehlversuche, Is.EqualTo(5));
        Assert.That(bremse.AnzahlEintraege, Is.EqualTo(1), "der Eintrag von Ab ist nach dem Zurücknehmen der einzigen Buchung weg");
    }

    [Test]
    public void Wenn_eine_buchung_nach_dem_erfolg_zurueckgenommen_wird_dann_entsteht_kein_eintrag()
    {
        var bremse = new Fehlversuchsbremse(new GestellteUhr(Zehn));
        var buchung = bremse.Buche(Mi).Buchung!;
        buchung.Erfolg();

        buchung.Zuruecknehmen();

        Assert.That(bremse.AnzahlEintraege, Is.EqualTo(0));
        Assert.That(bremse.Buche(Mi).Buchung!.Fehlversuche, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_nach_abgelaufener_sperre_gebucht_und_zurueckgenommen_wird_dann_beginnt_keine_neue_sperre()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);
        uhr.Jetzt = Zehn.AddSeconds(60);

        bremse.Buche(Mi).Buchung!.Zuruecknehmen();
        var danach = bremse.Buche(Mi);

        Assert.That(danach.IstGesperrt, Is.False, "die Sperre lief um 10:00:30 ab; das Zurücknehmen darf keine neue beginnen");
        Assert.That(danach.Buchung!.Fehlversuche, Is.EqualTo(6));
    }

    [Test]
    public void Wenn_bei_vier_fehlversuchen_gebucht_und_zurueckgenommen_wird_dann_beginnt_die_sperre_30_sekunden_ab_der_alten_zeit()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        for (var versuch = 1; versuch <= 4; versuch++)
        {
            bremse.Buche(Mi);
        }

        uhr.Jetzt = Zehn.AddSeconds(20);
        bremse.Buche(Mi).Buchung!.Zuruecknehmen();
        var fuenfter = bremse.Buche(Mi);
        uhr.Jetzt = Zehn.AddSeconds(20 + 29);
        var zuFrueh = bremse.Buche(Mi);
        uhr.Jetzt = Zehn.AddSeconds(20 + 30);
        var rechtzeitig = bremse.Buche(Mi);

        Assert.That(fuenfter.Buchung!.Fehlversuche, Is.EqualTo(5));
        Assert.That(zuFrueh.IstGesperrt, Is.True);
        Assert.That(zuFrueh.Wartezeit, Is.EqualTo(TimeSpan.FromSeconds(1)));
        Assert.That(rechtzeitig.IstGesperrt, Is.False);
    }

    [Test]
    public void Wenn_bei_neun_fehlversuchen_nach_der_sperre_gebucht_und_zurueckgenommen_wird_dann_gilt_die_alte_zeit()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);
        for (var weiterer = 6; weiterer <= 9; weiterer++)
        {
            uhr.Jetzt = uhr.Jetzt + Wartezeit.Nach(weiterer - 1)!.Value;
            Assert.That(bremse.Buche(Mi).IstGesperrt, Is.False);
        }

        var neunte = uhr.Jetzt;
        uhr.Jetzt = neunte + Wartezeit.Nach(9)!.Value + TimeSpan.FromSeconds(5);
        bremse.Buche(Mi).Buchung!.Zuruecknehmen();
        var danach = bremse.Buche(Mi);

        Assert.That(danach.IstGesperrt, Is.False);
        Assert.That(danach.Buchung!.Fehlversuche, Is.EqualTo(10));
    }

    [Test]
    public void Wenn_nach_dem_buchen_eine_fremde_buchung_kam_dann_nimmt_das_zuruecknehmen_nur_die_zahl_zurueck_und_laesst_die_neuere_zeit()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        var erste = bremse.Buche(Mi).Buchung!;
        uhr.Jetzt = Zehn.AddSeconds(10);
        bremse.Buche(Mi);

        erste.Zuruecknehmen();
        for (var versuch = 1; versuch <= 3; versuch++)
        {
            bremse.Buche(Mi);
        }

        Assert.That(bremse.Buche(Mi).Buchung!.Fehlversuche, Is.EqualTo(5), "nach 1 + 1 - 1 + 3 Buchungen ist die vierte neue die fünfte");
        Assert.That(bremse.Buche(Mi).Wartezeit, Is.EqualTo(TimeSpan.FromSeconds(30)));
    }

    [Test]
    public void Wenn_das_zuruecknehmen_die_fuenfte_buchung_trifft_dann_beginnt_keine_sperre()
    {
        var bremse = new Fehlversuchsbremse(new GestellteUhr(Zehn));
        for (var versuch = 1; versuch <= 4; versuch++)
        {
            bremse.Buche(Mi);
        }

        bremse.Buche(Mi).Buchung!.Zuruecknehmen();

        Assert.That(bremse.Buche(Mi).IstGesperrt, Is.False);
    }

    [Test]
    public void Wenn_nach_ablauf_der_sperre_fuenfzehn_minuten_nichts_kommt_dann_zaehlt_der_naechste_fehlversuch_als_erster_einer_neuen_folge()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);

        uhr.Jetzt = Zehn.AddMinutes(15).AddSeconds(30);
        var ersterDerNeuenFolge = bremse.Buche(Mi);
        var weitere = Enumerable.Range(1, 3).Select(_ => bremse.Buche(Mi)).ToArray();
        var fuenfter = bremse.Buche(Mi);

        Assert.That(ersterDerNeuenFolge.Buchung!.Fehlversuche, Is.EqualTo(1));
        Assert.That(weitere.Select(entscheid => entscheid.IstGesperrt), Is.All.False);
        Assert.That(fuenfter.Buchung!.WartezeitNachFehlversuch, Is.EqualTo(TimeSpan.FromSeconds(30)));
    }

    [Test]
    public void Wenn_derselbe_fehlversuch_eine_sekunde_frueher_kommt_dann_gilt_danach_eine_sperre_von_60_sekunden()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        BucheFuenfmal(bremse, Mi);

        uhr.Jetzt = Zehn.AddMinutes(15).AddSeconds(29);
        var buchung = bremse.Buche(Mi).Buchung!;

        Assert.That(buchung.Fehlversuche, Is.EqualTo(6));
        Assert.That(buchung.WartezeitNachFehlversuch, Is.EqualTo(TimeSpan.FromSeconds(60)));
    }

    [TestCase(899, 5)]
    [TestCase(900, 1)]
    public void Wenn_unter_fuenf_fehlversuche_ruhe_ist_dann_beginnt_die_zaehlung_nach_fuenfzehn_minuten_neu_und_eine_sekunde_davor_nicht(int sekundenRuhe, int erwarteteZahl)
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        for (var versuch = 1; versuch <= 4; versuch++)
        {
            bremse.Buche(Mi);
        }

        uhr.Jetzt = Zehn.AddSeconds(sekundenRuhe);
        var naechster = bremse.Buche(Mi);

        Assert.That(naechster.Buchung!.Fehlversuche, Is.EqualTo(erwarteteZahl));
    }

    [Test]
    public void Wenn_der_eintrag_zwischen_zwei_aufraeumlaeufen_verfaellt_dann_vergisst_ihn_das_buchen_trotzdem_sofort()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        for (var versuch = 1; versuch <= 4; versuch++)
        {
            bremse.Buche(Mi);
        }

        uhr.Jetzt = Zehn.AddMinutes(14).AddSeconds(30);
        bremse.Buche(Ab);
        uhr.Jetzt = Zehn.AddMinutes(15);
        var nachDemVerfall = bremse.Buche(Mi);

        Assert.That(nachDemVerfall.Buchung!.Fehlversuche, Is.EqualTo(1), "der Eintrag verfiel um 10:15:00, das Aufräumen lief zuletzt um 10:14:30");
    }

    [Test]
    public void Wenn_hunderttausend_unbekannte_namen_je_einmal_versuchen_und_31_minuten_ruhe_ist_dann_haelt_die_bremse_nur_den_neuen_eintrag()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        for (var nummer = 0; nummer < 100_000; nummer++)
        {
            bremse.Buche(Zaehlschluessel.Aus(null, $"name-{nummer}"));
        }

        var vorDerRuhe = bremse.AnzahlEintraege;
        uhr.Jetzt = Zehn.AddMinutes(31);
        bremse.Buche(Mi);

        Assert.That(vorDerRuhe, Is.EqualTo(100_000));
        Assert.That(bremse.AnzahlEintraege, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_in_einer_minute_mehrfach_gebucht_wird_dann_raeumt_die_bremse_nur_einmal_auf()
    {
        var uhr = new GestellteUhr(Zehn);
        var bremse = new Fehlversuchsbremse(uhr);
        bremse.Buche(Ab);
        uhr.Jetzt = Zehn.AddMinutes(16);
        bremse.Buche(Mi);
        var nachDemAufraeumen = bremse.AnzahlEintraege;
        bremse.Buche(Zaehlschluessel.Aus(null, "neu-1"));
        uhr.Jetzt = Zehn.AddMinutes(16).AddSeconds(30);
        bremse.Buche(Zaehlschluessel.Aus(null, "neu-2"));

        Assert.That(nachDemAufraeumen, Is.EqualTo(1), "der verfallene Eintrag von Ab wurde beim Aufräumen entfernt");
        Assert.That(bremse.AnzahlEintraege, Is.EqualTo(3));
    }

    private static void BucheFuenfmal(Fehlversuchsbremse bremse, Zaehlschluessel schluessel)
    {
        for (var versuch = 1; versuch <= 5; versuch++)
        {
            Assert.That(bremse.Buche(schluessel).IstGesperrt, Is.False);
        }
    }
}
