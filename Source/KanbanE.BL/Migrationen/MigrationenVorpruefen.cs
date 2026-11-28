using KanbanE.BL.Start;

namespace KanbanE.BL.Migrationen;

internal static class MigrationenVorpruefen
{
    public static void Pruefe(Migrationen alle, Journalzeilen journal, AusstehendeMigrationen ausstehende)
    {
        PruefePruefsummen(alle, journal);
        PruefeTransaktionssteuerung(ausstehende);
    }

    private static void PruefePruefsummen(Migrationen alle, Journalzeilen journal)
    {
        var zeileJeNummer = new Dictionary<int, Journalzeile>();
        foreach (var zeile in journal)
        {
            zeileJeNummer.Add(zeile.Nummer, zeile);
        }

        foreach (var migration in alle)
        {
            var wurdeVeraendert = zeileJeNummer.TryGetValue(migration.Nummer, out var zeile)
                && !string.Equals(zeile.Pruefsumme, migration.Pruefsumme, StringComparison.OrdinalIgnoreCase);
            if (wurdeVeraendert)
            {
                throw new StartVerweigertException(Startcode.Migration, $"Migration {migration.Name} verändert: Prüfsumme weicht vom Journal ab.");
            }
        }
    }

    private static void PruefeTransaktionssteuerung(AusstehendeMigrationen ausstehende)
    {
        foreach (var migration in ausstehende)
        {
            var befehl = Transaktionssteuerung.Finde(migration.Sql);
            if (befehl is not null)
            {
                throw new StartVerweigertException(Startcode.Migration, $"Migration {migration.Name} abgelehnt: enthält Transaktionssteuerung ({befehl}).");
            }
        }
    }
}
