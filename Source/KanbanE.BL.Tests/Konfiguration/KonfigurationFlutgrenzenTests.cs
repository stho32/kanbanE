using KanbanE.BL.Konfiguration;
using KanbanE.BL.Start;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Tests.Konfiguration;

// R00161 (I0047, B1684, B1691): die drei Grenzen der Flut sind nur beim Start setzbar; ungültig verweigert den Start, es gibt keinen Wert „aus“
// (Angriffsmatrix-I0047 E1–E6). Muster: der Herzschlag.
[TestFixture]
public sealed class KonfigurationFlutgrenzenTests
{
    private static readonly string Konfigurationspfad = Path.Combine(Path.GetTempPath(), "kanbanE-konfig", "kanbanE.json");

    [Test]
    public void Wenn_keine_der_drei_Einstellungen_angegeben_ist_dann_gelten_zwanzig_zehn_und_sieben()
    {
        var konfiguration = Lies();

        Assert.That((konfiguration.KeyAnfragenJeSekunde, konfiguration.BenutzerStroeme, konfiguration.BenutzerKeyStroeme), Is.EqualTo((20, 10, 7)));
    }

    [TestCase("1", 1)]
    [TestCase("20", 20)]
    [TestCase("020", 20)]
    [TestCase("1000", 1000)]
    public void Wenn_key_anfragen_je_sekunde_in_der_Spanne_liegt_dann_wird_er_genommen(string wert, int erwartet)
    {
        Assert.That(Lies(("key-anfragen-je-sekunde", wert)).KeyAnfragenJeSekunde, Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("20.5")]
    [TestCase("20,5")]
    [TestCase("1e1")]
    [TestCase("True")]
    [TestCase("1001")]
    [TestCase("2147483648")]
    [TestCase(" 20")]
    [TestCase("20 ")]
    [TestCase("+20")]
    [TestCase("٢٠")]
    [TestCase("abc")]
    [TestCase("Infinity")]
    public void Wenn_key_anfragen_je_sekunde_ausserhalb_der_Spanne_oder_keine_ganze_Zahl_ist_dann_scheitert_der_Start_und_nennt_den_Schluessel(string wert)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Lies(("key-anfragen-je-sekunde", wert)));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("key-anfragen-je-sekunde").And.Contain("zwischen 1 und 1000"));
    }

    [Test]
    public void Wenn_key_anfragen_je_sekunde_eine_Liste_ist_dann_scheitert_der_Start()
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Lies(("key-anfragen-je-sekunde:0", "20")));

        Assert.That(fehler.Message, Does.Contain("key-anfragen-je-sekunde"));
    }

    [TestCase("1", 1)]
    [TestCase("100", 100)]
    [TestCase("010", 10)]
    public void Wenn_benutzer_stroeme_in_der_Spanne_liegt_dann_wird_er_genommen(string wert, int erwartet)
    {
        Assert.That(Lies(("benutzer-stroeme", wert), ("benutzer-key-stroeme", "1")).BenutzerStroeme, Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("10.5")]
    [TestCase("1e1")]
    [TestCase("True")]
    [TestCase("101")]
    [TestCase("2147483648")]
    [TestCase(" 10")]
    public void Wenn_benutzer_stroeme_ausserhalb_der_Spanne_ist_dann_scheitert_der_Start_und_nennt_den_Schluessel(string wert)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Lies(("benutzer-stroeme", wert), ("benutzer-key-stroeme", "1")));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("benutzer-stroeme").And.Contain("zwischen 1 und 100"));
    }

    [TestCase("1", 1)]
    [TestCase("10", 10)]
    [TestCase("007", 7)]
    public void Wenn_benutzer_key_stroeme_bei_Gesamt_zehn_in_der_Spanne_liegt_dann_wird_er_genommen(string wert, int erwartet)
    {
        Assert.That(Lies(("benutzer-key-stroeme", wert)).BenutzerKeyStroeme, Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("7.5")]
    [TestCase("True")]
    [TestCase("11")]
    [TestCase("101")]
    [TestCase("2147483648")]
    public void Wenn_benutzer_key_stroeme_ausserhalb_der_Spanne_ist_dann_scheitert_der_Start_und_nennt_den_Schluessel(string wert)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Lies(("benutzer-key-stroeme", wert)));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("benutzer-key-stroeme"));
    }

    [Test]
    public void Wenn_benutzer_stroeme_unter_dem_Standard_der_Key_Grenze_liegt_dann_scheitert_der_Start_und_nennt_beide_Schluessel()
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Lies(("benutzer-stroeme", "5")));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("benutzer-stroeme").And.Contain("benutzer-key-stroeme"));
    }

    [Test]
    public void Wenn_benutzer_stroeme_und_benutzer_key_stroeme_zusammenpassen_dann_startet_die_Konfiguration_mit_beiden_Werten()
    {
        var konfiguration = Lies(("benutzer-stroeme", "3"), ("benutzer-key-stroeme", "2"));

        Assert.That((konfiguration.BenutzerStroeme, konfiguration.BenutzerKeyStroeme), Is.EqualTo((3, 2)));
    }

    [Test]
    public void Wenn_die_Kopplung_nur_ueber_alle_Quellen_zusammen_verletzt_ist_dann_scheitert_der_Start()
    {
        var datei = Dictionary(("benutzer-stroeme", "7"));
        var umgebung = new Dictionary<string, string?> { ["KANBANE_BENUTZER-STROEME"] = "5" };
        var zusammen = new ConfigurationBuilder()
            .AddInMemoryCollection(Grundwerte())
            .AddInMemoryCollection(datei)
            .AddInMemoryCollection(umgebung.ToDictionary(eintrag => eintrag.Key["KANBANE_".Length..], eintrag => eintrag.Value))
            .Build();

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(zusammen, Konfigurationspfad));

        Assert.That(fehler.Message, Does.Contain("benutzer-stroeme").And.Contain("benutzer-key-stroeme"), "Datei 7 + Umgebung 5: der Standard 7 der Key-Grenze liegt über 5");
    }

    [Test]
    public void Wenn_benutzer_key_stroeme_aus_der_Befehlszeile_ueber_der_Gesamtgrenze_liegt_dann_scheitert_der_Start()
    {
        var quelle = new ConfigurationBuilder()
            .AddInMemoryCollection(Grundwerte())
            .AddCommandLine(["--benutzer-key-stroeme=11"])
            .Build();

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(quelle, Konfigurationspfad));

        Assert.That(fehler.Message, Does.Contain("benutzer-key-stroeme"));
    }

    [Test]
    public void Wenn_ein_Wert_null_ist_dann_gilt_der_Standard()
    {
        var konfiguration = Lies(("key-anfragen-je-sekunde", null), ("benutzer-stroeme", null), ("benutzer-key-stroeme", null));

        Assert.That((konfiguration.KeyAnfragenJeSekunde, konfiguration.BenutzerStroeme, konfiguration.BenutzerKeyStroeme), Is.EqualTo((20, 10, 7)));
    }

    [Test]
    public void Wenn_der_Schluesselname_einen_Tippfehler_hat_dann_gilt_der_Standard_und_die_Konfiguration_zeigt_ihn_fuer_die_Startzeile()
    {
        var konfiguration = Lies(("key-anfragen-je-sekund", "3"));

        Assert.That(konfiguration.KeyAnfragenJeSekunde, Is.EqualTo(20));
        Assert.That(konfiguration.Flutzeile, Is.EqualTo("flut.grenzen key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7"));
    }

    [Test]
    public void Wenn_die_Werte_gesetzt_sind_dann_nennt_die_Flutzeile_die_wirksamen_Werte()
    {
        var konfiguration = Lies(("key-anfragen-je-sekunde", "3"), ("benutzer-stroeme", "4"), ("benutzer-key-stroeme", "2"));

        Assert.That(konfiguration.Flutzeile, Is.EqualTo("flut.grenzen key_anfragen_je_sekunde=3 benutzer_stroeme=4 benutzer_key_stroeme=2"));
    }

    private static KanbanE.BL.Konfiguration.Konfiguration Lies(params (string Schluessel, string? Wert)[] eintraege)
    {
        var quelle = new ConfigurationBuilder().AddInMemoryCollection(Grundwerte()).AddInMemoryCollection(Dictionary(eintraege)).Build();
        return new KonfigurationLeser().Lies(quelle, Konfigurationspfad);
    }

    private static Dictionary<string, string?> Dictionary(params (string Schluessel, string? Wert)[] eintraege) =>
        eintraege.ToDictionary(eintrag => eintrag.Schluessel, eintrag => eintrag.Wert);

    private static Dictionary<string, string?> Grundwerte() => new() { ["datenbank"] = "Server=x", ["port"] = "8080" };
}
