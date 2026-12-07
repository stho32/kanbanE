using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Benutzerverwaltung;

public static class Benutzerlistenpruefung
{
    private const int VorgabeSeite = 1;
    private const int VorgabeProSeite = 40;
    private const int HoechsteProSeite = 100;
    internal const int HoechsteSuchlaenge = 64;

    public static Benutzerlistenpruefergebnis Pruefe(Abfragewert q, Abfragewert seite, Abfragewert proSeite)
    {
        var suche = Suchtext.Lies(q, HoechsteSuchlaenge);
        var suchtext = suche.AlsOptionalerFilter();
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
}
