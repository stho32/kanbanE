using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Benutzer.Pruefplatz;

public static class PruefplatzFuerBuchung
{
    // Wer keinen Platz bekommt (oder abbricht), hat nichts geprüft: sein Versuch zählt nicht.
    public static async Task<IDisposable?> BelegeOderNimmZurueckAsync(this Pruefplatz pruefplatz, Buchung buchung, CancellationToken ct)
    {
        try
        {
            var platz = await pruefplatz.BelegeAsync(ct);
            if (platz is null)
            {
                buchung.Zuruecknehmen();
            }

            return platz;
        }
        catch
        {
            buchung.Zuruecknehmen();
            throw;
        }
    }
}
