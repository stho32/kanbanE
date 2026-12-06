namespace KanbanE.Web.Aufgaben;

// Elementwege der Aufgabe (Herkunft, Signale) haben keinen Körper: leer gilt, jeder Inhalt ist 400, über 16 KiB 413 ohne Lesen.
internal static class Leerkoerper
{
    private const int HoechstgroesseInByte = 16 * 1024;

    public static async Task<Koerperabweisung?> PruefeAsync(HttpContext kontext)
    {
        var bytes = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);

        if (bytes is null)
        {
            return new Koerperabweisung(413, "anfrage.zu-gross");
        }

        if (bytes.Length > 0)
        {
            return new Koerperabweisung(400, "anfrage.ungueltig");
        }

        return null;
    }
}

internal sealed record Koerperabweisung(int Status, string Grund);
