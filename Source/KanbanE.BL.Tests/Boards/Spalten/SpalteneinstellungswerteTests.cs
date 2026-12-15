using System.Text.Json;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Farben;

namespace KanbanE.BL.Tests.Boards.Spalten;

// B1527 (R00149, ADR-0103 Entscheidung 3): die Wertregeln als Spanne mit den Rändern, nicht als Obergrenze (gemeinsames Gelerntes „Wert aus einer Einstellung als Spanne prüfen“).
[TestFixture]
public sealed class SpalteneinstellungswerteTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    [TestCase("1", 1)]
    [TestCase("2", 2)]
    [TestCase("3", 3)]
    [TestCase("9998", 9998)]
    [TestCase("9999", 9999)]
    public void Wenn_die_Grenze_in_der_Spanne_liegt_dann_gilt_sie_samt_den_Raendern(string roh, int erwartet)
    {
        Assert.That(Spalteneinstellungswerte.PruefeWipGrenze(Json(roh)), Is.EqualTo(erwartet));
    }

    [TestCase("0")]
    [TestCase("10000")]
    [TestCase("10001")]
    [TestCase("-1")]
    [TestCase("-0")]
    [TestCase("3.0")]
    [TestCase("3.5")]
    [TestCase("3e0")]
    [TestCase("1e3")]
    [TestCase("9e999")]
    [TestCase("\"3\"")]
    [TestCase("true")]
    [TestCase("[3]")]
    [TestCase("{\"wert\":3}")]
    public void Wenn_die_Grenze_ausserhalb_der_Spanne_oder_keine_ganze_Zahl_ist_dann_ist_sie_ungueltig(string roh)
    {
        Assert.That(Spalteneinstellungswerte.PruefeWipGrenze(Json(roh)), Is.Null, roh);
    }

    [Test]
    public void Wenn_die_Spanne_der_Grenze_gezaehlt_wird_dann_sind_es_9999_gueltige_Werte()
    {
        var gueltige = Enumerable.Range(0, 10001).Count(zahl => Spalteneinstellungswerte.PruefeWipGrenze(Json(zahl.ToString(System.Globalization.CultureInfo.InvariantCulture))) is not null);

        Assert.That(gueltige, Is.EqualTo(9999), "9999 − 1 + 1 gültige Werte: die Ränder 1 und 9999 gelten, 0 und 10000 nicht");
    }

    [TestCase("nur Fertiges", "nur Fertiges")]
    [TestCase("  nur Fertiges  ", "nur Fertiges")]
    [TestCase("Cafe\\u0301", "Caf\u00e9")]
    [TestCase("123", "123")]
    [TestCase("<img src=x onerror=alert(1)>", "<img src=x onerror=alert(1)>")]
    public void Wenn_die_Notiz_gueltig_ist_dann_wird_sie_getrimmt_und_nach_NFC_gespeichert(string roh, string erwartet)
    {
        var ergebnis = Spalteneinstellungswerte.PruefeNotiz(Json($"\"{roh}\""));

        Assert.That(ergebnis, Is.EqualTo(new Notizergebnis.Gueltig(erwartet)));
    }

    [Test]
    public void Wenn_die_Notiz_200_Codepunkte_hat_dann_gilt_sie_auch_ausserhalb_der_BMP_und_201_nicht()
    {
        var zweihundertEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 200));

        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json($"\"{zweihundertEmoji}\"")), Is.EqualTo(new Notizergebnis.Gueltig(zweihundertEmoji)));
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json($"\"{new string('a', 200)}\"")), Is.TypeOf<Notizergebnis.Gueltig>());
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json($"\"{zweihundertEmoji}\U0001F600\"")), Is.EqualTo(new Notizergebnis.Abgewiesen("spalte.notiz-zu-lang")));
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json($"\"{new string('a', 201)}\"")), Is.EqualTo(new Notizergebnis.Abgewiesen("spalte.notiz-zu-lang")));
    }

    [Test]
    public void Wenn_die_Notiz_nur_aus_Leerzeichen_besteht_dann_ist_sie_leer_und_kein_leeren()
    {
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json("\"\"")), Is.EqualTo(new Notizergebnis.Abgewiesen("spalte.notiz-leer")));
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json("\"   \"")), Is.EqualTo(new Notizergebnis.Abgewiesen("spalte.notiz-leer")));
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json("\"\\u00a0\"")), Is.EqualTo(new Notizergebnis.Abgewiesen("spalte.notiz-leer")));
    }

    [TestCase("\"a\\nb\"")]
    [TestCase("\"a\\u2028b\"")]
    [TestCase("\"\\u202eRLO\"")]
    [TestCase("\"\\u2066Isolat\"")]
    [TestCase("\"Nul\\u0000l\"")]
    [TestCase("5")]
    [TestCase("true")]
    [TestCase("[\"a\"]")]
    [TestCase("{\"text\":\"a\"}")]
    public void Wenn_die_Notiz_Zeilenumbruch_Steuer_oder_Bidi_Zeichen_traegt_oder_kein_Text_ist_dann_ist_sie_ungueltig(string roh)
    {
        Assert.That(Spalteneinstellungswerte.PruefeNotiz(Json(roh)), Is.EqualTo(new Notizergebnis.Abgewiesen("spalte.notiz-ungueltig")), roh);
    }

    [Test]
    public void Wenn_jeder_der_16_Palettennamen_geprueft_wird_dann_gilt_er_und_C_Menge_und_Datenbank_bleiben_eine_Menge()
    {
        Assert.That(Farbpalette.Namen, Has.Count.EqualTo(16));
        foreach (var name in Farbpalette.Namen)
        {
            Assert.That(Spalteneinstellungswerte.PruefeFarbe(Json($"\"{name}\"")), Is.EqualTo(name), name);
        }
    }

    [TestCase("\"Green\"")]
    [TestCase("\"GREEN\"")]
    [TestCase("\"green \"")]
    [TestCase("\" green\"")]
    [TestCase("\"#00aa00\"")]
    [TestCase("\"brown\"")]
    [TestCase("\"\"")]
    [TestCase("1")]
    [TestCase("true")]
    [TestCase("[\"green\"]")]
    public void Wenn_die_Farbe_nicht_genau_ein_Palettenname_ist_dann_ist_sie_ungueltig(string roh)
    {
        Assert.That(Spalteneinstellungswerte.PruefeFarbe(Json(roh)), Is.Null, roh);
    }

    [Test]
    public void Wenn_der_Eigentuemer_human_ist_dann_gilt_er_und_jeder_andere_Wert_nicht()
    {
        Assert.That(Spalteneinstellungswerte.PruefeEigentuemer(Json("\"human\"")), Is.EqualTo("human"));
        foreach (var roh in new[] { "\"Human\"", "\"HUMAN\"", "\"human \"", "\"agent\"", "\"\"", "1", "true", "[\"human\"]" })
        {
            Assert.That(Spalteneinstellungswerte.PruefeEigentuemer(Json(roh)), Is.Null, roh);
        }
    }

    [Test]
    public void Wenn_der_Datumstrenner_true_oder_false_ist_dann_gilt_er_sonst_nicht()
    {
        Assert.That(Spalteneinstellungswerte.PruefeDatumstrenner(Json("true")), Is.True);
        Assert.That(Spalteneinstellungswerte.PruefeDatumstrenner(Json("false")), Is.False);
        foreach (var roh in new[] { "null", "\"true\"", "1", "0", "[]" })
        {
            Assert.That(Spalteneinstellungswerte.PruefeDatumstrenner(Json(roh)), Is.Null, roh);
        }
    }
}
