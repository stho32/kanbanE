using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Was eine abgewiesene Einrichtung nie berühren darf (Angriffsmatrix I0206): Zeilenzahl und Prüfsumme je Tabelle, dazu Benutzerzeile,
// Ereignisse und Zuständigkeiten als Text.
internal static class Anmeldungsbestand
{
    public static Task<string> StandAsync(string verbindung) => LiesWertAsync(verbindung, """
        SELECT CONCAT('Benutzer ', COUNT_BIG(*), '/', ISNULL(CHECKSUM_AGG(CHECKSUM(Id, PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, GeloeschtAm)), 0),
                      ' Person ', (SELECT COUNT_BIG(*) FROM dbo.Person), '/', (SELECT ISNULL(CHECKSUM_AGG(CHECKSUM(Id, Kuerzel, Name, Art, StillgelegtAm, AngelegtVonBenutzerId)), 0) FROM dbo.Person),
                      ' Ereignis ', (SELECT COUNT_BIG(*) FROM dbo.BenutzerEreignis),
                      ' Sitzung ', (SELECT COUNT_BIG(*) FROM dbo.Sitzung),
                      ' Key ', (SELECT COUNT_BIG(*) FROM dbo.ApiKey),
                      ' Recht ', (SELECT COUNT_BIG(*) FROM dbo.BoardRecht),
                      ' Zustaendige ', (SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige))
          FROM dbo.Benutzer;
        """);

    public static Task<string> BenutzerzeileAsync(string verbindung, string kuerzel) => LiesWertAsync(verbindung, $"""
        SELECT ISNULL((SELECT CONCAT(b.Anmeldename, '|', b.IstSuperadmin, '|', b.MussPasswortAendern, '|', ISNULL(FORMAT(b.GeloeschtAm, 'O'), 'offen'))
                         FROM dbo.Benutzer b
                         JOIN dbo.Person   p ON p.Id = b.PersonId
                        WHERE p.Kuerzel = N'{kuerzel}'), 'keine');
        """);

    public static Task<int> AnzahlBenutzerzeilenAsync(string verbindung, string kuerzel) => ZaehleAsync(verbindung, $"""
        SELECT COUNT(*)
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE p.Kuerzel = N'{kuerzel}';
        """);

    public static Task<int> AnzahlPersonenAsync(string verbindung) => ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Person;");

    public static Task<int> AnzahlEreignisseAsync(string verbindung) => ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BenutzerEreignis;");

    // Je Ereignis: Art, handelnder und betroffener Benutzer als Kürzel, neuer Wert — nach Nr geordnet.
    public static Task<string> EreignisseAsync(string verbindung) => LiesWertAsync(verbindung, """
        SELECT ISNULL(STRING_AGG(CONCAT(e.Art, '|', hp.Kuerzel, '|', bp.Kuerzel, '|', e.NeuerWert), ';') WITHIN GROUP (ORDER BY e.Nr), '')
          FROM dbo.BenutzerEreignis e
          JOIN dbo.Benutzer         hb ON hb.Id = e.BenutzerId
          JOIN dbo.Person           hp ON hp.Id = hb.PersonId
          JOIN dbo.Benutzer         bb ON bb.Id = e.BetroffenerBenutzerId
          JOIN dbo.Person           bp ON bp.Id = bb.PersonId;
        """);

    public static Task<string> ZustaendigeAsync(string verbindung, string titel) => LiesWertAsync(verbindung, $"""
        SELECT ISNULL(STRING_AGG(p.Kuerzel, ',') WITHIN GROUP (ORDER BY p.Kuerzel), '')
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Aufgabe            a ON a.Id = z.AufgabeId
          JOIN dbo.Person             p ON p.Id = z.PersonId
         WHERE a.Titel = N'{titel}';
        """);

    // Die Invarianten der Matrix: kein Agent mit Benutzer, keine Stillgelegte mit offenem Benutzer, höchstens eine Benutzerzeile je Person, genau ein Superadmin.
    public static Task<int> VerletzteInvariantenAsync(string verbindung) => ZaehleAsync(verbindung, """
        SELECT (SELECT COUNT(*) FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id WHERE p.Art = 2)
             + (SELECT COUNT(*) FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id WHERE p.StillgelegtAm IS NOT NULL AND b.GeloeschtAm IS NULL)
             + (SELECT COUNT(*) FROM (SELECT PersonId FROM dbo.Benutzer GROUP BY PersonId HAVING COUNT(*) > 1) mehrfach)
             + (SELECT CASE WHEN COUNT(*) = 1 THEN 0 ELSE 1 END FROM dbo.Benutzer WHERE IstSuperadmin = 1);
        """);

    private static async Task<int> ZaehleAsync(string verbindung, string sql) => (int)(await LiesRohAsync(verbindung, sql) ?? 0);

    private static async Task<string> LiesWertAsync(string verbindung, string sql) => (string)(await LiesRohAsync(verbindung, sql))!;

    private static async Task<object?> LiesRohAsync(string verbindung, string sql)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        return await befehl.ExecuteScalarAsync();
    }
}
