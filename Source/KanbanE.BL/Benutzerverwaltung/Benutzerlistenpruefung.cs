using System.Globalization;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Benutzerverwaltung;

public static class Benutzerlistenpruefung
{
    private const int VorgabeSeite = 1;
    private const int VorgabeProSeite = 40;
    private const int HoechsteProSeite = 100;
    private const int KleinsteSuchlaenge = 0;

    public static Benutzerlistenpruefergebnis Pruefe(Abfragewert q, Abfragewert seite, Abfragewert proSeite)
    {
        var seitennummer = LiesZahlInSpanne(seite, VorgabeSeite, kleinste: 1, groesste: int.MaxValue);
        if (seitennummer is null)
        {
            return Benutzerlistenpruefergebnis.Ungueltig(Benutzerlistenformgrund.Seite);
        }

        var seitengroesse = LiesZahlInSpanne(proSeite, VorgabeProSeite, kleinste: 1, groesste: HoechsteProSeite);
        if (seitengroesse is null)
        {
            return Benutzerlistenpruefergebnis.Ungueltig(Benutzerlistenformgrund.ProSeite);
        }

        var suchtext = LiesSuchtext(q);
        if (suchtext is null)
        {
            return Benutzerlistenpruefergebnis.Ungueltig(Benutzerlistenformgrund.Suche);
        }

        return Benutzerlistenpruefergebnis.Gueltig(new Benutzerlistenform(suchtext, seitennummer.Value, seitengroesse.Value));
    }

    private static int? LiesZahlInSpanne(Abfragewert wert, int vorgabe, int kleinste, int groesste)
    {
        if (wert.KommtMehrfach)
        {
            return null;
        }

        if (wert.Text is null)
        {
            return vorgabe;
        }

        var istZiffernfolge = int.TryParse(wert.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        var liegtInDerSpanne = istZiffernfolge && zahl >= kleinste && zahl <= groesste;
        if (!liegtInDerSpanne)
        {
            return null;
        }

        return zahl;
    }

    private static string? LiesSuchtext(Abfragewert q)
    {
        if (q.KommtMehrfach)
        {
            return null;
        }

        if (q.Text is null)
        {
            return "";
        }

        return Suchtextregel.Bereinige(q.Text, KleinsteSuchlaenge);
    }
}
