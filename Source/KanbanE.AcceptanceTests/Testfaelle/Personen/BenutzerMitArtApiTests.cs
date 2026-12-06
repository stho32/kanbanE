using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public class BenutzerMitArtApiTests
{
    [Test]
    public async Task N1_Wenn_Mi_eine_Anmeldung_anlegt_dann_wird_sie_vor_der_Formpruefung_abgewiesen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync("Debug");
        var vorher = await verzeichnis.ZaehleBestandAsync();
        var gueltig = Angaben("pkurz", "frei");
        foreach (var inhalt in new[] { gueltig, "{" })
        {
            var antwort = await LegeAnmeldungAnAsync(verzeichnis, inhalt, verzeichnis.CookieVonMi);
            Assert.That((antwort.Status, PersonenApi.Fehlercode(antwort)), Is.EqualTo((403, "recht.fehlt")));
        }

        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
        var erlaubt = await LegeAnmeldungAnAsync(verzeichnis, gueltig, verzeichnis.CookieDesSuperadmins);
        Assert.That(erlaubt.Status, Is.EqualTo(201));
        await verzeichnis.Instanz.BeendeGeordnetAsync();
        var antworten = verzeichnis.Instanz.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("pfad") == "/api/benutzer"
                && zeile.Text("methode") == "POST").ToArray();
        Assert.That(antworten.Where(zeile => zeile.Zahl("status") == 403)
            .Select(zeile => zeile.Zahl("koerper_gelesen")), Is.EqualTo(new[] { 0, 0 }));
        Assert.That(antworten.Where(zeile => zeile.Zahl("status") == 201)
            .Select(zeile => zeile.Zahl("koerper_gelesen")), Does.Contain(gueltig.Length));
    }

    [Test]
    public async Task N2_Wenn_ein_Key_eine_Anmeldung_anlegt_dann_genuegt_auch_der_Key_des_Superadmins_nicht()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (mi, superadmin) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var vorher = await verzeichnis.ZaehleBestandAsync();
        foreach (var key in new[] { mi, superadmin })
        {
            var antwort = await LegeAnmeldungAnAsync(verzeichnis, Angaben("pkurz", "frei"), null, key);
            Assert.That((antwort.Status, PersonenApi.Fehlercode(antwort)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")));
        }

        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task N3_Wenn_die_Personenangaben_nicht_genau_drei_zulaessige_Felder_haben_dann_entsteht_nichts()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await verzeichnis.ZaehleBestandAsync();
        const string korrekt = """{"kuerzel":"probe","name":"Probe","art":"human"}""";
        string[] zusatzfelder = ["anmeldename", "passwort", "benutzer", "istSuperadmin", "istsuperadmin", "mussPasswortAendern", "zustand"];
        foreach (var feld in zusatzfelder)
        {
            var antwort = await LegePersonAnAsync(verzeichnis, korrekt[..^1] + $$""","{{feld}}":true}""");
            PersonenApi.PruefeFormfehler(antwort, "anfrage.ungueltig");
        }

        foreach (var art in new[] { "mensch", "benutzer", "admin", "Human", "human " })
        {
            var antwort = await LegePersonAnAsync(verzeichnis, korrekt.Replace("\"human\"", JsonSerializer.Serialize(art), StringComparison.Ordinal));
            PersonenApi.PruefeFormfehler(antwort, "art.ungueltig");
        }

        foreach (var wert in new[] { """["agent"]""", "null", "5", """"agent","art":"human"""" })
        {
            var antwort = await LegePersonAnAsync(verzeichnis, korrekt.Replace("\"human\"", wert, StringComparison.Ordinal));
            PersonenApi.PruefeFormfehler(antwort, "anfrage.ungueltig");
        }

        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
        PersonenApi.PruefeAngelegt(await LegePersonAnAsync(verzeichnis, korrekt), "probe", "Probe", "human");
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo((vorher.Personen + 1, vorher.Benutzer, vorher.Sitzungen)));
    }

    [Test]
    public async Task N5_Wenn_Kuerzel_oder_Anmeldename_belegt_sind_dann_entsteht_keine_Teilanlage()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await verzeichnis.ZaehleBestandAsync();
        var cookie = verzeichnis.CookieDesSuperadmins;
        foreach (var kuerzel in new[] { "pk", "entw", "al", "sa" })
        {
            var antwort = await LegeAnmeldungAnAsync(verzeichnis, Angaben("pkurz", kuerzel), cookie);
            PersonenApi.PruefeKonflikt(antwort, "benutzer.kuerzel-vergeben");
            Assert.That(PersonenApi.Feldnamen(antwort), Is.EqualTo(new[] { "fehler" }));
        }

        foreach (var anmeldename in new[] { "jbauer", "JBAUER" })
        {
            var antwort = await LegeAnmeldungAnAsync(verzeichnis, Angaben(anmeldename, "frei"), cookie);
            PersonenApi.PruefeKonflikt(antwort, "benutzer.anmeldename-vergeben");
            Assert.That(PersonenApi.Feldnamen(antwort), Is.EqualTo(new[] { "fehler" }));
        }

        // Vollbreite Zeichen erreichen nach dem unveränderten ASCII-Vertrag die Konfliktprüfung nicht.
        var vollbreit = await LegeAnmeldungAnAsync(verzeichnis, Angaben("ｊｂａｕｅｒ", "frei"), cookie);
        PersonenApi.PruefeFormfehler(vollbreit, "anmeldename.ungueltig");
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
        var liste = await verzeichnis.WennMiDieListeLiestAsync("?filter=ohne-anmeldung");
        Assert.That(PersonenApi.Eintraege(liste).Select(zeile => zeile["kuerzel"].GetString()), Does.Contain("pk"));
        await new PersonenApi(verzeichnis.Instanz, cookie).PruefeAnmeldungAbgewiesenAsync("pkurz");
    }

    [Test]
    public async Task N6_Wenn_Mi_vergebene_Kennungen_verwendet_dann_erfaehrt_sie_nur_das_oeffentliche_Kuerzel()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await verzeichnis.ZaehleBestandAsync();
        var vergeben = await LegeAnmeldungAnAsync(verzeichnis, Angaben("jbauer", "frei"), verzeichnis.CookieVonMi);
        var frei = await LegeAnmeldungAnAsync(verzeichnis, Angaben("pkurz", "frei"), verzeichnis.CookieVonMi);
        Assert.That((vergeben.Status, PersonenApi.Fehlercode(vergeben)), Is.EqualTo((403, "recht.fehlt")));
        Assert.That((frei.Status, frei.Inhalt), Is.EqualTo((vergeben.Status, vergeben.Inhalt)));
        var person = await LegePersonAnAsync(verzeichnis, """{"kuerzel":"jb","name":"Probe","art":"human"}""");
        PersonenApi.PruefeKonflikt(person, "person.kuerzel-vergeben");
        Assert.That(PersonenApi.Feldnamen(person), Is.EqualTo(new[] { "fehler" }));
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task N7_Wenn_das_Erstpasswort_die_Grenzen_prueft_dann_bleibt_es_aus_Antwort_und_Protokoll()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await verzeichnis.ZaehleBestandAsync();
        var cookie = verzeichnis.CookieDesSuperadmins;
        const string anmeldename = "grenzwert";
        const string kuerzel = "grenze";
        foreach (var (passwort, code) in new (object, string)[]
        {
            ("elfzeichen!", "passwort.zu-kurz"),
            (new string('x', 129), "passwort.zu-lang"),
            ("   ", "passwort.zu-kurz"),
            (12, "anfrage.ungueltig")
        })
        {
            var antwort = await LegeAnmeldungAnAsync(verzeichnis, Angaben(anmeldename, kuerzel, passwort), cookie);
            PersonenApi.PruefeFormfehler(antwort, code);
            Assert.That(PersonenApi.Feldnamen(antwort), Is.EqualTo(new[] { "fehler" }));
        }

        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
        var grenzwert = new string('a', 128);
        var angelegt = await LegeAnmeldungAnAsync(verzeichnis, Angaben(anmeldename, kuerzel, grenzwert), cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201));
        Assert.That(angelegt.Inhalt, Does.Not.Contain(grenzwert));
        await new PasswortpflichtApi(verzeichnis.Instanz).PruefeAnmeldungMitWechselpflichtAsync(anmeldename, grenzwert);
        var protokoll = await verzeichnis.ProtokollNachAsync("benutzer.angelegt", 3);
        var erfolg = protokoll.Single(zeile => zeile.Ereignis == "benutzer.angelegt" && zeile.Text("kuerzel") == kuerzel);
        Assert.That(erfolg.Hat("anmeldename"), Is.False);
        Assert.That(verzeichnis.RoheProtokollzeilen(), Has.None.Contains(grenzwert));
    }

    [Test]
    public async Task N8_Wenn_die_letzte_freie_Stelle_gleichzeitig_belegt_wird_dann_gelingt_genau_eine_Anlage()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenNummeriertePersonenAsync("Person", "v", 997, "human");
        var vorher = await verzeichnis.ZaehleBestandAsync();
        Assert.That(vorher.Personen, Is.EqualTo(999));
        var versuche = Enumerable.Range(1, 4)
            .Select(nummer => LegePersonAnAsync(verzeichnis, JsonSerializer.Serialize(new
            {
                kuerzel = $"grenze{nummer}", name = $"Probe {nummer}", art = "human"
            })));

        var antworten = await Task.WhenAll(versuche);

        Assert.That(antworten.Select(antwort => antwort.Status), Is.EquivalentTo(new[] { 201, 409, 409, 409 }));
        foreach (var abgewiesen in antworten.Where(antwort => antwort.Status == 409))
        {
            PersonenApi.PruefeKonflikt(abgewiesen, "person.zu-viele");
        }

        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo((1000, vorher.Benutzer, vorher.Sitzungen)));
    }

    [Test]
    public async Task N9_Wenn_Mi_einen_Namen_anlegt_dann_bleibt_Fremdtext_woertlich_und_Steuerzeichen_werden_abgewiesen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await verzeichnis.ZaehleBestandAsync();
        const string fremdtext = """< "&' {{x}} javascript:""";
        var name = fremdtext.PadRight(200, 'x');
        var zuLang = await LegePersonAnAsync(verzeichnis, Personenangaben(name + "x"));
        PersonenApi.PruefeFormfehler(zuLang, "name.ungueltig");
        foreach (var zeichen in new[] { '\u0001', '\u2028', '\u2029', '\u200B' })
        {
            foreach (var position in new[] { 0, 1, 2 })
            {
                var ungueltig = await LegePersonAnAsync(verzeichnis, Personenangaben("ab".Insert(position, zeichen.ToString())));
                PersonenApi.PruefeFormfehler(ungueltig, "name.ungueltig");
            }
        }

        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
        PersonenApi.PruefeAngelegt(await LegePersonAnAsync(verzeichnis, Personenangaben(name)), "probe", name, "human");
        Assert.That((await verzeichnis.PersonenMitKuerzelAsync("probe")).Select(zeile => zeile.Name), Is.EqualTo(new[] { name }));
    }

    private static string Angaben(string anmeldename, string kuerzel, object? passwort = null) =>
        JsonSerializer.Serialize(new { anmeldename, kuerzel, name = "Probe", passwort = passwort ?? BenutzerAnlegen.PasswortVonJb });

    private static string Personenangaben(string name) =>
        JsonSerializer.Serialize(new { kuerzel = "probe", name, art = "human" });

    private static Task<Apiantwort> LegePersonAnAsync(Personenverzeichnis verzeichnis, string inhalt) =>
        new PersonenApi(verzeichnis.Instanz, verzeichnis.CookieDesSuperadmins).SendeAsync(inhalt, verzeichnis.CookieVonMi);

    private static Task<Apiantwort> LegeAnmeldungAnAsync(Personenverzeichnis verzeichnis, string inhalt, string? cookie, string? key = null) =>
        verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/benutzer", inhalt, "application/json", cookie, Autorisierung: key));
}
