using System.Text.RegularExpressions;

namespace KanbanE.BL.Migrationen;

public static class Transaktionssteuerung
{
    private static readonly Regex SqlLexeme = new("""
        (?<kommentar>
              --[^\r\n]*
            | /\*(?>[^*/]+|/(?!\*)|\*(?!/)|(?<tiefe>/\*)|(?<-tiefe>\*/))*(?(tiefe)(?!))\*/
        )
        | '(?:''|[^'])*'
        | "(?:""|[^"])*"
        | \[(?:\]\]|[^\]])*\]
        | [\p{L}\p{Nd}\p{M}_@$#]+
        | \S
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant);

    public static string? Finde(string sql)
    {
        string? davor = null;
        string? vorDavor = null;
        foreach (Match lexem in SqlLexeme.Matches(sql))
        {
            var istKommentar = lexem.Groups["kommentar"].Success;
            if (istKommentar)
            {
                continue;
            }

            var token = lexem.Value.ToUpperInvariant();
            var transaktionsbefehl = ErkenneBefehl(token, davor, vorDavor);
            if (transaktionsbefehl is not null)
            {
                return transaktionsbefehl;
            }

            vorDavor = davor;
            davor = token;
        }

        return null;
    }

    private static string? ErkenneBefehl(string token, string? davor, string? vorDavor)
    {
        return (token, davor, vorDavor) switch
        {
            ("COMMIT" or "ROLLBACK", _, _) => token,
            ("TRAN" or "TRANSACTION", "BEGIN" or "SAVE", _) => $"{davor} TRAN",
            ("TRAN" or "TRANSACTION", "DISTRIBUTED", "BEGIN") => "BEGIN DISTRIBUTED TRAN",
            _ => null
        };
    }
}
