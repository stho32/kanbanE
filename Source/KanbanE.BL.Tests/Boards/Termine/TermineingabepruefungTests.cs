using System.Globalization;
using KanbanE.BL.Boards.Termine;

namespace KanbanE.BL.Tests.Boards.Termine;

// B1307 (ADR-0084 Entscheidung 1, Angriffsmatrix I0079 D1–D14): die Wertregeln eines Termins in fester Folge Name → Datum → Farbe → Linie → Stärke → Version.
[TestFixture]
public sealed class TermineingabepruefungTests
{
    private static Termineingabeergebnis Pruefe(string? name = "Release", string? datum = "2026-12-15", string? farbe = "red", string? linie = "gestrichelt", string? staerke = "dick") =>
        Termineingabepruefung.Pruefe(name, datum, farbe, linie, staerke);

    private static string? Fehler(Termineingabeergebnis ergebnis) => (ergebnis as Termineingabeergebnis.Abgewiesen)?.Fehlercode;

    [Test]
    public void Wenn_alle_Werte_gueltig_sind_dann_entsteht_die_Eingabe_in_Speicherform()
    {
        var ergebnis = Pruefe(name: "  Cafe\u0301 Release  ");

        Assert.That(ergebnis, Is.EqualTo(new Termineingabeergebnis.Gueltig(new Termineingabe("Caf\u00e9 Release", "2026-12-15", "red", "gestrichelt", "dick"))));
    }

    [Test]
    public void Wenn_alles_ungueltig_ist_dann_gilt_die_feste_Folge_und_jedes_Beheben_rueckt_den_naechsten_Fehler_vor()
    {
        Assert.That(Fehler(Pruefe("", "15.12.2026", "#ff0000", "wellig", "fett")), Is.EqualTo("termin.name-leer"));
        Assert.That(Fehler(Pruefe("Release", "15.12.2026", "#ff0000", "wellig", "fett")), Is.EqualTo("termin.datum-ungueltig"));
        Assert.That(Fehler(Pruefe("Release", "2026-12-15", "#ff0000", "wellig", "fett")), Is.EqualTo("termin.farbe-ungueltig"));
        Assert.That(Fehler(Pruefe("Release", "2026-12-15", "red", "wellig", "fett")), Is.EqualTo("termin.linie-ungueltig"));
        Assert.That(Fehler(Pruefe("Release", "2026-12-15", "red", "gepunktet", "fett")), Is.EqualTo("termin.staerke-ungueltig"));
    }

    [TestCase(null, null, null, null, null)]
    [TestCase(null, "2026-12-15", "red", "gepunktet", "dick")]
    [TestCase("Release", null, "red", "gepunktet", "dick")]
    [TestCase("Release", "2026-12-15", null, "gepunktet", "dick")]
    [TestCase("Release", "2026-12-15", "red", null, "dick")]
    [TestCase("Release", "2026-12-15", "red", "gepunktet", null)]
    public void Wenn_ein_Wert_fehlt_dann_fehlt_die_Angabe(string? name, string? datum, string? farbe, string? linie, string? staerke)
    {
        Assert.That(Pruefe(name, datum, farbe, linie, staerke), Is.TypeOf<Termineingabeergebnis.Fehlt>());
    }

    [TestCase("", "termin.name-leer")]
    [TestCase(" ", "termin.name-leer")]
    [TestCase("\u00a0", "termin.name-leer")]
    [TestCase("\u3000", "termin.name-leer")]
    [TestCase("\u200b", "termin.name-leer")]
    [TestCase("\u2800", "termin.name-ungueltig")]
    [TestCase("\u3164", "termin.name-ungueltig")]
    [TestCase("\u200d", "termin.name-leer")]
    [TestCase("\ufeff", "termin.name-leer")]
    [TestCase("a\nb", "termin.name-ungueltig")]
    [TestCase("a\rb", "termin.name-ungueltig")]
    [TestCase("a\tb", "termin.name-ungueltig")]
    [TestCase("a\0b", "termin.name-ungueltig")]
    [TestCase("a\u001b[31m", "termin.name-ungueltig")]
    [TestCase("a\u007f", "termin.name-ungueltig")]
    [TestCase("a\u0085b", "termin.name-ungueltig")]
    [TestCase("a\u2028b", "termin.name-ungueltig")]
    [TestCase("a\u2029b", "termin.name-ungueltig")]
    [TestCase("\u202eRLO", "termin.name-ungueltig")]
    [TestCase("\u2066Isolat\u2069", "termin.name-ungueltig")]
    [TestCase("a\ufffeb", "termin.name-ungueltig")]
    [TestCase("a\uffffb", "termin.name-ungueltig")]
    public void Wenn_der_Name_leer_oder_ungueltig_ist_dann_nennt_die_Abweisung_das_verschiedene_Wort(string name, string erwartet)
    {
        Assert.That(Fehler(Pruefe(name: name)), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_der_Name_ein_loses_Surrogat_traegt_dann_ist_er_ungueltig_und_wirft_nicht()
    {
        var name = new string(['a', (char)0xD800, 'b']);

        Assert.That(Fehler(Pruefe(name: name)), Is.EqualTo("termin.name-ungueltig"));
    }

    [Test]
    public void Wenn_der_Name_100_Codepunkte_hat_dann_gilt_er_auch_aus_Zeichen_ausserhalb_der_BMP_und_101_ist_zu_lang()
    {
        var hundertAusEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 100));

        Assert.That(Pruefe(name: new string('a', 100)), Is.TypeOf<Termineingabeergebnis.Gueltig>());
        Assert.That(Pruefe(name: hundertAusEmoji), Is.TypeOf<Termineingabeergebnis.Gueltig>());
        Assert.That(Fehler(Pruefe(name: new string('a', 101))), Is.EqualTo("termin.name-zu-lang"));
        Assert.That(Fehler(Pruefe(name: hundertAusEmoji + "x")), Is.EqualTo("termin.name-zu-lang"));
    }

