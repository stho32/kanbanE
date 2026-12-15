using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;

namespace KanbanE.AcceptanceTests.Testfaelle.Ziehen;

// R00156 (I0038), Angriffsmatrix I0038 (L2: das echte Programm): Kontrolle (D1), Reihenfolge der Abweisungen (A, B, E), Besitz (C), Spaltennamen (D), Körper (E).
// Jede abgewiesene Zeile prüft den Zustand der Datenbank vorher und nachher; die Positivkontrolle K1 läuft im selben Lauf.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ZiehenApiTests
{
    [Test]
    public async Task K1_D1_ein_Agent_zieht_die_oberste_Karte_und_eine_leere_Spalte_ist_204_ohne_Koerper()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var erste = await fall.NeueAufgabeAsync();

        var antwort = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, "lauf-7");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var json = JsonDocument.Parse(antwort.Inhalt).RootElement;
        Assert.That(json.GetProperty("aufgabe").GetGuid(), Is.EqualTo(erste));
        Assert.That(json.GetProperty("von").GetProperty("name").GetString(), Is.EqualTo("Zu erledigen"));
        Assert.That(json.GetProperty("nach").GetProperty("name").GetString(), Is.EqualTo("In Arbeit"));
        var reservierung = json.GetProperty("reservierung");
        Assert.That(reservierung.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("entw"));
        Assert.That(reservierung.GetProperty("instanz").GetString(), Is.EqualTo("lauf-7"));
        Assert.That(antwort.Inhalt, Does.Not.Contain("benutzerId").And.Not.Contain("anmeldename"), "F: nie ein Benutzer in der Antwort");
        Assert.That(await fall.SpalteDerAufgabeAsync(erste), Is.EqualTo("In Arbeit"));

        var vorhandene = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, "lauf-7");
        Assert.That(vorhandene.Status, Is.EqualTo(200), "die Karte, die das Board schon hatte");
        var leer = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, "lauf-7");

        Assert.That(leer.Status, Is.EqualTo(204), leer.Inhalt);
        Assert.That(leer.Inhalt, Is.Empty);
    }

    [Test]
    public async Task A_B_E_die_Reihenfolge_der_Abweisungen_401_415_413_Koerper_Kopf_und_jede_Abweisung_aendert_nichts()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.NeueAufgabeAsync();
        var vorher = await fall.ZugzustandAsync();
        var gueltig = JsonSerializer.Serialize(new { von = AlsAgent.ErsteSpalte });

        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(null, "entw", gueltig, "lauf-7"), 401, "anmeldung.erforderlich", "A0 ohne Key");
        AlsAgent.PruefeAbgewiesen(await fall.Keys.RufeAsync("POST", fall.ZiehPfad, fall.Factory, inhalt: gueltig, typ: "text/plain",
            zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7")), 415, "anfrage.kein-json", "E4 text/plain");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", gueltig.PadRight(16385), "lauf-7"), 413, "anfrage.zu-gross", "E1 16385");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", "[]", "lauf-7"), 400, "anfrage.ungueltig", "E5 Feld");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", "null", "lauf-7"), 400, "anfrage.ungueltig", "E5 null");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", "{}", "lauf-7"), 400, "spalte.ungueltig", "D9 ohne von");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", gueltig), 400, "instanz.fehlt", "A2 ohne Kopf");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", gueltig, "lauf 7"), 400, "instanz.ungueltig", "A8 Leerzeichen");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", gueltig, "lauf-7", "lauf-7"), 400, "instanz.ungueltig", "A5 zweimal");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", gueltig, new string('a', 65)), 400, "instanz.ungueltig", "A4 65 Zeichen");
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt");

        Assert.That((await fall.ZieheAsync(fall.Factory, "entw", gueltig, "lauf-7")).Status, Is.EqualTo(200), "Positivkontrolle im selben Lauf");
    }

    [Test]
    public async Task F5_ein_unsichtbares_und_ein_unbekanntes_Board_antworten_byte_gleich_404_auch_ohne_Instanzkopf()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var gueltig = JsonSerializer.Serialize(new { von = AlsAgent.ErsteSpalte });
        var unsichtbar = fall.Keys.FremdesBoard.Slug;

        var erste = await fall.ZieheAufPfadAsync($"/api/boards/{unsichtbar}/ziehen", fall.Factory, "entw", gueltig);
        var zweite = await fall.ZieheAufPfadAsync("/api/boards/gibt-es-nicht/ziehen", fall.Factory, "entw", gueltig);
        var drittes = await fall.ZieheAufPfadAsync("/api/boards/GIBT%20ES/ziehen", fall.Factory, "entw", gueltig);

        AlsAgent.PruefeAbgewiesen(erste, 404, "board.nicht-gefunden", "unsichtbar");
        Assert.That(zweite.Inhalt, Is.EqualTo(erste.Inhalt));
        Assert.That(zweite.Status, Is.EqualTo(404));
        Assert.That(drittes.Inhalt, Is.EqualTo(erste.Inhalt));
    }

    [Test]
    public async Task C1_C7_der_Besitz_ist_das_Paar_aus_Benutzer_und_Kennung_auch_der_Superadmin_uebernimmt_nicht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var karte = await fall.NeueAufgabeAsync();
        var gezogen = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, "lauf-7");
        Assert.That(AlsAgent.AufgabeAus(gezogen), Is.EqualTo(karte));
        var abfrage = $"SELECT CONCAT(BenutzerId, '|', PersonId, '|', Instanz, '|', Beginn) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{karte}'";
        var zeile = await fall.LiesTextAsync(abfrage);

        var andererBenutzer = await fall.ZieheVonAsync(fall.Keys.Admin, "pk", "In Arbeit", "lauf-7");
        var ausErsterSpalte = await fall.ZieheVonAsync(fall.Keys.Admin, "pk", AlsAgent.ErsteSpalte, "lauf-7");

        Assert.That(andererBenutzer.Status, Is.EqualTo(204), "C1/C7: die einzige Karte in „In Arbeit“ gehört einem anderen, auch mit gleicher Kennung");
        Assert.That(ausErsterSpalte.Status, Is.EqualTo(200), "die vorhandene Karte ist frei");
        Assert.That(AlsAgent.AufgabeAus(ausErsterSpalte), Is.Not.EqualTo(karte));
        Assert.That(await fall.LiesTextAsync(abfrage), Is.EqualTo(zeile), "die Reservierung des anderen bleibt unverändert");
    }

    [Test]
    public async Task D2_bis_D9_Schreibvarianten_Sonderzeichen_Typen_und_Laengen_der_Spaltennamen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        foreach (var _ in Enumerable.Range(0, 3))
        {
            await fall.NeueAufgabeAsync();
        }

        var vorher = await fall.ZugzustandAsync();
        foreach (var name in new[]
        {
            "Zu erledigen​", "Zu erledigen\0", "Zu erledigenı", "'; DROP TABLE dbo.Spalte; --", "Zu erledigen' OR 1=1 --", "%", "_", "[Zu erledigen]", "", "   ", new string('x', 201),
            "Gehalt-Eingang"
        })
        {
            var antwort = await fall.ZieheVonAsync(fall.Factory, "entw", name, "lauf-7");
            AlsAgent.PruefeAbgewiesen(antwort, 400, "spalte.ungueltig", $"D „{name}“");
        }

        foreach (var koerper in new[] { """{"von":1}""", """{"von":["Zu erledigen"]}""", """{"von":{}}""", """{"von":true}""", """{"von":null}""",
                     """{"von":"Zu erledigen","nach":5}""", """{"von":"Zu erledigen","nach":""}""", """{"von":"Zu erledigen","nach":"Zu erledigen"}""",
                     """{"von":"Zu erledigen","nach":"zu ERLEDIGEN"}""", """{"von":"Zu erledigen","nach":"Gibt es nicht"}""" })
        {
            AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", koerper, "lauf-7"), 400, "spalte.ungueltig", koerper);
        }

        AlsAgent.PruefeAbgewiesen(await fall.ZieheVonAsync(fall.Factory, "entw", "Erledigt", "lauf-7"), 400, "spalte.keine-folge", "letzte Spalte");
        AlsAgent.PruefeAbgewiesen(await fall.ZieheAsync(fall.Factory, "entw", """{"von":"Zu erledigen","nach":"Zu erledigen","nach":"x"}""", "lauf-7"), 400, "spalte.ungueltig",
            "E6 letzter Wert gewinnt");
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "keine dieser Abweisungen schreibt");

        foreach (var name in new[] { "zu erledigen", " ZU ERLEDIGEN ", "Zu erledigen" })
        {
            Assert.That((await fall.ZieheVonAsync(fall.Factory, "entw", name, "lauf-" + name.Trim().Length)).Status, Is.EqualTo(200), $"D2 „{name}“ trifft");
        }
    }

    [Test]
    public async Task E7_unbekannte_Felder_im_Koerper_haben_keine_Wirkung_und_nach_null_ist_die_Folgespalte()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var tiefere = await fall.NeueAufgabeAsync();
        var oberste = await fall.NeueAufgabeAsync();

        var antwort = await fall.ZieheAsync(fall.Factory, "entw",
            $$"""{"von":"Zu erledigen","nach":null,"aufgabe":"{{tiefere}}","person":"rev","instanz":"fremd","board":"personal","zustaendig":["rev"]}""", "lauf-7");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(AlsAgent.AufgabeAus(antwort), Is.EqualTo(oberste), "die Auswahl bestimmt die Karte, nie der Körper");
        Assert.That(JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("reservierung").GetProperty("instanz").GetString(), Is.EqualTo("lauf-7"));
        Assert.That(await fall.LiesTextAsync($"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{oberste}'"), Is.EqualTo("1"));
    }

    [Test]
    public async Task H8_die_Wegliste_nennt_den_Weg_mit_Wirkung_Zugang_Kopfparameter_und_204_und_die_Groessen_halten_die_Grenzen()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var kurz = await fall.Keys.RufeAsync("GET", "/api/endpunkte", fall.Factory);
        var voll = await fall.Keys.RufeAsync("GET", "/api/endpunkte?format=voll", fall.Factory);
        var dokument = await fall.Keys.RufeAsync("GET", "/api/openapi.json", fall.Factory);

        using var kurzJson = JsonDocument.Parse(kurz.Inhalt);
        var meine = kurzJson.RootElement.GetProperty("endpunkte").EnumerateArray().Where(eintrag => eintrag.GetProperty("pfad").GetString() == "/api/boards/{slug}/ziehen").ToList();
        Assert.That(meine.Select(eintrag => eintrag.GetProperty("methode").GetString()), Is.EqualTo(new[] { "POST" }));
        Assert.That(meine.Single().GetProperty("zugangsgrenze").GetString(), Is.EqualTo("auch-key"));
        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152, Schwelle 22118)");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(KanbanE.AcceptanceTests.Testsprache.Api.Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(KanbanE.AcceptanceTests.Testsprache.Api.Endpunktgrenzen.Vollform));
        using var dokumentJson = JsonDocument.Parse(dokument.Inhalt);
        var post = dokumentJson.RootElement.GetProperty("paths").GetProperty("/api/boards/{slug}/ziehen").GetProperty("post");
        var kopf = post.GetProperty("parameters").EnumerateArray().Single(parameter => parameter.GetProperty("name").GetString() == "X-KanbanE-Instanz");
        Assert.That(kopf.GetProperty("required").GetBoolean(), Is.True);
        Assert.That(post.GetProperty("summary").GetString(), Does.Contain("204"));
    }
}
