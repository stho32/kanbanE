using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// B1813 (R00169 K1–K6, K9, K10; ADR-0121; Angriffsmatrix I0113): der Weg GET /api/aufgaben/{guid}/verlauf gegen das echte Programm. Welt aus R00042: mi bearbeitet „Entwicklung“,
// Rechnung steht auch auf „Personal“, das mi nicht sieht, Gehalt nur dort.
[TestFixture]
[Category("Akzeptanz")]
public sealed class VerlaufUeberDieApiTests
{
    private static readonly IReadOnlyList<string> Grundfelder = ["art", "nachgetragen", "ueber", "wer", "zeitpunkt"];

    // R00169 Fertig-Kriterium: angelegt, umbenannt, zweimal bewegt — vier Einträge, neueste zuerst, mit Person, Zeitpunkt und bei der Umbenennung altem und neuem Wert.
    [Test]
    public async Task K1_Wenn_eine_Aufgabe_angelegt_umbenannt_und_zweimal_bewegt_wurde_dann_stehen_vier_Eintraege_neueste_zuerst_mit_Person_Zeitpunkt_und_altem_und_neuem_Titel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await fall.WennMiDenTitelAendertUndZweimalBewegtAsync(fall.Login, "Login repariert");

        var antwort = AufgabeLesen.DannIstGelesen(await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D")));

        var eintraege = AufgabeLesen.Eintraege(antwort);
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("art").GetString()), Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.bewegt", "aufgabe.titel", "aufgabe.angelegt" }));
        Assert.That(antwort.GetProperty("anzahl").GetInt64(), Is.EqualTo(4));
        Assert.That(antwort.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        var zeiten = eintraege.Select(eintrag => eintrag.GetProperty("zeitpunkt").GetDateTimeOffset()).ToList();
        Assert.That(zeiten, Is.Ordered.Descending);
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("wer").GetProperty("kuerzel").GetString()), Is.All.EqualTo("mi"));
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("wer").GetProperty("name").GetString()), Is.All.EqualTo("Mira Imhof"));
        var titel = eintraege[2];
        Assert.That(titel.GetProperty("alt").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(titel.GetProperty("neu").GetString(), Is.EqualTo("Login repariert"));
        Assert.That(eintraege[0].GetProperty("von").GetProperty("name").GetString(), Is.EqualTo("Erledigt"));
        Assert.That(eintraege[0].GetProperty("nach").GetProperty("name").GetString(), Is.EqualTo("Zu erledigen"));
        Assert.That(eintraege[1].GetProperty("von").GetProperty("name").GetString(), Is.EqualTo("In Arbeit"));
        Assert.That(eintraege[0].GetProperty("board").GetProperty("slug").GetString(), Is.EqualTo("entwicklung"));
        Assert.That(eintraege[3].GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
    }

    // V2: je Art genau die Felder der Positivliste, nie ein fremdes; ein Idempotenzschlüssel, eine Kennung einer Spalte oder eines Boards verlässt das Haus nie.
    [Test]
    public async Task K2_Wenn_der_Verlauf_gelesen_wird_dann_traegt_jeder_Eintrag_genau_die_Felder_seiner_Art()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await fall.WennMiDenTitelAendertUndZweimalBewegtAsync(fall.Login, "Login repariert");

        var antwort = AufgabeLesen.DannIstGelesen(await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D")));

        var eintraege = AufgabeLesen.Eintraege(antwort);
        Assert.That(AufgabeLesen.Felder(antwort), Is.EqualTo(new[] { "anzahl", "eintraege", "weiter" }));
        Assert.That(AufgabeLesen.Felder(eintraege[0]), Is.EqualTo(Grundfelder.Concat(["board", "nach", "von"]).Order(StringComparer.Ordinal)));
        Assert.That(AufgabeLesen.Felder(eintraege[2]), Is.EqualTo(Grundfelder.Concat(["alt", "neu"]).Order(StringComparer.Ordinal)));
        Assert.That(AufgabeLesen.Felder(eintraege[3]), Is.EqualTo(Grundfelder.Concat(["board", "spalte", "titel", "zustaendige"]).Order(StringComparer.Ordinal)));
        Assert.That(AufgabeLesen.Felder(eintraege[0].GetProperty("wer")), Is.EqualTo(new[] { "kuerzel", "name", "stillgelegt" }));
        Assert.That(AufgabeLesen.Felder(eintraege[0].GetProperty("nach")), Is.EqualTo(new[] { "id", "name" }));
        Assert.That(AufgabeLesen.Felder(eintraege[0].GetProperty("board")), Is.EqualTo(new[] { "slug", "titel" }));
        Assert.That(antwort.GetRawText(), Does.Not.Contain("schluessel").And.Not.Contain("\"key\"").And.Not.Contain("boardId").And.Not.Contain("spalteId").And.Not.Contain("anmeldename"));
    }

    // E1/D3/V0: ein Board, das mi nicht sieht, ergibt anonyme Einträge „bewegt“ für Zugang und Bewegung, byte-gleich bis auf Zeit; nichts davon nennt das Board.
    [Test]
    public async Task K3_Wenn_die_Aufgabe_auf_einem_Board_bewegt_wurde_das_mi_nicht_sieht_dann_stehen_zwei_anonyme_Eintraege_ohne_jeden_Hinweis_auf_das_Board()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await fall.GegebenDieRechnungWurdeAufPersonalZugefuegtUndBewegtAsync();

        var antwort = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Rechnung.ToString("D"));

        var gelesen = AufgabeLesen.DannIstGelesen(antwort);
        var eintraege = AufgabeLesen.Eintraege(gelesen);
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("art").GetString()), Is.EqualTo(new[] { "aufgabe.bewegt-anonym", "aufgabe.bewegt-anonym", "aufgabe.angelegt" }));
        Assert.That(gelesen.GetProperty("anzahl").GetInt64(), Is.EqualTo(3), "die anonymen zählen mit");
        Assert.That(AufgabeLesen.Felder(eintraege[0]), Is.EqualTo(Grundfelder));
        Assert.That(AufgabeLesen.Felder(eintraege[1]), Is.EqualTo(Grundfelder));
        Assert.That(AufgabeLesen.Felder(eintraege[2]), Is.EqualTo(Grundfelder.Concat(["board", "spalte", "titel", "zustaendige"]).Order(StringComparer.Ordinal)), "angelegt wurde die Rechnung auf „Entwicklung“, das mi sieht: mit Ort");
        Assert.That(antwort.Inhalt, Does.Not.Contain("ersonal").And.Not.Contain("\"von\"").And.Not.Contain("\"nach\""));
        Assert.That(string.Concat(eintraege.Take(2).Select(eintrag => eintrag.GetRawText())), Does.Not.Contain("board"), "die anonymen Einträge nennen kein Board");
        var ohneZeit = eintraege.Take(2).Select(eintrag => eintrag.GetProperty("art").GetString() + eintrag.GetProperty("wer").GetRawText() + eintrag.GetProperty("ueber").GetRawText());
        Assert.That(ohneZeit.Distinct().Count(), Is.EqualTo(1), "Zugang und Bewegung sind nicht zu unterscheiden");
    }

    // A1/A2: wer die Aufgabe nicht sieht, bekommt dieselbe Antwort wie bei einer, die es nicht gibt.
    [Test]
    public async Task K4_Wenn_die_Aufgabe_unbekannt_oder_nicht_sichtbar_ist_dann_ist_die_Antwort_Byte_fuer_Byte_gleich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var unsichtbar = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Gehalt.ToString("D"));
        var unbekannt = await fall.WennDerVerlaufGelesenWirdAsync(mi, Guid.NewGuid().ToString("D"));

        AufgabeLesen.DannWurdeAbgewiesen(unsichtbar, 404, "aufgabe.nicht-gefunden");
        Assert.That(unbekannt.Inhalt, Is.EqualTo(unsichtbar.Inhalt));
        Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unbekannt), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar)));
        Assert.That(unsichtbar.Inhalt, Does.Not.Contain("Gehalt"));
    }

    // E3/F-Reihenfolge: ohne Anmeldung 401, dann die Form der Kennung, dann die Form der Abfrage, dann die Sicht — nie von Recht oder Sicht abhängig.
    [Test]
    public async Task K5_Wenn_Anmeldung_Kennung_oder_Abfrage_nicht_stimmen_dann_gilt_die_Reihenfolge_401_aufgabe_ungueltig_verlauf_ungueltig_404()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var unbekannt = Guid.NewGuid().ToString("D");

        var ohneAnmeldung = await fall.WennDerVerlaufGelesenWirdAsync(null, fall.Login.ToString("D"));
        var kennungSchlecht = await fall.WennDerVerlaufGelesenWirdAsync(mi, "keine-guid", "?limit=0");
        var abfrageSchlecht = await fall.WennDerVerlaufGelesenWirdAsync(mi, unbekannt, "?limit=0");
        var abfrageBeiSichtbarer = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D"), "?limit=0");

        Assert.That(ohneAnmeldung.Status, Is.EqualTo(401));
        AufgabeLesen.DannWurdeAbgewiesen(kennungSchlecht, 400, "aufgabe.ungueltig");
        AufgabeLesen.DannWurdeAbgewiesen(abfrageSchlecht, 400, "verlauf.ungueltig");
        Assert.That(abfrageBeiSichtbarer.Inhalt, Is.EqualTo(abfrageSchlecht.Inhalt), "die Form hängt nie an der Sicht");
        foreach (var abfrage in new[] { "?limit=101", "?limit=-1", "?limit=%2B5", "?limit=05", "?limit=1&limit=2", "?nach=1", "?nach=1.2.3", "?nach=abc", "?foo=1", "?nach=00001.1", "?limit=1e1" })
        {
            var schlecht = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D"), abfrage);
            AufgabeLesen.DannWurdeAbgewiesen(schlecht, 400, "verlauf.ungueltig");
        }
    }

    // K6/D6: `limit` und `nach` führen von Seite zu Seite; die Gesamtzahl bleibt, die letzte Seite hat kein `weiter`; der Cursor trägt nur Zeit und Nummer.
    [Test]
    public async Task K6_Wenn_limit_1_gesetzt_wird_dann_fuehrt_weiter_durch_alle_vier_Eintraege_ohne_Wiederholung_und_anzahl_bleibt_vier()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await fall.WennMiDenTitelAendertUndZweimalBewegtAsync(fall.Login, "Login repariert");
        var arten = new List<string>();
        string? nach = null;

        for (var seite = 0; seite < 4; seite++)
        {
            var abfrage = "?limit=1" + (nach is null ? "" : "&nach=" + Uri.EscapeDataString(nach));
            var gelesen = AufgabeLesen.DannIstGelesen(await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D"), abfrage));
            arten.Add(AufgabeLesen.Eintraege(gelesen).Single().GetProperty("art").GetString()!);
            Assert.That(gelesen.GetProperty("anzahl").GetInt64(), Is.EqualTo(4));
            nach = gelesen.GetProperty("weiter").GetString();
            if (seite < 3)
            {
                Assert.That(nach, Does.Match(@"^[1-9][0-9]*\.[0-9]+$"), "Ticks.Nummer, kanonisch");
            }
        }

        Assert.That(arten, Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.bewegt", "aufgabe.titel", "aufgabe.angelegt" }));
        Assert.That(nach, Is.Null, "die letzte Seite hat kein weiter");
    }

    // I0031: der Weg steht für Keys offen, und der Key liest dasselbe wie die Sitzung des Eigentümers.
    [Test]
    public async Task K7_Wenn_mi_mit_Key_und_mit_Sitzung_liest_dann_ist_die_Antwort_gleich_und_der_Key_ist_ein_Lese_Key()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();

        var mitSitzung = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D"));
        var mitKey = await fall.WennDerVerlaufGelesenWirdAsync(null, fall.Login.ToString("D"), autorisierung: key);

        AufgabeLesen.DannIstGelesen(mitSitzung);
        AufgabeLesen.DannIstGelesen(mitKey);
        Assert.That(mitKey.Inhalt, Does.Contain("\"kuerzel\":\"mi\"").And.Contain("aufgabe.angelegt"));
        Assert.That(JsonDocument.Parse(mitKey.Inhalt).RootElement.GetProperty("anzahl").GetInt64(), Is.EqualTo(JsonDocument.Parse(mitSitzung.Inhalt).RootElement.GetProperty("anzahl").GetInt64()));
    }

    // Probe A8: der Weg fällt nicht in die Aufgabennummer (`/api/aufgaben/{kreis}/{nummer}`).
    [Test]
    public async Task K8_Wenn_die_Route_verlauf_heisst_dann_gewinnt_sie_gegen_die_Route_der_Aufgabennummer()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var verlauf = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D"));
        var nummer = await fall.WennGelesenWirdAsync(mi, "entwicklung/1");

        AufgabeLesen.DannIstGelesen(verlauf);
        Assert.That(verlauf.Inhalt, Does.Contain("eintraege"));
        Assert.That(nummer.Inhalt, Does.Not.Contain("eintraege"));
    }

    // E4/K2/B8: jede Antwort — auch 400, 401, 404 — trägt no-store und keinen CORS-Kopf, Schreibmethoden bekommen 405, und Schreibweisen des Pfads öffnen nie eine nicht sichtbare Aufgabe.
    [Test]
    public async Task K9_Wenn_der_Weg_mit_allen_Antwortarten_Methoden_und_Pfadvarianten_gerufen_wird_dann_gelten_no_store_kein_CORS_405_und_nie_eine_fremde_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var login = fall.Login.ToString("D");
        var antworten = new[]
        {
            await fall.WennDerVerlaufGelesenWirdAsync(mi, login),
            await fall.WennDerVerlaufGelesenWirdAsync(mi, login, "?limit=0"),
            await fall.WennDerVerlaufGelesenWirdAsync(null, login),
            await fall.WennDerVerlaufGelesenWirdAsync(mi, Guid.NewGuid().ToString("D"))
        };

        Assert.That(antworten.Select(antwort => antwort.Status), Is.EqualTo(new[] { 200, 400, 401, 404 }));
        foreach (var antwort in antworten)
        {
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"), $"Status {antwort.Status}");
            Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("access-control-"), $"Status {antwort.Status}");
        }

        Assert.That(antworten[0].Kopfzeilen, Has.Some.StartsWith("content-type: application/json"));
        foreach (var methode in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
        {
            var abgewiesen = await fall.WennDerPfadGesendetWirdAsync(mi, methode, $"/api/aufgaben/{login}/verlauf");
            Assert.That(abgewiesen.Status, Is.EqualTo(405), methode.Method);
            Assert.That(abgewiesen.Kopfzeilen, Does.Contain("cache-control: no-store"), methode.Method);
        }

        var gehalt = fall.Gehalt.ToString("D");
        foreach (var pfad in new[] { $"/api/aufgaben/{gehalt}/verlauf/", $"/api/aufgaben/{gehalt.ToUpperInvariant()}/verlauf", $"/api/aufgaben/{gehalt}/verlauf//", $"/api/aufgaben/{gehalt}/verlauf?limit=5&limit=5",
                     $"/api/aufgaben/%2e/{gehalt}/verlauf", $"/api/aufgaben/{gehalt}%2fverlauf", $"/api/aufgaben/{gehalt}/Verlauf" })
        {
            var versuch = await fall.WennDerPfadGesendetWirdAsync(mi, HttpMethod.Get, pfad);
            Assert.That(versuch.Status, Is.Not.EqualTo(200), pfad);
            Assert.That(versuch.Status, Is.LessThan(500), pfad);
            Assert.That(versuch.Inhalt, Does.Not.Contain("Gehalt"), pfad);
        }
    }

    // K1/H1/H2: das Lesen steht mit Aufgabe, Benutzer, Zahl und Grenze im Protokoll — nie mit Titel, Namen oder Werten; die Abweisung ohne Anmeldung schreibt keine solche Zeile.
    [Test]
    public async Task K10_Wenn_der_Verlauf_gelesen_wird_dann_steht_aufgabe_verlauf_gelesen_mit_Zahlen_und_ohne_Titel_Namen_oder_Werte_im_Protokoll()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(logStufe: "Debug");
        await fall.WennMiDenTitelAendertUndZweimalBewegtAsync(fall.Login, "Zebrafink-113-Neu");
        var mi = await fall.MiAsync();

        var gelesen = await fall.WennDerVerlaufGelesenWirdAsync(mi, fall.Login.ToString("D"), "?limit=2");
        await fall.WennDerVerlaufGelesenWirdAsync(null, fall.Login.ToString("D"));
        var protokoll = await fall.DasProtokollNachDemBeendenAsync();

        Assert.That(gelesen.Status, Is.EqualTo(200));
        var zeilen = protokoll.Where(zeile => zeile.Ereignis == "aufgabe.verlauf-gelesen").ToArray();
        Assert.That(zeilen, Has.Length.EqualTo(1), "genau das eine angemeldete Lesen");
        Assert.That(zeilen[0].Zahl("anzahl"), Is.EqualTo(4));
        Assert.That(zeilen[0].Zahl("limit"), Is.EqualTo(2));
        Assert.That(zeilen[0].Roh, Does.Not.Contain("Zebrafink-113").And.Not.Contain("Login reparieren").And.Not.Contain("Mira").And.Not.Contain("Imhof"));
        Assert.That(protokoll.Select(zeile => zeile.Roh), Has.None.Contain("Zebrafink-113"), "kein Wert im ganzen Protokoll des Lesens");
    }
}
