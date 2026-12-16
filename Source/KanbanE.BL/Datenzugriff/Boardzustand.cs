namespace KanbanE.BL.Datenzugriff;

internal static class Boardzustand
{
    public static string Aktiv(string alias)
    {
        var nichtGeloescht = NichtGeloescht(alias);
        return $"{nichtGeloescht} AND {alias}.ArchiviertAm IS NULL";
    }

    public static string Archiviert(string alias)
    {
        var nichtGeloescht = NichtGeloescht(alias);
        return $"{nichtGeloescht} AND {alias}.ArchiviertAm IS NOT NULL";
    }

    public static string NichtGeloescht(string alias) => $"{PruefeAlias(alias)}.GeloeschtAm IS NULL";

    public static string Geloescht(string alias) => $"{PruefeAlias(alias)}.GeloeschtAm IS NOT NULL";

    private static string PruefeAlias(string alias)
    {
        var istSqlAlias = !string.IsNullOrEmpty(alias) && char.IsAsciiLetter(alias[0]) && alias.All(char.IsAsciiLetterOrDigit);
        if (!istSqlAlias)
        {
            throw new ArgumentException("Ein Boardalias beginnt mit einem ASCII-Buchstaben und enthält nur ASCII-Buchstaben oder Ziffern.", nameof(alias));
        }

        return alias;
    }
}
