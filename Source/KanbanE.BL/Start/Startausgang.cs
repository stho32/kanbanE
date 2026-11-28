namespace KanbanE.BL.Start;

public sealed record Startausgang(Startcode Code, string Zeile)
{
    public static Startausgang Abbilden(Exception fehler)
    {
        if (fehler is StartVerweigertException verweigert)
        {
            return Bilde(verweigert.Code, ErsteZeile(verweigert.Message));
        }

        return Bilde(Startcode.Unerwartet, "Unerwarteter Fehler beim Start.");
    }

    internal static string ErsteZeile(string text)
    {
        var zeilenumbruch = text.AsSpan().IndexOfAny("\r\n\u0085\u2028\u2029");
        var istMehrzeilig = zeilenumbruch >= 0;
        if (istMehrzeilig)
        {
            return text[..zeilenumbruch].Trim();
        }

        return text.Trim();
    }

    private static Startausgang Bilde(Startcode code, string grund)
    {
        var grundFehlt = grund.Length == 0;
        if (grundFehlt)
        {
            grund = "Keine weitere Ursache verfügbar.";
        }

        var zeile = FormattableString.Invariant($"kanbanE: Start verweigert ({(int)code}): {grund}");
        return new Startausgang(code, zeile);
    }
}
