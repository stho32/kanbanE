namespace KanbanE.Datenzugriff.Migrationen;

public static class AusstehendeMigrationenBestimmen
{
    public static AusstehendeMigrationen Bestimme(Migrationen alle, Journalzeilen journal)
    {
        var eingespielteNummern = new HashSet<int>();
        foreach (var zeile in journal)
        {
            eingespielteNummern.Add(zeile.Nummer);
        }

        var ausstehende = new List<Migration>();
        foreach (var migration in alle)
        {
            var istBereitsEingespielt = eingespielteNummern.Contains(migration.Nummer);
            if (istBereitsEingespielt)
            {
                continue;
            }

            ausstehende.Add(migration);
        }

        ausstehende.Sort((links, rechts) => links.Nummer.CompareTo(rechts.Nummer));
        return new AusstehendeMigrationen(ausstehende);
    }
}
