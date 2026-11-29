using KanbanE.BL.Benutzer;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Altbestand
{
    private const string MigrationDerPersonen = "_person.sql";
    private const string MigrationBoardAnsehen = "_board_ansehen.sql";

    private const string LegeSuperadminImStandVorDenPersonenAn = """
        INSERT INTO dbo.Benutzer (Anmeldename, Kuerzel, Name, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (N'superadmin', N'sa', N'Superadmin', @PasswortHash, 1, 0, SYSDATETIMEOFFSET())
        """;

    private const string LegeSuperadminMitPersonAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET());

            SET @PersonId = SCOPE_IDENTITY();

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@PersonId, N'superadmin', @PasswortHash, 1, 0, SYSDATETIMEOFFSET());
        """;

    private const string MiLegtEntwicklungUndSpaeterPrivatAn = """
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             VALUES ('eigen', 'entwicklung', 0),
                    ('eigen', 'privat', 0);

        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId)
             SELECT v.Slug, v.Titel, n.Id, v.AngelegtAm, mi.Id, v.AngelegtAm, mi.Id
               FROM (VALUES ('entwicklung', N'Entwicklung', '2026-10-01T10:00:00+00:00'),
                            ('privat', N'Privat', '2026-10-02T09:30:00+00:00'))
                    AS v (Slug, Titel, AngelegtAm)
               JOIN dbo.Nummernkreis n ON n.Kennung = v.Slug
         CROSS JOIN dbo.Benutzer mi
              WHERE mi.Anmeldename = N'mi';

        INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId,
                                GeaendertAm, GeaendertVonBenutzerId)
             SELECT b.Id, v.Name, v.Position, b.AngelegtAm, b.AngelegtVonBenutzerId, b.AngelegtAm, b.AngelegtVonBenutzerId
               FROM dbo.Board b
         CROSS JOIN (VALUES (N'Zu erledigen', 1), (N'In Arbeit', 2), (N'Erledigt', 3)) AS v (Name, Position);

        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
             SELECT b.Id, b.AngelegtVonBenutzerId, 3
               FROM dbo.Board b;
        """;

    public static async Task RichteSuperadminImStandVorDenPersonenEinAsync(string verbindungszeichenfolge, string passwort)
    {
        await SpieleEinBisVorAsync(verbindungszeichenfolge, MigrationDerPersonen);
        var hash = new Passwort(new Zufall()).Hashe(passwort);
        await FuehreAusAsync(verbindungszeichenfolge, LegeSuperadminImStandVorDenPersonenAn, hash);
    }

    public static async Task RichteMiMitEntwicklungUndPrivatImStandVorBoardAnsehenEinAsync(string verbindungszeichenfolge, string passwortSuperadmin, string passwortMi, string anmeldenameJb, string passwortJb)
    {
        await SpieleEinBisVorAsync(verbindungszeichenfolge, MigrationBoardAnsehen);
        await FuehreAusAsync(verbindungszeichenfolge, LegeSuperadminMitPersonAn, new Passwort(new Zufall()).Hashe(passwortSuperadmin));
        await Benutzeranlage.LegeAnAsync(verbindungszeichenfolge, "mi", passwortMi);
        await Benutzeranlage.LegeAnAsync(verbindungszeichenfolge, anmeldenameJb, passwortJb);
        await FuehreAusAsync(verbindungszeichenfolge, MiLegtEntwicklungUndSpaeterPrivatAn, null);
    }

    private static async Task SpieleEinBisVorAsync(string verbindungszeichenfolge, string endungDerErstenAusgelassenenMigration)
    {
        var davor = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieErsteAusgelassene = migration.Name.EndsWith(endungDerErstenAusgelassenenMigration, StringComparison.Ordinal);
            if (istDieErsteAusgelassene)
            {
                break;
            }

            davor.Add(migration);
        }

        await new MigrationenEinspielen(new Migrationen(davor)).EinspielenAsync(verbindungszeichenfolge, DateTimeOffset.UtcNow);
    }

    private static async Task FuehreAusAsync(string verbindungszeichenfolge, string sql, Passworthash? hash)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        if (hash is not null)
        {
            befehl.Parameters.AddWithValue("@PasswortHash", hash.Wert);
        }

        await befehl.ExecuteNonQueryAsync();
    }
}
