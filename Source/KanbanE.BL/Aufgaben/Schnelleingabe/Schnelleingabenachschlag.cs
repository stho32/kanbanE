using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Die Mengenabfragen der Auflösung (ADR-0104 Entscheidung 4): höchstens drei, je eine für Personen, Klassen und Anwendungen, gleich viele bei jeder Wortzahl;
// jede über das Repository ihres Besitzers. Beim Anlegen (`sperren`) halten Personen und Anwendungen ihre Sperre bis zum Commit, die Vorschau liest ohne.
internal sealed class Schnelleingabenachschlag
{
    private readonly PersonenRepository _personen = new();
    private readonly KlassenwahlRepository _klassen = new();

    public async Task<Nachschlag> LiesAsync(SqlTransaktion tx, int boardId, Rohtextzerlegung zerlegung, Gesendetefelder gesendet, bool sperren, CancellationToken ct)
    {
        var schluessel = zerlegung.Klassenschluessel.ToList();
        var hatGesendeteKlasse = gesendet.Klasse is not null;
        if (hatGesendeteKlasse)
        {
            schluessel.Add(gesendet.Klasse!);
        }

        var anwendungen = zerlegung.Herkunftswoerter.Select(wort => wort[..wort.IndexOf(':', StringComparison.Ordinal)])
            .Concat(gesendet.Herkunft.Select(angabe => angabe.Kuerzel)).Distinct(StringComparer.Ordinal).ToList();
        return await LiesAsync(tx, boardId, zerlegung.Personen, schluessel, anwendungen, sperren, ct);
    }

    // Die Mengenabfragen für beliebig viele Anfragen zugleich (Listen, ADR-0122): die Vereinigung aller Kürzel, Schlüssel und Anwendungskürzel, höchstens drei Abfragen.
    public async Task<Nachschlag> LiesAsync(SqlTransaktion tx, int boardId, IReadOnlyList<string> personen, IReadOnlyList<string> klassenschluessel,
        IReadOnlyList<string> anwendungskuerzel, bool sperren, CancellationToken ct)
    {
        var anwendungen = anwendungskuerzel.Where(kuerzel => Anwendungskuerzel.Pruefe(kuerzel) is null).Distinct(StringComparer.Ordinal).ToList();
        var personentreffer = await _personen.SchlageNachAsync(tx, personen.Distinct(StringComparer.Ordinal).ToList(), sperren, ct);
        var klassentreffer = await _klassen.SchlageNachAsync(tx, klassenschluessel, boardId, ct);
        var anwendungsids = await AnwendungRepository.SchlageNachAsync(tx, anwendungen, sperren, ct);
        return new Nachschlag(
            personentreffer.ToDictionary(treffer => treffer.Kuerzel, treffer => new Kuerzeltreffer(treffer.Kuerzel, treffer.PersonId, treffer.Name, treffer.IstStillgelegt), StringComparer.Ordinal),
            klassentreffer.ToDictionary(treffer => treffer.Schluessel, treffer => new ErkannteKlasse(treffer.KlasseId, treffer.Schluessel, treffer.Bezeichnung, treffer.Farbe), StringComparer.Ordinal),
            anwendungsids);
    }
}
