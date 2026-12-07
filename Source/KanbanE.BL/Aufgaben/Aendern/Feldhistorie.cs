using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aendern;

// Die Historienzeilen der Aufgabenfelder, an einer Stelle: das Ändern schreibt sie je geändertem Feld, das Ausgliedern (ADR-0056 Festlegung 4) je
// übernommenem Feld der neuen Aufgabe. Dieselben Arten, dieselben Werte (Historienwerte), dieselbe Reihenfolge.
internal sealed class Feldhistorie
{
    private readonly EreignisRepository _ereignisse = new();

    // Je geändertem Feld eine Zeile in der Reihenfolge Titel, Klasse, Labels, Fälligkeit, Beschreibung; die Meldung trägt die letzte Nummer.
    public async Task<long> HaengeAnAsync(SqlTransaktion tx, Guid aufgabe, AngemeldeterBenutzer benutzer, Feldaenderungen aenderungen,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        long nummer = 0;
        if (aenderungen.Titel is { } titel)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.titel", titel.Alt, titel.Neu, jetzt, ct);
        }

        if (aenderungen.Klasse is { } klasse)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.klasse", Historienwerte.Klasse(klasse.Alt),
                Historienwerte.Klasse(klasse.Neu), jetzt, ct);
        }

        if (aenderungen.Labels is { } labels)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.labels", Historienwerte.Labels(labels.Alt),
                Historienwerte.Labels(labels.Neu), jetzt, ct);
        }

        if (aenderungen.Faellig is { } faellig)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.faellig", Historienwerte.Faelligkeit(faellig.Alt),
                Historienwerte.Faelligkeit(faellig.Neu), jetzt, ct);
        }

        if (aenderungen.Beschreibung is { } beschreibung)
        {
            nummer = await _ereignisse.AufgabeBeschreibungAnhaengenAsync(tx, aufgabe, benutzer, beschreibung.Text, jetzt, ct);
        }

        return nummer;
    }

    // Die übernommenen Felder einer neuen Aufgabe: die Zeile des Änderungsweges mit dem Vorgänger NULL (es gab nichts davor), Klasse, Labels, Beschreibung.
    public async Task HaengeUebernahmeAnAsync(SqlTransaktion tx, Guid aufgabe, AngemeldeterBenutzer benutzer, int? klasseId, Labelliste labels,
        string? beschreibung, DateTimeOffset jetzt, CancellationToken ct)
    {
        if (klasseId is int klasse)
        {
            await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.klasse", null, Historienwerte.Klasse(klasse), jetzt, ct);
        }

        var hatLabels = labels.Labelanzahl > 0;
        if (hatLabels)
        {
            await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.labels", null, Historienwerte.Labels(labels), jetzt, ct);
        }

        if (beschreibung is not null)
        {
            await _ereignisse.AufgabeBeschreibungAnhaengenAsync(tx, aufgabe, benutzer, beschreibung, jetzt, ct);
        }
    }
}
