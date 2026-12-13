using KanbanE.BL.Boards.Berichtsbasis;

namespace KanbanE.BL.Tests.Boards.Berichtsbasis;

// B1321 (R00130, Angriffsmatrix I0080 D1–D6): „Rechnen ab“ ist ein Kalendertag JJJJ-MM-TT aus zehn ASCII-Zeichen von 2000-01-01 bis 2100-12-31.
[TestFixture]
public sealed class BerichtsbasisdatumTests
{
    [TestCase("2000-01-01", 2000, 1, 1)]
    [TestCase("2026-11-01", 2026, 11, 1)]
    [TestCase("2024-02-29", 2024, 2, 29)]
    [TestCase("2100-12-31", 2100, 12, 31)]
    public void Wenn_der_Text_ein_Tag_im_Bereich_ist_dann_liefert_die_Regel_diesen_Tag(string roh, int jahr, int monat, int tag)
    {
        Assert.That(Berichtsbasisdatum.Pruefe(roh), Is.EqualTo(new DateOnly(jahr, monat, tag)));
    }

    [TestCase("1999-12-31", "eine Sekunde vor der unteren Grenze")]
    [TestCase("2101-01-01", "ein Tag nach der oberen Grenze")]
    [TestCase("0001-01-01", "kleinster Wert")]
    [TestCase("9999-12-31", "größter Wert")]
    [TestCase("2025-02-29", "kein Schaltjahr")]
    [TestCase("2026-02-30", "Tag gibt es nicht")]
    [TestCase("2026-13-01", "Monat gibt es nicht")]
    [TestCase("2026-00-10", "Monat null")]
    [TestCase("2026-1-1", "ohne führende Null")]
    [TestCase("26-11-01", "zweistelliges Jahr")]
    [TestCase("2026/11/01", "falsches Trennzeichen")]
    [TestCase("01.11.2026", "deutsche Schreibweise")]
    [TestCase(" 2026-11-01", "Leerraum davor")]
    [TestCase("2026-11-01 ", "Leerraum dahinter")]
    [TestCase("2026-11-01T00:00:00", "mit Zeitanteil")]
    [TestCase("2026-11-01Z", "mit Zone")]
    [TestCase("２０２６-１１-０１", "Vollbreite-Ziffern")]
    [TestCase("٢٠٢٦-١١-٠١", "arabisch-indische Ziffern")]
    [TestCase("2026‐11‐01", "Bindestrich U+2010")]
    [TestCase("2026‑11‑01", "geschützter Bindestrich U+2011")]
    [TestCase("2026-11-0​1", "Nullbreiten-Zeichen")]
    [TestCase("", "leer")]
    [TestCase("   ", "nur Leerraum")]
    [TestCase(null, "kein Text")]
    public void Wenn_der_Text_kein_zulaessiger_Tag_ist_dann_liefert_die_Regel_nichts(string? roh, string grund)
    {
        Assert.That(Berichtsbasisdatum.Pruefe(roh), Is.Null, grund);
    }

    [Test]
    public void Wenn_die_Grenzen_abgefragt_werden_dann_sind_es_die_des_Kriteriums()
    {
        Assert.That(Berichtsbasisdatum.Fruehestens, Is.EqualTo(new DateOnly(2000, 1, 1)));
        Assert.That(Berichtsbasisdatum.Spaetestens, Is.EqualTo(new DateOnly(2100, 12, 31)));
    }
}
