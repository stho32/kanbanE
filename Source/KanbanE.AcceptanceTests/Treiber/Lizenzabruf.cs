using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Lizenzabruf
{
    public static Task<ReadOnlyMemory<byte>> LadeHinweiseAsync(Testinstanz instanz, string? sitzung, bool pruefeInhaltstyp = true) =>
        LadeTextAsync(instanz, "/LIZENZEN.md", sitzung, pruefeInhaltstyp);

    public static Task<ReadOnlyMemory<byte>> LadeSchriftlizenzAsync(Testinstanz instanz, string? sitzung) =>
        LadeTextAsync(instanz, "/fonts/LICENSE-OFL.txt", sitzung, true);

    private static async Task<ReadOnlyMemory<byte>> LadeTextAsync(Testinstanz instanz, string pfad, string? sitzung, bool pruefeInhaltstyp)
    {
        var anfrage = new Apianfrage(HttpMethod.Get, pfad, Cookie: sitzung, KoerperbytesLesen: true);
        var antwort = await instanz.SendeAsync(anfrage);
        Assert.That(antwort.Status, Is.EqualTo(200), pfad);
        if (pruefeInhaltstyp)
        {
            Assert.That(antwort.Kopfzeilen, Does.Contain("content-type: text/plain; charset=utf-8"), pfad);
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: public, max-age=3600"), pfad);
        }

        return antwort.Koerperbytes;
    }
}
