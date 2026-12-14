namespace KanbanE.BL.Aufgaben.Aendern;

// Die Fehlercodes der Feldregeln an einer Stelle: der Einzelweg und der Sammelweg antworten mit denselben Codes (ADR-0098 Entscheidung 5).
public static class Aenderungscodes
{
    public static string Text(Beschreibungsgrund grund) => grund switch
    {
        Beschreibungsgrund.ZuLang => "beschreibung.zu-lang",
        Beschreibungsgrund.UngueltigesZeichen => "beschreibung.ungueltig",
        _ => throw new InvalidOperationException("Unbekannter Grund einer ungültigen Beschreibung.")
    };

    public static string Text(Feldgrund grund) => grund switch
    {
        Feldgrund.TitelUngueltig => "titel.ungueltig",
        Feldgrund.LabelsUngueltig => "labels.ungueltig",
        Feldgrund.FaelligUngueltig => "faellig.ungueltig",
        _ => throw new InvalidOperationException("Unbekannter Grund eines ungültigen Felds.")
    };
}
