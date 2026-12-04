using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    public Task<string> GegebenEinAgentAufEntwicklungAsync() => _welt.GegebenStMitBearbeitungsrechtAsync();

    public Task<Anmeldeseite> GegebenSuperadminImBrowserAsync() => _welt.GegebenDerSuperadminImBrowserAufEntwicklungAsync();

    public Task<Anmeldeseite> GegebenMiImBrowserOhneStromAsync(string pfad = Brett) =>
        ImBrowserAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, pfad, "board",
            vorDerAnmeldung: mi => mi.LiveKarte.LasseStromUnerreichbarAsync());

    public async Task<Anmeldeseite> GegebenKaAufPersonalImBrowserAsync()
    {
        const string ka = "ka";
        const string testpasswort = "ka-test-passwort-4711";
        await Benutzeranlage.LegeAnAsync(_welt.Testdatenbank, ka, testpasswort);
        await Aufgabenbestand.GewaehreAsync(_welt.Testdatenbank, "personal", ka, 2);
        return await ImBrowserAsync(ka, testpasswort, "/#/board/personal", "board");
    }

    public async Task WennDerAgentDieFelderSetztAsync(string sitzung, object felder)
    {
        var antwort = await WennFelderGesendetWerdenAsync(sitzung, Login, felder);
        Assert.That(antwort.Status, Is.EqualTo(200));
    }

    public async Task WennDerAgentDieHerkunftSetztAsync(string sitzung)
    {
        var herkunft = await WennHerkunftGesetztWirdAsync(sitzung, Login, "kd%3AI0007");
        Assert.That(herkunft.Status, Is.EqualTo(200));
    }

    public async Task WennDerAgentDasSignalSetztAsync(string sitzung)
    {
        var signal = await WennSignalGesetztWirdAsync(sitzung, Login, "fragen");
        Assert.That(signal.Status, Is.EqualTo(200));
    }

    public async Task WennInfoAufPersonalErscheintAsync()
    {
        var antwort = await _welt.WennInfoGesetztWirdAsync(Superadmin, """{"text":"Kontrolle auf Personal"}""", "personal");
        Assert.That(antwort.Status, Is.EqualTo(200));
    }
}
