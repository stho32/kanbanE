using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anlegen;

internal static class Anlegebestand
{
    public static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    public static async Task<AngemeldeterBenutzer> RichteSuperadminEinAsync(Testdatenbank datenbank)
    {
        await new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt)).SuperadminFestlegenAsync("korrekt-pferd-42");
        var id = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1"))!;
        return new AngemeldeterBenutzer(id, Superadmin.Anmeldename, Superadmin.Kuerzel, true, Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung);
    }

    public static async Task<int> AnzahlPersonenAsync(Testdatenbank datenbank, string kuerzel)
    {
        return await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, $"SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'{kuerzel}'");
    }

    public static async Task<int> AnzahlBenutzerAsync(Testdatenbank datenbank, string anmeldename)
    {
        return await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, $"SELECT COUNT(*) FROM dbo.Benutzer WHERE Anmeldename = N'{anmeldename}'");
    }

    public static async Task<int> AnzahlPersonenOhneBenutzerAsync(Testdatenbank datenbank)
    {
        return await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, """
            SELECT COUNT(*)
              FROM dbo.Person p
             WHERE NOT EXISTS (SELECT 1
                                 FROM dbo.Benutzer b
                                WHERE b.PersonId = p.Id)
            """);
    }

    public static string MitSprache(string verbindungszeichenfolge, string sprache)
    {
        return $"{verbindungszeichenfolge};Current Language={sprache}";
    }
}
