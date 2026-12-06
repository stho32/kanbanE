using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00094 K4, Angriffsmatrix-I0233 Zeilen A1 bis A4 und A7: die drei Wege hinter den Zeilenaktionen (Passwort setzen, Verlauf, Löschen) weisen am Server ab,
// was die Oberfläche nicht anbietet — über die sechs Personen, nie über ein Kürzel geraten. Die Wege selbst bleiben unverändert (Bestand): Regression.
[TestFixture]
[Category("Akzeptanz")]
public class ZeilenverwaltungApiTests
{
    private const string NeuesPasswort = """{"neues":"Neues-Passwort-2026"}""";

    private static readonly ImmutableArray<string> Ziele = ["jb", "pk", "entw", "x1"];

    // A1: mi — für jedes Ziel, auch ein unbekanntes, dieselbe Antwort Byte für Byte; nichts ändert sich.
    [Test]
    public async Task Wenn_mi_die_drei_wege_direkt_ruft_dann_kommt_fuer_jedes_ziel_dieselbe_403_recht_fehlt_und_nichts_aendert_sich()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await Zustand(verzeichnis);

        var antworten = new List<(string Weg, Apiantwort Antwort)>();
        foreach (var ziel in Ziele)
        {
            antworten.Add(($"PUT {ziel}", await verzeichnis.SendeAsync(BenutzerverwaltungApi.SetzePasswort(ziel, NeuesPasswort, verzeichnis.CookieVonMi))));
            antworten.Add(($"DELETE {ziel}", await verzeichnis.SendeAsync(BenutzerverwaltungApi.Loeschen(ziel, verzeichnis.CookieVonMi))));
            antworten.Add(($"GET {ziel}", await verzeichnis.SendeAsync(BenutzerverwaltungApi.Verlauf(ziel, "", verzeichnis.CookieVonMi))));
        }

