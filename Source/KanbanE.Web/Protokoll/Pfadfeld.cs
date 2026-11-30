namespace KanbanE.Web.Protokoll;

internal static class Pfadfeld
{
    public const string Bewegungsroute = "/api/boards/{slug}/bewegen";
    private const int Hoechstlaenge = 200;

    public static string Standard(HttpRequest anfrage)
    {
        var pfad = anfrage.Path.Value;
        var istKartenzug = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var rest)
            && rest.Value?.TrimEnd('/').EndsWith("/bewegen", StringComparison.OrdinalIgnoreCase) == true;
        if (istKartenzug)
        {
            return Bewegungsroute;
        }

        var istInfo = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var boardrest)
            && boardrest.Value?.TrimEnd('/').EndsWith("/info", StringComparison.OrdinalIgnoreCase) == true;
        if (istInfo)
        {
            return Boards.BoardInfoEndpunkt.Route;
        }

        return Kappe(pfad);
    }

    // Ein Pfad kommt ungeprüft vom Client: gekappt und mit seiner wahren Länge geschrieben bleibt jede Zeile klein.
    public static string Kappe(string? pfad)
    {
        var text = pfad ?? "";
        if (text.Length <= Hoechstlaenge)
        {
            return text;
        }

        var schnitt = Hoechstlaenge;
        var trenntPaar = char.IsHighSurrogate(text[schnitt - 1]);
        if (trenntPaar)
        {
            schnitt--;
        }

        return text[..schnitt];
    }

    public static int Laenge(string? pfad)
    {
        return pfad?.Length ?? 0;
    }
}
