using System.Text.Json;
using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Superadmin;

// R00137 US-2, Kriterium „Aufgabe nur auf gelöschtem oder archiviertem Board“ (Angriffsmatrix I0093 S6), nachgeführt durch ADR-0123 Nachtrag (PO #128, `AI-Team/po-entscheidungen.md`
// Zeilen 591 bis 593; Angriffsmatrix I0128 B1861): Boardwege auf einem gelöschten oder archivierten Board antworten für `sa` wie für mi (404 oder 409). Eine Aufgabe, die nur auf
// einem gelöschten Board liegt, ist „ohne Board“: ihr Anleger (mit verbliebener Rechtezeile) und `sa` ändern und lesen sie, eine dritte Person bekommt für sie dieselbe 404 wie für eine
// unbekannte GUID und ändert nichts. Die Aufgabe nur auf einem archivierten Board bleibt für alle unsichtbar. Alles, was ein Weg als Ziel braucht, legt mi an, bevor das Board
// gelöscht oder archiviert wird.
internal sealed partial class AufgabenOhneAktivesBoard(Superadminzugang sa)
{
    private Eingeladenenwelt Welt => sa.Welt;

    private sealed record Fall(string Slug, Guid Aufgabe, Guid Teilaufgabe, int Teilversion);

    // Die ersten Aufrufe von Aufrufe(fall) sind Wege der Aufgabe (bis einschließlich „GET …/kommentare“), danach folgen Wege des Boards.
    private const int Aufgabenwege = 17;

