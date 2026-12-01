using System.Net;
using System.Net.Sockets;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
public sealed class SuperadminNotwegProgrammTests
{
    private const string Marke = "Marke-Notweg-4711";
    private const string Hashformat = "pbkdf2-sha512$";
    private const string Superadmin = "superadmin";
    private const string Alt = NotwegSzenario.AltesPasswort;

    [Test]
    public async Task Wenn_der_Notweg_gelingt_dann_gilt_nur_das_neue_Passwort_und_Superadmin_Sitzungen_enden()
    {
        await using var lauf = await NotwegSzenario.GegebenEingerichtetAsync();
        var ersteSitzung = lauf.CookieDesSuperadmins;
        var zweiteAnmeldung = await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Alt);
        var zweiteSitzung = SuperadminFestlegen.SitzungscookieAus(zweiteAnmeldung);
        var mi = await lauf.GegebenMiIstAngemeldetAsync();
        var pid = lauf.Instanz.ProzessId;
        Assert.That((await lauf.WerBinIchAsync(ersteSitzung)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WerBinIchAsync(zweiteSitzung)).Status, Is.EqualTo(200));

        var vorher = await NotwegTreiber.LiesZustandAsync(lauf.TestdatenbankVerbindung);
        var ausgang = await NotwegSzenario.WennDoppeltEingegebenAsync(lauf, Marke);

