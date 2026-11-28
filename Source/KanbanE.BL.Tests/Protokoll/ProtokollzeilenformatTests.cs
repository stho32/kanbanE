using System.Globalization;
using System.Text.Json;
using KanbanE.BL.Protokoll;
using Serilog.Events;
using Serilog.Parsing;

namespace KanbanE.BL.Tests.Protokoll;

[TestFixture]
public class ProtokollzeilenformatTests
{
    private static readonly DateTimeOffset Ortszeit = new(2026, 11, 28, 10, 15, 3, 123, TimeSpan.FromHours(1));

    [Test]
    public void Wenn_ein_eintrag_geschrieben_wird_dann_ist_er_eine_zeile_json_mit_den_hausfeldern()
    {
        var eintrag = Eintrag(LogEventLevel.Information, "start.bereit adresse={Adresse} port={Port}", ("Adresse", "https://nuc5"), ("Port", 51234));

        var text = Schreibe(eintrag);
        var zeile = Lies(text);

        Assert.That(text, Does.EndWith("\n"));
        Assert.That(text.TrimEnd('\n'), Does.Not.Contain("\n"));
        Assert.That(zeile.GetProperty("zeit").GetString(), Does.StartWith("2026-11-28T10:15:03.123").And.EndWith("+01:00"));
        Assert.That(zeile.GetProperty("stufe").GetString(), Is.EqualTo("Information"));
        Assert.That(zeile.GetProperty("ereignis").GetString(), Is.EqualTo("start.bereit"));
        Assert.That(zeile.GetProperty("adresse").GetString(), Is.EqualTo("https://nuc5"));
        Assert.That(zeile.GetProperty("port").GetInt32(), Is.EqualTo(51234));
        Assert.That(zeile.GetProperty("nachricht").GetString(), Does.Contain("https://nuc5").And.Contain("51234"));
    }

