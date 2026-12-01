using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
public sealed class SuperadminNotwegProgrammTests
{
    private const string Marke = "Marke-Notweg-4711";
    private const string Schalter = "--superadmin-passwort";
    private const string Superadmin = "superadmin";

    [Test]
    public async Task Wenn_der_Notweg_gelingt_dann_gilt_nur_das_neue_Passwort_und_Superadmin_Sitzungen_enden()
    {
        await using var lauf = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var ersteSitzung = lauf.CookieDesSuperadmins;
        var zweiteAnmeldung = await lauf.WennSichEinClientAnmeldetAsync(Superadmin, SuperadminFestlegen.Beispielpasswort);
        var zweiteSitzung = SuperadminFestlegen.SitzungscookieAus(zweiteAnmeldung);
        var mi = await lauf.GegebenMiIstAngemeldetAsync();
        var pid = lauf.Instanz.ProzessId;
        Assert.That((await lauf.WerBinIchAsync(ersteSitzung)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WerBinIchAsync(zweiteSitzung)).Status, Is.EqualTo(200));

        var ausgang = await NotwegTreiber.FahreAsync(lauf.Konfiguration, ZweiZeilen(Marke), [Schalter]);

        Assert.That(ausgang.Exitcode, Is.Zero, string.Join(" | ", ausgang.Fehlerausgabe));
        Assert.That(ausgang.Ausgabe, Has.Count.EqualTo(2));
        Assert.That(ausgang.Ausgabe[0], Is.EqualTo("Superadmin-Passwort neu gesetzt · beendete Sitzungen: 2"));
        Assert.That(ausgang.Ausgabe[1], Does.Contain("Anmeldesperre"));
        Assert.That((await lauf.WerBinIchAsync(ersteSitzung)).Status, Is.EqualTo(401));
        Assert.That((await lauf.WerBinIchAsync(zweiteSitzung)).Status, Is.EqualTo(401));
        Assert.That((await lauf.WerBinIchAsync(mi)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Marke)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, SuperadminFestlegen.Beispielpasswort)).Status, Is.EqualTo(401));
        Assert.That(lauf.Instanz.ProzessId, Is.EqualTo(pid));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke);
    }

    [TestCase("ungleich", "stimmen nicht überein")]
    [TestCase("kurz", "12")]
    [TestCase("lang", "128")]
    [TestCase("eine Zeile", "Eingabe")]
    [TestCase("Million", "zu lang")]
    public async Task Wenn_die_Eingabe_abgelehnt_wird_dann_bleiben_Passwort_und_Sitzung(string variante, string grund)
    {
        await using var lauf = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var inhalt = variante switch
        {
            "ungleich" => $"{Marke}\n{Marke}-x\n",
            "kurz" => $"{Marke[..11]}\n{Marke[..11]}\n",
            "lang" => string.Concat(Enumerable.Repeat(Marke, 8)) + "\n",
            "eine Zeile" => $"{Marke}\n",
            "Million" => Marke + new string('x', 1_000_000 - Marke.Length),
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        };
        if (variante == "lang")
        {
            inhalt += inhalt;
        }

        var ausgang = await NotwegTreiber.FahreAsync(lauf.Konfiguration, Encoding.UTF8.GetBytes(inhalt), [Schalter]);

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Some.Contains(grund));
        Assert.That((await lauf.WerBinIchAsync(lauf.CookieDesSuperadmins)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, SuperadminFestlegen.Beispielpasswort)).Status, Is.EqualTo(200));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke[..11]);
    }

    [TestCase("--superadmin-passwort=Marke-Notweg-4711")]
    [TestCase("--Superadmin-Passwort", Marke)]
    [TestCase("--superadmin-passwort", Marke)]
    [TestCase("--superadmin-passwort", "--superadmin-passwort")]
    [TestCase("--superadmin-passwort", "--stammzertifikat", "x.pem")]
    public async Task Wenn_der_Sonderlaufschalter_falsch_gebraucht_wird_dann_ist_der_Lauf_wirkungslos(params string[] argumente)
    {
        await using var lauf = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var ausgang = await NotwegTreiber.FahreAsync(lauf.Konfiguration, ZweiZeilen(Marke), argumente);

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Count.EqualTo(1));
        Assert.That(File.Exists(Path.Combine(lauf.Konfiguration.Ordner, "x.pem")), Is.False);
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, SuperadminFestlegen.Beispielpasswort)).Status, Is.EqualTo(200));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke);
    }

    [TestCase(false, "Instanz zuerst einmal starten")]
    [TestCase(true, "Die Instanz hat noch keinen Superadmin; ihn legt die Einrichtung im Browser an.")]
    public async Task Wenn_die_Voraussetzung_fehlt_dann_benennt_der_Notweg_sie(bool gestartet, string grund)
    {
        await using var db = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(db.Verbindungszeichenfolge, "127.0.0.1", out var port);
        await using var instanz = gestartet ? await Testsprache.Testinstanz.StarteAsync(konfiguration, port, null, null) : null;

        var ausgang = await NotwegTreiber.FahreAsync(konfiguration, ZweiZeilen(Marke), [Schalter]);

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Some.Contains(grund));
        if (!gestartet)
        {
            Assert.That(Directory.Exists(konfiguration.Zertifikatsordner), Is.False);
            Assert.That(Directory.Exists(konfiguration.Logordner), Is.False);
        }
    }

    private static byte[] ZweiZeilen(string passwort) => Encoding.UTF8.GetBytes($"{passwort}\n{passwort}\n");

    private static void PruefeGeheimhaltung(Testkonfiguration konfiguration, NotwegTreiber.Befehlsausgang ausgang, string marke)
    {
        static bool Enthaelt(string text, string gesucht) => text.Contains(gesucht, StringComparison.Ordinal);
        var dateien = Directory.GetFiles(konfiguration.Logordner, "*", SearchOption.AllDirectories);
        Assert.That(ausgang.Ausgabe.Concat(ausgang.Fehlerausgabe).Any(zeile => Enthaelt(zeile, marke)), Is.False);
        Assert.That(dateien.Any(datei => Enthaelt(File.ReadAllText(datei), marke)), Is.False);
        var kontrollpfad = Path.Combine(konfiguration.Logordner, "positivkontrolle.txt");
        File.WriteAllText(kontrollpfad, marke);
        Assert.That(Directory.EnumerateFiles(konfiguration.Logordner, "*", SearchOption.AllDirectories)
            .Any(datei => Enthaelt(File.ReadAllText(datei), marke)), Is.True);
    }
}
