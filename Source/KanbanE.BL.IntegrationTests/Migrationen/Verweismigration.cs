using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// Die Migration wird über ihren Namen gefunden, nie über ihre Nummer: wer später auf main kommt, nummeriert beim Rebase um.
internal static class Verweismigration
{
    public const string Namensende = "_verweise_per_primaerschluessel.sql";

    public static bool IstVerweismigration(Migration migration) => migration.Name.EndsWith(Namensende, StringComparison.Ordinal);

    // Spätere Migrationen anderer Karten laufen beim Start auf dem Bestand mit; gezählt wird ab der Verweismigration.
    public static int AnzahlAbVerweismigration()
    {
        var anzahl = 0;
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (anzahl > 0 || IstVerweismigration(migration))
            {
                anzahl++;
            }
        }

        return anzahl;
    }

    public static async Task SpieleEinBisVorAsync(string verbindung)
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (IstVerweismigration(migration))
            {
                break;
            }

            vorher.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);
    }

    public static MigrationenEinspielen MitFehlerAmEnde(string fehler)
    {
        var migrationen = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var gestoert = migration;
            if (IstVerweismigration(migration))
            {
                gestoert = migration with { Sql = migration.Sql + "\n" + fehler };
            }

            migrationen.Add(gestoert);
        }

        return new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(migrationen));
    }
}
