namespace KanbanE.Web.Protokoll;

internal static class Pfadfeld
{
    private const int Hoechstlaenge = 200;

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
