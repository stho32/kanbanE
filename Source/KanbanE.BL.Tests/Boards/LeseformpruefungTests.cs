using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Tests.Boards;

[TestFixture]
public sealed class LeseformpruefungTests
{
    [TestCase(" ent ", "ent", 3)]
    [TestCase(" a  b ", "a  b", 4)]
    public void Wenn_der_Suchtext_Randleerzeichen_hat_dann_bleiben_die_inneren_erhalten(string roh, string suchtext, int laenge)
    {
        var form = PruefeAuswahl(null, null, null, roh);

        Assert.That(form, Is.EqualTo(new Suchform(suchtext, laenge, 1, 40)));
    }

    [TestCase("a")]
    [TestCase("🚀")]
    public void Wenn_der_Suchtext_genau_100_UTF16_Einheiten_hat_dann_ist_er_gueltig_und_darueber_nicht(string zeichen)
    {
        var hundert = string.Concat(Enumerable.Repeat(zeichen, 100 / zeichen.Length));

        var gueltig = PruefeAuswahl(null, "2", "20", hundert);
        var ungueltig = PruefeAuswahl(null, "2", "20", hundert + zeichen);

        Assert.That(gueltig, Is.EqualTo(new Suchform(hundert, 100, 2, 20)));
        Assert.That(ungueltig, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Suche)));
    }

    [TestCase("ent")]
    public void Wenn_Sortierung_und_q_uebergeben_werden_dann_wird_die_Form_abgelehnt(string text)
    {
        var form = PruefeAuswahl("zuletzt", null, null, text);

        Assert.That(form, Is.EqualTo(new LeseformUngueltig(Leseformgrund.SortierungMitSuche)));
    }

    [TestCase("")]
    [TestCase(" \t ")]
    public void Wenn_Sortierung_mit_leerem_Suchtext_kommt_dann_gilt_zuletzt_benutzt(string text)
    {
        var form = PruefeAuswahl("zuletzt", null, null, text);

        Assert.That(form, Is.EqualTo(new Boardauswahlform(1, 40)));
    }

    [Test]
    public void Wenn_nur_Leerzeichen_gesucht_werden_dann_gilt_zuletzt_benutzt()
    {
        var form = PruefeAuswahl(null, "2", "20", " \t ");

        Assert.That(form, Is.EqualTo(new Boardauswahlform(2, 20)));
    }

    [TestCase("0", 0)]
    [TestCase("1", 1)]
    [TestCase("200", 200)]
    [TestCase(null, 50)]
    public void Wenn_Karten_je_Spalte_in_der_Spanne_liegen_dann_gilt_der_Wert(string? roh, int erwartet)
    {
        var form = Leseformpruefung.PruefeBoardlesen(Wert(roh));

        Assert.That(form, Is.EqualTo(new Boardleseform(erwartet)));
    }

    [TestCase("-1")]
    [TestCase("201")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase(" 5")]
    [TestCase("+5")]
    [TestCase("1,2")]
    [TestCase("99999999999")]
    public void Wenn_Karten_je_Spalte_ausserhalb_der_Spanne_liegen_dann_ist_die_Leseform_ungueltig(string roh)
    {
        var form = Leseformpruefung.PruefeBoardlesen(Wert(roh));

        Assert.That(form, Is.EqualTo(new LeseformUngueltig(Leseformgrund.KartenProSpalte)));
    }

    [TestCase("1", 1)]
    [TestCase("200", 200)]
    [TestCase(null, 50)]
    public void Wenn_das_Limit_der_Folgeseite_in_der_Spanne_liegt_dann_gilt_es(string? roh, int erwartet)
    {
        var form = PruefeKartenseite(7, null, roh);

        Assert.That(form, Is.EqualTo(new Kartenseitenform(null, erwartet)));
    }

    [TestCase("0")]
    [TestCase("201")]
    [TestCase("-1")]
    [TestCase("x")]
    public void Wenn_das_Limit_der_Folgeseite_ausserhalb_liegt_dann_ist_die_Leseform_ungueltig(string roh)
    {
        var form = PruefeKartenseite(7, null, roh);

        Assert.That(form, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Limit)));
    }

    [TestCase("1", 1)]
    [TestCase("100", 100)]
    [TestCase(null, 40)]
    public void Wenn_die_Seitengroesse_der_Board_Liste_in_der_Spanne_liegt_dann_gilt_sie(string? roh, int erwartet)
    {
        var form = PruefeAuswahl("zuletzt", null, roh);

        Assert.That(form, Is.EqualTo(new Boardauswahlform(1, erwartet)));
    }

    [TestCase("0")]
    [TestCase("101")]
    [TestCase("")]
    public void Wenn_die_Seitengroesse_der_Board_Liste_ausserhalb_liegt_dann_ist_die_Leseform_ungueltig(string roh)
    {
        var form = PruefeAuswahl("zuletzt", null, roh);

        Assert.That(form, Is.EqualTo(new LeseformUngueltig(Leseformgrund.ProSeite)));
    }

    [TestCase("1", 1)]
    [TestCase("2147483647", int.MaxValue)]
    public void Wenn_die_Seite_ab_eins_gezaehlt_ist_dann_gilt_sie(string roh, int erwartet)
    {
        var form = PruefeAuswahl(null, roh, "1");

        Assert.That(form, Is.EqualTo(new Boardauswahlform(erwartet, 1)));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("2147483648")]
    public void Wenn_die_Seite_nicht_ab_eins_liegt_dann_ist_die_Leseform_ungueltig(string roh)
    {
        var form = PruefeAuswahl("zuletzt", roh, "1");

        Assert.That(form, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Seite)));
    }

    [TestCase("name")]
    [TestCase("")]
    [TestCase("Zuletzt")]
    public void Wenn_eine_andere_Sortierung_als_zuletzt_verlangt_wird_dann_ist_die_Leseform_ungueltig(string roh)
    {
        var form = PruefeAuswahl(roh, "1", "1");

        Assert.That(form, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Sortierung)));
    }

    [Test]
    public void Wenn_ein_Cursor_mit_einer_Position_ueber_2_hoch_53_als_Text_laeuft_dann_liefert_er_dieselben_Werte()
    {
        var cursor = new Kartencursor(7, 9_007_199_254_740_993);

        var text = cursor.AlsText();
        var gelesen = PruefeKartenseite(7, text, "50");

        Assert.That(text, Does.Not.Contain("9007199254740993"), "der Cursor ist undurchsichtig");
        Assert.That(gelesen, Is.EqualTo(new Kartenseitenform(new Kartencursor(7, 9_007_199_254_740_993), 50)));
    }

    [TestCase(long.MinValue)]
    [TestCase(-1L)]
    [TestCase(0L)]
    [TestCase(long.MaxValue)]
    public void Wenn_ein_Cursor_eine_Randposition_traegt_dann_laeuft_er_rund(long position)
    {
        var text = new Kartencursor(int.MaxValue, position).AlsText();

        var gelesen = PruefeKartenseite(int.MaxValue, text, null);

        Assert.That(gelesen, Is.EqualTo(new Kartenseitenform(new Kartencursor(int.MaxValue, position), 50)));
    }

    [Test]
    public void Wenn_der_Cursor_aus_einer_anderen_Spalte_stammt_dann_ist_die_Leseform_ungueltig()
    {
        var ausInArbeit = new Kartencursor(8, 30).AlsText();

        var gelesen = PruefeKartenseite(9, ausInArbeit, "50");

        Assert.That(gelesen, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Cursor)));
    }

    [TestCase("")]
    [TestCase("kaputt")]
    [TestCase("!!!")]
    [TestCase("Nw")]
    [TestCase("Ny4")]
    [TestCase("Ny4xMg==")]
    [TestCase("Ny4xMi4z")]
    [TestCase("eC4x")]
    public void Wenn_der_Cursor_leer_oder_nicht_lesbar_ist_dann_ist_die_Leseform_ungueltig(string roh)
    {
        var gelesen = PruefeKartenseite(7, roh, "50");

        Assert.That(gelesen, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Cursor)));
    }

    [Test]
    public void Wenn_Cursor_und_Limit_beide_ungueltig_sind_dann_nennt_der_Grund_den_Cursor()
    {
        var gelesen = PruefeKartenseite(7, "kaputt", "0");

        Assert.That(gelesen, Is.EqualTo(new LeseformUngueltig(Leseformgrund.Cursor)));
    }
    private static Leseformergebnis PruefeAuswahl(string? sortierung, string? seite, string? proSeite, string? q = null) =>
        Leseformpruefung.PruefeBoardauswahl(Wert(sortierung), Wert(seite), Wert(proSeite), Wert(q));

    private static Leseformergebnis PruefeKartenseite(int spalte, string? nach, string? limit) =>
        Leseformpruefung.PruefeKartenseite(spalte, Wert(nach), Wert(limit));

    private static Abfragewert Wert(string? text) => new(text, false);
}
