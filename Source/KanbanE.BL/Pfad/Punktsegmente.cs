namespace KanbanE.BL.Pfad;

public static class Punktsegmente
{
    private const char Segmenttrenner = '/';
    private const char Abfragebeginn = '?';
    private const char Prozentzeichen = '%';
    private const char Punkt = '.';
    private const int HexziffernHinterProzent = 2;

    // Kestrel löst Dot-Segmente vor der Anwendung auf; geprüft wird deshalb das Rohziel, nie der normalisierte Pfad.
    public static bool EnthaeltEines(string rohziel)
    {
        var pfad = OhneAbfrage(rohziel);
        var segmente = pfad.Split(Segmenttrenner);
        return segmente.Any(IstPunktsegment);
    }

    private static string OhneAbfrage(string rohziel)
    {
        var abfragebeginn = rohziel.IndexOf(Abfragebeginn);
        var hatAbfrage = abfragebeginn >= 0;
        if (hatAbfrage)
        {
            return rohziel[..abfragebeginn];
        }

        return rohziel;
    }

    // Einmal von links nach rechts dekodiert wie Kestrel: ein Prozentzeichen ohne zwei Hexziffern bleibt Zeichen, ein zweites Dekodieren gibt es nicht.
    private static bool IstPunktsegment(string segment)
    {
        var dekodiert = new List<char>(segment.Length);
        var stelle = 0;
        while (stelle < segment.Length)
        {
            var istKodiert = segment[stelle] == Prozentzeichen && HatZweiHexziffernAb(segment, stelle + 1);
            if (istKodiert)
            {
                dekodiert.Add((char)Convert.ToInt32(segment.Substring(stelle + 1, HexziffernHinterProzent), 16));
                stelle += 1 + HexziffernHinterProzent;
            }
            else
            {
                dekodiert.Add(segment[stelle]);
                stelle++;
            }

            var istZuLangFuerEinPunktsegment = dekodiert.Count > 2;
            if (istZuLangFuerEinPunktsegment)
            {
                return false;
            }
        }

        var istEinPunkt = dekodiert.Count == 1 && dekodiert[0] == Punkt;
        var sindZweiPunkte = dekodiert.Count == 2 && dekodiert[0] == Punkt && dekodiert[1] == Punkt;
        return istEinPunkt || sindZweiPunkte;
    }

    private static bool HatZweiHexziffernAb(string text, int stelle)
    {
        var hatPlatz = stelle + HexziffernHinterProzent <= text.Length;
        return hatPlatz && Uri.IsHexDigit(text[stelle]) && Uri.IsHexDigit(text[stelle + 1]);
    }
}
