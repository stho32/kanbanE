using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Der Ausgang der vier Wege (A00179). Gesetzt, Entfernt und Unveraendert tragen die Leseantwort der Aufgabe im Pfad; Besucht (Kreissuche) und Kennungen sind für die Protokollzeile da.
public abstract record Abhaengigkeitsergebnis
{
    private Abhaengigkeitsergebnis() { }

    public sealed record Gesetzt(Aufgabenbild Aufgabe, int Besucht) : Abhaengigkeitsergebnis;
    public sealed record Entfernt(Aufgabenbild Aufgabe) : Abhaengigkeitsergebnis;
    public sealed record Unveraendert(Aufgabenbild Aufgabe) : Abhaengigkeitsergebnis;
    public sealed record NichtGefunden : Abhaengigkeitsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Abhaengigkeitsergebnis;
    public sealed record SelbstVerweis : Abhaengigkeitsergebnis;
    public sealed record Kreis(int Besucht) : Abhaengigkeitsergebnis;
    public sealed record ZuVerzweigt(int Besucht) : Abhaengigkeitsergebnis;
    public sealed record ZuViele : Abhaengigkeitsergebnis;
    public sealed record ZielVoll : Abhaengigkeitsergebnis;
    public sealed record Beschaeftigt : Abhaengigkeitsergebnis;
}
