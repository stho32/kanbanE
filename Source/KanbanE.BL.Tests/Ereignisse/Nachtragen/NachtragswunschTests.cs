using System.Globalization;
using System.Text.Json;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Tests.Ereignisse.Nachtragen;

// F0070 B1140, Angriffsmatrix I0041 C1–C8: eine Lesart für das Feld `zeitpunkt`; Tabelle ohne Datenbank und ohne Uhr.
[TestFixture]
public sealed class NachtragswunschTests
{
    private static readonly object[] GueltigeWerte =
    [
        new object[] { "2026-03-01T09:00:00+01:00", "2026-03-01T08:00:00.0000000+00:00" },
        new object[] { "2026-03-01T08:00:00Z", "2026-03-01T08:00:00.0000000+00:00" },
        new object[] { "2026-03-01T08:00:00.1Z", "2026-03-01T08:00:00.1000000+00:00" },
        new object[] { "2026-03-01T08:00:00.1234567Z", "2026-03-01T08:00:00.1234567+00:00" },
        new object[] { "2026-03-01T08:00:00.12Z", "2026-03-01T08:00:00.1200000+00:00" },
        new object[] { "2026-03-01T08:00:00+00:00", "2026-03-01T08:00:00.0000000+00:00" },
        new object[] { "2026-03-01T08:00:00-00:00", "2026-03-01T08:00:00.0000000+00:00" },
        new object[] { "2026-03-01T22:00:00+14:00", "2026-03-01T08:00:00.0000000+00:00" },
        new object[] { "2026-03-01T06:00:00-14:00", "2026-03-01T20:00:00.0000000+00:00" },
        new object[] { "2026-03-01T13:30:00+05:30", "2026-03-01T08:00:00.0000000+00:00" },
        new object[] { "2024-02-29T08:00:00Z", "2024-02-29T08:00:00.0000000+00:00" }
    ];

    private static readonly string[] UngueltigeWerte =
    [
        "2026-03-01T09:00:00",
        "2026-03-01",
        " 2026-03-01T08:00:00Z",
        "2026-03-01T08:00:00Z ",
        "\t2026-03-01T08:00:00Z",
        "\u00a02026-03-01T08:00:00Z",
        "2026-03-01T08:59:60Z",
        "2026-03-01T08:00:00+14:01",
        "2026-03-01T08:00:00-14:01",
        "2026-03-01T08:00:00.12345678Z",
        "2026-03-01t08:00:00Z",
        "2026-03-01T08:00:00z",
        "2026-03-01t08:00:00z",
        "2026-03-01 08:00:00Z",
        "2026-03-01T08:00:00+0100",
        "2026-03-01T08:00:00+01",
        "2026-03-01T08:00:00+1:00",
        "2026-03-01T24:00:00Z",
        "2026-02-29T08:00:00Z",
        "2026-02-30T08:00:00Z",
        "2026-13-01T08:00:00Z",
        "2026-3-1T8:0:0Z",
        "+02026-03-01T08:00:00Z",
        "2026-03-01T08:00:00,5Z",
        "2026-03-01T08:00:00Z+01:00",
        "2026-W09-7T08:00:00Z",
        "2026-060T08:00:00Z",
        "٢٠٢٦-٠٣-٠١T٠٨:٠٠:٠٠Z",
        "２０２６-０３-０１T０８:００:００Z",
        "2026-03-01T08:00:00Z\0",
        "2026-03-01T08:00:00Z\n",
        "9999-12-31T23:59:59-14:00",
        "0001-01-01T00:00:00+14:00",
        "",
        new string('9', 41),
        new string('a', 16 * 1024)
    ];

    [TestCaseSource(nameof(GueltigeWerte))]
    public void Wenn_der_Wert_eine_feste_Form_hat_dann_ist_der_Wunsch_der_UTC_Zeitpunkt(string wert, string erwartetUtc)
    {
        var lesung = Lies($$"""{"zeitpunkt":"{{wert}}"}""");

        var gelesen = lesung as Nachtragslesung.Gelesen;
        Assert.That(gelesen, Is.Not.Null, wert);
        Assert.That(gelesen!.Wunsch.Zeitpunkt, Is.EqualTo(DateTimeOffset.Parse(erwartetUtc, CultureInfo.InvariantCulture)));
        Assert.That(gelesen.Wunsch.Zeitpunkt.Offset, Is.EqualTo(TimeSpan.Zero));
    }

    [TestCaseSource(nameof(UngueltigeWerte))]
    public void Wenn_der_Wert_nicht_zu_einer_festen_Form_passt_dann_ist_er_ungueltig(string wert)
    {
        var lesung = Lies(Koerper(wert));

        Assert.That(lesung, Is.TypeOf<Nachtragslesung.Ungueltig>(), wert.Length > 60 ? "langer Wert" : wert);
    }

    [TestCase("5")]
    [TestCase("true")]
    [TestCase("false")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("1.5")]
    [TestCase("\"\"")]
    public void Wenn_der_Wert_kein_Text_mit_Zeitpunkt_ist_dann_ist_er_ungueltig(string json)
    {
        Assert.That(Lies("{\"zeitpunkt\":" + json + "}"), Is.TypeOf<Nachtragslesung.Ungueltig>());
    }

