using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class Benutzersuche(IBenutzerverzeichnis verzeichnis)
{
    private const int HoechsteTrefferzahl = 20;

    public async Task<Suchergebnis> SucheAsync(Abfragewert q, CancellationToken ct)
    {
        var suchtext = Benutzersuchpruefung.Pruefe(q);
        if (suchtext is null)
        {
            return new Suchergebnis.SuchtextUngueltig();
        }

        var gelesen = await verzeichnis.SucheAsync(suchtext, HoechsteTrefferzahl + 1, ct);
        return BildeErgebnis(gelesen);
    }

    private static Suchergebnis.MitTreffern BildeErgebnis(Benutzersuchzeilen gelesen)
    {
        var gibtEsMehr = gelesen.Zeilenanzahl > HoechsteTrefferzahl;
        var treffer = new List<Suchzeile>(HoechsteTrefferzahl);
        foreach (var zeile in gelesen)
        {
            var istInnerhalbDerGrenze = treffer.Count < HoechsteTrefferzahl;
            if (istInnerhalbDerGrenze)
            {
                treffer.Add(zeile);
            }
        }

        return new Suchergebnis.MitTreffern(new Benutzertreffer(treffer, gelesen.Lesemass), gibtEsMehr);
    }
}
