namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class PersonenLesen(IPersonenverzeichnis verzeichnis)
{
    public async Task<Personenleseergebnis> AusfuehrenAsync(Lesewert q, Lesewert art, Lesewert filter, Lesewert seite, Lesewert proSeite, CancellationToken ct)
    {
        var pruefung = Personenlistenpruefung.Pruefe(q, art, filter, seite, proSeite);
        if (pruefung.Form is null)
        {
            return new Personenleseergebnis.Abgewiesen(pruefung.Grund!.Value);
        }

        var gelesen = await verzeichnis.LiesSeiteAsync(pruefung.Form, ct);
        return new Personenleseergebnis.Gelesen(gelesen, pruefung.Form);
    }
}
