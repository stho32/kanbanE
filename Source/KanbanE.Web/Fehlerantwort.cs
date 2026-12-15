namespace KanbanE.Web;

internal sealed record Fehlerantwort(string Fehler);

// Der Fehler eines Eintrags eines Sammelaufrufs (R00144): dazu der Index des Eintrags in der Anfrage, 0-basiert. Fehler des ganzen Aufrufs tragen ihn nie (Fehlerantwort).
internal sealed record Eintragsfehler(string Fehler, int Eintrag);

internal sealed record Wartezeitantwort(string Fehler, int WartezeitSekunden);
