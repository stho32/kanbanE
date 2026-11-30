using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Oberflaechenabruf
{
    public static async Task ErwarteStartseiteUndRueckfallAsync(Testinstanz instanz, byte[] startseite)
    {
        await ErwarteAntwortAsync(instanz, "/", startseite);
        await ErwarteAntwortAsync(instanz, "/gibtsnicht.js", startseite);
    }

    public static async Task ErwarteDateiAsync(Testinstanz instanz, string name, byte[] inhalt)
    {
        var segmente = name.Split(Path.DirectorySeparatorChar).Select(Uri.EscapeDataString);
        var adresse = "/" + string.Join('/', segmente);
        await ErwarteAntwortAsync(instanz, adresse, inhalt);
    }

    private static async Task ErwarteAntwortAsync(Testinstanz instanz, string pfad, byte[] erwartet)
    {
        var (status, inhalt) = await instanz.RufeBytesAsync(pfad);
        Assert.That(status, Is.EqualTo(200), pfad);
        Assert.That(inhalt, Is.EqualTo(erwartet), pfad);
    }
}
