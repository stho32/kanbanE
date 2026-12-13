using KanbanE.BL.Boards.Fever;

namespace KanbanE.BL.Tests.Boards.Fever;

// B1337 (R00131, Angriffsmatrix I0081 B1, D5, D6, D12, D13): der gespeicherte Stand und die Änderung ergeben den neuen Stand — genannte Felder setzen oder zurücksetzen, die übrigen bleiben;
// Gelb nicht über Rot an beiden Enden am wirksamen Stand mit Vorgaben; der gleiche Zeilenwert ist keine Änderung.
[TestFixture]
public sealed class FevermischungTests
{
    private static readonly Feverzeile Standard = new(14, 85, 7, new Feverzone(20, 60), new Feverzone(40, 90), 7, new DateOnly(2027, 3, 31));

    private static Feveraenderung Nur(Func<Feveraenderung, Feveraenderung> aendere) => aendere(Feveraenderung.Leer);

    private static Feverzeile NeuerStand(Fevermischungsergebnis ergebnis) => ((Fevermischungsergebnis.Geaendert)ergebnis).Neu;

    [Test]
    public void Wenn_nur_das_Perzentil_geaendert_wird_dann_bleibt_jedes_andere_Feld_und_nur_das_Perzentil_steht_in_der_Liste()
    {
        var ergebnis = Fevermischung.Mische(Standard, Nur(a => a with { Perzentil = Feverangabe<int>.Setze(70) }));

        Assert.That(NeuerStand(ergebnis), Is.EqualTo(Standard with { Perzentil = 70 }));
        var wechsel = ((Fevermischungsergebnis.Geaendert)ergebnis).Wechsel;
        Assert.That(wechsel.Select(w => (w.Feld, w.Alt, w.Neu)), Is.EqualTo(new[] { ("perzentil", (object?)85, (object?)70) }));
    }

    [Test]
    public void Wenn_der_Puffer_zurueckgesetzt_wird_dann_ist_er_leer_und_alles_andere_bleibt()
    {
        var ergebnis = Fevermischung.Mische(Standard, Nur(a => a with { Puffer = Feverangabe<int>.Zuruecksetzen }));

        Assert.That(NeuerStand(ergebnis), Is.EqualTo(Standard with { Puffer = null }));
        Assert.That(((Fevermischungsergebnis.Geaendert)ergebnis).Wechsel.Single().Neu, Is.Null, "leer im Verlauf");
    }

    [Test]
    public void Wenn_Gelb_zurueckgesetzt_wird_dann_gilt_die_Vorgabe_als_wirksam_und_die_Zeile_traegt_nichts()
    {
        var bisher = Standard with { Rot = new Feverzone(30, 100) };

        var ergebnis = Fevermischung.Mische(bisher, Nur(a => a with { Gelb = Feverangabe<Feverzone>.Zuruecksetzen }));

        Assert.That(NeuerStand(ergebnis).Gelb, Is.Null);
        Assert.That(NeuerStand(ergebnis).WirksamesGelb, Is.EqualTo(new Feverzone(10, 70)));
    }

    [TestCase(40, 90, 30, 100, false, "Gelb 40→90 bei Rot 30→100: 40 > 30")]
    [TestCase(10, 70, 30, 60, false, "Gelb 10→70 bei Rot 30→60: 70 > 60")]
    [TestCase(30, 100, 30, 100, true, "Gleichheit ist nicht „über“")]
    [TestCase(10, 70, 30, 100, true, "die Vorgaben")]
    [TestCase(0, 0, 0, 0, true, "beide Enden an der Grenze")]
    [TestCase(1000, 0, 1000, 1000, true, "keine Ordnung innerhalb einer Zone")]
    [TestCase(41, 60, 40, 90, false, "Gelb 41→60 bei Rot 40→90: 41 > 40")]
    [TestCase(20, 91, 40, 90, false, "Gelb 20→91 bei Rot 40→90: 91 > 90")]
    public void Wenn_beide_Zonen_gesetzt_werden_dann_gilt_Gelb_nicht_ueber_Rot_an_beiden_Enden(int gelbVon, int gelbBis, int rotVon, int rotBis, bool gueltig, string grund)
    {
        var ergebnis = Fevermischung.Mische(Feverzeile.Leer, Nur(a => a with
        {
            Gelb = Feverangabe<Feverzone>.Setze(new Feverzone(gelbVon, gelbBis)), Rot = Feverangabe<Feverzone>.Setze(new Feverzone(rotVon, rotBis))
        }));

        Assert.That(ergebnis is Fevermischungsergebnis.Geaendert, Is.EqualTo(gueltig), grund);
        if (!gueltig)
        {
            Assert.That(ergebnis, Is.TypeOf<Fevermischungsergebnis.ZonenUngueltig>(), grund);
        }
    }

