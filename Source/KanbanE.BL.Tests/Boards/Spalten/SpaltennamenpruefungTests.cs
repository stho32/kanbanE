using KanbanE.BL.Boards.Spalten;

namespace KanbanE.BL.Tests.Boards.Spalten;

[TestFixture]
public sealed class SpaltennamenpruefungTests
{
    [TestCase("Review", "Review")]
    [TestCase("  Review  ", "Review")]
    [TestCase("Cafe\u0301", "Caf\u00e9")]
    [TestCase("123", "123")]
    [TestCase("!!!", "!!!")]
    public void Wenn_der_Name_gueltig_ist_dann_wird_er_getrimmt_und_nach_NFC_gespeichert(string roh, string erwartet)
    {
        var ergebnis = Spaltennamenpruefung.Pruefe(roh);

        Assert.That(ergebnis, Is.EqualTo(new Spaltennamenergebnis.Gueltig(new Spaltenname(erwartet))));
    }

    [TestCase(null, Spaltennamengrund.Leer)]
    [TestCase("", Spaltennamengrund.Leer)]
    [TestCase("   ", Spaltennamengrund.Leer)]
    [TestCase("\u00a0", Spaltennamengrund.Leer)]
    [TestCase("Zeile\nzwei", Spaltennamengrund.Ungueltig)]
    [TestCase("Zeile\u2028zwei", Spaltennamengrund.Ungueltig)]
    [TestCase("\u202eRLO", Spaltennamengrund.Ungueltig)]
    [TestCase("\u2066Isolat", Spaltennamengrund.Ungueltig)]
    [TestCase("Nul\0l", Spaltennamengrund.Ungueltig)]
    public void Wenn_der_Name_leer_oder_ungueltig_ist_dann_wird_er_mit_Grund_abgewiesen(string? roh, Spaltennamengrund grund)
    {
        Assert.That(Spaltennamenpruefung.Pruefe(roh), Is.EqualTo(new Spaltennamenergebnis.Abgewiesen(grund)));
    }

    [Test]
    public void Wenn_der_Name_genau_100_Codepunkte_hat_dann_ist_er_gueltig_auch_ausserhalb_der_BMP()
    {
        var hundert = string.Concat(Enumerable.Repeat("😀", 100));
        var einhunderteins = hundert + "x";

        Assert.That(Spaltennamenpruefung.Pruefe(hundert), Is.TypeOf<Spaltennamenergebnis.Gueltig>());
        Assert.That(Spaltennamenpruefung.Pruefe(new string('a', 100)), Is.TypeOf<Spaltennamenergebnis.Gueltig>());
        Assert.That(Spaltennamenpruefung.Pruefe(einhunderteins), Is.EqualTo(new Spaltennamenergebnis.Abgewiesen(Spaltennamengrund.ZuLang)));
        Assert.That(Spaltennamenpruefung.Pruefe(new string('a', 101)), Is.EqualTo(new Spaltennamenergebnis.Abgewiesen(Spaltennamengrund.ZuLang)));
    }

    [TestCase("Pr\u00fcfung", "pr\u00fcfung", true)]
    [TestCase("Pr\u00fcfung", "PR\u00dcFUNG", true)]
    [TestCase("Pr\u00fcfung", "Pru\u0308fung", true)]
    [TestCase("Pr\u00fcfung", "Prufung", false)]
    [TestCase("Straße", "STRASSE", false)]
    [TestCase("Straße", "STRAßE", true)]
    [TestCase("Caf\u00e9", "Cafe\u0301", true)]
    [TestCase("Review", " Review ", true)]
    public void Wenn_zwei_Namen_verglichen_werden_dann_gilt_NFC_ohne_Beachtung_der_Gross_und_Kleinschreibung(string links, string rechts, bool gleich)
    {
        Assert.That(Spaltennamenpruefung.SindGleich(links, rechts), Is.EqualTo(gleich));
        Assert.That(Spaltennamenpruefung.SindGleich(rechts, links), Is.EqualTo(gleich));
    }
}
