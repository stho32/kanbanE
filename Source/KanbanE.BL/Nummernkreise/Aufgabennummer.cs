namespace KanbanE.BL.Nummernkreise;

// Die Nummer einer Aufgabe, wie sie jeder Leser liefert: Art und Kennung des Kreises zusammen mit der Zahl; die Anzeige entsteht daraus, sie wird nie gespeichert.
public sealed record Aufgabennummer(Nummernkreisart Art, string Kreis, long Nummer)
{
    public string Anzeige => Nummernanzeige.Aus(Art, Kreis, Nummer);
}