    [Test]
    public void Wenn_Gelb_gegen_die_Vorgabe_von_Rot_geprueft_wird_dann_ist_Gelb_40_90_ungueltig_und_Rot_5_100_gegen_die_Vorgabe_von_Gelb_auch()
    {
        Assert.That(Fevermischung.Mische(Feverzeile.Leer, Nur(a => a with { Gelb = Feverangabe<Feverzone>.Setze(new Feverzone(40, 90)) })), Is.TypeOf<Fevermischungsergebnis.ZonenUngueltig>());
        Assert.That(Fevermischung.Mische(Feverzeile.Leer, Nur(a => a with { Rot = Feverangabe<Feverzone>.Setze(new Feverzone(5, 100)) })), Is.TypeOf<Fevermischungsergebnis.ZonenUngueltig>(), "10 > 5");
        Assert.That(Fevermischung.Mische(Feverzeile.Leer, Nur(a => a with { Rot = Feverangabe<Feverzone>.Setze(new Feverzone(30, 60)) })), Is.TypeOf<Fevermischungsergebnis.ZonenUngueltig>(), "70 > 60");
    }

    [Test]
    public void Wenn_das_Zuruecksetzen_der_Zone_den_Stand_verletzt_dann_ist_es_ungueltig_und_die_andere_Zone_wird_nie_mitgenommen()
    {
        var bisher = Feverzeile.Leer with { Gelb = new Feverzone(40, 90), Rot = new Feverzone(40, 90) };

        var ergebnis = Fevermischung.Mische(bisher, Nur(a => a with { Rot = Feverangabe<Feverzone>.Zuruecksetzen }));

        Assert.That(ergebnis, Is.TypeOf<Fevermischungsergebnis.ZonenUngueltig>(), "Rot 30→100 (Vorgabe) bei Gelb 40→90: 40 > 30");
    }

    [Test]
    public void Wenn_dieselbe_Aenderung_noch_einmal_kommt_dann_ist_es_unveraendert()
    {
        var aenderung = Nur(a => a with { Puffer = Feverangabe<int>.Setze(14), Gelb = Feverangabe<Feverzone>.Setze(new Feverzone(20, 60)) });

        Assert.That(Fevermischung.Mische(Standard, aenderung), Is.TypeOf<Fevermischungsergebnis.Unveraendert>());
    }

    [Test]
    public void Wenn_null_auf_ein_Feld_ohne_Wert_kommt_dann_ist_es_unveraendert_und_die_Zeile_bleibt_leer()
    {
        var ergebnis = Fevermischung.Mische(Feverzeile.Leer, Nur(a => a with { Puffer = Feverangabe<int>.Zuruecksetzen, Zieltermin = Feverangabe<DateOnly>.Zuruecksetzen }));

        Assert.That(ergebnis, Is.TypeOf<Fevermischungsergebnis.Unveraendert>());
    }

    [Test]
    public void Wenn_ein_Wert_gesetzt_wird_der_der_Vorgabe_gleicht_dann_ist_es_eine_Aenderung_und_umgekehrt_das_Zuruecksetzen_eines_gesetzten_Vorgabewerts()
    {
        var gesetzt = Fevermischung.Mische(Feverzeile.Leer, Nur(a => a with { Perzentil = Feverangabe<int>.Setze(95) }));
        var zurueck = Fevermischung.Mische(Feverzeile.Leer with { Perzentil = 95 }, Nur(a => a with { Perzentil = Feverangabe<int>.Zuruecksetzen }));

        Assert.That(NeuerStand(gesetzt).Perzentil, Is.EqualTo(95), "die Zeile trägt die 95; „Vorgabe“ ändert sich");
        Assert.That(((Fevermischungsergebnis.Geaendert)gesetzt).Wechsel.Single().Alt, Is.Null);
        Assert.That(NeuerStand(zurueck).Perzentil, Is.Null);
        Assert.That(((Fevermischungsergebnis.Geaendert)zurueck).Wechsel.Single().Neu, Is.Null);
    }

    [Test]
    public void Wenn_mehrere_Felder_geaendert_werden_dann_nennt_die_Liste_nur_die_geaenderten_in_Feldreihenfolge_mit_Wort_Datum_und_Zone()
    {
        var ergebnis = Fevermischung.Mische(Standard, Nur(a => a with
        {
            Zieltermin = Feverangabe<DateOnly>.Setze(new DateOnly(2031, 7, 19)), Aufloesung = Feverangabe<int>.Setze(30), Gelb = Feverangabe<Feverzone>.Setze(new Feverzone(20, 61)),
            Perzentil = Feverangabe<int>.Setze(85)
        }));

        var wechsel = ((Fevermischungsergebnis.Geaendert)ergebnis).Wechsel;
        Assert.That(wechsel.Select(w => w.Feld), Is.EqualTo(new[] { "gelb", "aufloesung", "zieltermin" }), "Perzentil 85 ist gleich geblieben");
        Assert.That(wechsel[1].Alt, Is.EqualTo("woche"));
        Assert.That(wechsel[1].Neu, Is.EqualTo("monat"));
        Assert.That(wechsel[2].Alt, Is.EqualTo("2027-03-31"));
        Assert.That(wechsel[2].Neu, Is.EqualTo("2031-07-19"));
        Assert.That(((Dictionary<string, int>)wechsel[0].Neu!)["bis"], Is.EqualTo(61));
    }
}
