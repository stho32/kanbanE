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
        var suchtext = LiesSuchtext(q);
        if (suchtext is null)
        {
            return Benutzerlistenpruefergebnis.Ungueltig(Benutzerlistenformgrund.Suche);
        }

        var seitennummer = Ziffernspanne.Lies(seite, VorgabeSeite, kleinste: 1, groesste: int.MaxValue);
        if (seitennummer is null)
        {
            return Benutzerlistenpruefergebnis.Ungueltig(Benutzerlistenformgrund.Seite);
        }

        var seitengroesse = Ziffernspanne.Lies(proSeite, VorgabeProSeite, kleinste: 1, groesste: HoechsteProSeite);
        if (seitengroesse is null)
        {
            return Benutzerlistenpruefergebnis.Ungueltig(Benutzerlistenformgrund.ProSeite);
        }

        var form = new Benutzerlistenform(suchtext, (int)seitennummer.Value, (int)seitengroesse.Value);
        return Benutzerlistenpruefergebnis.Gueltig(form);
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
