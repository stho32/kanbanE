namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Je Feld drei Zustände: fehlt (bleibt), gesendet mit Wert. Bei Nach heißt ein leeres Ziel „an den Anfang“.
public sealed record Teilaufgabenaenderung(string? Text, bool? Erledigt, Teilaufgabennach? Nach, int? Version)
{
    public bool HatEineAenderung => Text is not null || Erledigt is not null || Nach is not null;
}

// Die Kennung der Teilaufgabe, hinter der die bewegte stehen soll; null heißt an den Anfang.
public sealed record Teilaufgabennach(Teilaufgabenkennung? Ziel);
