using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

[TestFixture]
[Category("Akzeptanz")]
public class BenutzerSuchenApiTests
{
    [Test]
    public async Task Wenn_Mueller_ohne_Akzent_gesucht_wird_dann_finden_Benutzersuche_und_Benutzerliste_Jana()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenDieBenutzerAsync(new Verzeichniseintrag("jm", "Jana Müller", "jmueller"));

        var suche = await verwaltung.WennMiSuchtAsync("?q=muller");
        var liste = await verwaltung.WennDerSuperadminDieListeLiestAsync("?q=MULLER");

        Assert.That((suche.Status, liste.Status), Is.EqualTo((200, 200)));
        Assert.That(Kuerzel(suche), Is.EqualTo(new[] { "jm" }));
        Assert.That(BenutzerverwaltungApi.Eintraege(liste).Select(eintrag => eintrag["kuerzel"]), Is.EqualTo(new[] { "jm" }));
    }

    [Test]
    public async Task Wenn_mi_oder_der_superadmin_nach_j_und_ma_suchen_dann_kuerzel_praefix_oder_name_nach_name_mit_gleichem_kuerzel_zuerst()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);

        var j = await verwaltung.WennMiSuchtAsync("?q=j");
        var jAlsSuperadmin = await verwaltung.WennDerSuperadminSuchtAsync("?q=j");
        var jbGross = await verwaltung.WennMiSuchtAsync("?q=JB");
        var ma = await verwaltung.WennMiSuchtAsync("?q=ma");
        var maGross = await verwaltung.WennMiSuchtAsync("?q=MA");

        Assert.That((j.Status, jAlsSuperadmin.Status), Is.EqualTo((200, 200)), j.Inhalt);
        Assert.That(BenutzerverwaltungApi.Feldnamen(j), Is.EqualTo(new[] { "treffer", "mehr" }));
        Assert.That(BenutzerverwaltungApi.Treffer(j).Select(treffer => (treffer["kuerzel"], treffer["name"])),
            Is.EqualTo(new[] { ("jb", "Jonas Bauer"), ("jk", "Julia Kern"), ("ma", "Maja Roth") }));
        Assert.That(BenutzerverwaltungApi.Wahrheitswert(j, "mehr"), Is.False);
        Assert.That(jAlsSuperadmin.Inhalt, Is.EqualTo(j.Inhalt));
        Assert.That(Kuerzel(jbGross), Is.EqualTo(new[] { "jb" }));
        Assert.That(Kuerzel(ma), Is.EqualTo(new[] { "ma", "am" }));
        Assert.That(Kuerzel(maGross), Is.EqualTo(new[] { "ma", "am" }));
        Assert.That(j.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
    }

    [Test]
    public async Task Wenn_ein_key_sucht_dann_antwortet_die_suche_mit_den_treffern_und_ein_erfundener_oder_gemischter_key_wird_abgewiesen()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);
        var (keyVonMi, keyDesSuperadmins) = await verwaltung.GegebenKeysVonMiUndDemSuperadminAsync();

        var mitKeyVonMi = await verwaltung.WennMitKeyGesuchtWirdAsync(keyVonMi, "?q=j");
        var mitKeyDesSuperadmins = await verwaltung.WennMitKeyGesuchtWirdAsync(keyDesSuperadmins, "?q=j");
        var mitSitzung = await verwaltung.WennMiSuchtAsync("?q=j");
        var erfunden = await verwaltung.WennMitKeyGesuchtWirdAsync(Testsprache.Benutzerverwaltung.Benutzerverwaltung.ErfundenerKey(keyVonMi), "?q=j");
        var cookieUndFalscherKey = await verwaltung.WennMitKeyGesuchtWirdAsync(
            Testsprache.Benutzerverwaltung.Benutzerverwaltung.ErfundenerKey(keyVonMi), "?q=j", verwaltung.CookieVonMi);

        foreach (var antwort in new[] { mitKeyVonMi, mitKeyDesSuperadmins })
        {
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            Assert.That(antwort.Inhalt, Is.EqualTo(mitSitzung.Inhalt), "der Key sieht dieselben Treffer wie die Sitzung");
            Assert.That(antwort.GesetzteCookies, Is.Empty, "ein Key setzt kein Cookie");
        }

        Assert.That(BenutzerverwaltungApi.Treffer(mitKeyVonMi).Select(treffer => treffer["kuerzel"]), Is.EqualTo(new[] { "jb", "jk", "ma" }));
        foreach (var antwort in new[] { erfunden, cookieUndFalscherKey })
        {
            Assert.That((antwort.Status, BenutzerverwaltungApi.Fehlercode(antwort)), Is.EqualTo((401, "anmeldung.erforderlich")));
            Assert.That(antwort.Inhalt, Does.Not.Contain("treffer"));
        }
    }

    [Test]
    public async Task Wenn_mi_nach_jedem_buchstaben_und_jeder_ziffer_sucht_dann_hat_jeder_treffer_genau_kuerzel_und_name_und_mehr_ist_ein_wahrheitswert()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);
        await verwaltung.GegebenNummerierteBenutzerAsync("Nutzer", "n", 25);

        var antworten = new List<Apiantwort>();
        foreach (var zeichen in "abcdefghijklmnopqrstuvwxyz0123456789")
        {
            antworten.Add(await verwaltung.WennMiSuchtAsync("?q=" + zeichen));
        }

        var alleTreffer = antworten.SelectMany(BenutzerverwaltungApi.Treffer).ToList();
        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(alleTreffer, Has.Count.GreaterThan(0), "Positivkontrolle: mindestens ein Treffer");
        Assert.That(alleTreffer.Where(treffer => !treffer.Keys.Order().SequenceEqual(new[] { "kuerzel", "name" })), Is.Empty);
        Assert.That(antworten.Select(antwort => BenutzerverwaltungApi.ArtDesFelds(antwort, "mehr")),
            Is.All.EqualTo(JsonValueKind.True).Or.EqualTo(JsonValueKind.False));
        Assert.That(antworten.Select(antwort => BenutzerverwaltungApi.Treffer(antwort).Count), Is.All.LessThanOrEqualTo(20));
        Assert.That(antworten.Where(antwort => antwort.Inhalt.Contains(".login", StringComparison.Ordinal)), Is.Empty);
    }

    [Test]
    public async Task Wenn_nach_dem_anmeldenamen_gesucht_wird_dann_kein_treffer_und_der_anmeldename_steht_nie_im_rumpf()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenDieBenutzerAsync(new Verzeichniseintrag("gh", "Gerda Hanse", "geheim.login"));

        var antworten = new[]
        {
            await verwaltung.WennMiSuchtAsync("?q=geheim"), await verwaltung.WennMiSuchtAsync("?q=geheim.login"),
            await verwaltung.WennMiSuchtAsync("?q=.login"), await verwaltung.WennMiSuchtAsync("?q=GEHEIM")
        };
        var gerda = await verwaltung.WennMiSuchtAsync("?q=gerda");

        Assert.That(antworten.Select(antwort => (antwort.Status, BenutzerverwaltungApi.Treffer(antwort).Count, BenutzerverwaltungApi.Wahrheitswert(antwort, "mehr"))),
            Is.All.EqualTo((200, 0, false)));
        Assert.That(antworten.Concat([gerda]).Where(antwort => antwort.Inhalt.Contains("geheim", StringComparison.OrdinalIgnoreCase)), Is.Empty);
        Assert.That(Kuerzel(gerda), Is.EqualTo(new[] { "gh" }), "Positivkontrolle: der Benutzer ist über den Namen auffindbar");
    }

    [Test]
    public async Task Wenn_ohne_sitzung_gesucht_wird_dann_401_ohne_treffer()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);

        var ohne = await verwaltung.WennMitCookieGesuchtWirdAsync(null, "?q=j");
        var kaputt = await verwaltung.WennMitCookieGesuchtWirdAsync("__Host-kanbanE-sitzung=kaputt", "?q=j");

        Assert.That((ohne.Status, ohne.Inhalt), Is.EqualTo((401, "{\"fehler\":\"anmeldung.erforderlich\"}")));
        Assert.That((kaputt.Status, kaputt.Inhalt), Is.EqualTo((401, "{\"fehler\":\"anmeldung.erforderlich\"}")));
    }

    [Test]
    public async Task Wenn_der_suchtext_fehlt_leer_leerraum_doppelt_oder_zu_lang_ist_dann_400_mit_protokollzeile_und_die_grenzen_gelten()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);
        var emoji = "%F0%9F%98%80";
        string[] ungueltig = ["", "?q=", "?q=%20", "?q=%09", "?q=%0A", "?q=%C2%A0", "?q=%E3%80%80", "?q=" + new string('a', 65),
            "?q=" + string.Concat(Enumerable.Repeat(emoji, 33)), "?q=j&q=k", "?q=j&Q=k", "?q=j&q=", "?q[]=j", "?q=%00", "?q=a%01", "?q=%1B",
            "?q=a%7F", "?q=%C2%85"];
        string[] gueltig = ["?q=%20j%20", "?q=" + new string('a', 64), "?q=" + string.Concat(Enumerable.Repeat(emoji, 32))];

        var abweisungen = new List<Apiantwort>();
        foreach (var abfrage in ungueltig)
        {
            abweisungen.Add(await verwaltung.WennMiSuchtAsync(abfrage));
        }

        var erfolge = new List<Apiantwort>();
        foreach (var abfrage in gueltig)
        {
            erfolge.Add(await verwaltung.WennMiSuchtAsync(abfrage));
        }

        var protokoll = await verwaltung.ProtokollNachAbweisungenAsync(ungueltig.Length);

        Assert.That(abweisungen.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(),
            Is.EqualTo(new[] { (400, "{\"fehler\":\"lesen.suche-ungueltig\"}") }));
        Assert.That(erfolge.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(Kuerzel(erfolge[0]), Is.EqualTo(new[] { "jb", "jk", "ma" }), "„ j “ sucht wie „j“");
        var gruende = protokoll.Where(zeile => zeile.Ereignis == "benutzer.verwaltung-abgewiesen").Select(zeile => zeile.Text("grund")).ToList();
        Assert.That(gruende, Is.EqualTo(Enumerable.Repeat("ungueltig", ungueltig.Length)));
    }

    [Test]
    public async Task Wenn_sonderzeichen_oder_kaputtes_utf8_gesucht_wird_dann_nie_500_und_nie_ein_fremder_treffer()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);
        await verwaltung.GegebenDieBenutzerAsync(new Verzeichniseintrag("pc", "50 % Rabatt", "pc"), new Verzeichniseintrag("ul", "Anna_Berg", "ul"),
            new Verzeichniseintrag("kl", "Max [Test]", "kl"));
        string[] abfragen = ["?q=%ED%A0%80", "?q=%FF", "?q=%0D", "?q=%27%20OR%201%3D1--", "?q=%25%27%20OR%20%271%27%3D%271", "?q=%5Ba-z%5D",
            "?q=" + string.Concat(Enumerable.Repeat("%25", 64)), "?q=" + new string('_', 64)];

        var antworten = new List<Apiantwort>();
        foreach (var abfrage in abfragen)
        {
            antworten.Add(await verwaltung.WennMiSuchtAsync(abfrage));
        }

        var prozent = await verwaltung.WennMiSuchtAsync("?q=%25");
        var unterstrich = await verwaltung.WennMiSuchtAsync("?q=_");
        var klammer = await verwaltung.WennMiSuchtAsync("?q=%5B");

        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(200).Or.EqualTo(400));
        Assert.That(antworten.Where(antwort => antwort.Status == 200).SelectMany(BenutzerverwaltungApi.Treffer), Is.Empty);
        Assert.That((Kuerzel(prozent), Kuerzel(unterstrich), Kuerzel(klammer)), Is.EqualTo((new[] { "pc" }, new[] { "ul" }, new[] { "kl" })));
    }

    [Test]
    public async Task Wenn_300_benutzer_passen_und_blaettern_oder_grenzen_verlangt_werden_dann_hoechstens_20_treffer_mit_mehr()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenNummerierteBenutzerAsync("Suchtest", "s", 300);
        string[] zusaetze = ["", "&seite=2", "&proSeite=100", "&limit=500", "&top=1000", "&alle=1", "&mehr=1", "&anmeldename=x"];

        var antworten = new List<Apiantwort>();
        foreach (var zusatz in zusaetze)
        {
            antworten.Add(await verwaltung.WennMiSuchtAsync("?q=Suchtest" + zusatz));
        }

        Assert.That(antworten.Select(antwort => antwort.Inhalt).Distinct().Count(), Is.EqualTo(1), "unbekannte Parameter sind ohne Wirkung");
        Assert.That(BenutzerverwaltungApi.Treffer(antworten[0]), Has.Count.EqualTo(20));
        Assert.That(BenutzerverwaltungApi.Wahrheitswert(antworten[0], "mehr"), Is.True);
    }

    [Test]
    public async Task Wenn_eine_andere_methode_oder_ein_anderer_pfad_benutzt_wird_dann_ist_es_nicht_die_suche_und_benutzer_suche_kollidiert_nicht()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await GegebenDieKollegenAsync(verwaltung);
        var antworten = new List<Apiantwort>();
        foreach (var methode in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            antworten.Add(await verwaltung.SendeAsync(new Apianfrage(methode, BenutzerverwaltungApi.Suchweg + "?q=j", Cookie: verwaltung.CookieVonMi)));
        }

        var kopf = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Head, BenutzerverwaltungApi.Suchweg + "?q=j", Cookie: verwaltung.CookieVonMi));
        var pfade = new List<Apiantwort>();
        foreach (var pfad in new[] { "/api/benutzer-suche/x?q=j", "/api/benutzer/suche", "/api/benutzer/suche?q=j" })
        {
            pfade.Add(await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: verwaltung.CookieVonMi)));
        }

        var grossgeschrieben = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/API/BENUTZER-SUCHE?q=j", Cookie: verwaltung.CookieVonMi));
        var mitSchraegstrich = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer-suche/?q=j", Cookie: verwaltung.CookieVonMi));
        var echt = await verwaltung.WennMiSuchtAsync("?q=j");

        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(405));
        Assert.That(antworten.Where(antwort => antwort.Inhalt.Contains("treffer", StringComparison.Ordinal)), Is.Empty);
        Assert.That(kopf.Status, Is.EqualTo(405), "HEAD kennt die Suche nicht");
        Assert.That(kopf.Inhalt, Is.Empty);
        Assert.That(pfade.Select(antwort => antwort.Status), Is.EqualTo(new[] { 404, 405, 405 }), "ein Pfad ohne Weg ist 404, die Kürzelwege kennen nur DELETE");
        Assert.That(pfade.Where(antwort => antwort.Inhalt.Contains("treffer", StringComparison.Ordinal) || antwort.Inhalt.Contains("eintraege", StringComparison.Ordinal)), Is.Empty);
        Assert.That(new[] { grossgeschrieben, mitSchraegstrich }.Where(antwort => antwort.Status is >= 200 and < 300).Select(antwort => antwort.Inhalt),
            Is.All.EqualTo(echt.Inhalt), "Pfadvarianten liefern nichts anderes als die Suche selbst");
    }

    private static Task GegebenDieKollegenAsync(Testsprache.Benutzerverwaltung.Benutzerverwaltung verwaltung) =>
        verwaltung.GegebenDieBenutzerAsync(new Verzeichniseintrag("jb", "Jonas Bauer", "jonas.bauer"), new Verzeichniseintrag("jk", "Julia Kern", "julia.kern"),
            new Verzeichniseintrag("ma", "Maja Roth", "maja.roth"), new Verzeichniseintrag("am", "Amara Hoff", "amara.hoff"));

    private static IReadOnlyList<string> Kuerzel(Apiantwort antwort) =>
        BenutzerverwaltungApi.Treffer(antwort).Select(treffer => treffer["kuerzel"]).ToList();
}
