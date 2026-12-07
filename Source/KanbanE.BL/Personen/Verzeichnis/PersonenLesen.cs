using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class PersonenLesen(IPersonenverzeichnis verzeichnis)
{
    // Der Suchbereich hat keinen Vorgabewert: wer liest, nennt ausdrücklich, ob der Suchtext auch den Anmeldenamen trifft.
    public async Task<Personenleseergebnis> AusfuehrenAsync(Abfragewert q, Abfragewert art, Abfragewert filter, Abfragewert seite, Abfragewert proSeite, Suchbereich suchbereich,
        CancellationToken ct)
    {
        var pruefung = Personenlistenpruefung.Pruefe(q, art, filter, seite, proSeite);
        if (pruefung.Form is null)
        {
            return new Personenleseergebnis.Abgewiesen(pruefung.Grund!.Value);
        }

        var form = pruefung.Form with { Suchbereich = suchbereich };
        var gelesen = await verzeichnis.LiesSeiteAsync(form, ct);
        return new Personenleseergebnis.Gelesen(gelesen, form);
    }
}
