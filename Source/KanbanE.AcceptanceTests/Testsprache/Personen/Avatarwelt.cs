using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

internal sealed class Avatarwelt(Fuellzeichenwelt welt) : IAsyncDisposable
{
    public static async Task<Avatarwelt> GegebenAsync() => new(await Fuellzeichenwelt.GegebenAsync());

    public async Task GegebenPersonAsync(string kuerzel, string name, bool istAltwert)
    {
        var anlegename = name;
        if (istAltwert)
        {
            anlegename = "Testperson " + kuerzel;
        }

        var koerper = Fuellzeichenwelt.Koerper(("kuerzel", kuerzel), ("name", anlegename), ("art", "agent"));
        var antwort = await welt.SendeAsync(welt.Superadmin, "POST", Fuellzeichenwelt.Personenweg, koerper);
        PersonenApi.PruefeAngelegt(antwort, kuerzel, anlegename, "agent");
        if (istAltwert)
        {
            await SetzeAltwertAsync(kuerzel, name);
        }
    }

    private Task SetzeAltwertAsync(string kuerzel, string name) =>
        welt.SetzeAsync("""
            UPDATE dbo.Person
               SET Name = @name
             WHERE Kuerzel = @kuerzel;
            """, ("@name", name), ("@kuerzel", kuerzel));

    public async Task<Anmeldeseite> WennMiPersonenOeffnetAsync()
    {
        var browser = await welt.Welt.GegebenMiImBrowserAufEntwicklungAsync();
        try
        {
            await browser.Personen.OeffneUeberKontomenueAsync();
            return browser;
        }
        catch
        {
            await browser.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => welt.DisposeAsync();
}
