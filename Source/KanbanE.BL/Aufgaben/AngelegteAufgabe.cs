using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben;

public sealed record AngelegteAufgabe(Guid Id, string Kreis, long Nummer, string Titel, int BoardId, string Board, int SpalteId, string Spaltenname,
    Kuerzelliste Zustaendige, Nummernkreisart KreisArt, bool Nachgetragen = false, string? Schluessel = null, AngelegteFelder? Felder = null)
{
    public Aufgabennummer Aufgabennummer => new(KreisArt, Kreis, Nummer);
}

// Was beim Anlegen zusätzlich geschrieben wurde; die Antwort nennt es (nur, was gesetzt ist).
public sealed record AngelegteFelder(string? Klasse, IReadOnlyList<string> Labels, string? Faellig, IReadOnlyList<string> Herkunft);
