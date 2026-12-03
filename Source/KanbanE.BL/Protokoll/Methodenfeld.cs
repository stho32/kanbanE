namespace KanbanE.BL.Protokoll;

public static class Methodenfeld
{
    private const string Andere = "andere";
    private static readonly string[] Bekannte = ["GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS", "TRACE", "CONNECT"];

    // Nur eine der neun bekannten Methoden oder "andere": der Text des Aufrufers erreicht nie eine Protokollzeile.
    public static string Standard(string? methode)
    {
        var bekannt = Bekannte.FirstOrDefault(name => string.Equals(name, methode, StringComparison.OrdinalIgnoreCase));
        return bekannt ?? Andere;
    }
}