        Assert.That(ausgang.Exitcode, Is.Zero, string.Join(" | ", ausgang.Fehlerausgabe));
        Assert.That(ausgang.Ausgabe, Has.Count.EqualTo(2));
        Assert.That(ausgang.Ausgabe[0], Is.EqualTo("Superadmin-Passwort neu gesetzt · beendete Sitzungen: 2"));
        Assert.That(ausgang.Ausgabe[1], Does.Contain("Anmeldesperre"));
        Assert.That((await lauf.WerBinIchAsync(ersteSitzung)).Status, Is.EqualTo(401));
        Assert.That((await lauf.WerBinIchAsync(zweiteSitzung)).Status, Is.EqualTo(401));
        Assert.That((await lauf.WerBinIchAsync(mi)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Marke)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Alt)).Status, Is.EqualTo(401));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync("mi", AnmeldenUndAbmelden.PasswortVonMi)).Status, Is.EqualTo(200));
        Assert.That(lauf.Instanz.ProzessId, Is.EqualTo(pid));
        var nachher = await NotwegTreiber.LiesZustandAsync(lauf.TestdatenbankVerbindung);
        Assert.That(nachher.Hash, Is.Not.EqualTo(vorher.Hash));
        var historie = await NotwegTreiber.LiesHistorieAsync(lauf.TestdatenbankVerbindung);
        Assert.That(historie, Has.Count.EqualTo(1));
        Assert.That(historie.Single(), Does.Contain("benutzer.passwort-notweg").And.Contain("\"beendeteSitzungen\":2")
            .And.Not.Contain(Marke).And.Not.Contain(Alt).And.Not.Contain(nachher.Hash).And.Not.Contain(vorher.Hash));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke, Alt, nachher.Hash, vorher.Hash);
    }

    [TestCase("ungleich", "stimmen nicht überein")]
    [TestCase("kurz", "12")]
    [TestCase("lang", "128")]
    [TestCase("eine Zeile", "Eingabe")]
    [TestCase("4097", "zu lang")]
    [TestCase("Million", "zu lang")]
    public async Task Wenn_die_Eingabe_abgelehnt_wird_dann_bleiben_Passwort_und_Sitzung(string variante, string grund)
    {
        await using var lauf = await NotwegSzenario.GegebenEingerichtetAsync();
        var inhalt = variante switch
        {
            "ungleich" => $"{Marke}\n{Marke}-x\n",
            "kurz" => $"{Marke[..11]}\n{Marke[..11]}\n",
            "lang" => string.Concat(Enumerable.Repeat(Marke, 8)) + "\n",
            "eine Zeile" => $"{Marke}\n",
            "4097" => Marke + new string('x', 4097 - Marke.Length) + "\n",
            "Million" => Marke + new string('x', 1_000_000 - Marke.Length),
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        };
        if (variante == "lang")
        {
            inhalt += inhalt;
        }

        var vorher = await NotwegTreiber.LiesZustandAsync(lauf.TestdatenbankVerbindung);
        var ausgang = await NotwegSzenario.WennEingabeAsync(lauf.Konfiguration, inhalt);

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Some.Contains(grund));
        Assert.That(await NotwegTreiber.LiesZustandAsync(lauf.TestdatenbankVerbindung), Is.EqualTo(vorher));
        Assert.That((await lauf.WerBinIchAsync(lauf.CookieDesSuperadmins)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Alt)).Status, Is.EqualTo(200));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke[..11]);
    }

    [TestCase("--superadmin-passwort=Marke-Notweg-4711")]
    [TestCase("--Superadmin-Passwort", Marke)]
    [TestCase("--superadmin-passwort", Marke)]
    [TestCase("--superadmin-passwort", "--superadmin-passwort")]
    [TestCase("--superadmin-passwort", "--stammzertifikat", "x.pem")]
    public async Task Wenn_der_Sonderlaufschalter_falsch_gebraucht_wird_dann_ist_der_Lauf_wirkungslos(params string[] argumente)
    {
        await using var lauf = await NotwegSzenario.GegebenEingerichtetAsync();
        var vorher = await NotwegTreiber.LiesZustandAsync(lauf.TestdatenbankVerbindung);
        var dateienVorher = Directory.GetFiles(lauf.Konfiguration.Ordner, "*", SearchOption.AllDirectories);

        var ausgang = await NotwegSzenario.WennOhneGeschlosseneEingabeAufgerufenAsync(lauf, argumente);

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Count.EqualTo(1));
        Assert.That(ausgang.Ausgabe, Has.None.Contains("migration.eingespielt").And.None.Contains("start.bereit"));
        Assert.That(File.Exists(Path.Combine(lauf.Konfiguration.Ordner, "x.pem")), Is.False);
        Assert.That(Directory.GetFiles(lauf.Konfiguration.Ordner, "*", SearchOption.AllDirectories), Is.EquivalentTo(dateienVorher));
        Assert.That(await NotwegTreiber.LiesZustandAsync(lauf.TestdatenbankVerbindung), Is.EqualTo(vorher));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Alt)).Status, Is.EqualTo(200));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke);
    }

    [TestCase(false, "Instanz zuerst einmal starten")]
    [TestCase(true, "Die Instanz hat noch keinen Superadmin; ihn legt die Einrichtung im Browser an.")]
    public async Task Wenn_die_Voraussetzung_fehlt_dann_benennt_der_Notweg_sie(bool gestartet, string grund)
    {
        await using var db = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(db.Verbindungszeichenfolge, "127.0.0.1", out var port);
        if (gestartet)
        {
            await using var instanz = await Testsprache.Testinstanz.StarteAsync(konfiguration, port, null, null);
            await PruefeFehlendeVoraussetzungAsync(db, konfiguration, grund);
            Assert.That(await Datenbankleser.AnzahlSuperadminsAsync(db.Verbindungszeichenfolge), Is.Zero);
            Assert.That(await NotwegTreiber.LiesHistorieAsync(db.Verbindungszeichenfolge), Is.Empty);
            return;
        }

        await PruefeFehlendeVoraussetzungAsync(db, konfiguration, grund);
        Assert.That(Directory.Exists(konfiguration.Zertifikatsordner), Is.False);
        Assert.That(Directory.Exists(konfiguration.Logordner), Is.False);
    }

    [Test]
    public async Task Wenn_nur_die_Historientabelle_fehlt_dann_bleiben_Sitzung_und_altes_Passwort_gueltig()
    {
        await using var lauf = await NotwegSzenario.GegebenEingerichtetAsync();
        var verbindung = lauf.TestdatenbankVerbindung;
        var vorher = await NotwegTreiber.LiesZustandAsync(verbindung);
        await NotwegTreiber.EntferneHistorientabelleAsync(verbindung);
        var tabellen = await StartfehlerDatenbank.ZaehleTabellenAsync(verbindung);

        var ausgang = await NotwegSzenario.WennDoppeltEingegebenAsync(lauf, Marke);

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Some.Contains("Instanz zuerst einmal starten"));
        Assert.That(await StartfehlerDatenbank.ZaehleTabellenAsync(verbindung), Is.EqualTo(tabellen));
        Assert.That(await Datenbankleser.PasswortHashDesSuperadminsAsync(verbindung), Is.EqualTo(vorher.Hash));
        Assert.That(await Datenbankleser.AnzahlSitzungenAsync(verbindung), Is.EqualTo(vorher.Sitzungen));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Alt)).Status, Is.EqualTo(200));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke);
    }

    [Test]
    public async Task Wenn_die_Datenbank_nicht_erreichbar_ist_dann_wird_der_Notweg_mit_5_abgewiesen()
    {
        using var reserviert = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        reserviert.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var nichtLauschend = (IPEndPoint)reserviert.LocalEndPoint!;
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(
            $"Server=127.0.0.1,{nichtLauschend.Port};Database=kanbanE_Test_{Guid.NewGuid():N};Connect Timeout=1",
            "127.0.0.1", out var webPort);

        var ausgang = await NotwegSzenario.WennEingabeAsync(konfiguration, $"{Marke}\n{Marke}\n");

        Assert.That(ausgang.Exitcode, Is.EqualTo(5));
        Assert.That(ausgang.Fehlerausgabe, Has.Some.Contains("Datenbank nicht erreichbar"));
        PruefeAusgaben(ausgang, [Marke, Hashformat]);
        Assert.That(FreierPort.IstErreichbar(webPort), Is.False);
        Assert.That(Directory.Exists(konfiguration.Zertifikatsordner), Is.False);
        Assert.That(Directory.Exists(konfiguration.Logordner), Is.False);
    }

    [TestCase("", "neues-passwort-2026")]
    [TestCase("", "Grüße-Straße-2026 ")]
    [TestCase("\uFEFF", "Grüße-Straße-2026 ")]
    public async Task Wenn_die_Umgebung_ein_Passwort_vorgibt_dann_gilt_nur_UTF8_aus_der_Standardeingabe(string bom, string stdin)
    {
        await using var lauf = await NotwegSzenario.GegebenEingerichtetAsync();
        await lauf.WennSichEinClientAbmeldetAsync(lauf.CookieDesSuperadmins);
        var umgebung = new Dictionary<string, string>
        {
            ["KANBANE_SUPERADMIN_PASSWORT"] = Marke,
            ["KANBANE_SUPERADMIN-PASSWORT"] = Marke,
            ["KANBANE_SUPERADMINPASSWORT"] = Marke
        };

        var ausgang = await NotwegSzenario.WennEingabeAsync(lauf.Konfiguration, $"{bom}{stdin}\r\n{stdin}", umgebung);

        Assert.That(ausgang.Exitcode, Is.Zero, string.Join(" | ", ausgang.Fehlerausgabe));
        Assert.That(ausgang.Ausgabe, Does.Contain("Superadmin-Passwort neu gesetzt · beendete Sitzungen: 0"));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, stdin)).Status, Is.EqualTo(200));
        Assert.That((await lauf.WennSichEinClientAnmeldetAsync(Superadmin, Marke)).Status, Is.EqualTo(401));
        PruefeGeheimhaltung(lauf.Konfiguration, ausgang, Marke, stdin);
    }

    private static async Task PruefeFehlendeVoraussetzungAsync(Testdatenbank db, Testkonfiguration konfiguration, string grund)
    {
        var tabellen = await StartfehlerDatenbank.ZaehleTabellenAsync(db.Verbindungszeichenfolge);
        var ausgang = await NotwegSzenario.WennEingabeAsync(konfiguration, $"{Marke}\n{Marke}\n");

        Assert.That(ausgang.Exitcode, Is.EqualTo(2));
        Assert.That(ausgang.Fehlerausgabe, Has.Some.Contains(grund));
        PruefeAusgaben(ausgang, [Marke, Hashformat]);
        Assert.That(await StartfehlerDatenbank.ZaehleTabellenAsync(db.Verbindungszeichenfolge), Is.EqualTo(tabellen));
    }

    private static void PruefeAusgaben(NotwegTreiber.Befehlsausgang ausgang, string[] geheimnisse)
    {
        foreach (var geheimnis in geheimnisse)
        {
            Assert.That(ausgang.Ausgabe.Concat(ausgang.Fehlerausgabe).Any(zeile => zeile.Contains(geheimnis, StringComparison.Ordinal)),
                Is.False, "Keine Passworteingabe und kein Hash auf der Konsole.");
        }
    }

    private static void PruefeGeheimhaltung(Testkonfiguration konfiguration, NotwegTreiber.Befehlsausgang ausgang,
        string marke, params string[] weitere)
    {
        string[] geheimnisse = [marke, Hashformat, .. weitere];
        PruefeAusgaben(ausgang, geheimnisse);

        var dateien = Directory.GetFiles(konfiguration.Logordner, "*", SearchOption.AllDirectories);
        var dateitexte = dateien.Select(File.ReadAllText).ToArray();
        foreach (var geheimnis in geheimnisse)
        {
            Assert.That(Enthalten(dateitexte, geheimnis), Is.False, "Keine Passworteingabe und kein Hash in den Protokolldateien.");
        }

        var kontrollpfad = Path.Combine(konfiguration.Logordner, "positivkontrolle.txt");
        File.WriteAllText(kontrollpfad, marke);
        var mitKontrolle = Directory.EnumerateFiles(konfiguration.Logordner, "*", SearchOption.AllDirectories).Select(File.ReadAllText);
        Assert.That(Enthalten(mitKontrolle, marke), Is.True);
    }

    private static bool Enthalten(IEnumerable<string> texte, string gesucht) =>
        texte.Any(text => text.Contains(gesucht, StringComparison.Ordinal));
}
