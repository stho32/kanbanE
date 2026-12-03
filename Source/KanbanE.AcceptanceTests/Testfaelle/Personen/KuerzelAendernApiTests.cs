using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00052 K1–K5 über das echte Programm (B0619, B0622); jede Abweisung mit Positivkontrolle desselben Wegs.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelAendernApiTests
{
    [Test]
    public async Task K1_Wenn_der_Superadmin_pk_in_pko_aendert_und_bestaetigt_dann_zeigen_beide_Karten_pko_und_pk_laeuft_ins_Leere()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenDerAgentPkMitZustaendigkeitenUndErwaehnungenAsync();
        var listeVorher = await welt.PersonenlisteAsync();

        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");

        Assert.That(await welt.ZustaendigeDerKarteAsync("Login reparieren"), Is.EqualTo(new[] { "pko" }));
        Assert.That(await welt.ZustaendigeDerKarteAsync("Suche verbessern"), Is.EqualTo(new[] { "pko" }));
        var listeNachher = await welt.PersonenlisteAsync();
        Assert.That(listeNachher, Has.Count.EqualTo(listeVorher.Count));
        Assert.That(listeNachher, Does.Contain(("pko", "Prüfagent")).And.Not.Contain(("pk", "Prüfagent")));
        KuerzelAendern.PruefeAbgewiesen(await welt.MiLegtAufgabeMitZustaendigemAnAsync("Altes Kürzel", "pk"), 400, "zustaendige.unbekannt");
        Assert.That((await welt.MiLegtAufgabeMitZustaendigemAnAsync("Neues Kürzel", "pko")).Status, Is.EqualTo(201));
        KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pk", KuerzelApi.Bestaetigt("pq"), welt.Superadmin), 404, "person.unbekannt");
    }

    [Test]
    public async Task K2_Wenn_der_Superadmin_die_Folgen_prueft_dann_nennt_die_Antwort_nur_Zahlen_Art_und_Benutzer()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenDerAgentPkMitZustaendigkeitenUndErwaehnungenAsync();

        var folgen = await welt.FolgenAsync("pk", "pko", welt.Superadmin);
        var leer = await welt.FolgenAsync("entw", "entw2", welt.Superadmin);
        var mensch = await welt.FolgenAsync("jb", "jbx", welt.Superadmin);

        Assert.That(folgen.Status, Is.EqualTo(200), folgen.Inhalt);
        var felder = KuerzelApi.Felder(folgen);
        Assert.That(felder.Keys, Is.EquivalentTo(new[] { "zustaendigkeiten", "aufgabenMitErwaehnung", "infobereicheMitErwaehnung", "art", "mitBenutzer" }));
        Assert.That((felder["zustaendigkeiten"].GetInt32(), felder["aufgabenMitErwaehnung"].GetInt32(), felder["infobereicheMitErwaehnung"].GetInt32()),
            Is.EqualTo((2, 2, 1)));
        Assert.That((felder["art"].GetString(), felder["mitBenutzer"].GetBoolean()), Is.EqualTo(("agent", false)));
        var leerfelder = KuerzelApi.Felder(leer);
        Assert.That((leerfelder["zustaendigkeiten"].GetInt32(), leerfelder["aufgabenMitErwaehnung"].GetInt32(), leerfelder["infobereicheMitErwaehnung"].GetInt32()),
            Is.EqualTo((0, 0, 0)));
        var menschfelder = KuerzelApi.Felder(mensch);
        Assert.That((menschfelder["art"].GetString(), menschfelder["mitBenutzer"].GetBoolean()), Is.EqualTo(("human", true)));
        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1), "Folgen lesen ändert nichts");
    }

    [Test]
    public async Task K3_Wenn_der_Wechsel_ohne_Bestaetigung_als_JSON_true_kommt_dann_400_und_pk_bleibt()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        var koerper = new[]
        {
            """{"neu":"pko"}""", """{"neu":"pko","bestaetigt":false}""", """{"neu":"pko","bestaetigt":null}""",
            """{"neu":"pko","bestaetigt":"true"}""", """{"neu":"pko","bestaetigt":1}""", """{"neu":"pko","bestaetigt":"ja"}""",
            """{"neu":"pko","bestaetigt":[true]}""", """{"neu":"pko","bestaetigt":{}}"""
        };

        foreach (var inhalt in koerper)
        {
            KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pk", inhalt, welt.Superadmin), 400, "kuerzel.unbestaetigt");
        }

        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1));
        Assert.That(await welt.PersonenMitKuerzelAsync("pko"), Is.Empty);
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");
    }

    [Test]
    public async Task K4_Wenn_pk_in_pko_geaendert_wurde_dann_wird_pk_nirgends_wieder_vergeben_und_falsche_Formen_bekommen_400()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await welt.GegebenEinAgentAsync(welt.Mi, "entw", "Entwickler");
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");

        KuerzelAendern.PruefeAbgewiesen(await welt.LegePersonAnAsync(welt.Mi, "pk", "Neue Person"), 409, "person.kuerzel-vergeben");
        KuerzelAendern.PruefeAbgewiesen(await welt.LegeBenutzerAnAsync("neupk", "pk"), 409, "benutzer.kuerzel-vergeben");
        KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("entw", KuerzelApi.Bestaetigt("pk"), welt.Superadmin), 409, "person.kuerzel-vergeben");
        KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync("entw", "pk", welt.Superadmin), 409, "person.kuerzel-vergeben");
        KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pko", KuerzelApi.Bestaetigt("pk"), welt.Superadmin), 409, "person.kuerzel-vergeben");
        foreach (var neu in new[] { "PKO", "pko ", " pko", "p-k", "", "pkopkopko" })
        {
            KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pko", KuerzelApi.Bestaetigt(neu), welt.Superadmin), 400, "kuerzel.ungueltig");
            KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync("pko", neu, welt.Superadmin), 400, "kuerzel.ungueltig");
        }

        KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pko", KuerzelApi.Bestaetigt("pko"), welt.Superadmin), 400, "kuerzel.unveraendert");
        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Is.Empty);
        Assert.That(await welt.PersonenMitKuerzelAsync("pko"), Has.Count.EqualTo(1));
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("entw", "entw2", "Entwickler");
    }

    [Test]
    public async Task K5_Wenn_mi_ein_Key_oder_niemand_die_Wege_ruft_dann_403_bzw_401_ohne_Zahlen_und_der_Superadmin_bekommt_404_fuer_Unbekannte()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Mi, "entw", "Entwickler");
        var key = await welt.KeyDesSuperadminAsync();

        foreach (var ziel in new[] { "entw", "mi", "sa", "zz", "PK" })
        {
            var folgen = await welt.FolgenAsync(ziel, "x1", welt.Mi);
            var wechsel = await welt.WechselAsync(ziel, KuerzelApi.Bestaetigt("x1"), welt.Mi);
            KuerzelAendern.PruefeAbgewiesen(folgen, 403, "recht.fehlt");
            KuerzelAendern.PruefeAbgewiesen(wechsel, 403, "recht.fehlt");
            Assert.That(folgen.Inhalt, Is.EqualTo("""{"fehler":"recht.fehlt"}"""));
            KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync(ziel, "x1", null, key), 403, "anmeldung.sitzung-erforderlich");
            KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync(ziel, KuerzelApi.Bestaetigt("x1"), null, key), 403, "anmeldung.sitzung-erforderlich");
            KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync(ziel, "x1", null), 401, "anmeldung.erforderlich");
            KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync(ziel, KuerzelApi.Bestaetigt("x1"), null), 401, "anmeldung.erforderlich");
        }

        KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync("zz", "x1", welt.Superadmin), 404, "person.unbekannt");
        KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("PK", KuerzelApi.Bestaetigt("x1"), welt.Superadmin), 404, "person.unbekannt");
        Assert.That((await welt.FolgenAsync("entw", "x1", welt.Superadmin)).Status, Is.EqualTo(200), "Positivkontrolle: der Superadmin mit Sitzung");
        Assert.That(await welt.PersonenMitKuerzelAsync("entw"), Has.Count.EqualTo(1));
    }
}
