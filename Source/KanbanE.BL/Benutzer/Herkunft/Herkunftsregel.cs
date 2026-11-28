namespace KanbanE.BL.Benutzer.Herkunft;

public static class Herkunftsregel
{
    private static readonly string[] LesendeMethoden = ["GET", "HEAD", "OPTIONS"];
    private static readonly string[] FremdeAbrufStellen = ["same-site", "cross-site"];

    public static bool IstZulaessig(string methode, string schema, string host, string? herkunft, string? abrufStelle)
    {
        var istLesend = LesendeMethoden.Contains(methode, StringComparer.OrdinalIgnoreCase);
        if (istLesend)
        {
            return true;
        }

        var nenntHerkunft = !string.IsNullOrEmpty(herkunft);
        if (nenntHerkunft)
        {
            return IstEigeneHerkunft(schema, host, herkunft!);
        }

        var kommtVonFremderStelle = FremdeAbrufStellen.Contains(abrufStelle, StringComparer.OrdinalIgnoreCase);
        return !kommtVonFremderStelle;
    }

    private static bool IstEigeneHerkunft(string schema, string host, string herkunft)
    {
        var herkunftIstLesbar = Uri.TryCreate(herkunft, UriKind.Absolute, out var genannt);
        var eigeneIstLesbar = Uri.TryCreate($"{schema}://{host}", UriKind.Absolute, out var eigene);
        if (!herkunftIstLesbar || !eigeneIstLesbar)
        {
            return false;
        }

        var unterschied = Uri.Compare(genannt, eigene, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase);
        return unterschied == 0;
    }
}
