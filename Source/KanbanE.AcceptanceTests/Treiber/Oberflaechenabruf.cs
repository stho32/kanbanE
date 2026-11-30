using System.Text;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Oberflaechenabruf
{
    public static async Task ErwarteStartseiteUndRueckfallAsync(Testinstanz instanz, byte[] startseite)
    {
        var (startstatus, startinhalt) = await instanz.RufeBytesAsync("/");
        var html = Encoding.UTF8.GetString(startinhalt);
        var htmlOhneDateiversion = Regex.Replace(html, "((?:src|href)=\"/[^\"?]+\\.(?:js|css))\\?v=[0-9a-f]{12}\"", "$1\"");
        Assert.That(startstatus, Is.EqualTo(200));
        Assert.That(htmlOhneDateiversion, Is.EqualTo(Encoding.UTF8.GetString(startseite)));
        await ErwarteAntwortAsync(instanz, "/gibtsnicht.js", startinhalt);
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
