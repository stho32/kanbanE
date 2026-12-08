namespace KanbanE.BL.Nummernkreise;

// Die einzige Bauform der Anzeige: gespeichert wird nie eine Anzeige (ADR-0061 Entscheidung 3).
public static class Nummernanzeige
{
    public static string Aus(Nummernkreisart art, string kennung, long nummer)
    {
        var trenner = art == Nummernkreisart.Global ? "-" : "#";
        return $"{kennung}{trenner}{nummer}";
    }
}
