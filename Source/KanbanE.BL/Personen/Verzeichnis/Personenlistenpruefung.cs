using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Personen.Verzeichnis;

public static class Personenlistenpruefung
{
    private const int VorgabeSeite = 1;
    private const int VorgabeProSeite = 40;
    private const int HoechsteProSeite = 100;
    private const int KleinsteSuchlaenge = 0;
    private const string Mensch = "human";
    private const string Agent = "agent";

    public static Personenlistenpruefergebnis Pruefe(Abfragewert q, Abfragewert art, Abfragewert filter, Abfragewert seite, Abfragewert proSeite)
    {
        var suchtext = LiesSuchtext(q);
        if (suchtext is null)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Suche);
        }

        var artfilter = LiesArt(art);
        if (!artfilter.IstGueltig)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Art);
        }

        var personenfilter = LiesFilter(filter, art);
        if (personenfilter is null)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Filter);
        }

        var seitennummer = Ziffernspanne.Lies(seite, VorgabeSeite, 1, int.MaxValue);
        if (seitennummer is null)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Seite);
        }

        var seitengroesse = Ziffernspanne.Lies(proSeite, VorgabeProSeite, 1, HoechsteProSeite);
        if (seitengroesse is null)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.ProSeite);
        }

        var form = new Personenlistenform(suchtext, artfilter.Art, (int)seitennummer.Value, (int)seitengroesse.Value, personenfilter.Value);
        return Personenlistenpruefergebnis.Zulaessig(form);
    }

    private static (bool IstGueltig, Personenart? Art) LiesArt(Abfragewert art)
    {
        if (art.KommtMehrfach)
        {
            return (false, null);
        }

        return art.Text switch
        {
            null => (true, null),
            Mensch => (true, Personenart.Mensch),
            Agent => (true, Personenart.Agent),
            _ => (false, null)
        };
    }

    // Eine Anfrage hat eine Lesart: neben `art` (Bestandsclients) ist `filter` nicht zulässig.
    private static Personenfilter? LiesFilter(Abfragewert filter, Abfragewert art)
    {
        if (filter.KommtMehrfach)
        {
            return null;
        }

        if (filter.Text is null)
        {
            return Personenfilter.Alle;
        }

        var kommtMitArt = art.Text is not null;
        if (kommtMitArt)
        {
            return null;
        }

        // Ein leerer Filter ist wie keine Angabe: alle (Angriffsmatrix-I0233 L1).
        if (filter.Text.Length == 0)
        {
            return Personenfilter.Alle;
        }

        return Personenfiltercodes.Lies(filter.Text);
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

        return Personensuchtext.Bereinige(q.Text, KleinsteSuchlaenge);
    }
}
