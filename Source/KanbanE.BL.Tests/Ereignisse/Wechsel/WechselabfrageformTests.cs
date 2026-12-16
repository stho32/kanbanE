using KanbanE.BL.Abfragen;
using KanbanE.BL.Ereignisse.Wechsel;

namespace KanbanE.BL.Tests.Ereignisse.Wechsel;

// B1629 (R00157, ADR-0111, X00015, Angriffsmatrix I0043 D1–D3, D7–D9): die Form aller Parameter, vor jeder Datenbank und vor jeder Frage nach Existenz oder Sichtbarkeit.
[TestFixture]
public sealed class WechselabfrageformTests
{
    private const string Gueltig = "3f2a8c10-1b2c-4d5e-8f90-123456789abc";

    private static Dictionary<string, Abfragewert> Werte(params (string Name, string? Text)[] paare) =>
        paare.ToDictionary(paar => paar.Name, paar => new Abfragewert(paar.Text, false), StringComparer.Ordinal);

    private static Wechselabfrage Gelesen(Wechselabfrageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.InstanceOf<Wechselabfrageergebnis.Gelesen>(), ergebnis.ToString());
        return ((Wechselabfrageergebnis.Gelesen)ergebnis).Abfrage;
    }

    private static Wechselformgrund Falsch(Wechselabfrageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.InstanceOf<Wechselabfrageergebnis.FormFalsch>(), ergebnis.ToString());
        return ((Wechselabfrageergebnis.FormFalsch)ergebnis).Grund;
    }

    [Test]
    public void Wenn_kein_Parameter_gesetzt_ist_dann_gilt_die_Vorgabe_50_ohne_Filter()
    {
        var abfrage = Gelesen(Wechselabfrageform.Lies(Werte()));

        Assert.That(abfrage, Is.EqualTo(new Wechselabfrage(null, null, null, null, null, 50)));
        Assert.That(abfrage.Filternamen, Is.Empty);
    }

    [Test]
    public void Wenn_jeder_Name_der_Positivliste_gesetzt_ist_dann_werden_alle_sechs_angenommen()
    {
        var cursor = Wechselcursor.Aus(DateTimeOffset.Parse("2026-12-01T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture), 5).AlsText();

        var abfrage = Gelesen(Wechselabfrageform.Lies(Werte(("aufgabe", Gueltig), ("ab", "2026-12-02T00:00:00+01:00"), ("bis", "2026-12-03T00:00:00+01:00"),
            ("nachSpalte", "12"), ("nach", cursor), ("limit", "200"))));

        Assert.That(abfrage.Aufgabe, Is.EqualTo(Guid.Parse(Gueltig)));
        Assert.That(abfrage.Ab, Is.EqualTo(DateTimeOffset.Parse("2026-12-01T23:00:00Z", System.Globalization.CultureInfo.InvariantCulture)));
        Assert.That(abfrage.Bis, Is.EqualTo(DateTimeOffset.Parse("2026-12-02T23:00:00Z", System.Globalization.CultureInfo.InvariantCulture)));
        Assert.That(abfrage.NachSpalte, Is.EqualTo(12));
        Assert.That(abfrage.Nach, Is.EqualTo(Wechselcursor.AusText(cursor)));
        Assert.That(abfrage.Limit, Is.EqualTo(200));
        Assert.That(abfrage.Filternamen, Is.EqualTo(new[] { "aufgabe", "ab", "bis", "nachSpalte" }), "nur die Namen der Filter, nie die Werte");
    }

    // Abtastung der Positivliste: jeder andere Name ist ein Filterfehler, auch bei gültigem Wert, groß geschrieben, als Feld, mit Nullbyte.
    [TestCase("lmit")]
    [TestCase("Aufgabe")]
    [TestCase("LIMIT")]
    [TestCase("vonSpalte")]
    [TestCase("person")]
    [TestCase("spalte")]
    [TestCase("board")]
    [TestCase("q")]
    [TestCase("limit[]")]
    [TestCase("limit.x")]
    [TestCase("limit\0")]
    [TestCase("")]
    public void Wenn_ein_Name_nicht_in_der_Positivliste_steht_dann_ist_es_ein_Filterfehler(string name)
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte((name, "5")))), Is.EqualTo(Wechselformgrund.Filter));
    }

    [TestCase("limit")]
    [TestCase("aufgabe")]
    [TestCase("ab")]
    [TestCase("nach")]
    public void Wenn_ein_Name_doppelt_vorkommt_dann_ist_es_ein_Filterfehler_auch_bei_gleichem_Wert(string name)
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal) { [name] = new(null, true) };

        Assert.That(Falsch(Wechselabfrageform.Lies(werte)), Is.EqualTo(Wechselformgrund.Filter));
    }

    [TestCase("3F2A8C10-1B2C-4D5E-8F90-123456789ABC", true)]
    [TestCase("3f2a8c10-1b2c-4d5e-8f90-123456789abc", true)]
    [TestCase("3f2a8c101b2c4d5e8f90123456789abc", false)]
    [TestCase("{3f2a8c10-1b2c-4d5e-8f90-123456789abc}", false)]
    [TestCase("(3f2a8c10-1b2c-4d5e-8f90-123456789abc)", false)]
    [TestCase("3f2a8c10-1b2c-4d5e-8f90-123456789abcd", false)]
    [TestCase(" 3f2a8c10-1b2c-4d5e-8f90-123456789abc", false)]
    [TestCase("3f2a8c10-1b2c-4d5e-8f90-123456789abc\n", false)]
    [TestCase("", false)]
    [TestCase("abc", false)]
    public void Wenn_aufgabe_nicht_die_Form_8_4_4_4_12_hat_dann_ist_es_ein_Filterfehler(string wert, bool gueltig)
    {
        var ergebnis = Wechselabfrageform.Lies(Werte(("aufgabe", wert)));

        if (gueltig)
        {
            Assert.That(Gelesen(ergebnis).Aufgabe, Is.EqualTo(Guid.Parse(wert)));
            return;
        }

        Assert.That(Falsch(ergebnis), Is.EqualTo(Wechselformgrund.Filter));
    }

    [TestCase("2026-12-01T08:00", "ohne Versatz, nur Minuten")]
    [TestCase("2026-12-01", "nur Datum")]
    [TestCase("2026-12-01T08:00:00", "ohne Versatz")]
    [TestCase("2026-12-01T08:00:00+0100", "Versatz ohne Doppelpunkt")]
    [TestCase("2026-12-01T08:00:00+01", "Versatz nur Stunden")]
    [TestCase("2026-12-01T08:00:00z", "z klein")]
    [TestCase("2026-12-01 08:00:00Z", "Leerzeichen statt T")]
    [TestCase("1764576000", "Unix-Zahl")]
    [TestCase("12/1/2026", "Kultur")]
    [TestCase("1 Dec 2026", "Kultur ausgeschrieben")]
    [TestCase("2026-12-01T08:00:00.12345678Z", "acht Nachkommastellen")]
    [TestCase("2026-12-01T08:00:00.1234567+01:00 ", "Leerraum am Ende")]
    [TestCase("2026-12-01T08:00:00Z\n", "Zeilenende")]
    [TestCase("2026-12-01T08:00:60Z", "Sekunde 60")]
    [TestCase("0001-01-01T00:00:00+14:00", "UTC vor dem Bereich")]
    [TestCase("9999-12-31T23:59:59-14:00", "UTC hinter dem Bereich")]
    [TestCase("", "leer")]
    [TestCase("2026-12-01T08:00:00.1234567+01:00xxxxxxxxxx", "41 Zeichen und mehr")]
    public void Wenn_eine_Zeit_nicht_die_feste_Form_mit_Versatz_hat_dann_ist_es_ein_Filterfehler_und_die_Zone_wird_nie_geraten(string wert, string grund)
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("ab", wert)))), Is.EqualTo(Wechselformgrund.Filter), $"ab: {grund}");
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("bis", wert)))), Is.EqualTo(Wechselformgrund.Filter), $"bis: {grund}");
    }

    [Test]
    public void Wenn_Zeiten_gueltig_sind_dann_zaehlt_der_Augenblick_nicht_der_Versatz()
    {
        var abfrage = Gelesen(Wechselabfrageform.Lies(Werte(("ab", "2026-12-01T09:00:00+01:00"), ("bis", "2026-12-01T08:00:01Z"))));

        Assert.That(abfrage.Ab!.Value.UtcTicks, Is.EqualTo(DateTimeOffset.Parse("2026-12-01T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture).UtcTicks));
        Assert.That(abfrage.Bis, Is.GreaterThan(abfrage.Ab));
    }

    [TestCase("2026-12-01T08:00:00Z", "2026-12-01T08:00:00Z")]
    [TestCase("2026-12-01T09:00:00+01:00", "2026-12-01T08:00:00Z")]
    [TestCase("2026-12-02T08:00:00Z", "2026-12-01T08:00:00Z")]
    public void Wenn_bis_nicht_nach_ab_liegt_dann_ist_es_ein_Filterfehler(string ab, string bis)
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("ab", ab), ("bis", bis)))), Is.EqualTo(Wechselformgrund.Filter));
    }

    [TestCase("0")]
    [TestCase("01")]
    [TestCase("+1")]
    [TestCase("-1")]
    [TestCase(" 1")]
    [TestCase("1.0")]
    [TestCase("0x1")]
    [TestCase("2147483648")]
    [TestCase("99999999999999999999")]
    [TestCase("")]
    [TestCase("abc")]
    public void Wenn_nachSpalte_keine_kanonische_Zahl_ab_1_im_Bereich_von_int_ist_dann_ist_es_ein_Filterfehler(string wert)
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("nachSpalte", wert)))), Is.EqualTo(Wechselformgrund.Filter));
    }

    [TestCase("0")]
    [TestCase("201")]
    [TestCase("01")]
    [TestCase("-1")]
    [TestCase("+5")]
    [TestCase(" 5")]
    [TestCase("1e2")]
    [TestCase("")]
    public void Wenn_limit_nicht_zwischen_1_und_200_liegt_dann_ist_es_ein_Limitfehler(string wert)
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("limit", wert)))), Is.EqualTo(Wechselformgrund.Limit));
    }

    [TestCase("1")]
    [TestCase("200")]
    public void Wenn_limit_an_der_Grenze_liegt_dann_wird_es_angenommen(string wert)
    {
        Assert.That(Gelesen(Wechselabfrageform.Lies(Werte(("limit", wert)))).Limit, Is.EqualTo(int.Parse(wert)));
    }

    [TestCase("")]
    [TestCase("!!!")]
    [TestCase("MS41")]
    public void Wenn_nach_kein_Cursor_der_Wechsel_ist_dann_ist_es_ein_Cursorfehler(string wert)
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("nach", wert)))), Is.EqualTo(Wechselformgrund.Cursor));
    }

    // X00015: Form aller Parameter (Namen, aufgabe, ab, bis, nachSpalte) → nach → limit; der erste Fehler gewinnt, so dass 400 und 404 kein Orakel werden.
    [Test]
    public void Wenn_mehrere_Parameter_falsch_sind_dann_gilt_die_Rangfolge_Form_nach_limit()
    {
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("nach", "!!!"), ("limit", "0"), ("lmit", "1")))), Is.EqualTo(Wechselformgrund.Filter), "Name vor nach und limit");
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("nach", "!!!"), ("limit", "0"), ("ab", "x")))), Is.EqualTo(Wechselformgrund.Filter), "Wert vor nach und limit");
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("nach", "!!!"), ("limit", "0")))), Is.EqualTo(Wechselformgrund.Cursor), "nach vor limit");
        Assert.That(Falsch(Wechselabfrageform.Lies(Werte(("limit", "0")))), Is.EqualTo(Wechselformgrund.Limit));
    }
}
