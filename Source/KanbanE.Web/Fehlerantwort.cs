namespace KanbanE.Web;

internal sealed record Fehlerantwort(string Fehler);

internal sealed record Wartezeitantwort(string Fehler, int WartezeitSekunden);