    // S6.1, S6.2: „Altakte“ von mi gelöscht. Boardwege: sa wie mi. Aufgabenwege: der Anleger mi und sa lesen und ändern, jb (Recht bleibt) bekommt für die Aufgabe dieselbe 404 wie für
    // eine unbekannte GUID und ändert nichts. Die Zahl der 404- und 409-Zellen für Dritte ist nachher nicht kleiner als vorher (alle Wege dieses Falls).
    public async Task<IReadOnlyList<Abweichung>> PruefeGeloeschtesBoardAsync()
    {
        var abweichungen = (await PruefeVerborgenesBoardAsync("Altakte", loeschen: true, vonWeg: Aufgabenwege)).ToList();
        var fall = await BaueFallAsync("Altakte-Aufgabe");
        await Aufgabenbestand.GewaehreAsync(Welt.Verbindung, fall.Slug, AufgabeAnlegen.Jb, 1);
        var geloescht = await Welt.RufeAlsMiAsync("DELETE", $"/api/boards/{fall.Slug}", null);
        Assert.That(geloescht.Status, Is.InRange(200, 299), geloescht.Inhalt);
        var unbekannt = Aufrufe(fall with { Aufgabe = Guid.NewGuid() });
        var aufrufe = Aufrufe(fall);

        var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var dritteZellen = 0;
        for (var index = 0; index < Aufgabenwege; index++)
        {
            var alsJb = Antwortbild.Von(await Welt.RufeAlsJbMitSitzungAsync(aufrufe[index].Methode, aufrufe[index].Pfad, aufrufe[index].Koerper));
            var alsJbUnbekannt = Antwortbild.Von(await Welt.RufeAlsJbMitSitzungAsync(unbekannt[index].Methode, unbekannt[index].Pfad, unbekannt[index].Koerper));
            if (alsJb.Status is 404 or 409)
            {
                dritteZellen++;
            }

            if (alsJb != alsJbUnbekannt)
            {
                abweichungen.Add(new($"{aufrufe[index].Methode} {aufrufe[index].Name}", $"Altakte-Aufgabe: jb (Recht bleibt) bekommt {alsJb}, für eine unbekannte GUID {alsJbUnbekannt}"));
            }
        }

        var nachJb = await Datenbankstand.LiesAsync(Welt.Verbindung);
        if (vorher.Abweichungen(nachJb).Count > 0)
        {
            abweichungen.Add(new("Altakte-Aufgabe", $"jb hat die Aufgabe auf dem gelöschten Board geändert ({string.Join(", ", vorher.Abweichungen(nachJb))})"));
        }

        Assert.That(dritteZellen, Is.EqualTo(Aufgabenwege), "Positivkontrolle: jb bekommt auf allen Aufgabenwegen 404 oder 409 (vorher gaben alle 17 Zellen für mi 404 oder 409)");

        var fortschritt = Koerper(new { prozent = 40, kurzstatus = "Anleger" });
        var alsMi = await Welt.RufeAlsMiAsync("PUT", $"/api/aufgaben/{fall.Aufgabe}/fortschritt", fortschritt);
        var alsSa = await sa.MitSitzungAsync("PUT", $"/api/aufgaben/{fall.Aufgabe}/fortschritt", Koerper(new { prozent = 50, kurzstatus = "Superadmin" }));
        var leseMi = await Welt.RufeAlsMiAsync("GET", $"/api/aufgaben/{fall.Aufgabe}", null);
        var leseSa = await sa.MitSitzungAsync("GET", $"/api/aufgaben/{fall.Aufgabe}", null);
        var leseJb = await Welt.RufeAlsJbMitSitzungAsync("GET", $"/api/aufgaben/{fall.Aufgabe}", null);
        if (alsMi.Status is < 200 or >= 300 || alsSa.Status is < 200 or >= 300)
        {
            abweichungen.Add(new("PUT …/fortschritt", $"Aufgabe nur auf gelöschtem Board: mi (Anleger) {alsMi.Status}, sa {alsSa.Status} — erwartet Erfolg"));
        }

        if (leseMi.Status != 200 || leseSa.Status != 200 || leseJb.Status != 404)
        {
            abweichungen.Add(new("GET /api/aufgaben/{guid}", $"Aufgabe nur auf gelöschtem Board: mi {leseMi.Status}, sa {leseSa.Status} (erwartet 200), jb {leseJb.Status} (erwartet 404)"));
        }

        var stand = await Datenbankleser.LiesIntAsync(Welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeFortschritt WHERE AufgabeId = '{fall.Aufgabe}' AND Prozent = 50;");
        if (stand != 1)
        {
            abweichungen.Add(new("PUT …/fortschritt", "Aufgabe nur auf gelöschtem Board: der Fachstand trägt nicht den Fortschritt, den sa zuletzt gesetzt hat"));
        }

        return abweichungen;
    }

    // S6.5–S6.7: „Altsystem“ archiviert; S6.3: nicht im Umschalter, wohl in der Archivliste.
    public async Task<IReadOnlyList<Abweichung>> PruefeArchiviertesBoardAsync()
    {
        var abweichungen = (await PruefeVerborgenesBoardAsync("Altsystem", loeschen: false, vonWeg: 0)).ToList();
        abweichungen.AddRange(await PruefeUmschalterUndArchivlisteAsync());
        return abweichungen;
    }

    // S6.4: Zurückholen gelingt `sa` wie mi und danach steht das Board im Umschalter.
    public async Task<IReadOnlyList<Abweichung>> PruefeZurueckholenAsync()
    {
        var abweichungen = new List<Abweichung>();
        var fall = await BaueFallAsync("Rueckholung");
        await Welt.RufeAlsMiAsync("PUT", $"/api/boards/{fall.Slug}/archivierung", null);
        var alsSa = await sa.MitSitzungAsync("DELETE", $"/api/boards/{fall.Slug}/archivierung", null);
        if (alsSa.Status is < 200 or >= 300)
        {
            abweichungen.Add(new("DELETE …/archivierung", $"sa holt das Board nicht zurück: {alsSa.Status} {alsSa.Inhalt}"));
        }

        var suche = await Welt.RufeAsync("GET", "/api/boards?q=Rueckholung", null, sa.Sitzung, null);
        if (!suche.Inhalt.Contains($"\"slug\":\"{fall.Slug}\"", StringComparison.Ordinal))
        {
            abweichungen.Add(new("GET /api/boards", $"nach dem Zurückholen findet sa das Board im Umschalter nicht: {suche.Inhalt}"));
        }

        return abweichungen;
    }

    // Eine Aufgabe auf gar keinem Board: ihr Anleger und `sa` ändern und lesen sie; eine dritte Person (mi, wenn jb die Aufgabe angelegt hat) bekommt 404 und ändert nichts.
    // Der Anleger-Fall: mi hat sie angelegt (R00172).
    public async Task<IReadOnlyList<Abweichung>> PruefeVerwaisteAufgabeAsync()
    {
        var abweichungen = new List<Abweichung>();
        var fremde = await BaueFallAsync("Waise");
        await EntferneAllePlatzzeilenAsync(fremde.Aufgabe);
        var jb = await Datenbankleser.BenutzerIdAsync(Welt.Verbindung, AufgabeAnlegen.Jb);
        await Superadminzugang.FuehreAusAsync(Welt.Verbindung, $"UPDATE dbo.Aufgabe SET AngelegtVonBenutzerId = {jb} WHERE Id = '{fremde.Aufgabe}';");

        var fortschritt = Koerper(new { prozent = 40, kurzstatus = "Waise" });
        var alsMi = await Welt.RufeAlsMiAsync("PUT", $"/api/aufgaben/{fremde.Aufgabe}/fortschritt", fortschritt);
        var alsSa = await sa.MitSitzungAsync("PUT", $"/api/aufgaben/{fremde.Aufgabe}/fortschritt", fortschritt);
        if (alsMi.Status != 404)
        {
            abweichungen.Add(new("PUT …/fortschritt", $"mi bekommt für die Aufgabe ohne Board eines anderen {alsMi.Status} statt 404: {alsMi.Inhalt}"));
        }

        if (alsSa.Status is < 200 or >= 300)
        {
            abweichungen.Add(new("PUT …/fortschritt", $"sa ändert die Aufgabe ohne Board nicht: {alsSa.Status} {alsSa.Inhalt}"));
        }

        var leseMi = await Welt.RufeAlsMiAsync("GET", $"/api/aufgaben/{fremde.Aufgabe}", null);
        var leseSa = await sa.MitSitzungAsync("GET", $"/api/aufgaben/{fremde.Aufgabe}", null);
        if (leseMi.Status != 404 || leseSa.Status != 200)
        {
            abweichungen.Add(new("GET /api/aufgaben/{guid}", $"Aufgabe ohne Board eines anderen: mi {leseMi.Status} (erwartet 404), sa {leseSa.Status} (erwartet 200)"));
        }

        var eigene = await BaueFallAsync("Waise-eigen");
        await EntferneAllePlatzzeilenAsync(eigene.Aufgabe);
        var eigenAlsMi = await Welt.RufeAlsMiAsync("PUT", $"/api/aufgaben/{eigene.Aufgabe}/fortschritt", fortschritt);
        var eigenLeseMi = await Welt.RufeAlsMiAsync("GET", $"/api/aufgaben/{eigene.Aufgabe}", null);
        var eigenLeseJb = await Welt.RufeAlsJbMitSitzungAsync("GET", $"/api/aufgaben/{eigene.Aufgabe}", null);
        if (eigenAlsMi.Status is < 200 or >= 300 || eigenLeseMi.Status != 200 || eigenLeseJb.Status != 404)
        {
            abweichungen.Add(new("Aufgabe ohne Board von mi", $"mi ändert {eigenAlsMi.Status} und liest {eigenLeseMi.Status} (erwartet Erfolg), jb liest {eigenLeseJb.Status} (erwartet 404)"));
        }

        return abweichungen;
    }

    private async Task EntferneAllePlatzzeilenAsync(Guid aufgabe)
    {
        await Superadminzugang.FuehreAusAsync(Welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
        var plaetze = await Datenbankleser.LiesIntAsync(Welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
        Assert.That(plaetze, Is.Zero, "Vorbedingung: die Aufgabe liegt auf gar keinem Board");
    }

    // Die Aufrufe ab `vonWeg` (Aufgabenwege davor entfallen, wenn die Aufgabe auf dem gelöschten Board für ihren Anleger gilt).
    private async Task<IReadOnlyList<Abweichung>> PruefeVerborgenesBoardAsync(string titel, bool loeschen, int vonWeg)
    {
        var abweichungen = new List<Abweichung>();
        var fall = await BaueFallAsync(titel);
        string verbergen = $"/api/boards/{fall.Slug}/archivierung";
        var verborgen = await Welt.RufeAlsMiAsync(loeschen ? "DELETE" : "PUT", loeschen ? $"/api/boards/{fall.Slug}" : verbergen, null);
        Assert.That(verborgen.Status, Is.InRange(200, 299), verborgen.Inhalt);

        var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var aufrufe = Aufrufe(fall).Skip(vonWeg).ToList();
        var bildMi = new List<Antwortbild>();
        foreach (var aufruf in aufrufe)
        {
            bildMi.Add(Antwortbild.Von(await Welt.RufeAlsMiAsync(aufruf.Methode, aufruf.Pfad, aufruf.Koerper)));
        }

        var nachMi = await Datenbankstand.LiesAsync(Welt.Verbindung);
        Assert.That(vorher.Abweichungen(nachMi), Is.Empty, $"{titel}: mi ändert auf dem verborgenen Board nichts");
        Assert.That(bildMi.All(bild => bild.Status is 404 or 409), Is.True, $"{titel}: Positivkontrolle — mi bekommt überall 404 oder 409: {string.Join(", ", bildMi)}");
        for (var index = 0; index < aufrufe.Count; index++)
        {
            var aufruf = aufrufe[index];
            var alsSa = Antwortbild.Von(await sa.MitSitzungAsync(aufruf.Methode, aufruf.Pfad, aufruf.Koerper));
            if (alsSa != bildMi[index])
            {
                abweichungen.Add(new($"{aufruf.Methode} {aufruf.Name}", $"{titel}: sa bekommt {alsSa}, mi bekommt {bildMi[index]}"));
            }
        }

        var nachSa = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var verandert = vorher.Abweichungen(nachSa);
        if (verandert.Count > 0)
        {
            abweichungen.Add(new(titel, $"sa hat auf dem verborgenen Board den Fachstand geändert ({string.Join(", ", verandert)})"));
        }

        return abweichungen;
    }

    // Aufgabenwege ohne eigene Vorbereitung (Teilaufgabe, Anwendung und Signal sind vorher da), dazu Lesewege und Boardwege des verborgenen Boards.
    private static IReadOnlyList<(string Methode, string Pfad, string Name, string? Koerper)> Aufrufe(Fall fall)
    {
        var aufgabe = $"/api/aufgaben/{fall.Aufgabe}";
        var board = $"/api/boards/{fall.Slug}";
        return
        [
            ("PUT", aufgabe + "/fortschritt", "/api/aufgaben/{guid}/fortschritt", Koerper(new { prozent = 40, kurzstatus = "Probe" })),
            ("DELETE", aufgabe + "/fortschritt", "/api/aufgaben/{guid}/fortschritt", null),
            ("PUT", aufgabe + "/zustaendige/mi", "/api/aufgaben/{guid}/zustaendige/{kuerzel}", null),
            ("DELETE", aufgabe + "/zustaendige/mi", "/api/aufgaben/{guid}/zustaendige/{kuerzel}", null),
            ("PUT", aufgabe + $"/signale/{Signal}", "/api/aufgaben/{guid}/signale/{schluessel}", null),
            ("DELETE", aufgabe + $"/signale/{Signal}", "/api/aufgaben/{guid}/signale/{schluessel}", null),
            ("PUT", aufgabe + $"/herkunft/{Anwendung}:probe", "/api/aufgaben/{guid}/herkunft/{element}", null),
            ("DELETE", aufgabe + $"/herkunft/{Anwendung}:probe", "/api/aufgaben/{guid}/herkunft/{element}", null),
            ("POST", aufgabe + "/commits", "/api/aufgaben/{guid}/commits", Koerper(new { commits = new[] { $"{Anwendung}:3f2a9c1" } })),
            ("PATCH", aufgabe, "/api/aufgaben/{guid}", Koerper(new { beschreibung = "## Verborgen" })),
            ("POST", aufgabe + "/kommentare", "/api/aufgaben/{guid}/kommentare", Koerper(new { text = "Läuft" })),
            ("POST", aufgabe + "/kommentare", "/api/aufgaben/{guid}/kommentare (Nachtrag)", Koerper(new { text = "Nachtrag", zeitpunkt = "2026-12-01T10:00:00Z" })),
            ("POST", aufgabe + "/teilaufgaben", "/api/aufgaben/{guid}/teilaufgaben", Koerper(new { id = Guid.NewGuid(), text = "Neu" })),
            ("PATCH", aufgabe + $"/teilaufgaben/{fall.Teilaufgabe}", "/api/aufgaben/{guid}/teilaufgaben/{id}", Koerper(new { text = "Geändert" })),
            ("POST", aufgabe + $"/teilaufgaben/{fall.Teilaufgabe}/ausgliedern", "/api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern",
                Koerper(new { board = "entwicklung", version = fall.Teilversion })),
            ("GET", aufgabe, "/api/aufgaben/{guid}", null),
            ("GET", aufgabe + "/kommentare", "/api/aufgaben/{guid}/kommentare", null),
            ("POST", "/api/aufgaben", "/api/aufgaben (auf dem verborgenen Board)", Koerper(new { titel = "Neu", board = fall.Slug })),
            ("GET", board, "/api/boards/{slug}", null),
            ("GET", board + "/rechte", "/api/boards/{slug}/rechte", null),
            ("PUT", board + "/titel", "/api/boards/{slug}/titel", Koerper(new { titel = "Umbenannt" })),
            ("PUT", board + "/info", "/api/boards/{slug}/info", Koerper(new { text = "Info" })),
            ("POST", board + "/spalten", "/api/boards/{slug}/spalten", Koerper(new { name = "Neue Spalte" })),
            ("PUT", board + "/rechte/tk", "/api/boards/{slug}/rechte/{kuerzel}", Koerper(new { stufe = "bearbeiten" })),
            ("PATCH", board + "/fever", "/api/boards/{slug}/fever", Koerper(new { puffer = 20 }))
        ];
    }

    private async Task<IReadOnlyList<Abweichung>> PruefeUmschalterUndArchivlisteAsync()
    {
        var abweichungen = new List<Abweichung>();
        var fall = await BaueFallAsync("Umschalterprobe");
        await Welt.RufeAlsMiAsync("PUT", $"/api/boards/{fall.Slug}/archivierung", null);
        var umschalter = await sa.MitSitzungAsync("GET", "/api/boards?q=Umschalterprobe", null);
        if (umschalter.Inhalt.Contains(fall.Slug, StringComparison.Ordinal))
        {
            abweichungen.Add(new("GET /api/boards", $"das archivierte Board steht im Umschalter von sa: {umschalter.Inhalt}"));
        }

        var archiv = await sa.MitSitzungAsync("GET", "/api/archivierte-boards", null);
        if (!archiv.Inhalt.Contains($"\"slug\":\"{fall.Slug}\"", StringComparison.Ordinal))
        {
            abweichungen.Add(new("GET /api/archivierte-boards", $"die Archivliste von sa nennt das archivierte Board nicht: {archiv.Inhalt}"));
        }

        return abweichungen;
    }

    // Ein Board von mi mit einer Aufgabe, einer Teilaufgabe und einem Kommentar; jb ist eingeladen, tk hat Bearbeiten (Welt des Eingeladenen).
    private async Task<Fall> BaueFallAsync(string titel)
    {
        var angelegt = await Welt.RufeAlsMiAsync("POST", "/api/boards", Koerper(new { titel }));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var slug = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("slug").GetString()!;
        var aufgabe = await Welt.RufeAlsMiAsync("POST", "/api/aufgaben", Koerper(new { titel = "Login reparieren", board = slug }));
        Assert.That(aufgabe.Status, Is.EqualTo(201), aufgabe.Inhalt);
        var guid = JsonDocument.Parse(aufgabe.Inhalt).RootElement.GetProperty("id").GetGuid();
        var teil = Guid.NewGuid();
        var teilantwort = await Welt.RufeAlsMiAsync("POST", $"/api/aufgaben/{guid}/teilaufgaben", Koerper(new { id = teil, text = "Probe" }));
        Assert.That(teilantwort.Status, Is.InRange(200, 299), teilantwort.Inhalt);
        var version = JsonDocument.Parse(teilantwort.Inhalt).RootElement.GetProperty("version").GetInt32();
        return new Fall(slug, guid, teil, version);
    }
}
