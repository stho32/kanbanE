namespace KanbanE.BL.Boards;

internal static class Boardzustand
{
    public static string Aktiv(string alias)
    {
        var board = PruefeAlias(alias);
        return $"{board}.GeloeschtAm IS NULL AND {board}.ArchiviertAm IS NULL";
    }

    public static string Archiviert(string alias)
    {
        var board = PruefeAlias(alias);
        return $"{board}.GeloeschtAm IS NULL AND {board}.ArchiviertAm IS NOT NULL";
    }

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