    [TestCase("{}")]
    [TestCase("{\"titel\":\"a\"}")]
    [TestCase("{\"zeitpunkt\":null}")]
    [TestCase("{\"zeitpunkt\":null,\"titel\":\"a\"}")]
    public void Wenn_das_Feld_fehlt_oder_null_ist_dann_gibt_es_keinen_Wunsch(string koerper)
    {
        Assert.That(Lies(koerper), Is.TypeOf<Nachtragslesung.KeinWunsch>());
    }

    [TestCase("{\"zeitpunkt\":\"2026-03-01T08:00:00Z\",\"zeitpunkt\":null}")]
    [TestCase("{\"zeitpunkt\":null,\"zeitpunkt\":\"2026-03-01T08:00:00Z\"}")]
    [TestCase("{\"zeitpunkt\":\"2026-03-01T08:00:00Z\",\"zeitpunkt\":\"2026-03-02T08:00:00Z\"}")]
    [TestCase("{\"zeitpunkt\":\"2026-03-01T08:00:00Z\",\"zeitpunkt\":\"2026-03-01T08:00:00Z\"}")]
    [TestCase("{\"zeitpunkt\":null,\"zeitpunkt\":null}")]
    [TestCase("{\"zeitpunkt\":\"2026-03-01T08:00:00Z\",\"\\u007aeitpunkt\":null}")]
    public void Wenn_der_Schluessel_doppelt_vorkommt_dann_ist_er_ungueltig_und_nie_der_letzte_gewinnt(string koerper)
    {
        Assert.That(Lies(koerper), Is.TypeOf<Nachtragslesung.Ungueltig>());
    }

    [TestCase("Zeitpunkt")]
    [TestCase("ZEITPUNKT")]
    [TestCase("zeitPunkt")]
    public void Wenn_der_Name_nur_in_der_Schreibweise_abweicht_dann_ist_er_mit_jedem_Wert_ungueltig(string name)
    {
        Assert.That(Lies("{\"" + name + "\":\"2026-03-01T08:00:00Z\"}"), Is.TypeOf<Nachtragslesung.Ungueltig>());
        Assert.That(Lies("{\"" + name + "\":null}"), Is.TypeOf<Nachtragslesung.Ungueltig>());
        Assert.That(Lies("{\"" + name + "\":5}"), Is.TypeOf<Nachtragslesung.Ungueltig>());
    }

    [Test]
    public void Wenn_der_Name_Leerraum_oder_ein_unsichtbares_Zeichen_traegt_dann_ist_er_ein_unbekanntes_Feld()
    {
        Assert.That(Lies("{\"zeitpunkt \":\"2026-03-01T09:00:00\"}"), Is.TypeOf<Nachtragslesung.KeinWunsch>());
        Assert.That(Lies("{\"zeitpunkt\u200b\":\"x\"}"), Is.TypeOf<Nachtragslesung.KeinWunsch>());
    }

    [Test]
    public void Wenn_der_Name_oder_der_Wert_maskiert_ist_dann_gilt_der_entmaskierte_Text()
    {
        var name = Lies("{\"\\u007aeitpunkt\":\"2026-03-01T08:00:00Z\"}");
        var wert = Lies("{\"zeitpunkt\":\"2026-03-01T08:00:00\\u005a\"}");

        Assert.That(name, Is.TypeOf<Nachtragslesung.Gelesen>());
        Assert.That(wert, Is.TypeOf<Nachtragslesung.Gelesen>());
    }

    [TestCase("de-DE")]
    [TestCase("en-US")]
    [TestCase("th-TH")]
    [TestCase("ar-SA")]
    [TestCase("fa-IR")]
    [TestCase("tr-TR")]
    public void Wenn_die_Kultur_wechselt_dann_bleibt_das_Ergebnis_der_Tabellen_gleich(string kultur)
    {
        var vorher = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(kultur);
        try
        {
            var gueltige = GueltigeWerte.Cast<object[]>().Select(zeile => Lies($$"""{"zeitpunkt":"{{zeile[0]}}"}""")).ToList();
            var ungueltige = UngueltigeWerte.Select(wert => Lies(Koerper(wert))).ToList();
            var gross = Lies("{\"ZEITPUNKT\":\"2026-03-01T08:00:00Z\"}");

            Assert.That(gueltige, Is.All.TypeOf<Nachtragslesung.Gelesen>());
            Assert.That(ungueltige, Is.All.TypeOf<Nachtragslesung.Ungueltig>());
            Assert.That(gross, Is.TypeOf<Nachtragslesung.Ungueltig>(), "tr-TR darf Groß- und Kleinschreibung des Namens nicht verwechseln");
            Assert.That(((Nachtragslesung.Gelesen)gueltige[0]).Wunsch.Zeitpunkt,
                Is.EqualTo(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero)));
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    private static string Koerper(string wert) => JsonSerializer.Serialize(new Dictionary<string, string> { ["zeitpunkt"] = wert });

    private static Nachtragslesung Lies(string koerper)
    {
        using var dokument = JsonDocument.Parse(koerper);
        return Nachtragswunsch.Lies(dokument.RootElement);
    }
}
