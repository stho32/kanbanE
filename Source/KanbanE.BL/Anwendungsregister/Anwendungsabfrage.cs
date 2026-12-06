using KanbanE.BL.Anwendungsregister.Remotes;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Anwendungsregister;

// Die eine Abfrage „Anwendungen mit ihren Zuordnungen“ (A00089): Anwendung LEFT JOIN Zuordnung LEFT JOIN Remote, gruppiert im Speicher. Die
// Klon-Adresse einer Zuordnung ist Basis + Pfad; beim Lesen gebildet, nie gespeichert. Eine Abfrage, unabhängig von der Zahl der Anwendungen.
internal static class Anwendungsabfrage
{
    public const string Auswahl = """
        SELECT a.Kuerzel, a.Name, a.Repository, r.Kuerzel, ar.Pfad, r.Basis, ar.KlonenVon
          FROM dbo.Anwendung a
          LEFT JOIN dbo.AnwendungRemote ar ON ar.AnwendungId = a.Id
          LEFT JOIN dbo.GitRemote       r  ON r.Id = ar.RemoteId
        """;
    public const string Ordnung = "\n ORDER BY a.Kuerzel, r.Kuerzel;";

    public static Anwendungszeile LiesZeile(SqlDataReader leser)
    {
        string? repository = null;
        if (!leser.IsDBNull(2))
        {
            repository = leser.GetString(2);
        }

        Zuordnungszeile? zuordnung = null;
        if (!leser.IsDBNull(3))
        {
            zuordnung = new Zuordnungszeile(leser.GetString(3), leser.GetString(4), leser.GetString(5), leser.GetBoolean(6));
        }

        return new Anwendungszeile(leser.GetString(0), leser.GetString(1), repository, zuordnung);
    }

    public static IReadOnlyList<Anwendungsansicht> Gruppiere(IEnumerable<Anwendungszeile> zeilen) =>
        zeilen.GroupBy(zeile => zeile.Kuerzel).Select(Ansicht).ToArray();

    private static Anwendungsansicht Ansicht(IGrouping<string, Anwendungszeile> gruppe)
    {
        var erste = gruppe.First();
        var zuordnungen = gruppe.Where(zeile => zeile.Zuordnung is not null).Select(zeile => zeile.Zuordnung!)
            .Select(zuordnung => new Zuordnung(zuordnung.Remote, zuordnung.Pfad, Klonadresse.Bilde(zuordnung.Basis, zuordnung.Pfad), zuordnung.KlonenVon))
            .ToArray();
        var klonquelle = zuordnungen.FirstOrDefault(zuordnung => zuordnung.KlonenVon);
        return new Anwendungsansicht(erste.Kuerzel, erste.Name, erste.Repository, klonquelle?.Adresse, zuordnungen);
    }

    public sealed record Anwendungszeile(string Kuerzel, string Name, string? Repository, Zuordnungszeile? Zuordnung);

    public sealed record Zuordnungszeile(string Remote, string Pfad, string Basis, bool KlonenVon);
}
