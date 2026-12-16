using System.Buffers.Text;
using System.Text;
using KanbanE.BL.Ereignisse.Wechsel;

namespace KanbanE.BL.Tests.Ereignisse.Wechsel;

// B1628 (R00157, ADR-0111, Angriffsmatrix I0043 E4, E5): der Cursor trägt Zeitpunkt (UTC-Ticks) und Nummer der letzten gelieferten Zeile, sonst nichts.
[TestFixture]
public sealed class WechselcursorTests
{
    private static string Kodiert(string klartext) => Base64Url.EncodeToString(Encoding.ASCII.GetBytes(klartext));

    [TestCase("2026-12-01T09:00:00.1234567+01:00")]
    [TestCase("2026-12-01T09:00:00.1234567+02:00")]
    [TestCase("2026-12-01T08:00:00.1234567Z")]
    [TestCase("2026-12-01T09:00:00+01:00")]
    public void Wenn_ein_Zeitpunkt_mit_sieben_Nachkommastellen_ueber_Text_und_zurueck_laeuft_dann_ist_es_derselbe_Augenblick(string zeitpunkt)
    {
        var gelesen = DateTimeOffset.Parse(zeitpunkt, System.Globalization.CultureInfo.InvariantCulture);

        var zurueck = Wechselcursor.AusText(Wechselcursor.Aus(gelesen, 7).AlsText());

        Assert.That(zurueck, Is.Not.Null);
        Assert.That(zurueck!.Nr, Is.EqualTo(7));
        Assert.That(zurueck.Zeitpunkt.UtcTicks, Is.EqualTo(gelesen.UtcTicks), "derselbe Augenblick, gleich in welchem Versatz er geschrieben wurde");
    }

    [Test]
    public void Wenn_zwei_Versaetze_denselben_Augenblick_meinen_dann_ist_der_Cursor_gleich()
    {
        var eins = DateTimeOffset.Parse("2026-12-01T09:00:00+01:00", System.Globalization.CultureInfo.InvariantCulture);
        var zwei = DateTimeOffset.Parse("2026-12-01T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

        Assert.That(Wechselcursor.Aus(eins, 3).AlsText(), Is.EqualTo(Wechselcursor.Aus(zwei, 3).AlsText()));
    }

    [TestCase(1L)]
    [TestCase(long.MaxValue)]
    public void Wenn_die_Nummer_ueber_Text_und_zurueck_laeuft_dann_bleibt_sie_gleich(long nr)
    {
        var zeit = DateTimeOffset.Parse("2026-12-01T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

        Assert.That(Wechselcursor.AusText(Wechselcursor.Aus(zeit, nr).AlsText())!.Nr, Is.EqualTo(nr));
    }

    [Test]
    public void Der_Text_hat_hoechstens_64_Zeichen_und_traegt_Version_Ticks_und_Nummer_sonst_nichts()
    {
        var zeit = new DateTimeOffset(DateTime.MaxValue.Ticks, TimeSpan.Zero);
        var text = Wechselcursor.Aus(zeit, long.MaxValue).AlsText();

        Assert.That(text.Length, Is.LessThanOrEqualTo(64));
        Assert.That(Encoding.ASCII.GetString(Base64Url.DecodeFromChars(text)), Is.EqualTo($"1.{DateTime.MaxValue.Ticks}.{long.MaxValue}"));
    }

    [TestCase("", "leer")]
    [TestCase("!!!", "kein Base64Url")]
    [TestCase("1.5", "ein Feld statt zwei (der Cursor der Aufgabenliste)")]
    [TestCase("2.5.6", "falsche Version")]
    [TestCase("1.5.6.7", "drei Felder")]
    [TestCase("1.05.6", "führende Null in den Ticks")]
    [TestCase("1.5.+6", "Pluszeichen")]
    [TestCase("1.5.-0", "negative Null")]
    public void Wenn_der_Klartext_nicht_zwei_kanonische_Zahlen_der_Version_eins_traegt_dann_ist_er_ungueltig(string klartext, string grund)
    {
        Assert.That(Wechselcursor.AusText(klartext.Contains('.') ? Kodiert(klartext) : klartext), Is.Null, grund);
    }

    [Test]
    public void Wenn_der_Text_65_Zeichen_hat_dann_ist_er_ungueltig()
    {
        Assert.That(Wechselcursor.AusText(new string('A', 65)), Is.Null);
    }

    // Matrix E4: gültige Form, beliebiger Wert — nie ein Überlauf; Ticks liegen danach im Bereich von DateTimeOffset, die Nummer im Bereich von long.
    [TestCase("1.0.0", 0L, 0L)]
    [TestCase("1.-5.-5", 0L, -5L)]
    [TestCase("1.9999999999999999999.9999999999999999999", 3155378975999999999L, long.MaxValue)]
    [TestCase("1.-9999999999999999999.-9999999999999999999", 0L, long.MinValue)]
    [TestCase("1.3155378975999999999.1", 3155378975999999999L, 1L)]
    public void Wenn_die_Form_stimmt_dann_gilt_jeder_Wert_begrenzt_und_ohne_Ueberlauf(string klartext, long erwarteteTicks, long erwarteteNr)
    {
        var cursor = Wechselcursor.AusText(Kodiert(klartext));

        Assert.That(cursor, Is.Not.Null, "gültige Form, beliebiger Wert");
        Assert.That(cursor!.Zeitpunkt.UtcTicks, Is.EqualTo(erwarteteTicks));
        Assert.That(cursor.Nr, Is.EqualTo(erwarteteNr));
    }
}
