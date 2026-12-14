using System.Diagnostics;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Matrix Teil 5 (T1–T4, T7, T10, T11): der Ereignisstrom von „Entwicklung“ trägt nichts von „Personal“, der Strom von „Personal“ wird nie geöffnet, und ein Entzug
// schließt den offenen Strom binnen einer Sekunde.
internal sealed class Stromprobe(Sichtbarkeitswelt welt)
{
    private const int Frist = 20;

    // T1, T2: die Adresse von „Personal“ und eine nicht vorhandene bekommen dieselbe Abweisung, kein Strom, kein belegter Platz.
    public async Task<IReadOnlyList<string>> PruefeAbweisungAsync()
    {
        var befunde = new List<string>();
        foreach (var (ausweis, name) in new[] { (new Ausweis("jb", welt.JbSitzung, null), "Sitzung"), (new Ausweis("jb", null, welt.JbBearer), "Key") })
        {
            foreach (var form in new[] { "", "&x=1", "&board=zweites" })
            {
                using var fremd = await welt.Instanz.OeffneStromAsync($"/api/ereignisse?board={Marker.Slug}{form}", ausweis.Sitzung, ausweis.Bearer, Frist);
                using var nichts = await welt.Instanz.OeffneStromAsync($"/api/ereignisse?board=gibt-es-nicht{form}", ausweis.Sitzung, ausweis.Bearer, Frist);
                if (fremd.Status == 200)
                {
                    befunde.Add($"{name}{form}: der Strom von „Personal“ wurde für jb geöffnet");
                }

                var gleich = fremd.Status == nichts.Status && fremd.Inhalt.Replace(Marker.Slug, "X", StringComparison.Ordinal) == nichts.Inhalt.Replace("gibt-es-nicht", "X", StringComparison.Ordinal)
                    && fremd.Kopfzeilen.Where(Gleichbleibend).SequenceEqual(nichts.Kopfzeilen.Where(Gleichbleibend));
                if (!gleich)
                {
                    befunde.Add($"{name}{form}: Antwort für „Personal“ ({fremd.Status} {fremd.Inhalt}) ungleich der für eine nicht vorhandene Adresse ({nichts.Status} {nichts.Inhalt})");
                }

                var verrat = fremd.Status != 200 && fremd.Inhalt.Contains("recht.fehlt", StringComparison.Ordinal);
                if (verrat)
                {
                    befunde.Add($"{name}{form}: 403 recht.fehlt verrät das Board");
                }
            }
        }

        foreach (var form in new[] { "?board=ZQX7!", "?board=" })
        {
            using var a = await welt.Instanz.OeffneStromAsync("/api/ereignisse" + form, welt.JbSitzung, null, Frist);
            using var b = await welt.Instanz.OeffneStromAsync("/api/ereignisse" + form, welt.JbSitzung, null, Frist);
            if (a.Status != b.Status || a.Inhalt != b.Inhalt)
            {
                befunde.Add($"Form {form}: zwei gleiche Anfragen unterscheiden sich");
            }
        }

        return befunde;
    }