    [Test]
    public void Wenn_die_Zeichen_erst_nach_NFC_100_sind_dann_zaehlt_die_Speicherform()
    {
        var hundertZerlegt = string.Concat(Enumerable.Repeat("e\u0301", 100));

        var ergebnis = Pruefe(name: hundertZerlegt);

        Assert.That(ergebnis, Is.EqualTo(new Termineingabeergebnis.Gueltig(new Termineingabe(string.Concat(Enumerable.Repeat("\u00e9", 100)), "2026-12-15", "red", "gestrichelt", "dick"))));
    }

    [TestCase("<b>x</b>")]
    [TestCase("\"><img src=x onerror=window.__x=1>")]
    [TestCase("'; DROP TABLE dbo.BoardTermin;--")]
    [TestCase("{{7*7}} ${7*7} %s%s")]
    [TestCase("\\ \U0001F642 \u00c4")]
    public void Wenn_der_Name_Markup_oder_Anweisungstext_ist_dann_bleibt_er_ein_Name_unveraendert(string name)
    {
        Assert.That(Pruefe(name: name), Is.EqualTo(new Termineingabeergebnis.Gueltig(new Termineingabe(name.Normalize(System.Text.NormalizationForm.FormC), "2026-12-15", "red", "gestrichelt", "dick"))));
    }

    [TestCase("2000-01-01")]
    [TestCase("2100-12-31")]
    [TestCase("2028-02-29")]
    [TestCase("2026-12-15")]
    public void Wenn_das_Datum_in_den_Grenzen_liegt_dann_gilt_es(string datum)
    {
        Assert.That(Pruefe(datum: datum), Is.TypeOf<Termineingabeergebnis.Gueltig>());
    }

    [TestCase("1999-12-31")]
    [TestCase("2101-01-01")]
    [TestCase("0001-01-01")]
    [TestCase("9999-12-31")]
    [TestCase("2026-02-29")]
    [TestCase("2026-02-30")]
    [TestCase("2026-04-31")]
    [TestCase("2026-13-01")]
    [TestCase("2026-00-10")]
    [TestCase("2026-12-00")]
    [TestCase("2100-02-29")]
    [TestCase("2026-12-15T10:00")]
    [TestCase("2026-12-15T00:00:00Z")]
    [TestCase("2026-12-15 ")]
    [TestCase(" 2026-12-15")]
    [TestCase("2026-12-15\n")]
    [TestCase("2026-1-5")]
    [TestCase("26-12-15")]
    [TestCase("15.12.2026")]
    [TestCase("12/15/2026")]
    [TestCase("2026/12/15")]
    [TestCase("20261215")]
    [TestCase("2026-12-15+01:00")]
    [TestCase("+2026-12-15")]
    [TestCase("\uff12\uff10\uff12\uff16-\uff11\uff12-\uff11\uff15")]
    [TestCase("\u0662\u0660\u0662\u0666-\u0661\u0662-\u0661\u0665")]
    [TestCase("2026-W50-2")]
    [TestCase("2026-349")]
    [TestCase("now")]
    [TestCase("heute")]
    [TestCase("0")]
    [TestCase("")]
    public void Wenn_das_Datum_nicht_genau_yyyy_MM_dd_eines_Kalendertags_im_Bereich_ist_dann_wird_es_abgewiesen(string datum)
    {
        Assert.That(Fehler(Pruefe(datum: datum)), Is.EqualTo("termin.datum-ungueltig"));
    }

    [Test]
    public void Wenn_das_Datum_langer_Text_ist_dann_wird_es_abgewiesen_ohne_Ausnahme()
    {
        Assert.That(Fehler(Pruefe(datum: new string('9', 400))), Is.EqualTo("termin.datum-ungueltig"));
    }

