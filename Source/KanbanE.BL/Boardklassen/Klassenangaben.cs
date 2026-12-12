using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Die Werte einer Klasse so geprüft, wie die Vorgabe sie prüft (Schlüssel, einzeilige Bezeichnung bis 60 Zeichen, Farbe aus der Palette oder als Hex mit Kontrastprobe);
// eine Abweisung nennt das Ergebnis des Interactors in der Reihenfolge Schlüssel, Bezeichnung, Farbe.
internal static class Klassenangaben
{
    public static (Klasse? Klasse, Boardklassenergebnis? Abweisung) Pruefe(int boardId, string? schluessel, string? bezeichnung, string? farbe, Klassenthemen themen)
    {
        if (schluessel is null || bezeichnung is null || farbe is null)
        {
            return (null, new Boardklassenergebnis.AngabeFehlt(boardId));
        }

        var schluesselfehler = Klassenschluessel.Pruefe(schluessel);
        if (schluesselfehler is not null)
        {
            return (null, new Boardklassenergebnis.SchluesselAbgewiesen(boardId, schluesselfehler));
        }

        var getrimmt = Pruefe(boardId, bezeichnung, farbe, themen);
        return (getrimmt.Klasse is { } klasse ? klasse with { Schluessel = schluessel } : null, getrimmt.Abweisung);
    }

    // Nur Bezeichnung und Farbe (das Ändern); der Schlüssel ist dann leer und wird vom Aufrufer gesetzt.
    public static (Klasse? Klasse, Boardklassenergebnis? Abweisung) Pruefe(int boardId, string bezeichnung, string farbe, Klassenthemen themen)
    {
        var wert = Klassenbezeichnung.GueltigerWert(bezeichnung);
        if (wert is null)
        {
            return (null, new Boardklassenergebnis.BezeichnungAbgewiesen(boardId));
        }

        var gepruefteFarbe = Klassenfarbe.Pruefe(farbe, themen);
        if (gepruefteFarbe.Wert is not { } farbwert)
        {
            return (null, new Boardklassenergebnis.FarbeAbgewiesen(boardId, gepruefteFarbe.Fehlercode!));
        }

        return (new Klasse("", wert, farbwert), null);
    }
}
