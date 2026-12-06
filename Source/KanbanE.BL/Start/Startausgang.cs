namespace KanbanE.BL.Start;

public sealed record Startausgang(Startcode Code, string Zeile, string Ursache, Portbelegung? Portdiagnose = null)
{
    private const string Ersetzt = "[geschützt]";
    private const string KeineUrsache = "Keine weitere Ursache verfügbar.";

    public static Startausgang Abbilden(Exception fehler, IReadOnlyCollection<string>? geheimnisse = null)
    {
        if (fehler is StartVerweigertException verweigert)
        {
            var grund = ErsteZeileOderKeine(verweigert.Message);
            return Bilde(verweigert.Code, grund, grund, verweigert.Portdiagnose);
        }

        var ursache = ErsteZeileOderKeine(Verberge(fehler.Message, geheimnisse ?? []));
        var typ = fehler.GetType().Name;
        if (fehler is GeschuetzteStartdiagnose diagnose)
        {
            typ = diagnose.Ursachentyp;
        }

        return Bilde(Startcode.Unerwartet, "Unerwarteter Fehler beim Start.", $"{typ}: {ursache}");
    }

    internal static Exception SchuetzeDiagnose(Exception fehler, IReadOnlyCollection<string> geheimnisse)
    {
        var sichereZeile = ErsteZeileOderKeine(Verberge(fehler.Message, geheimnisse));
        if (fehler is StartVerweigertException verweigert)
        {
            return new StartVerweigertException(verweigert.Code, sichereZeile);
        }

        return new GeschuetzteStartdiagnose(fehler.GetType().Name, sichereZeile);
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

    private static string Verberge(string text, IReadOnlyCollection<string> geheimnisse)
    {
        foreach (var geheimnis in geheimnisse.Where(geheimnis => geheimnis.Length > 0).OrderByDescending(geheimnis => geheimnis.Length))
        {
            text = text.Replace(geheimnis, Ersetzt, StringComparison.Ordinal);
        }

        return text;
    }

    private static string ErsteZeileOderKeine(string text)
    {
        var ersteZeile = ErsteZeile(text);
        var ursacheFehlt = ersteZeile.Length == 0;
        if (ursacheFehlt)
        {
            return KeineUrsache;
        }

        return ersteZeile;
    }

    private static Startausgang Bilde(Startcode code, string grundFuerStderr, string ursache, Portbelegung? portdiagnose = null)
    {
        var zeile = FormattableString.Invariant($"kanbanE: Start verweigert ({(int)code}): {grundFuerStderr}");
        return new Startausgang(code, zeile, ursache, portdiagnose);
    }

    private sealed class GeschuetzteStartdiagnose(string ursachentyp, string sichereZeile) : Exception(sichereZeile)
    {
        public string Ursachentyp { get; } = ursachentyp;
    }
}
