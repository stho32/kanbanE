using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
public class FehlversucheBremsenTests
{
    private const string Mi = AnmeldenUndAbmelden.Mi;
    private const string PasswortVonMi = AnmeldenUndAbmelden.PasswortVonMi;
    private const string Marke = "Kanbane-Marke-7741";

    [Test]
    public async Task Wenn_mi_nach_fuenf_fehlversuchen_mit_dem_richtigen_passwort_anmeldet_dann_429_warten_mit_retry_after_ohne_cookie()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        var vorKontrolle = await bremsen.WennSichEinClientAnmeldetAsync(Mi, PasswortVonMi);
        await bremsen.GegebenFehlversucheAsync(Mi, 5);

        var antwort = await bremsen.WennSichEinClientAnmeldetAsync(Mi, PasswortVonMi);

        var sekunden = FehlversucheBremsen.WartezeitAus(antwort);
        Assert.That(vorKontrolle.Status, Is.EqualTo(200), "Positivkontrolle: dieselbe richtige Anmeldung gelingt ohne die Fehlversuche");
        Assert.That(antwort.Status, Is.EqualTo(429), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"anmeldung.warten\",\"wartezeitSekunden\":{sekunden}}}"));
        Assert.That(sekunden, Is.InRange(1, 30));
        Assert.That(antwort.Kopfzeilen, Does.Contain($"retry-after: {sekunden}").And.Contain("cache-control: no-store"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_gesperrt_ist_dann_meldet_sich_der_superadmin_an_und_sein_vertipper_ergibt_401_statt_429()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        await bremsen.GegebenFehlversucheAsync(Mi, 5);
        var miIstGesperrt = await bremsen.WennSichEinClientAnmeldetAsync(Mi, PasswortVonMi);

        var richtig = await bremsen.WennSichEinClientAnmeldetAsync(FehlversucheBremsen.Superadmin, SuperadminFestlegen.Beispielpasswort);
        var vertippt = await bremsen.WennSichEinClientAnmeldetAsync(FehlversucheBremsen.Superadmin, "korrekt-pferd-43");

        Assert.That(miIstGesperrt.Status, Is.EqualTo(429), "Positivkontrolle: mi ist gesperrt");
        Assert.That(richtig.Status, Is.EqualTo(200), richtig.Inhalt);
        Assert.That(SuperadminFestlegen.SitzungscookieAus(richtig), Is.Not.Null);
        Assert.That(vertippt.Status, Is.EqualTo(401));
        Assert.That(vertippt.Inhalt, Is.EqualTo("{\"fehler\":\"anmeldung.fehlgeschlagen\"}"));
    }

    [Test]
    public async Task Wenn_mi_und_der_unbekannte_name_xy_je_fuenf_fehlversuche_haben_dann_gleicht_die_antwort_fuer_xy_der_fuer_mi()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        var sperrbeginnXy = await bremsen.GegebenFehlversucheMitFensterDesLetztenAsync("xy", 5);
        var sperrbeginnMi = await bremsen.GegebenFehlversucheMitFensterDesLetztenAsync(Mi, 5);
        await bremsen.GegebenSeitDemSperrbeginnVergangenAsync(sperrbeginnXy, TimeSpan.FromSeconds(2));

        var (fuerMi, abfrageMi) = await bremsen.WennSichEinClientMitFensterAnmeldetAsync(Mi, PasswortVonMi);
        var (fuerXy, abfrageXy) = await bremsen.WennSichEinClientMitFensterAnmeldetAsync("xy", PasswortVonMi);

        Assert.That(fuerMi.Status, Is.EqualTo(429), fuerMi.Inhalt);
        Assert.That(fuerXy.Status, Is.EqualTo(429), fuerXy.Inhalt);
        Assert.That(FehlversucheBremsen.OhneDatumUndZahl(fuerXy), Is.EqualTo(FehlversucheBremsen.OhneDatumUndZahl(fuerMi)));
        Assert.That(FehlversucheBremsen.OhneDatumUndZahl(fuerMi), Does.Contain("retry-after: N"), "Positivkontrolle: die Köpfe wurden gelesen");
        Assert.That(FehlversucheBremsen.WartezeitAus(fuerMi), FehlversucheBremsen.WartezeitNachDerErstenSperre(sperrbeginnMi, abfrageMi));
        Assert.That(FehlversucheBremsen.WartezeitAus(fuerXy), FehlversucheBremsen.WartezeitNachDerErstenSperre(sperrbeginnXy, abfrageXy),
            "der unbekannte Name folgt derselben Regel ab seinem eigenen fünften Fehlversuch");
    }

    [Test]
    public async Task Wenn_ein_unbekannter_name_von_15_kib_und_mi_je_fuenf_fehlversuche_haben_dann_gleicht_die_antwort_fuer_den_langen_namen_der_fuer_mi()
    {
        var langerName = new string('x', 15 * 1024);
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        await bremsen.GegebenFehlversucheAsync(Mi, 5);
        await bremsen.GegebenFehlversucheAsync(langerName, 5);

        var fuerMi = await bremsen.WennSichEinClientAnmeldetAsync(Mi, PasswortVonMi);
        var fuerLang = await bremsen.WennSichEinClientAnmeldetAsync(langerName, PasswortVonMi);
        var fuerAnderenLangen = await bremsen.WennSichEinClientAnmeldetAsync(langerName + "y", PasswortVonMi);

        Assert.That(fuerLang.Status, Is.EqualTo(429), fuerLang.Inhalt);
        Assert.That(FehlversucheBremsen.OhneDatumUndZahl(fuerLang), Is.EqualTo(FehlversucheBremsen.OhneDatumUndZahl(fuerMi)));
        Assert.That(fuerMi.Status, Is.EqualTo(429), "Positivkontrolle: mi ist gesperrt");
        Assert.That(fuerAnderenLangen.Status, Is.EqualTo(401), "ein anderer langer Name teilt den Zähler nicht");
    }

    [Test]
    public async Task Wenn_ein_unbekannter_name_sechsmal_versucht_wird_dann_steht_die_sperrzeile_im_protokoll_und_der_name_in_keiner_zeile()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();

        await bremsen.GegebenFehlversucheAsync(Marke, 5);
        var sechster = await bremsen.WennSichEinClientAnmeldetAsync(Marke, FehlversucheBremsen.FalschesPasswort);

        Assert.That(sechster.Status, Is.EqualTo(429));
        Assert.That(await bremsen.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anmeldung.gesperrt" && zeile.Zahl("fehlversuche") == 5 && zeile.Zahl("wartezeitsekunden") == 30, 10), Is.True);
        Assert.That(bremsen.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anmeldung.gesperrt"), Is.EqualTo(1));
        Assert.That(bremsen.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anmeldung.abgewiesen" && zeile.Text("grund") == "anmeldung.warten"), Is.Not.Empty);
        Assert.That(bremsen.AlleGesendetenInhalte, Has.Some.Contain(Marke), "Positivkontrolle: die Marke steht im gesendeten Anfragekörper");
        Assert.That(bremsen.Konsolenausgabe(), Has.None.Contain(Marke));
    }

    [Test]
    public async Task Wenn_die_anmeldung_gesperrt_abweist_dann_steht_genau_eine_zeile_anfrage_abgewiesen_mit_dem_grund_anmeldung_warten()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        await bremsen.GegebenFehlversucheAsync(Mi, 5);

        var gesperrt = await bremsen.WennSichEinClientAnmeldetAsync(Mi, PasswortVonMi);

        Assert.That(gesperrt.Status, Is.EqualTo(429), "Positivkontrolle: die Abweisung ist erfolgt");
        Assert.That(await bremsen.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429, 10), Is.True);
        var zeilen = bremsen.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429).ToArray();
        Assert.That(zeilen, Has.Length.EqualTo(1));
        Assert.That(zeilen[0].Text("grund"), Is.EqualTo("anmeldung.warten"));
    }

    [Test]
    public async Task Wenn_viele_anmeldungen_gleichzeitig_auf_einen_pruefplatz_warten_dann_503_ueberlastet_und_deren_versuch_zaehlt_nicht()
    {
        var einPlatz = new Dictionary<string, string> { ["DOTNET_PROCESSOR_COUNT"] = "2" };
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync(einPlatz);
        var namen = Enumerable.Range(1, 40).Select(nummer => $"flut-{nummer:00}").ToArray();

        var antworten = await bremsen.WennGleichzeitigAnmeldungenMitFalschemPasswortKommenAsync(namen);

        var ueberlastet = antworten.Where(versuch => versuch.Antwort.Status == 503).ToArray();
        var geprueft = antworten.Where(versuch => versuch.Antwort.Status == 401).ToArray();
        Assert.That(geprueft, Is.Not.Empty, "Positivkontrolle: der erste Versuch bekam den Platz und wurde geprüft");
        Assert.That(ueberlastet, Is.Not.Empty);
        Assert.That(ueberlastet.Length + geprueft.Length, Is.EqualTo(namen.Length));
        Assert.That(ueberlastet.Select(versuch => versuch.Antwort.Inhalt).Distinct(), Is.EqualTo(new[] { "{\"fehler\":\"anmeldung.ueberlastet\"}" }));
        Assert.That(ueberlastet.All(versuch => versuch.Antwort.Kopfzeilen.Contains("retry-after: 1")), Is.True);
        Assert.That(ueberlastet.All(versuch => versuch.Antwort.GesetzteCookies.Length == 0), Is.True);

        var abgewiesen = ueberlastet[0].Anmeldename;
        await bremsen.GegebenFehlversucheAsync(abgewiesen, 5);
        var sechster = await bremsen.WennSichEinClientAnmeldetAsync(abgewiesen, FehlversucheBremsen.FalschesPasswort);
        Assert.That(sechster.Status, Is.EqualTo(429), "erst nach 5 geprüften Versuchen, die abgewiesene Anmeldung zählte nicht mit");

        Assert.That(await bremsen.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429, 10), Is.True);
        var abgewiesenImProtokoll = bremsen.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 503).ToArray();
        Assert.That(abgewiesenImProtokoll, Has.Length.EqualTo(ueberlastet.Length), "je 503 genau eine Zeile anfrage.abgewiesen");
        Assert.That(abgewiesenImProtokoll.Select(zeile => zeile.Text("grund")).Distinct(), Is.EqualTo(new[] { "anmeldung.ueberlastet" }));
    }
}