    [TestCase(LogEventLevel.Debug, "Debug")]
    [TestCase(LogEventLevel.Information, "Information")]
    [TestCase(LogEventLevel.Warning, "Warning")]
    [TestCase(LogEventLevel.Error, "Error")]
    [TestCase(LogEventLevel.Fatal, "Error")]
    [TestCase(LogEventLevel.Verbose, "Debug")]
    public void Wenn_die_stufe_geschrieben_wird_dann_steht_eine_der_vier_protokollstufen(LogEventLevel stufe, string erwartet)
    {
        var zeile = Lies(Schreibe(Eintrag(stufe, "x.y")));

        Assert.That(zeile.GetProperty("stufe").GetString(), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_der_versatz_negativ_ist_dann_endet_die_zeit_auf_diesen_versatz()
    {
        var eintrag = new LogEvent(new DateTimeOffset(2026, 7, 1, 23, 59, 59, 5, TimeSpan.FromHours(-5)), LogEventLevel.Information, null, new MessageTemplateParser().Parse("a.b"), []);

        var zeile = Lies(Schreibe(eintrag));

        Assert.That(zeile.GetProperty("zeit").GetString(), Is.EqualTo("2026-07-01T23:59:59.005-05:00"));
    }

    [Test]
    public void Wenn_ein_wert_einen_zeilenumbruch_traegt_dann_bleibt_der_eintrag_in_einer_zeile()
    {
        var eintrag = Eintrag(LogEventLevel.Information, "a.b pfad={Pfad}", ("Pfad", "/erste\r\nzweite\u2028dritte"));

        var text = Schreibe(eintrag);
        var zeile = Lies(text);

        Assert.That(text.TrimEnd('\n').Split('\n'), Has.Length.EqualTo(1));
        Assert.That(text, Does.Not.Contain("\r").And.Not.Contain("\u2028"));
        Assert.That(zeile.GetProperty("pfad").GetString(), Is.EqualTo("/erste\r\nzweite\u2028dritte"));
    }

    [Test]
    public void Wenn_ein_wert_umlaute_und_anfuehrungszeichen_traegt_dann_bleibt_der_text_lesbar_und_gueltig()
    {
        var eintrag = Eintrag(LogEventLevel.Information, "a.b ursache={Ursache}", ("Ursache", "Größe \"zu\" groß <&>"));

        var text = Schreibe(eintrag);

        Assert.That(text, Does.Contain("Größe"));
        Assert.That(Lies(text).GetProperty("ursache").GetString(), Is.EqualTo("Größe \"zu\" groß <&>"));
    }

    [Test]
    public void Wenn_die_vorlage_nur_den_namen_hat_dann_ist_die_nachricht_leer()
    {
        var zeile = Lies(Schreibe(Eintrag(LogEventLevel.Information, "anmeldung.fehlgeschlagen")));

        Assert.That(zeile.GetProperty("ereignis").GetString(), Is.EqualTo("anmeldung.fehlgeschlagen"));
        Assert.That(zeile.GetProperty("nachricht").GetString(), Is.Empty);
    }

    [Test]
    public void Wenn_feldnamen_gross_geschrieben_sind_dann_stehen_sie_klein_in_der_zeile()
    {
        var zeile = Lies(Schreibe(Eintrag(LogEventLevel.Information, "a.b grund={Grund} dauer_ms={Dauer_ms}", ("Grund", "x"), ("Dauer_ms", 12))));

        Assert.That(zeile.TryGetProperty("grund", out _), Is.True);
        Assert.That(zeile.GetProperty("dauer_ms").GetInt32(), Is.EqualTo(12));
        Assert.That(zeile.TryGetProperty("Grund", out _), Is.False);
    }

    [Test]
    public void Wenn_werte_zahlen_wahrheitswerte_oder_leer_sind_dann_stehen_sie_als_json_typen()
    {
        var eintrag = Eintrag(LogEventLevel.Information, "a.b n={N} ja={Ja} nix={Nix} anteil={Anteil}", ("N", 7L), ("Ja", true), ("Nix", null), ("Anteil", 0.5));

        var zeile = Lies(Schreibe(eintrag));

        Assert.That(zeile.GetProperty("n").GetInt64(), Is.EqualTo(7));
        Assert.That(zeile.GetProperty("ja").GetBoolean(), Is.True);
        Assert.That(zeile.GetProperty("nix").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(zeile.GetProperty("anteil").GetDouble(), Is.EqualTo(0.5));
    }

    [Test]
    public void Wenn_die_ausnahme_geschrieben_wird_dann_steht_nur_ihr_typ_in_der_zeile()
    {
        var fehler = new InvalidOperationException("Passwort Marke-XY steht im Text");
        var eintrag = new LogEvent(Ortszeit, LogEventLevel.Error, fehler, new MessageTemplateParser().Parse("anfrage.fehlgeschlagen pfad={Pfad}"), [new LogEventProperty("Pfad", new ScalarValue("/api/x"))]);

        var text = Schreibe(eintrag);
        var zeile = Lies(text);

        Assert.That(zeile.GetProperty("ausnahme").GetString(), Is.EqualTo("InvalidOperationException"));
        Assert.That(text, Does.Not.Contain("Marke-XY").And.Not.Contain("   at "));
    }

    [Test]
    public void Wenn_die_vorlage_selbst_ein_feld_ausnahme_traegt_dann_steht_es_nur_einmal_in_der_zeile()
    {
        var fehler = new InvalidOperationException("egal");
        var eintrag = new LogEvent(Ortszeit, LogEventLevel.Error, fehler, new MessageTemplateParser().Parse("anfrage.fehlgeschlagen ausnahme={Ausnahme}"), [new LogEventProperty("Ausnahme", new ScalarValue("InvalidOperationException"))]);

        var text = Schreibe(eintrag);

        Assert.That(text.Split("\"ausnahme\"").Length - 1, Is.EqualTo(1));
        Assert.That(Lies(text).GetProperty("ausnahme").GetString(), Is.EqualTo("InvalidOperationException"));
    }

    [Test]
    public void Wenn_ein_feld_wie_ein_hausfeld_heisst_dann_ueberschreibt_es_das_hausfeld_nicht()
    {
        var eintrag = Eintrag(LogEventLevel.Information, "benutzer.gesetzt stufe={Stufe}", ("Stufe", "Lesen"));

        var zeile = Lies(Schreibe(eintrag));

        Assert.That(zeile.GetProperty("stufe").GetString(), Is.EqualTo("Information"));
        Assert.That(zeile.GetProperty("stufe_wert").GetString(), Is.EqualTo("Lesen"));
    }

    [Test]
    public void Wenn_ein_wert_eine_struktur_ist_dann_steht_nur_ihr_text_in_einem_feld()
    {
        var struktur = new StructureValue([new LogEventProperty("Geheim", new ScalarValue("Marke-XY"))], "Eingabe");
        var eintrag = new LogEvent(Ortszeit, LogEventLevel.Information, null, new MessageTemplateParser().Parse("a.b eingabe={Eingabe}"), [new LogEventProperty("Eingabe", struktur)]);

        var zeile = Lies(Schreibe(eintrag));

        Assert.That(zeile.GetProperty("eingabe").ValueKind, Is.EqualTo(JsonValueKind.String));
    }

    private static LogEvent Eintrag(LogEventLevel stufe, string vorlage, params (string Name, object? Wert)[] werte)
    {
        var eigenschaften = werte.Select(wert => new LogEventProperty(wert.Name, new ScalarValue(wert.Wert)));
        return new LogEvent(Ortszeit, stufe, null, new MessageTemplateParser().Parse(vorlage), eigenschaften);
    }

    private static string Schreibe(LogEvent eintrag)
    {
        using var ziel = new StringWriter(CultureInfo.InvariantCulture);
        new Protokollzeilenformat().Format(eintrag, ziel);
        return ziel.ToString();
    }

    private static JsonElement Lies(string text)
    {
        return JsonDocument.Parse(text).RootElement.Clone();
    }
}
