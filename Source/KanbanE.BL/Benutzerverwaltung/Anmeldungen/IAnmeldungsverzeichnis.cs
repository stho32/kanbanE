namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

public interface IAnmeldungsverzeichnis
{
    // Die Kennungen kommen aus der gelesenen Seite, nie aus der Anfrage; eine Abfrage für alle, unabhängig von der Seitengröße.
    Task<Seitenanmeldungen> LiesAsync(IReadOnlyCollection<int> personIds, CancellationToken ct);
}
