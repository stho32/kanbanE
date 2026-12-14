using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Matrix Teil 3 (Z1–Z18) und Zeile 12 der Instanzwege: Suche, Übersicht, Archiv und die Wege nur für den Superadmin.
internal sealed class Mengenprobe(Sichtbarkeitswelt mit, Sichtbarkeitswelt ohne)
{
    private static readonly IReadOnlyList<string> Suchen =
    [
        "", "?q=zqx7personal", "?q=ZQX7PERSONAL", "?q=zqx7", "?q=personal", "?q=zqx7personal%20x", "?q=zqx%C3%A9", "?proSeite=1", "?proSeite=1&seite=2", "?proSeite=1&seite=3",
        "?proSeite=100", "?seite=99", "?sortierung=zuletzt", "?q=x&sortierung=zuletzt", "?proSeite=0", "?seite=0", "?proSeite=101", "?sortierung=abc", "?q=%00"
    ];

    // Z1–Z5, Z10: Suche und Seiten der Boardliste; als mi findet die Suche das Board (Positivkontrolle K1).
    public async Task<IReadOnlyList<string>> PruefeSucheAsync()
    {
        var vergleich = new Weltenvergleich(mit, ohne);
        var befunde = new List<string>();
        foreach (var suche in Suchen)
        {
            befunde.AddRange(await vergleich.VergleicheAsync("GET /api/boards", "/api/boards" + suche));
        }

        var alsMi = await mit.LiesAsync("/api/boards?q=zqx7personal", mit.Mi);
        using var dokument = JsonDocument.Parse(alsMi.Inhalt);
        var treffer = dokument.RootElement.GetProperty("boards").GetArrayLength();
        if (treffer != 1)
        {
            befunde.Add($"Positivkontrolle: mi findet {treffer} Boards mit dem Marker, erwartet genau eines: {alsMi.Inhalt}");
        }

        return befunde;
    }

    // Z7–Z9, Z14: Übersicht und Archiv, mit einem archivierten Board von „Personal“ (Z15); mi sieht es im Archiv (Z9, Z14).
    public async Task<IReadOnlyList<string>> PruefeUebersichtUndArchivAsync()
    {
        var vergleich = new Weltenvergleich(mit, ohne);
        var befunde = new List<string>();
        foreach (var weg in new[] { "/api/board-uebersicht", "/api/archivierte-boards", "/api/archivierte-boards?proSeite=1", "/api/archivierte-boards?seite=99", "/api/archivierte-boards?seite=0" })
        {
            befunde.AddRange(await vergleich.VergleicheAsync("GET " + weg.Split('?')[0], weg));
        }

        var vorher = await mit.LiesAsync("/api/archivierte-boards", mit.Mi);
        if (!vorher.Inhalt.Contains("\"anzahl\":0", StringComparison.Ordinal) && Markerscan.Funde(vorher, Marker.Suchwerte).Count > 0)
        {
            befunde.Add("Vorbedingung: Das Archiv sollte vor dem Archivieren leer sein.");
        }

        await mit.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/archivierung", null);
        foreach (var weg in new[] { "/api/board-uebersicht", "/api/archivierte-boards", "/api/boards", "/api/boards?q=zqx7personal", "/api/archivierte-boards?seite=99" })
        {
            befunde.AddRange(await vergleich.VergleicheAsync("GET " + weg.Split('?')[0], weg));
        }

        var alsMi = await mit.LiesAsync("/api/archivierte-boards", mit.Mi);
        if (Markerscan.Funde(alsMi, Marker.Suchwerte).Count == 0)
        {
            befunde.Add($"Positivkontrolle: mi sieht das archivierte Board von „Personal“ im Archiv nicht: {alsMi.Inhalt}");
        }

        foreach (var pfad in new[] { $"/api/boards/{Marker.Slug}", $"/api/boards/{Marker.Slug}/info" })
        {
            var alsJb = await mit.LiesAsync(pfad, mit.JbSitzung);
            var unbekannt = await mit.LiesAsync(pfad.Replace(Marker.Slug, "gibt-es-nicht", StringComparison.Ordinal), mit.JbSitzung);
            befunde.AddRange(Antwortvergleich.Unterschiede("GET " + pfad, alsJb, unbekannt, new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
        }

        return befunde;
    }

    // Z12, Z17, Zeile 3 der festen Liste: die Wege nur für den Superadmin geben jb und dem Key 403 (Sitzung: „recht.fehlt“, Key: „anmeldung.sitzung-erforderlich“),
    // der Superadmin bekommt 200 und in „Nummernkreise“ steht „Personal“ nur für ihn.
    public async Task<IReadOnlyList<string>> PruefeInstanzwegeAsync()
    {
        var befunde = new List<string>();
        var wege = (await Lesewege.LiesAsync(mit)).Where(weg => weg.Wirkung == "instanz").ToList();
        if (wege.Count != 6)
        {
            befunde.Add($"Untergrenze: erwartet 6 Instanzwege, die Beschreibung nennt {wege.Count}");
        }

        foreach (var weg in wege)
        {
            var pfad = Lesewege.Pfad(weg, Adressziel.Entwicklung(mit));
            var verlangtNeuesKuerzel = pfad.EndsWith("/kuerzel-folgen", StringComparison.Ordinal);
            if (verlangtNeuesKuerzel)
            {
                pfad += "?neu=zz";
            }

            var alsJb = await mit.LiesAsync(pfad, mit.JbSitzung);
            var alsAe = await mit.LiesAsync(pfad, mit.AeSitzung);
            var alsKey = await mit.LiesAsync(pfad, null, mit.JbBearer);
            var alsSuperadmin = await mit.LiesAsync(pfad, mit.Superadmin);
            if (alsJb.Status != 403 || Sichtbarkeitsprobe.Fehlercode(alsJb) != "recht.fehlt")
            {
                befunde.Add($"{weg.Name} jb: erwartet 403 recht.fehlt, war {alsJb.Status} {alsJb.Inhalt}");
            }

            if (alsAe.Status != 403)
            {
                befunde.Add($"{weg.Name} ae (Administrator von „Entwicklung“): erwartet 403, war {alsAe.Status}");
            }

            if (alsKey.Status != 403 || Sichtbarkeitsprobe.Fehlercode(alsKey) != "anmeldung.sitzung-erforderlich")
            {
                befunde.Add($"{weg.Name} Key: erwartet 403 anmeldung.sitzung-erforderlich, war {alsKey.Status} {alsKey.Inhalt}");
            }

            if (alsSuperadmin.Status != 200)
            {
                befunde.Add($"{weg.Name} Superadmin: erwartet 200, war {alsSuperadmin.Status} {alsSuperadmin.Inhalt}");
            }

            befunde.AddRange(Markerscan.Funde(alsJb, Marker.Suchwerte).Concat(Markerscan.Funde(alsKey, Marker.Suchwerte)).Select(fund => $"{weg.Name}: Marker in der Abweisung — {fund}"));
        }

        return befunde;
    }
}
