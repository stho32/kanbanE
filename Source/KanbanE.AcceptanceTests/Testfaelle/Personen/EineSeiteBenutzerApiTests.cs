using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00093 K1 und K2, Angriffsmatrix-I0233 Zeilen L1 bis L6: die Liste der Seite „Benutzer“ ist für jeden Angemeldeten gleich, die vier Filter zerlegen sie.
[TestFixture]
[Category("Akzeptanz")]
public class EineSeiteBenutzerApiTests
{
    private const string Ohne = "{\"fehler\":\"anmeldung.erforderlich\"}";

    private static readonly (string Filter, string[] Kuerzel)[] Zerlegung =
    [
        ("mit-anmeldung", ["jb", "mi", "sa"]), ("ohne-anmeldung", ["pk"]), ("agenten", ["entw"]), ("stillgelegte", ["al"])
    ];

    [Test]
    public async Task Wenn_mi_die_sechs_personen_liest_dann_stehen_alle_da_und_die_vier_filter_zerlegen_sie_in_3_1_1_1()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        var alle = await verzeichnis.WennMiDieListeLiestAsync();
        var jeFilter = new List<(string Filter, Apiantwort Antwort)>();
        foreach (var (filter, _) in Zerlegung)
        {
            jeFilter.Add((filter, await verzeichnis.WennMiDieListeLiestAsync("?filter=" + filter)));
        }

