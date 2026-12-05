using System.Globalization;

namespace KanbanE.BL.Personen.Verzeichnis;

public static class Personenlistenpruefung
{
    private const int VorgabeSeite = 1;
    private const int HoechsteSeite = 1000;
    private const int VorgabeProSeite = 40;
    private const int HoechsteProSeite = 100;
    private const int KleinsteSuchlaenge = 0;
    private const string Mensch = "human";
    private const string Agent = "agent";
    private const string MitAnmeldung = "mit-anmeldung";
    private const string OhneAnmeldung = "ohne-anmeldung";
    private const string Agenten = "agenten";
    private const string Stillgelegte = "stillgelegte";

    public static Personenlistenpruefergebnis Pruefe(Lesewert q, Lesewert art, Lesewert filter, Lesewert seite, Lesewert proSeite)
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

        var seitennummer = LiesZahlInSpanne(seite, VorgabeSeite, HoechsteSeite);
        if (seitennummer is null)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Seite);
        }

        var seitengroesse = LiesZahlInSpanne(proSeite, VorgabeProSeite, HoechsteProSeite);
        if (seitengroesse is null)
        {
            return Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.ProSeite);
        }

        return Personenlistenpruefergebnis.Zulaessig(new Personenlistenform(suchtext, artfilter.Art, seitennummer.Value, seitengroesse.Value,
            personenfilter.Value));
    }

    private static string? LiesSuchtext(Lesewert q)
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

    private static (bool IstGueltig, Personenart? Art) LiesArt(Lesewert art)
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
    private static Personenfilter? LiesFilter(Lesewert filter, Lesewert art)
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

        return filter.Text switch
        {
            MitAnmeldung => Personenfilter.MitAnmeldung,
            OhneAnmeldung => Personenfilter.OhneAnmeldung,
            Agenten => Personenfilter.Agenten,
            Stillgelegte => Personenfilter.Stillgelegte,
            _ => null
        };
    }

    private static int? LiesZahlInSpanne(Lesewert wert, int vorgabe, int groesste)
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
        var liegtInDerSpanne = istZiffernfolge && zahl >= 1 && zahl <= groesste;
        if (!liegtInDerSpanne)
        {
            return null;
        }

        return zahl;
    }
}
