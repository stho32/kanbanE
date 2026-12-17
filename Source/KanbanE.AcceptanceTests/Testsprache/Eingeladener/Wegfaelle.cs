using System.Text.Json;
using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;

namespace KanbanE.AcceptanceTests.Testsprache.Eingeladener;

// Je Board- oder Aufgabenweg ein gültiges Ziel samt Körper (R00133, Missing-Docs: ein Körper je Weg). Die MENGE der Wege kommt aus
// GET /api/endpunkte, nie von hier: ein Weg der Beschreibung ohne Eintrag unten lässt den Test scheitern, ein Eintrag ohne Weg ebenso.
internal static class Wegfaelle
{
    public static IReadOnlyDictionary<string, Func<Wegziel, Task<Aufruf>>> Alle { get; } = new Dictionary<string, Func<Wegziel, Task<Aufruf>>>
    {
        ["PUT /api/boards/{slug}/titel"] = ziel => Fertig($"/api/boards/{ziel.Slug}/titel", new { titel = "Neuer Titel" }),
        ["PUT /api/boards/{slug}/archivierung"] = ziel => Fertig($"/api/boards/{ziel.Slug}/archivierung"),
        ["DELETE /api/boards/{slug}/archivierung"] = async ziel =>
        {
            await ziel.ReicheAsync("PUT", $"/api/boards/{ziel.Slug}/archivierung", null);
            return new Aufruf($"/api/boards/{ziel.Slug}/archivierung", null);
        },
        ["DELETE /api/boards/{slug}"] = ziel => Fertig($"/api/boards/{ziel.Slug}"),
        ["POST /api/boards/{slug}/kopien"] = ziel => Fertig($"/api/boards/{ziel.Slug}/kopien", new { titel = "Kopie" }),
        ["PUT /api/boards/{slug}/info"] = ziel => Fertig($"/api/boards/{ziel.Slug}/info", new { text = "Neuer Infotext" }),
        ["POST /api/boards/{slug}/bewegen"] = async ziel =>
            new Aufruf($"/api/boards/{ziel.Slug}/bewegen", Koerper(new { aufgabe = ziel.Aufgabe, spalte = await ziel.SpalteAsync(2) })),
        ["POST /api/boards/{slug}/ziehen"] = ziel => Fertig($"/api/boards/{ziel.Slug}/ziehen", new { von = "Zu erledigen" }),
        ["POST /api/aufgaben"] = ziel => Fertig("/api/aufgaben", new { titel = "Neue Aufgabe", board = ziel.Slug }),
        ["POST /api/aufgaben/schnelleingabe"] = ziel => Fertig("/api/aufgaben/schnelleingabe", new { text = "Neue Aufgabe @jb", board = ziel.Slug }),
        ["POST /api/aufgaben/mehrere"] = ziel => Fertig("/api/aufgaben/mehrere", new { board = ziel.Slug, aufgaben = new[] { "Neue Aufgabe" } }),
        ["POST /api/boards/{slug}/spalten"] = ziel => Fertig($"/api/boards/{ziel.Slug}/spalten", new { name = "Neue Spalte" }),
        ["PUT /api/boards/{slug}/spalten/{id}/name"] = async ziel =>
            new Aufruf($"/api/boards/{ziel.Slug}/spalten/{await ziel.SpalteAsync(2)}/name", Koerper(new { name = "Umbenannt" })),
        ["PUT /api/boards/{slug}/spalten/{id}/stelle"] = async ziel =>
            new Aufruf($"/api/boards/{ziel.Slug}/spalten/{await ziel.SpalteAsync(2)}/stelle", Koerper(new { index = 0 })),
        ["PATCH /api/boards/{slug}/spalten/{id}/einstellungen"] = async ziel =>
            new Aufruf($"/api/boards/{ziel.Slug}/spalten/{await ziel.SpalteAsync(2)}/einstellungen", Koerper(new { farbe = "teal" })),
        ["DELETE /api/boards/{slug}/spalten/{id}"] = async ziel =>
        {
            var neu = await ziel.ReicheAsync("POST", $"/api/boards/{ziel.Slug}/spalten", Koerper(new { name = "Überflüssig" }));
            return new Aufruf($"/api/boards/{ziel.Slug}/spalten/{neu.GetProperty("id").GetInt32()}", null);
        },
        ["PUT /api/boards/{slug}/rechte/{kuerzel}"] = ziel => Fertig($"/api/boards/{ziel.Slug}/rechte/tk", new { stufe = "bearbeiten" }),
        ["DELETE /api/boards/{slug}/rechte/{kuerzel}"] = async ziel =>
        {
            await ziel.ReicheAsync("PUT", $"/api/boards/{ziel.Slug}/rechte/tk", Koerper(new { stufe = "bearbeiten" }));
            return new Aufruf($"/api/boards/{ziel.Slug}/rechte/tk", null);
        },
        ["POST /api/boards/{slug}/klassen"] = async ziel =>
        {
            await WaehleEigeneKlassenAsync(ziel);
            return new Aufruf($"/api/boards/{ziel.Slug}/klassen", Koerper(new { schluessel = "fehler", bezeichnung = "Fehler", farbe = "red" }));
        },
        ["PUT /api/boards/{slug}/klassen/{schluessel}"] = async ziel =>
        {
            await LegeKlasseAnAsync(ziel);
            return new Aufruf($"/api/boards/{ziel.Slug}/klassen/fehler", Koerper(new { bezeichnung = "Defekt", farbe = "green" }));
        },
        ["DELETE /api/boards/{slug}/klassen/{schluessel}"] = async ziel =>
        {
            await LegeKlasseAnAsync(ziel);
            return new Aufruf($"/api/boards/{ziel.Slug}/klassen/fehler", null);
        },
        ["PUT /api/boards/{slug}/klassenquelle"] = ziel => Fertig($"/api/boards/{ziel.Slug}/klassenquelle", new { quelle = "keine" }),
        ["POST /api/boards/{slug}/termine"] = ziel => Fertig($"/api/boards/{ziel.Slug}/termine", Termin()),
        ["PUT /api/boards/{slug}/termine/{id}"] = async ziel =>
        {
            var termin = await ziel.ReicheAsync("POST", $"/api/boards/{ziel.Slug}/termine", Koerper(Termin()));
            return new Aufruf($"/api/boards/{ziel.Slug}/termine/{termin.GetProperty("id").GetInt32()}",
                Koerper(new { name = "Verschoben", datum = "2026-12-20", farbe = "red", linie = "gestrichelt", staerke = "dick", version = termin.GetProperty("version").GetInt32() }));
        },
        ["DELETE /api/boards/{slug}/termine/{id}"] = async ziel =>
        {
            var termin = await ziel.ReicheAsync("POST", $"/api/boards/{ziel.Slug}/termine", Koerper(Termin()));
            return new Aufruf($"/api/boards/{ziel.Slug}/termine/{termin.GetProperty("id").GetInt32()}?version={termin.GetProperty("version").GetInt32()}", null);
        },
        ["PUT /api/boards/{slug}/rechnen-ab"] = ziel => Fertig($"/api/boards/{ziel.Slug}/rechnen-ab", new { datum = "2026-01-05" }),
        ["PUT /api/boards/{slug}/erledigt-heisst"] = async ziel =>
            new Aufruf($"/api/boards/{ziel.Slug}/erledigt-heisst", Koerper(new { spalteId = await ziel.SpalteAsync(2) })),
        ["PATCH /api/boards/{slug}/fever"] = ziel => Fertig($"/api/boards/{ziel.Slug}/fever", new { puffer = 20 }),
        ["PUT /api/boards/{slug}/transkripte"] = ziel => Fertig($"/api/boards/{ziel.Slug}/transkripte", new { erfassen = false }),
        ["DELETE /api/boards/{slug}/transkripte"] = ziel => Fertig($"/api/boards/{ziel.Slug}/transkripte"),
        ["PUT /api/boards/{slug}/anwendungen/{kuerzel}"] = ziel => Fertig($"/api/boards/{ziel.Slug}/anwendungen/{Anwendung}"),
        ["DELETE /api/boards/{slug}/anwendungen/{kuerzel}"] = async ziel =>
        {
            await ziel.ReicheAsync("PUT", $"/api/boards/{ziel.Slug}/anwendungen/{Anwendung}", null);
            return new Aufruf($"/api/boards/{ziel.Slug}/anwendungen/{Anwendung}", null);
        },
        ["PATCH /api/aufgaben/{guid}"] = ziel => Fertig(ziel.Aufgabenpfad, new { beschreibung = "## Neu" }),
        // I0036 B3: der Sammelweg trägt keine Aufgabe im Pfad; sein Körper ist ein gültiger Eintrag mit einem Feld, damit der Eingeladene das Recht prüft und nicht an der Tür scheitert.
        ["PATCH /api/aufgaben"] = ziel => Fertig("/api/aufgaben", new { aenderungen = new[] { new { aufgabe = ziel.Aufgabe, titel = "Neu per Sammelaufruf" } } }),
        ["POST /api/aufgaben/{guid}/kommentare"] = ziel => Fertig(ziel.Aufgabenpfad + "/kommentare", new { text = "Läuft" }),
        ["PUT /api/aufgaben/{guid}/herkunft/{element}"] = ziel => Fertig(ziel.Aufgabenpfad + $"/herkunft/{Anwendung}:probe"),
        ["DELETE /api/aufgaben/{guid}/herkunft/{element}"] = async ziel =>
        {
            await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + $"/herkunft/{Anwendung}:probe", null);
            return new Aufruf(ziel.Aufgabenpfad + $"/herkunft/{Anwendung}:probe", null);
        },
        // I0109: vier Wege der Abhängigkeiten; das Gegenstück liegt auf demselben Board, der Eingeladene sieht es und scheitert am Recht.
        ["PUT /api/aufgaben/{guid}/braucht/{vorgaenger}"] = async ziel => new Aufruf(ziel.Aufgabenpfad + $"/braucht/{await ziel.LegeAndereAufgabeAnAsync()}", null),
        ["DELETE /api/aufgaben/{guid}/braucht/{vorgaenger}"] = async ziel =>
        {
            var pfad = ziel.Aufgabenpfad + $"/braucht/{await ziel.LegeAndereAufgabeAnAsync()}";
            await ziel.ReicheAsync("PUT", pfad, null);
            return new Aufruf(pfad, null);
        },
        ["PUT /api/aufgaben/{guid}/verwandt/{andere}"] = async ziel => new Aufruf(ziel.Aufgabenpfad + $"/verwandt/{await ziel.LegeAndereAufgabeAnAsync()}", null),
        ["DELETE /api/aufgaben/{guid}/verwandt/{andere}"] = async ziel =>
        {
            var pfad = ziel.Aufgabenpfad + $"/verwandt/{await ziel.LegeAndereAufgabeAnAsync()}";
            await ziel.ReicheAsync("PUT", pfad, null);
            return new Aufruf(pfad, null);
        },
        ["POST /api/aufgaben/{guid}/commits"] = ziel => Fertig(ziel.Aufgabenpfad + "/commits", new { commits = new[] { $"{Anwendung}:3f2a9c1" } }),
        ["PUT /api/aufgaben/{guid}/signale/{schluessel}"] = ziel => Fertig(ziel.Aufgabenpfad + $"/signale/{Signal}"),
        ["DELETE /api/aufgaben/{guid}/signale/{schluessel}"] = async ziel =>
        {
            await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + $"/signale/{Signal}", null);
            return new Aufruf(ziel.Aufgabenpfad + $"/signale/{Signal}", null);
        },
        // Der Weg verlangt den Kopf X-KanbanE-Instanz; Eingeladenenwelt.RufeAsync setzt ihn an jeden Aufruf dieser Pfade (auch den der Vorbereitung und der Gegenproben).
        ["POST /api/aufgaben/{guid}/reservierung"] = ziel => Fertig(ziel.Aufgabenpfad + "/reservierung"),
        ["DELETE /api/aufgaben/{guid}/reservierung"] = async ziel =>
        {
            await ziel.ReicheAsync("POST", ziel.Aufgabenpfad + "/reservierung", null);
            return new Aufruf(ziel.Aufgabenpfad + "/reservierung", null);
        },
        ["PUT /api/aufgaben/{guid}/zustaendige/{kuerzel}"] = ziel => Fertig(ziel.Aufgabenpfad + "/zustaendige/mi"),
        ["DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}"] = async ziel =>
        {
            await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + "/zustaendige/mi", null);
            return new Aufruf(ziel.Aufgabenpfad + "/zustaendige/mi", null);
        },
        ["PUT /api/aufgaben/{guid}/fortschritt"] = ziel => Fertig(ziel.Aufgabenpfad + "/fortschritt", new { prozent = 50, kurzstatus = "Tests laufen" }),
        ["DELETE /api/aufgaben/{guid}/fortschritt"] = ziel => Fertig(ziel.Aufgabenpfad + "/fortschritt"),
        ["POST /api/aufgaben/{guid}/teilaufgaben"] = ziel => Fertig(ziel.Aufgabenpfad + "/teilaufgaben", new { id = Guid.NewGuid(), text = "Probe" }),
        ["PATCH /api/aufgaben/{guid}/teilaufgaben/{id}"] = async ziel =>
            new Aufruf(ziel.Aufgabenpfad + $"/teilaufgaben/{(await ziel.LegeTeilaufgabeAnAsync("Probe")).Id}", Koerper(new { text = "Geänderte Probe" })),
        ["DELETE /api/aufgaben/{guid}/teilaufgaben/{id}"] = async ziel =>
        {
            var teil = await ziel.LegeTeilaufgabeAnAsync("Probe");
            return new Aufruf(ziel.Aufgabenpfad + $"/teilaufgaben/{teil.Id}?version={teil.Version}", null);
        },
        ["POST /api/aufgaben/{guid}/teilaufgaben/entfernen"] = async ziel =>
        {
            var teil = await ziel.LegeTeilaufgabeAnAsync("Probe");
            return new Aufruf(ziel.Aufgabenpfad + "/teilaufgaben/entfernen",
                Koerper(new { teilaufgaben = new[] { new { id = teil.Id, version = teil.Version } } }));
        },
        ["POST /api/aufgaben/{guid}/teilaufgaben/wiederherstellen"] = async ziel =>
        {
            var teil = await ziel.LegeTeilaufgabeAnAsync("Probe");
            await ziel.ReicheAsync("POST", ziel.Aufgabenpfad + "/teilaufgaben/entfernen", Koerper(new { teilaufgaben = new[] { new { id = teil.Id, version = teil.Version } } }));
            return new Aufruf(ziel.Aufgabenpfad + "/teilaufgaben/wiederherstellen", Koerper(new { teilaufgaben = new[] { teil.Id } }));
        },
        ["POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern"] = async ziel =>
        {
            var teil = await ziel.LegeTeilaufgabeAnAsync("Probe");
            return new Aufruf(ziel.Aufgabenpfad + $"/teilaufgaben/{teil.Id}/ausgliedern", Koerper(new { board = ziel.Slug, version = teil.Version }));
        }
    };

    private static Task<Aufruf> Fertig(string pfad, object? koerper = null)
    {
        string? text = null;
        if (koerper is not null)
        {
            text = Koerper(koerper);
        }

        return Task.FromResult(new Aufruf(pfad, text));
    }

    private static object Termin() => new { name = "Release", datum = "2026-12-15", farbe = "red", linie = "gestrichelt", staerke = "dick" };

    private static Task<JsonElement> WaehleEigeneKlassenAsync(Wegziel ziel) =>
        ziel.ReicheAsync("PUT", $"/api/boards/{ziel.Slug}/klassenquelle", Koerper(new { quelle = "eigene" }));

    private static async Task LegeKlasseAnAsync(Wegziel ziel)
    {
        await WaehleEigeneKlassenAsync(ziel);
        await ziel.ReicheAsync("POST", $"/api/boards/{ziel.Slug}/klassen", Koerper(new { schluessel = "fehler", bezeichnung = "Fehler", farbe = "red" }));
    }
}
