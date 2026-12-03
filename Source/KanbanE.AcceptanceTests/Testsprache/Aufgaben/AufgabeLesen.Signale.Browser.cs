using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine „Signale im Fenster und auf der Karte“ (B0591–B0595): Signale entstehen über die Signalwege der Anwendung, ihre Einrichtung
// über die Pflege des Superadmins (I0022).
internal sealed partial class AufgabeLesen
{
    public async Task GegebenDasGetrageneSignalAsync(Guid aufgabe, string schluessel)
    {
        var antwort = await WennSignalGesetztWirdAsync(Superadmin, aufgabe, schluessel);
        Assert.That(antwort.Status, Is.EqualTo(200), Text(antwort));
    }

    public async Task WennDerSuperadminDasSignalSetztAsync(Guid aufgabe, string schluessel) => await GegebenDasGetrageneSignalAsync(aufgabe, schluessel);

    public Task<Anmeldeseite> GegebenMiImDunklenBrowserAsync(string pfad) =>
        ImBrowserAsync(Testsprache.Benutzer.AnmeldenUndAbmelden.Mi, Testsprache.Benutzer.AnmeldenUndAbmelden.PasswortVonMi, pfad, "board",
            new Darstellung(IstTouch: false, IstDunkel: true));
}
