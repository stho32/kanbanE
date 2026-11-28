namespace KanbanE.BL.Benutzer;

public static class Passwortregel
{
    public const int MindestanzahlZeichen = 12;
    public const int HoechstanzahlZeichen = 128;

    public static Passwortpruefung Pruefe(string passwort)
    {
        var anzahlZeichen = passwort.EnumerateRunes().Count();
        var istZuKurz = anzahlZeichen < MindestanzahlZeichen;
        if (istZuKurz)
        {
            return Passwortpruefung.ZuKurz;
        }

        var istZuLang = anzahlZeichen > HoechstanzahlZeichen;
        if (istZuLang)
        {
            return Passwortpruefung.ZuLang;
        }

        return Passwortpruefung.Gueltig;
    }
}
