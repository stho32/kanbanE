namespace KanbanE.BL.Aufgaben.Liste;

// Was die Datenbank zu den Filterwerten sagt, gelesen in einer Abfrage (nur die Filter, die gesetzt sind, werden gefragt).
internal sealed record Filteraufloesung(int? BoardId, bool SpalteGibtEs, bool KlasseGibtEs, bool SignalGibtEs, bool ZustaendigeGibtEs);
