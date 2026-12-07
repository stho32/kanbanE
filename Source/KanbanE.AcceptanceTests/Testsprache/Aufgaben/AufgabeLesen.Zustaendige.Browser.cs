using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine „Zuständige im Fenster und auf der Karte“ (B0944–B0948, R00096 K4–K6): 300 Personen, darunter die stillgelegte vl; außer entw, ck und vl
// trägt keine „ent“ in Kürzel oder Name.
internal sealed partial class AufgabeLesen
{
    public static async Task<AufgabeLesen> GegebenDieZustaendigenweltMit300PersonenAsync()
    {
        var fall = await GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        try
        {
            var bestand = await fall.PersonenanzahlAsync();
            await Personenverzeichnisbestand.LegeAnAsync(fall._welt.Testdatenbank, Personenverzeichnisbestand.Nummeriert("Person", "p", 300 - bestand, "agent"));
            Assert.That(await fall.PersonenanzahlAsync(), Is.EqualTo(300));
            await fall.WennDerSuperadminStilllegtAsync("vl");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenEinePersonMitNamenAsync(string kuerzel, string name, string art = "agent") =>
        await Personenverzeichnisbestand.LegeAnAsync(_welt.Testdatenbank, [new(kuerzel, name, art)]);

    public async Task WennDerSuperadminZustaendigMachtAsync(Guid aufgabe, string kuerzel)
    {
        var antwort = await WennZustaendigeGesetztWirdAsync(Superadmin, aufgabe, kuerzel);
        Assert.That(antwort.Status, Is.EqualTo(200), Text(antwort));
    }

    public async Task GegebenZustaendigeSindAsync(Guid aufgabe, params string[] kuerzel)
    {
        foreach (var eintrag in kuerzel)
        {
            await WennDerSuperadminZustaendigMachtAsync(aufgabe, eintrag);
        }
    }
}
