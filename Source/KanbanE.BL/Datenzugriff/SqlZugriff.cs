using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

public sealed class SqlZugriff
{
    public async Task<T> MitVerbindungAsync<T>(string verbindungszeichenfolge, Func<SqlVerbindung, Task<T>> aktion, CancellationToken ct = default)
    {
        await using var verbindung = new SqlVerbindung(verbindungszeichenfolge);
        await verbindung.OeffnenAsync(ct);
        return await aktion(verbindung);
    }

    internal async Task<SqlVerbindung> OeffneZumStartAsync(string verbindungszeichenfolge, CancellationToken ct)
    {
        SqlVerbindung? verbindung = null;
        try
        {
            verbindung = new SqlVerbindung(verbindungszeichenfolge);
            await verbindung.OeffnenAsync(ct);
            return verbindung;
        }
        catch (Exception fehler)
        {
            if (verbindung is not null)
            {
                await verbindung.DisposeAsync();
            }

            var konnteNichtVerbinden = fehler is SqlException or ArgumentException or FormatException or InvalidOperationException;
            if (!konnteNichtVerbinden)
            {
                throw;
            }

            var grund = SqlFehlertext.ErsteZeileOhneZugangsdaten(fehler, verbindungszeichenfolge);
            if (SqlFehlertext.ScheitertAmZertifikat(fehler))
            {
                grund = $"{grund} {SqlFehlertext.Zertifikathinweis}";
            }

            throw new StartVerweigertException(Startcode.DatenbankNichtErreichbar, $"Datenbank nicht erreichbar: {grund}", fehler);
        }
    }
}
