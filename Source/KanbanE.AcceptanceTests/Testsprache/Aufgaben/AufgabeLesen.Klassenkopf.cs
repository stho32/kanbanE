using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    public static async Task<AufgabeLesen> GegebenEinFensterMitKlasseAsync(string bezeichnung = "Fehler")
    {
        var fall = await GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("bug", bezeichnung, "red");
            await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("feature", "Funktion", "green");
            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "bug" });
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public Task<Anmeldeseite> WennMiDasFensterOeffnetAsync(Guid aufgabe) => GegebenMiImBrowserAsync(Fensteradresse(aufgabe));

    public Task<Anmeldeseite> WennJbDasFensterOeffnetAsync(Guid aufgabe) => GegebenJbImBrowserAsync(Fensteradresse(aufgabe));

    public Task WennDasFensterWechseltAsync(Anmeldeseite seite, Guid aufgabe) =>
        seite.Aufgabenfenster.WechsleZurGelesenenAufgabeAsync(Fensteradresse(aufgabe)[1..], aufgabe);

    public async Task<Guid> GegebenEineAufgabeMitFarbeAsync(string farbe)
    {
        var schluessel = $"farbe-{farbe.TrimStart('#')}";
        await GegebenDerSuperadminLegtDieKlasseWiederAnAsync(schluessel, farbe, farbe);
        var aufgabe = await GegebenEineAufgabeAsync($"Aufgabe für {farbe}");
        await WennDerSuperadminDieFelderSetztAsync(aufgabe, new { klasse = schluessel });
        return aufgabe;
    }
}
