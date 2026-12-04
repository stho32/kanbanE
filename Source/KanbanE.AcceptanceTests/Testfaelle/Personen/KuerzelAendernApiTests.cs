using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00052 K1–K5 über das echte Programm (B0619, B0622); jede Abweisung mit Positivkontrolle desselben Wegs.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelAendernApiTests
{
    [Test]
    public async Task R00085_Wenn_Folgen_gelesen_werden_dann_traegt_nur_der_Erfolg_einen_stabilen_Personenstand()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await welt.GegebenEinAgentAsync(welt.Superadmin, "entw", "Entwickler");

        var standPk = await welt.StandDerFolgenAsync("pk", "pko");
        var standEntw = await welt.StandDerFolgenAsync("entw", "entw2");
        Assert.That(standPk, Is.Not.EqualTo(standEntw));
        Assert.That(await welt.StandDerFolgenAsync("pk", "pkx"), Is.EqualTo(standPk));

        foreach (var (ziel, neu, cookie, status) in new[]
        {
            ("pk", "PKO", welt.Superadmin, 400), ("pk", "pko", welt.Mi, 403),
            ("zz", "pko", welt.Superadmin, 404), ("pk", "entw", welt.Superadmin, 409)
        })
        {
            var antwort = await welt.FolgenAsync(ziel, neu, cookie);
            Assert.That(antwort.Status, Is.EqualTo(status));
            Assert.That(KuerzelAendern.Standkoepfe(antwort), Is.Empty);
        }

        var wechsel = await welt.BestaetigeMitStandAsync("pk", "pko", welt.Superadmin, standPk);
        Assert.That(wechsel.Status, Is.EqualTo(200));
        Assert.That(KuerzelAendern.Standkoepfe(wechsel), Is.Empty);
        Assert.That(await welt.StandDerFolgenAsync("pko", "pkx"), Is.EqualTo(standPk));
    }

    [Test]
    public async Task R00085_Wenn_die_Bestaetigung_nicht_zur_Person_passt_dann_bleibt_die_Liste_unveraendert()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await welt.GegebenEinAgentAsync(welt.Superadmin, "entw", "Entwickler");

        var listeVorher = await welt.PersonenlisteAsync();
        var eigenerStand = await welt.StandDerFolgenAsync("pk", "pko");
        var fremderStand = await welt.StandDerFolgenAsync("entw", "entw2");
        var angaben = new[] { fremderStand, "\"person-0\"", "*", "W/" + eigenerStand, $"{eigenerStand}, {eigenerStand}", "" };
        foreach (var angabe in angaben)
        {
            var antwort = await welt.BestaetigeMitStandAsync("pk", "pko", welt.Superadmin, angabe);
            Assert.That(antwort.Status, Is.EqualTo(412));
            Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"person.ausgetauscht"}"""));
            Assert.That(KuerzelAendern.Standkoepfe(antwort), Is.Empty);
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("Cache-Control: no-store").IgnoreCase);
        }

        Assert.That(await welt.PersonenlisteAsync(), Is.EquivalentTo(listeVorher));
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");
        var eintraege = await welt.ProtokollNachDemBeendenAsync();
        var abweisungen = eintraege.Where(zeile =>
            zeile.Contains("\"ereignis\":\"person.kuerzel-abgewiesen\"", StringComparison.Ordinal) &&
            zeile.Contains("\"grund\":\"ausgetauscht\"", StringComparison.Ordinal));
        var abgewieseneAnfragen = abweisungen.Select(Anfragekennung).ToHashSet(StringComparer.Ordinal);
        Assert.That(abgewieseneAnfragen, Has.Count.EqualTo(angaben.Length));
        Assert.That(eintraege.Any(zeile => zeile.Contains("person-0", StringComparison.Ordinal)), Is.False);
    }

    private static string Anfragekennung(string protokollzeile)
    {
        using var dokument = JsonDocument.Parse(protokollzeile);
        return dokument.RootElement.GetProperty("anfrage").GetString()!;
    }

    [Test]
    public async Task R00085_Wenn_weitere_Pruefungen_fehlschlagen_dann_gilt_die_Reihenfolge_Recht_Person_Stand_neues_Kuerzel()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        const string stand = "\"person-0\"";

        var eigenerStand = await welt.StandDerFolgenAsync("pk", "pko");
        KuerzelAendern.PruefeAbgewiesen(await welt.BestaetigeMitStandAsync("pk", "pko", welt.Mi, eigenerStand), 403, "recht.fehlt");
        KuerzelAendern.PruefeAbgewiesen(await welt.BestaetigeMitStandAsync("zz", "PKO", welt.Superadmin, stand), 404, "person.unbekannt");
        KuerzelAendern.PruefeAbgewiesen(await welt.BestaetigeMitStandAsync("pk", "PKO", welt.Superadmin, stand), 412, "person.ausgetauscht");
        KuerzelAendern.PruefeAbgewiesen(await welt.BestaetigeMitStandAsync("pk", "PKO", welt.Superadmin, eigenerStand), 400, "kuerzel.ungueltig");
    }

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
