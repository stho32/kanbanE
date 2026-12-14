namespace KanbanE.BL.Aufgaben.Commits;

// Welche Verweise eines Aufrufs neu sind: in Aufrufreihenfolge gegen den Bestand und die schon angenommenen Verweise dieses Aufrufs
// (ein deckender Verweis wird übersprungen, nie ersetzt). Die Obergrenze der Aufgabe zählt nach dem Überspringen.
public sealed record Commitauswahl(IReadOnlyList<Commitzeile> Neue, int Uebersprungen, bool IstZuVoll)
{
    public const int HoechstensJeAufgabe = 500;

    public static Commitauswahl Waehle(IReadOnlyList<Commitzeile> bestand, IReadOnlyList<Commitzeile> aufruf)
    {
        var neue = new List<Commitzeile>();
        var uebersprungen = 0;
        foreach (var zeile in aufruf)
        {
            var istSchonDa = bestand.Any(vorhanden => vorhanden.Deckt(zeile)) || neue.Any(angenommen => angenommen.Deckt(zeile));
            if (istSchonDa)
            {
                uebersprungen++;
                continue;
            }

            neue.Add(zeile);
        }

        var istZuVoll = bestand.Count + neue.Count > HoechstensJeAufgabe;
        return new Commitauswahl(neue, uebersprungen, istZuVoll);
    }
}
