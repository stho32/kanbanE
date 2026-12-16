using KanbanE.BL.Benutzer;
using KanbanE.BL.Flut;

namespace KanbanE.BL.Tests.Flut;

// R00161 (I0047, F0138, B1690): je Benutzer höchstens 10 Ströme gesamt, davon über Keys höchstens 7 — mindestens 3 bleiben der Sitzung (ADR-0115 Festlegung 9,
// Angriffsmatrix-I0047 S1–S9, S14). Der Bestand (B0308) zählte nur gesamt, mit der Konstante 10.
[TestFixture]
public sealed class StromplaetzeTests
{
    private const int Gesamt = 10;
    private const int Keys = 7;
    private const int Mi = 7;

    [Test]
    public void Wenn_ein_Benutzer_sieben_Key_Plaetze_belegt_dann_wird_der_achte_Key_Platz_abgewiesen_und_meldet_die_Belegung()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);

        for (var nummer = 1; nummer <= Keys; nummer++)
        {
            Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out var offen), Is.True, "Key-Platz " + nummer);
            Assert.That(offen, Is.EqualTo(nummer));
        }

        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out var belegt), Is.False);
        Assert.That(belegt, Is.EqualTo(Keys));
    }

    [Test]
    public void Wenn_sieben_Key_Plaetze_belegt_sind_dann_bekommt_die_Sitzung_noch_drei_und_der_elfte_Platz_gesamt_wird_abgewiesen()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys);

        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out var achter), Is.True);
        Assert.That(achter, Is.EqualTo(8));
        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out var neunter), Is.True);
        Assert.That(neunter, Is.EqualTo(9));
        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out var zehnter), Is.True);
        Assert.That(zehnter, Is.EqualTo(10));
        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out var offenNachSitzung), Is.False, "der 11. gesamt über die Sitzung");
        Assert.That(offenNachSitzung, Is.EqualTo(Gesamt));
        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out _), Is.False, "der 11. gesamt über einen Key");
    }

    [Test]
    public void Wenn_die_Sitzung_allein_belegt_dann_darf_sie_bis_zur_Gesamtgrenze()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);

        Belege(plaetze, Mi, Zugangsart.Sitzung, Gesamt);

        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out _), Is.False);
        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out _), Is.False);
    }

    [Test]
    public void Wenn_drei_Sitzungsplaetze_belegt_sind_dann_bekommen_die_Keys_noch_sieben_aber_nie_mehr()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 3);

        Belege(plaetze, Mi, Zugangsart.Key, Keys);

        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out _), Is.False);
    }

    [Test]
    public void Wenn_ein_Key_Platz_frei_wird_dann_ist_nur_ein_Key_Platz_wieder_frei_die_Zaehlung_driftet_nicht()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 3);

        plaetze.Gib(Mi, Zugangsart.Key);

        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out var offen), Is.True, "der erste neue Key-Strom");
        Assert.That(offen, Is.EqualTo(Gesamt));
        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out _), Is.False, "der zweite neue Key-Strom");
    }

    [Test]
    public void Wenn_ein_Sitzungsplatz_frei_wird_dann_ist_nur_ein_Sitzungsplatz_frei_und_kein_Key_Platz()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 3);

        plaetze.Gib(Mi, Zugangsart.Sitzung);

        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out _), Is.False, "die Key-Grenze 7 ist erreicht, ein frei gewordener Sitzungsplatz gehört der Sitzung");
        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out _), Is.True);
    }

    [Test]
    public void Wenn_alle_Plaetze_frei_werden_dann_ist_der_Eintrag_des_Benutzers_entfernt()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 3);

        for (var nummer = 0; nummer < Keys; nummer++)
        {
            plaetze.Gib(Mi, Zugangsart.Key);
        }

        for (var nummer = 0; nummer < 3; nummer++)
        {
            plaetze.Gib(Mi, Zugangsart.Sitzung);
        }

        Assert.That(plaetze.Benutzer, Is.EqualTo(0));
        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out var offen), Is.True);
        Assert.That(offen, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_anderer_Benutzer_belegt_dann_zaehlt_er_getrennt()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 3);

        Assert.That(plaetze.Belege(8, Zugangsart.Key, out var offen), Is.True);
        Assert.That(offen, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_eine_Gib_ohne_Belegung_kommt_dann_ist_das_ein_Fehler_statt_einer_stillen_Drift()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 1);

        Assert.Throws<InvalidOperationException>(() => plaetze.Gib(Mi, Zugangsart.Key));
        Assert.Throws<InvalidOperationException>(() => plaetze.Gib(99, Zugangsart.Sitzung));
    }

    [Test]
    public void Wenn_die_Grenzen_drei_und_zwei_sind_dann_ist_der_dritte_Key_Strom_abgewiesen_und_die_Sitzung_bekommt_den_dritten_gesamt()
    {
        var plaetze = new Stromplaetze(3, 2);

        Belege(plaetze, Mi, Zugangsart.Key, 2);
        Assert.That(plaetze.Belege(Mi, Zugangsart.Key, out _), Is.False);
        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out _), Is.True);
        Assert.That(plaetze.Belege(Mi, Zugangsart.Sitzung, out _), Is.False);
    }

    [Test]
    public void Wenn_sechs_Key_und_drei_Sitzungsplaetze_belegt_sind_und_zwei_Key_Aufrufe_um_den_siebten_Platz_ringen_dann_wartet_der_zweite_und_genau_einer_wird_angenommen()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys - 1);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 3);

        var (erster, zweiter, wartete) = ZweiAufrufeUmDenLetztenPlatz(plaetze, Zugangsart.Key);

        Assert.That(wartete, Is.True, "der zweite Aufruf darf nicht durch, solange der erste zwischen Entscheiden und Eintragen steht");
        Assert.That((erster, zweiter), Is.EqualTo((true, false)));
    }

    [Test]
    public void Wenn_sieben_Key_und_zwei_Sitzungsplaetze_belegt_sind_und_zwei_Sitzungsaufrufe_um_den_zehnten_Platz_ringen_dann_wartet_der_zweite_und_genau_einer_wird_angenommen()
    {
        var plaetze = new Stromplaetze(Gesamt, Keys);
        Belege(plaetze, Mi, Zugangsart.Key, Keys);
        Belege(plaetze, Mi, Zugangsart.Sitzung, 2);

        var (erster, zweiter, wartete) = ZweiAufrufeUmDenLetztenPlatz(plaetze, Zugangsart.Sitzung);

        Assert.That(wartete, Is.True);
        Assert.That((erster, zweiter), Is.EqualTo((true, false)));
    }

    private static (bool Erster, bool Zweiter, bool ZweiterWartete) ZweiAufrufeUmDenLetztenPlatz(Stromplaetze plaetze, Zugangsart zugang)
    {
        Task<bool>? zweiter = null;
        var wartete = false;
        plaetze.NachEntscheidung = () =>
        {
            plaetze.NachEntscheidung = null;
            zweiter = Task.Run(() => plaetze.Belege(Mi, zugang, out _));
            wartete = !zweiter.Wait(TimeSpan.FromMilliseconds(300));
        };

        var erster = plaetze.Belege(Mi, zugang, out _);

        return (erster, zweiter!.Result, wartete);
    }

    private static void Belege(Stromplaetze plaetze, int benutzerId, Zugangsart zugang, int anzahl)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            Assert.That(plaetze.Belege(benutzerId, zugang, out _), Is.True, $"{zugang}-Platz {nummer} von {anzahl}");
        }
    }
}
