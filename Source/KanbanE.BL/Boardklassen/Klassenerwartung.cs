namespace KanbanE.BL.Boardklassen;

// Was der Mensch vor sich hatte, als er „Klasse entfernen“ bestätigte: Bezeichnung und Farbe der Klasse (null = nichts erwartet, der Aufrufer bindet sich nicht). Stimmt die Zeile nicht
// mehr damit überein, entfernt der Weg sie nicht — der Mensch hat nie gesehen, was dort jetzt steht.
public sealed record Klassenerwartung(string? Bezeichnung, string? Farbe)
{
    internal bool Trifft(Boardklassenzeile zeile)
    {
        var bezeichnungStimmt = Bezeichnung is null || string.Equals(Bezeichnung, zeile.Bezeichnung, StringComparison.Ordinal);
        var farbeStimmt = Farbe is null || string.Equals(Farbe, zeile.Farbe, StringComparison.OrdinalIgnoreCase);
        return bezeichnungStimmt && farbeStimmt;
    }
}