    [TestCase("ar-SA")]
    [TestCase("th-TH")]
    [TestCase("fa-IR")]
    public void Wenn_der_Server_eine_andere_Kultur_hat_dann_bleibt_das_Datum_dasselbe(string kultur)
    {
        var vorher = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(kultur);

            var ergebnis = Pruefe(datum: "2026-12-15");

            Assert.That(ergebnis, Is.EqualTo(new Termineingabeergebnis.Gueltig(new Termineingabe("Release", "2026-12-15", "red", "gestrichelt", "dick"))));
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    [TestCase("yellow")]
    [TestCase("amber")]
    [TestCase("orange")]
    [TestCase("red")]
    [TestCase("rose")]
    [TestCase("pink")]
    [TestCase("magenta")]
    [TestCase("violet")]
    [TestCase("indigo")]
    [TestCase("blue")]
    [TestCase("sky")]
    [TestCase("cyan")]
    [TestCase("teal")]
    [TestCase("green")]
    [TestCase("lime")]
    [TestCase("grey")]
    public void Wenn_die_Farbe_ein_Palettenname_ist_dann_gilt_sie(string farbe)
    {
        Assert.That(Pruefe(farbe: farbe), Is.TypeOf<Termineingabeergebnis.Gueltig>());
    }

    [TestCase("Red")]
    [TestCase("RED")]
    [TestCase(" red")]
    [TestCase("red ")]
    [TestCase("red\n")]
    [TestCase("red\0")]
    [TestCase("#ff0000")]
    [TestCase("#f00")]
    [TestCase("rgb(255,0,0)")]
    [TestCase("red;x")]
    [TestCase("red\" onload=\"")]
    [TestCase("url(//x)")]
    [TestCase("")]
    [TestCase("\uff52\uff45\uff44")]
    [TestCase("gray")]
    [TestCase("grau")]
    public void Wenn_die_Farbe_nicht_genau_ein_Palettenname_ist_dann_wird_sie_abgewiesen_und_nie_umgeschrieben(string farbe)
    {
        Assert.That(Fehler(Pruefe(farbe: farbe)), Is.EqualTo("termin.farbe-ungueltig"));
    }

    [TestCase("durchgezogen")]
    [TestCase("gestrichelt")]
    [TestCase("gepunktet")]
    public void Wenn_die_Linie_eines_der_drei_Woerter_ist_dann_gilt_sie(string linie)
    {
        Assert.That(Pruefe(linie: linie), Is.TypeOf<Termineingabeergebnis.Gueltig>());
    }

    [TestCase("Durchgezogen")]
    [TestCase("durchgezogen ")]
    [TestCase("solid")]
    [TestCase("dashed")]
    [TestCase("gestrichelt;")]
    [TestCase("")]
    public void Wenn_die_Linie_nicht_genau_eines_der_drei_Woerter_ist_dann_wird_sie_abgewiesen(string linie)
    {
        Assert.That(Fehler(Pruefe(linie: linie)), Is.EqualTo("termin.linie-ungueltig"));
    }

    [TestCase("duenn")]
    [TestCase("mittel")]
    [TestCase("dick")]
    public void Wenn_die_Staerke_eines_der_drei_Woerter_ist_dann_gilt_sie(string staerke)
    {
        Assert.That(Pruefe(staerke: staerke), Is.TypeOf<Termineingabeergebnis.Gueltig>());
    }

    [TestCase("d\u00fcnn")]
    [TestCase("Dick")]
    [TestCase("fett")]
    [TestCase("1px")]
    [TestCase("10")]
    [TestCase("thin")]
    [TestCase("")]
    public void Wenn_die_Staerke_nicht_genau_eines_der_drei_Woerter_ist_dann_wird_sie_abgewiesen_und_die_API_kennt_keine_Pixel(string staerke)
    {
        Assert.That(Fehler(Pruefe(staerke: staerke)), Is.EqualTo("termin.staerke-ungueltig"));
    }

    [TestCase(1L)]
    [TestCase(2L)]
    [TestCase(2147483647L)]
    public void Wenn_die_Version_im_Bereich_liegt_dann_gilt_sie(long version)
    {
        Assert.That(Termineingabepruefung.PruefeVersion(version), Is.Null);
    }

    [TestCase(0L)]
    [TestCase(-1L)]
    [TestCase(2147483648L)]
    [TestCase(long.MaxValue)]
    [TestCase(long.MinValue)]
    public void Wenn_die_Version_ausserhalb_des_Bereichs_liegt_dann_wird_sie_abgewiesen(long version)
    {
        Assert.That(Termineingabepruefung.PruefeVersion(version), Is.EqualTo("termin.version-ungueltig"));
    }
}
