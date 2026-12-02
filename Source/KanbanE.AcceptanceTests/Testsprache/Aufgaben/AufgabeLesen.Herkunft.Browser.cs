using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine „Herkunft im Fenster“ (B0542–B0546): Herkünfte entstehen über den Herkunftsweg der Anwendung, das Register über die Anwendung.
internal sealed partial class AufgabeLesen
{
    public async Task GegebenDieHerkunftAsync(Guid aufgabe, string rohesElement, string? cookie = null)
    {
        var antwort = await WennHerkunftGesetztWirdAsync(cookie ?? Superadmin, aufgabe, rohesElement);
        Assert.That(antwort.Status, Is.EqualTo(200), Text(antwort));
    }

    public Task<Anmeldeseite> GegebenDerSuperadminImBrowserAsync(string pfad) =>
        ImBrowserAsync("superadmin", SuperadminFestlegen.Beispielpasswort, pfad, "board");

    public async Task<Anmeldeseite> GegebenDerSuperadminInDenAnwendungenAsync()
    {
        var seite = await GegebenDerSuperadminImBrowserAsync(Brett);
        try
        {
            await seite.Anwendungen.OeffneUeberKontoAsync();
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }
}