    // T3, T4, T11: jb liest den Strom von „Entwicklung“; mi arbeitet erst auf „Personal“ (Aufgabe, Kommentar, Recht, Titel), dann auf „Entwicklung“. Die erste Zeile
    // ist die Aufgabe auf „Entwicklung“ ohne Titel und ohne Marker; nach ihr folgt nichts von „Personal“.
    public async Task<IReadOnlyList<string>> PruefeStromVonEntwicklungAsync()
    {
        var befunde = new List<string>();
        using var strom = await welt.Instanz.OeffneStromAsync($"/api/ereignisse?board={Marker.Entwicklung}", welt.JbSitzung, null, Frist);
        if (strom.Status != 200)
        {
            return [$"jb kann den Strom von „Entwicklung“ nicht öffnen: {strom.Status} {strom.Inhalt}"];
        }

        var ausP = await welt.ReicheAsync("POST", "/api/aufgaben", new { titel = $"{Marker.Text} neu", board = Marker.Slug });
        var guidP = ausP.GetProperty("id").GetGuid();
        await welt.ReicheAsync("POST", $"/api/aufgaben/{guidP}/kommentare", new { text = $"{Marker.Text} zweiter Kommentar" });
        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/jb", new { stufe = "eingeladen" });
        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/titel", new { titel = $"{Marker.Text} umbenannt" });
        await welt.ReicheAsync("POST", $"/api/boards/{Marker.Slug}/termine", new { name = $"{Marker.Text} Termin zwei", datum = Marker.Datum, farbe = "green", linie = "gepunktet", staerke = "duenn" });
        await welt.ReicheAsync("POST", $"/api/boards/{Marker.Slug}/klassen", new { schluessel = "zweite", bezeichnung = $"{Marker.Text} zweite", farbe = "blue" });
        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/erledigt-heisst", new { spalteId = welt.PersonalSpalte });
        await welt.ReicheAsync("PATCH", $"/api/boards/{Marker.Slug}/fever", new { puffer = 55 });
        var zweiteSpalte = await Datenbankleser.LiesIntAsync(welt.Verbindung,
            $"SELECT s.Id FROM dbo.Spalte s JOIN dbo.Board b ON b.Id = s.BoardId WHERE b.Slug = N'{Marker.Slug}' ORDER BY s.Id OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY;");
        var gemeinsam = welt.Aufgaben[$"{Marker.Entwicklung}#3"];
        await welt.ReicheAsync("POST", $"/api/boards/{Marker.Slug}/bewegen", new { aufgabe = gemeinsam, spalte = zweiteSpalte });
        await welt.ReicheAsync("POST", "/api/aufgaben", new { titel = "Eine Aufgabe auf Entwicklung", board = Marker.Entwicklung });
        // Die gemeinsame Aufgabe von „Personal“ aus bewegt: erreicht die Meldung „Entwicklung“ (ADR-0048 8-A), trägt sie keinen Marker und keine Aufgabe von „Personal“;
        // die Spaltennummern sind Zeile 5 der festen Ausnahmeliste. Erreicht sie es nicht, ist nichts durchgesickert.
        var bewegt = await strom.LiesNaechstenAsync();
        var angelegt = bewegt;
        if (bewegt is { Art: "aufgabe.bewegt" })
        {
            angelegt = await strom.LiesNaechstenAsync();
        }
        else
        {
            bewegt = null;
        }

        if (angelegt is null || angelegt.Art != "aufgabe.angelegt")
        {
            befunde.Add($"Zeile des Stroms von „Entwicklung“: erwartet aufgabe.angelegt, war {angelegt?.Art} {angelegt?.Daten}");
        }
        else if (angelegt.Daten.Contains("Eine Aufgabe", StringComparison.Ordinal) || angelegt.Daten.Contains(guidP.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            befunde.Add($"die Stromzeile nennt einen Titel oder die Aufgabe von „Personal“: {angelegt.Daten}");
        }

        foreach (var teil in new[] { bewegt, angelegt })
        {
            var verrat = teil is not null && (teil.Daten.Contains(Marker.Text, StringComparison.OrdinalIgnoreCase) || teil.Daten.Contains(guidP.ToString(), StringComparison.OrdinalIgnoreCase)
                || teil.Art.Contains("recht", StringComparison.Ordinal) || teil.Art.Contains("board.", StringComparison.Ordinal));
            if (verrat)
            {
                befunde.Add($"Stromzeile mit Marker, Aufgabe von „Personal“ oder Recht: {teil!.Art} {teil.Daten}");
            }
        }

        return befunde;
    }

    // T7, T10: Entzug mitten im Lauf — der Schlussrahmen kommt binnen einer Sekunde, danach 404 wie für eine nicht vorhandene Adresse.
    public async Task<IReadOnlyList<string>> PruefeEntzugAsync()
    {
        var befunde = new List<string>();
        using var strom = await welt.Instanz.OeffneStromAsync($"/api/ereignisse?board={Marker.Entwicklung}", welt.JbSitzung, null, Frist);
        if (strom.Status != 200)
        {
            return [$"jb kann den Strom nicht öffnen: {strom.Status} {strom.Inhalt}"];
        }

        var uhr = Stopwatch.StartNew();
        var entzug = await welt.SendeAsync("DELETE", $"/api/boards/{Marker.Entwicklung}/rechte/jb", null, welt.Mi);
        if (entzug.Status != 204)
        {
            return [$"der Entzug scheiterte: {entzug.Status} {entzug.Inhalt}"];
        }

        Stromteil? schluss;
        do
        {
            schluss = await strom.LiesNaechstenAsync();
        }
        while (schluss is { Art: "recht.entzogen" or "recht.geaendert" });
        uhr.Stop();
        if (schluss is null || schluss.Art != "zugriff.beendet")
        {
            befunde.Add($"Schlussrahmen erwartet zugriff.beendet, war {schluss?.Art} {schluss?.Daten}");
        }
        else if (schluss.Daten.Contains(Marker.Text, StringComparison.OrdinalIgnoreCase) || schluss.Daten.Contains(Marker.Entwicklung, StringComparison.Ordinal))
        {
            befunde.Add($"Schlussrahmen nennt Titel oder Slug: {schluss.Daten}");
        }

        if (uhr.Elapsed > TimeSpan.FromSeconds(1))
        {
            befunde.Add($"Schlussrahmen kam nach {uhr.Elapsed.TotalSeconds:F1} s, erwartet höchstens 1 s");
        }

        var danach = await welt.LiesAsync($"/api/boards/{Marker.Entwicklung}", welt.JbSitzung);
        var nichts = await welt.LiesAsync("/api/boards/gibt-es-nicht", welt.JbSitzung);
        befunde.AddRange(Antwortvergleich.Unterschiede("GET /api/boards/{slug}", danach, nichts, new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
        if (danach.Status != 404)
        {
            befunde.Add($"nach dem Entzug erwartet 404, war {danach.Status}");
        }

        return befunde;
    }

    private static bool Gleichbleibend(string kopf) => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase)
        && !kopf.StartsWith("content-length:", StringComparison.OrdinalIgnoreCase);
}