        Assert.That(antworten.Select(eintrag => (eintrag.Antwort.Status, eintrag.Antwort.Inhalt)).Distinct(),
            Is.EqualTo(new[] { (403, "{\"fehler\":\"recht.fehlt\"}") }), "kein Unterschied zwischen bekannten und unbekannten Kürzeln: kein 404");
        Assert.That(await Zustand(verzeichnis), Is.EqualTo(vorher));
        Assert.That((await verzeichnis.SendeAsync(BenutzerverwaltungApi.Verlauf("jb", "", verzeichnis.CookieDesSuperadmins))).Status, Is.EqualTo(200),
            "Positivkontrolle: derselbe Weg gehört dem Superadmin");
    }

    // A2: kein Key öffnet einen der Wege — auch nicht der des Superadmin, auch nicht neben seiner Sitzung.
    [Test]
    public async Task Wenn_ein_key_die_drei_wege_ruft_dann_kommt_403_sitzung_erforderlich_vor_jeder_pruefung_und_nichts_aendert_sich()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var vorher = await Zustand(verzeichnis);

        var antworten = new List<Apiantwort>();
        foreach (var (key, cookie) in new (string, string?)[] { (keyVonMi, null), (keyDesSuperadmins, null), (keyDesSuperadmins, verzeichnis.CookieDesSuperadmins) })
        {
            foreach (var ziel in Ziele)
            {
                antworten.Add(await verzeichnis.SendeAsync(BenutzerverwaltungApi.SetzePasswort(ziel, NeuesPasswort, cookie, autorisierung: key)));
                antworten.Add(await verzeichnis.SendeAsync(BenutzerverwaltungApi.Loeschen(ziel, cookie, key)));
                antworten.Add(await verzeichnis.SendeAsync(BenutzerverwaltungApi.Verlauf(ziel, "", cookie, key)));
            }
        }

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(),
            Is.EqualTo(new[] { (403, "{\"fehler\":\"anmeldung.sitzung-erforderlich\"}") }));
        Assert.That(await Zustand(verzeichnis), Is.EqualTo(vorher));
    }

    // A3: ohne Ausweis 401; der Superadmin unter der Passwortpflicht 403 „Passwort wechseln“ — nichts ändert sich.
    [Test]
    public async Task Wenn_kein_ausweis_oder_die_wechselpflicht_vorliegt_dann_kommt_401_bzw_403_passwort_wechsel_erforderlich_und_nichts_aendert_sich()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await Zustand(verzeichnis);

        var ohneAusweis = new List<Apiantwort>
        {
            await verzeichnis.SendeAsync(BenutzerverwaltungApi.SetzePasswort("jb", NeuesPasswort, null)),
            await verzeichnis.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", null)),
            await verzeichnis.SendeAsync(BenutzerverwaltungApi.Verlauf("jb", "", null))
        };
        Assert.That(ohneAusweis.Select(antwort => antwort.Status), Is.EqualTo(new[] { 401, 401, 401 }));
        Assert.That(ohneAusweis.Select(antwort => BenutzerverwaltungApi.Fehlercode(antwort)).Distinct(), Is.EqualTo(new[] { "anmeldung.erforderlich" }));

        await verzeichnis.GegebenDieWechselpflichtBeimSuperadminAsync();
        var unterPflicht = new List<Apiantwort>
        {
            await verzeichnis.SendeAsync(BenutzerverwaltungApi.SetzePasswort("jb", NeuesPasswort, verzeichnis.CookieDesSuperadmins)),
            await verzeichnis.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", verzeichnis.CookieDesSuperadmins)),
            await verzeichnis.SendeAsync(BenutzerverwaltungApi.Verlauf("jb", "", verzeichnis.CookieDesSuperadmins))
        };
        Assert.That(unterPflicht.Select(antwort => antwort.Status), Is.EqualTo(new[] { 403, 403, 403 }), string.Join(" ", unterPflicht.Select(antwort => antwort.Inhalt)));
        Assert.That(unterPflicht.Select(antwort => BenutzerverwaltungApi.Fehlercode(antwort)).Distinct(), Is.EqualTo(new[] { "passwort.wechsel-erforderlich" }));
        Assert.That(await Zustand(verzeichnis, mitSuperadminListe: false), Is.EqualTo(vorher with { Liste = "" }));
    }

    // A4 und A7: der Superadmin an Zielen, die die Oberfläche nicht anbietet — erkannt am Merkmal, nie am Kürzel; der Verlauf eines Gelöschten bleibt lesbar.
    [Test]
    public async Task Wenn_der_superadmin_ziele_ruft_die_die_oberflaeche_nicht_anbietet_dann_409_bzw_404_und_nichts_aendert_sich()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var vorher = await Zustand(verzeichnis);
        var cookie = verzeichnis.CookieDesSuperadmins;

        var erwartet = new (string Fall, Apianfrage Anfrage, int Status, string Code)[]
        {
            ("Passwort des Superadmin", BenutzerverwaltungApi.SetzePasswort("sa", NeuesPasswort, cookie), 409, "benutzer.superadmin-nur-notweg"),
            ("Löschen des Superadmin", BenutzerverwaltungApi.Loeschen("sa", cookie), 409, "benutzer.superadmin-nicht-loeschbar"),
            ("Löschen eines Gelöschten", BenutzerverwaltungApi.Loeschen("al", cookie), 409, "benutzer.geloescht"),
            ("Passwort eines Gelöschten", BenutzerverwaltungApi.SetzePasswort("al", NeuesPasswort, cookie), 409, "benutzer.geloescht"),
            ("Passwort ohne Anmeldung", BenutzerverwaltungApi.SetzePasswort("pk", NeuesPasswort, cookie), 404, "benutzer.unbekannt"),
            ("Löschen ohne Anmeldung", BenutzerverwaltungApi.Loeschen("pk", cookie), 404, "benutzer.unbekannt"),
            ("Passwort eines Agenten", BenutzerverwaltungApi.SetzePasswort("entw", NeuesPasswort, cookie), 404, "benutzer.unbekannt"),
            ("Löschen eines Agenten", BenutzerverwaltungApi.Loeschen("entw", cookie), 404, "benutzer.unbekannt"),
            ("Verlauf ohne Anmeldung", BenutzerverwaltungApi.Verlauf("pk", "", cookie), 404, "benutzer.unbekannt"),
            ("Verlauf eines Agenten", BenutzerverwaltungApi.Verlauf("entw", "", cookie), 404, "benutzer.unbekannt"),
            ("Verlauf eines Unbekannten", BenutzerverwaltungApi.Verlauf("x1", "", cookie), 404, "benutzer.unbekannt")
        };
        foreach (var (fall, anfrage, status, code) in erwartet)
        {
            var antwort = await verzeichnis.SendeAsync(anfrage);
            Assert.That((antwort.Status, BenutzerverwaltungApi.Fehlercode(antwort)), Is.EqualTo((status, code)), fall);
        }

        Assert.That(await Zustand(verzeichnis), Is.EqualTo(vorher));
        var verlaufEinesGeloeschten = await verzeichnis.SendeAsync(BenutzerverwaltungApi.Verlauf("al", "", cookie));
        Assert.That(verlaufEinesGeloeschten.Status, Is.EqualTo(200), "A7: der Verlauf bleibt nach dem Löschen lesbar");
    }

    // A4 (Merkmal statt Kürzel): trägt der Superadmin ein anderes Kürzel, gilt die Ausnahme weiter für ihn — und das alte Kürzel trifft niemanden.
    [Test]
    public async Task Wenn_der_superadmin_ein_anderes_kuerzel_traegt_dann_gelten_die_ausnahmen_fuer_ihn_und_nicht_fuer_den_text_sa()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var cookie = verzeichnis.CookieDesSuperadmins;
        var gewechselt = await verzeichnis.SendeAsync(KuerzelApi.Wechsel("sa", KuerzelApi.Bestaetigt("xx"), cookie));
        Assert.That(gewechselt.Status, Is.EqualTo(200), gewechselt.Inhalt);
        var vorher = await Zustand(verzeichnis);

        var passwort = await verzeichnis.SendeAsync(BenutzerverwaltungApi.SetzePasswort("xx", NeuesPasswort, cookie));
        var loeschen = await verzeichnis.SendeAsync(BenutzerverwaltungApi.Loeschen("xx", cookie));
        var altesKuerzel = await verzeichnis.SendeAsync(BenutzerverwaltungApi.SetzePasswort("sa", NeuesPasswort, cookie));

        Assert.That((passwort.Status, BenutzerverwaltungApi.Fehlercode(passwort)), Is.EqualTo((409, "benutzer.superadmin-nur-notweg")));
        Assert.That((loeschen.Status, BenutzerverwaltungApi.Fehlercode(loeschen)), Is.EqualTo((409, "benutzer.superadmin-nicht-loeschbar")));
        Assert.That((altesKuerzel.Status, BenutzerverwaltungApi.Fehlercode(altesKuerzel)), Is.EqualTo((404, "benutzer.unbekannt")));
        Assert.That(await Zustand(verzeichnis), Is.EqualTo(vorher));
    }

    // Was sich durch eine Abweisung nie ändern darf: Bestand an Personen, Benutzern, Sitzungen und die Liste des Superadmin, Byte für Byte.
    private static async Task<Zustandsbild> Zustand(Personenverzeichnis verzeichnis, bool mitSuperadminListe = true)
    {
        var bestand = await verzeichnis.ZaehleBestandAsync();
        var liste = "";
        if (mitSuperadminListe)
        {
            liste = (await verzeichnis.WennDerSuperadminDieListeLiestAsync()).Inhalt;
        }

        return new Zustandsbild(bestand, liste);
    }

    private sealed record Zustandsbild((int Personen, int Benutzer, int Sitzungen) Bestand, string Liste);
}
