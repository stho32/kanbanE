using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Die geprüfte Wahl einer Seite des Verlaufs (ADR-0121 Festlegung 1, X00015): `limit` 1–100 (Vorgabe 50) und der Cursor `nach`. Jede Abweichung ist null, nie eine Ausnahme;
// die Form hängt nur am Wert, nie an Recht oder Sichtbarkeit und wird vor der Sicht der Aufgabe geprüft.
public sealed record Verlaufswahl(int Limit, Verlaufsschranke? Nach)
{
    public const int VorgabeLimit = 50;
    public const int HoechstesLimit = 100;
    private const string Limitname = "limit";
    private const string Cursorname = "nach";

    public static Verlaufswahl? Aus(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var sindNamenGueltig = werte.All(wert => (wert.Key == Limitname || wert.Key == Cursorname) && !wert.Value.KommtMehrfach);
        if (!sindNamenGueltig)
        {
            return null;
        }

        var limit = Ziffernspanne.Lies(werte.GetValueOrDefault(Limitname, new Abfragewert(null, false)), VorgabeLimit, 1, HoechstesLimit);
        if (limit is null)
        {
            return null;
        }

        var cursorText = werte.GetValueOrDefault(Cursorname)?.Text;
        if (cursorText is null)
        {
            return new Verlaufswahl((int)limit.Value, null);
        }

        var schranke = Verlaufsschranke.Aus(cursorText);
        if (schranke is null)
        {
            return null;
        }

        return new Verlaufswahl((int)limit.Value, schranke);
    }
}
