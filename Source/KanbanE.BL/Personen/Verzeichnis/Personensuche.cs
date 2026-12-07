using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class Personensuche(IPersonenverzeichnis verzeichnis)
{
    private const int HoechsteTrefferzahl = 20;
    private const int KleinsteSuchlaenge = 1;

    public async Task<Personensuchergebnis> SucheAsync(Abfragewert q, CancellationToken ct)
    {
        var suchtext = PruefeSuchtext(q);
        if (suchtext is null)
        {
            return new Personensuchergebnis.Abgewiesen();
        }

        var gelesen = await verzeichnis.SucheAsync(suchtext, HoechsteTrefferzahl + 1, ct);
        return BildeErgebnis(gelesen);
    }

    private static string? PruefeSuchtext(Abfragewert q)
    {
        var istGenauEinWert = !q.KommtMehrfach && q.Text is not null;
        if (!istGenauEinWert)
        {
            return null;
        }

        return Personensuchtext.Bereinige(q.Text!, KleinsteSuchlaenge);
    }

    private static Personensuchergebnis.Gesucht BildeErgebnis(Personensuchzeilen gelesen)
    {
        var gibtEsMehr = gelesen.Trefferanzahl > HoechsteTrefferzahl;
        var treffer = new List<Personentreffer>(HoechsteTrefferzahl);
        foreach (var zeile in gelesen)
        {
            var liegtInnerhalbDerGrenze = treffer.Count < HoechsteTrefferzahl;
            if (liegtInnerhalbDerGrenze)
            {
                treffer.Add(zeile);
            }
        }

        return new Personensuchergebnis.Gesucht(new Personensuchzeilen(treffer, gelesen.Lesezaehlung), gibtEsMehr);
    }
}
