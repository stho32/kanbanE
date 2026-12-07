using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen.Verzeichnis;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

public sealed class AnmeldungsverzeichnisRepository(string verbindungszeichenfolge) : IAnmeldungsverzeichnis
{
    // Die Kennungen stehen als @p0 bis @pN im Text, nie als Wert; auch gelöschte Benutzer gehören dazu (Zustand „gelöscht“).
    private const string LiesAnmeldungenKopf = """
        SELECT b.PersonId, b.Anmeldename, b.MussPasswortAendern, b.GeloeschtAm, b.AngelegtAm, b.IstSuperadmin, b.Id
          FROM dbo.Benutzer b
         WHERE b.PersonId IN (
        """;

    private readonly SqlZugriff _sql = new();

    public Task<Seitenanmeldungen> LiesAsync(IReadOnlyCollection<int> personIds, CancellationToken ct)
    {
        var hatKennungen = personIds.Count > 0;
        if (!hatKennungen)
        {
            return Task.FromResult(new Seitenanmeldungen(new Dictionary<int, Anmeldedaten>(), new Dictionary<int, int>(), new Lesezaehlung(0, 0)));
        }

        var parameter = personIds.Select((id, index) => new Abfrageparameter("@p" + index, id)).ToArray();
        var sql = LiesAnmeldungenKopf + string.Join(", ", parameter.Select(eintrag => eintrag.Name)) + ");";
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, verbindung => LiesGezaehltAsync(verbindung, sql, parameter, ct), ct);
    }

    private static async Task<Seitenanmeldungen> LiesGezaehltAsync(SqlVerbindung sql, string text, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(text, parameter, LiesAnmeldung, ct);
        var lesezaehlung = new Lesezaehlung(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
        var geloeschte = zeilen.Where(zeile => zeile.IstGeloescht).ToDictionary(zeile => zeile.PersonId, zeile => zeile.BenutzerId);
        return new Seitenanmeldungen(zeilen.ToDictionary(zeile => zeile.PersonId, zeile => zeile.Daten), geloeschte, lesezaehlung);
    }

    private static (int PersonId, int BenutzerId, bool IstGeloescht, Anmeldedaten Daten) LiesAnmeldung(SqlDataReader leser)
    {
        var istGeloescht = !leser.IsDBNull(3);
        var zustand = Benutzerzustand.Aus(leser.GetBoolean(2), istGeloescht);
        var daten = new Anmeldedaten(leser.GetString(1), zustand, leser.GetDateTimeOffset(4), leser.GetBoolean(5));
        return (leser.GetInt32(0), leser.GetInt32(6), istGeloescht, daten);
    }
}
