using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class Personensuche(IPersonenverzeichnis verzeichnis)
{
    private const int HoechsteTrefferzahl = 20;

    public async Task<Personensuchergebnis> SucheAsync(Abfragewert q, CancellationToken ct)
    {
        var gelesenSuchtext = Suchtext.Lies(q, Personenlistenpruefung.HoechsteSuchlaenge);
        var suchtext = (gelesenSuchtext as Suchtextergebnis.Text)?.Wert;
        if (suchtext is null)
        {
            return new Personensuchergebnis.Abgewiesen();
        }

        var gelesen = await verzeichnis.SucheAsync(suchtext, HoechsteTrefferzahl + 1, ct);
        return BildeErgebnis(gelesen);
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