        Assert.That(alle.Status, Is.EqualTo(200), alle.Inhalt);
        Assert.That(PersonenApi.Eintraege(alle).Select(Kuerzel), Is.EquivalentTo(new[] { "al", "entw", "jb", "mi", "pk", "sa" }));
        Assert.That(PersonenApi.Zahl(alle, "gesamt"), Is.EqualTo(6));
        var al = PersonenApi.Eintraege(alle).Single(eintrag => Kuerzel(eintrag) == "al");
        Assert.That((al["art"].GetString(), al["mitBenutzer"].GetBoolean(), al["zustand"].GetString()), Is.EqualTo(("human", true, "stillgelegt")), "gelöscht = Benutzer da, Person stillgelegt");
        var pk = PersonenApi.Eintraege(alle).Single(eintrag => Kuerzel(eintrag) == "pk");
        Assert.That((pk["mitBenutzer"].GetBoolean(), pk["zustand"].GetString()), Is.EqualTo((false, "aktiv")), "ohne Anmeldung");
        foreach (var (filter, antwort) in jeFilter)
        {
            var erwartet = Zerlegung.Single(zeile => zeile.Filter == filter).Kuerzel;
            Assert.That(PersonenApi.Eintraege(antwort).Select(Kuerzel).Order(), Is.EqualTo(erwartet), filter);
            Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.EqualTo(erwartet.Length), filter + ": gesamt stimmt mit den Zeilen");
        }

        var summe = jeFilter.SelectMany(eintrag => PersonenApi.Eintraege(eintrag.Antwort).Select(Kuerzel)).ToList();
        Assert.That(summe, Has.Count.EqualTo(6).And.Unique, "6 = 3 + 1 + 1 + 1: jede Person in genau einem Filter");
        var alsSuperadmin = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?filter=mit-anmeldung");
        var mitKeyVonMi = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "?filter=mit-anmeldung");
        var mitKeyDesSuperadmins = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, "?filter=mit-anmeldung");
        Assert.That(new[] { mitKeyVonMi.Inhalt, mitKeyDesSuperadmins.Inhalt, Anmeldeangaben.OhneAnmeldung(alsSuperadmin) },
            Is.All.EqualTo(jeFilter[0].Antwort.Inhalt), "dieselben Zeilen für jeden Zugang; seit I0233 trägt nur die Sitzung des Superadmin zusätzlich `anmeldung`");
    }

    [Test]
    public async Task Wenn_filter_und_seiten_zusammenkommen_dann_filtert_der_server_vor_dem_blaettern()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await verzeichnis.GegebenDiePersonenAsync(new("a2", "Agent Zwei", "agent"), new("a3", "Agent Drei", "agent"), new("a4", "Agent Vier", "agent"));

        var erste = await verzeichnis.WennMiDieListeLiestAsync("?filter=agenten&proSeite=2");
        var zweite = await verzeichnis.WennMiDieListeLiestAsync("?filter=agenten&proSeite=2&seite=2");
        var gesucht = await verzeichnis.WennMiDieListeLiestAsync("?filter=agenten&q=agent");
        var anderer = await verzeichnis.WennMiDieListeLiestAsync("?filter=mit-anmeldung&q=agent");

        Assert.That(Kuerzel(erste), Is.EqualTo(new[] { "a3", "a4" }));
        Assert.That(Kuerzel(zweite), Is.EqualTo(new[] { "a2", "entw" }));
        Assert.That((PersonenApi.Zahl(erste, "gesamt"), PersonenApi.Zahl(zweite, "gesamt")), Is.EqualTo((4, 4)));
        Assert.That(Kuerzel(gesucht).Order(), Is.EqualTo(new[] { "a2", "a3", "a4" }));
        Assert.That(PersonenApi.Zahl(anderer, "gesamt"), Is.Zero);
    }

    [Test]
    public async Task Wenn_der_filter_ungueltig_ist_dann_400_filter_ungueltig_ohne_lesen_fuer_mi_und_den_superadmin_gleich()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        string[] ungueltig = ["?filter=x", "?filter=Agenten", "?filter=Alle", "?filter=mit", "?filter=%00", "?filter=agenten%20",
            "?filter=mit-anmeldung&filter=ohne-anmeldung", "?filter=agenten&art=agent", "?filter=mit-anmeldung&art=human",
            "?filter=muss-passwort-aendern", "?filter=aktiv", "?filter=" + new string('a', 65), "?filter=agenten&filter=agenten"];

        var abweisungen = new List<(string Abfrage, Apiantwort Mi, Apiantwort Superadmin)>();
        foreach (var abfrage in ungueltig)
        {
            abweisungen.Add((abfrage, await verzeichnis.WennMiDieListeLiestAsync(abfrage), await verzeichnis.WennDerSuperadminDieListeLiestAsync(abfrage)));
        }

        var grossgeschriebenerSchluessel = await verzeichnis.WennMiDieListeLiestAsync("?Filter=agenten");
        var gelesen = await verzeichnis.ProtokollNachAsync("personen.gelesen", 1);
        Assert.That(abweisungen.Where(eintrag => (eintrag.Mi.Status, eintrag.Mi.Inhalt, eintrag.Superadmin.Status, eintrag.Superadmin.Inhalt)
            != (400, "{\"fehler\":\"lesen.filter-ungueltig\"}", 400, "{\"fehler\":\"lesen.filter-ungueltig\"}")).Select(eintrag => eintrag.Abfrage), Is.Empty);
        Assert.That(Kuerzel(grossgeschriebenerSchluessel), Is.EqualTo(new[] { "entw" }), "der Schlüssel ist nicht von Groß- und Kleinschreibung abhängig");
        Assert.That(gelesen.Count(zeile => zeile.Ereignis == "personen.gelesen"), Is.EqualTo(1), "jede Abweisung liest nichts; nur das gültige Lesen steht im Protokoll");
    }

    [Test]
    public async Task Wenn_mi_zwei_weitere_stillgelegte_hat_dann_stehen_sie_nur_unter_stillgelegte_und_acht_ist_3_plus_1_plus_1_plus_3()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitZweiStillgelegtenAsync();

        var alle = await verzeichnis.WennMiDieListeLiestAsync();
        var jeFilter = new List<(string Filter, Apiantwort Antwort)>();
        foreach (var (filter, _) in Zerlegung)
        {
            jeFilter.Add((filter, await verzeichnis.WennMiDieListeLiestAsync("?filter=" + filter)));
        }

        Assert.That(PersonenApi.Zahl(alle, "gesamt"), Is.EqualTo(8));
        var erwartet = new Dictionary<string, string[]>
        {
            ["mit-anmeldung"] = ["jb", "mi", "sa"], ["ohne-anmeldung"] = ["pk"], ["agenten"] = ["entw"], ["stillgelegte"] = ["agalt", "al", "pkalt"]
        };
        foreach (var (filter, antwort) in jeFilter)
        {
            Assert.That(Kuerzel(antwort).Order(), Is.EqualTo(erwartet[filter]), filter);
            Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.EqualTo(erwartet[filter].Length), filter + ": gesamt stimmt mit den Zeilen");
        }

        var summe = jeFilter.SelectMany(eintrag => Kuerzel(eintrag.Antwort)).ToList();
        Assert.That(summe, Has.Count.EqualTo(8).And.Unique, "8 = 3 + 1 + 1 + 3: jede Person in genau einem Filter");
        Assert.That(summe.Order(), Is.EqualTo(Kuerzel(alle).Order()));
    }

    [TestCase("")]
    [TestCase("?filter=")]
    [TestCase("?filter=alle")]
    public async Task Wenn_der_filter_fehlt_leer_oder_alle_ist_dann_liefert_die_liste_alle_sechs_wie_ohne_angabe(string abfrage)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var antwort = await verzeichnis.WennMiDieListeLiestAsync(abfrage);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(Kuerzel(antwort), Is.EquivalentTo(new[] { "al", "entw", "jb", "mi", "pk", "sa" }));
        Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.EqualTo(6));
    }

    [Test]
    public async Task Wenn_die_beschreibung_gelesen_wird_dann_nennt_sie_den_filter_und_seinen_fehlercode_am_listen_get()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var (parameter, fehlercodes) = await verzeichnis.BeschreibungDerListeAsync();

        Assert.That(parameter, Does.Contain("filter"));
        Assert.That(fehlercodes, Does.Contain("lesen.filter-ungueltig"));
    }

    [Test]
    public async Task Wenn_ohne_ausweis_gelesen_wird_dann_401_auch_mit_filter_und_ohne_lesen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var antworten = new[]
        {
            await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(null, "?filter=agenten"), await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(null, "?filter=x"),
            await verzeichnis.WennMitCookieDieListeGelesenWirdAsync("__Host-kanbanE-sitzung=kaputt", "?filter=stillgelegte")
        };

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(), Is.EqualTo(new[] { (401, Ohne) }));
        var protokoll = await verzeichnis.ProtokollNachAsync("anfrage.abgewiesen", antworten.Length);
        Assert.That(protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen"), Is.Empty);
    }

    [Test]
    public async Task Wenn_unbekannte_schluessel_oder_fremde_filter_kommen_dann_wirken_sie_nie_und_die_antwort_bleibt_byte_gleich()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, _) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        string[] zusaetze = ["anmeldung=1", "mitAnmeldung=true", "fields=anmeldung", "include=anmeldung", "superadmin=true", "zugang=sitzung", "admin=1",
            "callback=f", "zustand=stillgelegt", "angelegtAm=2020-01-01"];

        var ohneZusatz = await verzeichnis.WennMiDieListeLiestAsync("?filter=mit-anmeldung");
        var abweichend = new List<string>();
        foreach (var zusatz in zusaetze)
        {
            var sitzung = await verzeichnis.WennMiDieListeLiestAsync("?filter=mit-anmeldung&" + zusatz);
            var key = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "?filter=mit-anmeldung&" + zusatz);
            if (sitzung.Inhalt != ohneZusatz.Inhalt || key.Inhalt != ohneZusatz.Inhalt)
            {
                abweichend.Add(zusatz);
            }
        }

        Assert.That(abweichend, Is.Empty);
        Assert.That(ohneZusatz.Inhalt, Does.Not.Contain("jbauer").And.Not.Contain("alind").And.Not.Contain("anmeldename").And.Not.Contain("muss-passwort"));
    }

    [Test]
    public async Task Wenn_nach_dem_anmeldenamen_gesucht_wird_dann_findet_ihn_kein_filter_und_kein_zugang_ausser_dem_superadmin_mit_i0233()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        var antworten = new List<Apiantwort>();
        foreach (var filter in new[] { "", "&filter=mit-anmeldung", "&filter=stillgelegte" })
        {
            antworten.Add(await verzeichnis.WennMiDieListeLiestAsync("?q=jbauer" + filter));
            antworten.Add(await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "?q=alind" + filter));
            antworten.Add(await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, "?q=jbauer" + filter));
        }

        var nachDemNamen = await verzeichnis.WennMiDieListeLiestAsync("?q=bauer&filter=mit-anmeldung");
        Assert.That(antworten.Select(antwort => PersonenApi.Zahl(antwort, "gesamt")), Is.All.Zero);
        Assert.That(antworten.Select(antwort => antwort.Inhalt), Is.All.EqualTo("{\"eintraege\":[],\"seite\":1,\"proSeite\":40,\"gesamt\":0}"));
        Assert.That(Kuerzel(nachDemNamen), Is.EqualTo(new[] { "jb" }), "Positivkontrolle: der Name „Jonas Bauer“ ist auffindbar, ein Filter trennt nie nach Passwortpflicht");
    }

    [Test]
    public async Task Wenn_mit_filter_gelesen_wird_dann_nennt_das_protokoll_filter_und_zahlen_und_nie_den_suchtext_und_es_kostet_zwei_abfragen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        const string marke = "Marke-Suche-238";

        foreach (var abfrage in new[] { "?filter=agenten", "?filter=stillgelegte&proSeite=100", "?filter=mit-anmeldung&q=" + marke, "?proSeite=1" })
        {
            await verzeichnis.WennMiDieListeLiestAsync(abfrage);
        }

        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", 4);
        var gelesen = protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen").ToList();
        Assert.That(gelesen.Select(zeile => (zeile.Text("filter"), zeile.Text("abfragen"))),
            Is.EqualTo(new[] { ("agenten", "2"), ("stillgelegte", "2"), ("mit-anmeldung", "2"), ("-", "2") }));
        var roh = await verzeichnis.RoheProtokollzeilenNachDemBeendenAsync();
        Assert.That(roh.Where(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Empty, "weder Suchtext noch Filterwert aus dem Suchtext stehen im Protokoll");
    }

    private static IEnumerable<string> Kuerzel(Apiantwort antwort) => PersonenApi.Eintraege(antwort).Select(Kuerzel);

    private static string Kuerzel(IReadOnlyDictionary<string, JsonElement> eintrag) => eintrag["kuerzel"].GetString() ?? "";
}
