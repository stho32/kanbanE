namespace KanbanE.BL.Aufgaben.Schnelleingabe;

public sealed record Vorschauanfrage(string? Text, string? Board);

public sealed record Vorschauperson(string Kuerzel, string Name);

public sealed record Vorschauklasse(string Schluessel, string Bezeichnung, string Farbe);

public sealed record Vorschauherkunft(string Anwendung, string Verweis);

// Ein Fehler der Anlage, den die Vorschau vorher zeigt: Feld und Code des Einzelwegs, nie ein Wortlaut; nur bei einer stillgelegten Person die Kürzel (wie die Antwort der Anlage).
public sealed record Vorschaufehler(string Feld, string Code, IReadOnlyList<string>? Kuerzel = null);

public sealed record Vorschaubild(string Titel, IReadOnlyList<Vorschauperson> Zustaendige, Vorschauklasse? Klasse, IReadOnlyList<string> Labels, string? Faellig,
    IReadOnlyList<Vorschauherkunft> Herkunft, IReadOnlyList<string> Text, IReadOnlyList<Vorschaufehler> Fehler);

public abstract record Vorschauergebnis
{
    public sealed record Bild(Vorschaubild Inhalt, int BoardId) : Vorschauergebnis;
    public sealed record OhneBoard : Vorschauergebnis;
    public sealed record OhneSichtbaresBoard : Vorschauergebnis;
    public sealed record OhneBearbeitungsrecht(int BoardId) : Vorschauergebnis;
    public sealed record TextUngueltig(int BoardId) : Vorschauergebnis;
    public sealed record ZuLang(int BoardId) : Vorschauergebnis;
}
