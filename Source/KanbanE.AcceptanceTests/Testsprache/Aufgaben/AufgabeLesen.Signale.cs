using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Signale über die API“ (R00050 K1–K3, B0590) in der Testwelt aus R00042: Login reparieren liegt zusätzlich
// auf „Personal“; die Signale richtet der Superadmin über die Anwendung ein (I0022). Das Element geht roh hinaus: Treiber mit wörtlichem
// Request-Target (Angriffsmatrix I0110, „L2 roh“).
internal sealed partial class AufgabeLesen
{
    public static async Task<AufgabeLesen> GegebenDieSignalweltAsync()
    {
        var fall = await GegebenDieTestweltAsync();
        try
        {
            await Zweitplatz.PlatziereAuchAsync(fall._welt.Testdatenbank, fall.Login, "personal", "Erledigt");
            await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
            await fall.GegebenDasSignalAsync("wartet", "Wartet auf Systemressourcen", "grey");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenDasSignalAsync(string schluessel, string bezeichnung, string farbe)
    {
        var angelegt = await new SignalApi(_welt.Instanz).AnlegenAsync(Superadmin, schluessel, bezeichnung, farbe);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    public async Task<Guid> GegebenDieAufgabeAufEntwicklungAsync(string titel) =>
        await LegeAnAsync(await MiAsync(), titel, AufgabeAnlegen.Board, "Zu erledigen");

    public async Task WennDerSuperadminDasSignalEntferntAsync(string schluessel)
    {
        var entfernt = await new SignalApi(_welt.Instanz).EntfernenAsync(Superadmin, schluessel);
        Assert.That(entfernt.Status, Is.EqualTo(204), entfernt.Inhalt);
    }

    public Task GegebenDieGetragenenSignaleAsync(Guid aufgabe, IEnumerable<string> schluessel) =>
        Signalbestand.GibAsync(_welt.Testdatenbank, aufgabe, schluessel);

    public static string Signalweg(Guid aufgabe, string rohesElement) => $"{Pfadanfang}{aufgabe}/signale/{rohesElement}";

    public Task<Rohantwort> WennSignalGesetztWirdAsync(string? cookie, Guid aufgabe, string rohesElement, params string[] kopfzeilen) =>
        WennHerkunftGerufenWirdAsync("PUT", cookie, Signalweg(aufgabe, rohesElement), kopfzeilen);

    public Task<Rohantwort> WennSignalZurueckgenommenWirdAsync(string? cookie, Guid aufgabe, string rohesElement, params string[] kopfzeilen) =>
        WennHerkunftGerufenWirdAsync("DELETE", cookie, Signalweg(aufgabe, rohesElement), kopfzeilen);

    public Task<string> SignalbestandVonAsync(Guid aufgabe) => Signalbestand.BestandAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> SignalhistorieVonAsync(Guid aufgabe) => Signalbestand.HistorieAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> SignalidentitaetenAsync() => Signalbestand.IdentitaetenAsync(_welt.Testdatenbank);

    public Task<int> SignalIdAsync(string schluessel) => Signalbestand.SignalIdAsync(_welt.Testdatenbank, schluessel);

    public async Task<IReadOnlyList<Protokollzeile>> SignalzeilenAsync(int erfolgreiche)
    {
        await _welt.ProtokollEnthaeltAsync(_ => Signalzeilen().Count(zeile => zeile.Ereignis == "aufgabe.signal") >= erfolgreiche);
        return Signalzeilen();
    }

    private IReadOnlyList<Protokollzeile> Signalzeilen() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.signal").ToList();

    public static JsonElement DannTraegtDieAufgabeDieSignale(Rohantwort antwort, int version, params string[] signale)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), Text(antwort));
        Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
        using var json = JsonDocument.Parse(antwort.Koerper);
        var aufgabe = json.RootElement.Clone();
        Assert.That(aufgabe.GetProperty("version").GetInt32(), Is.EqualTo(version), Text(antwort));
        Assert.That(Signale(aufgabe), Is.EqualTo(signale));
        return aufgabe;
    }

    // „schlüssel|bezeichnung|farbe“, ein entferntes Signal mit „null“ an beiden Stellen.
    public static string[] Signale(JsonElement aufgabe) =>
        aufgabe.GetProperty("signale").EnumerateArray().Select(signal =>
            $"{signal.GetProperty("schluessel").GetString()}|{Wert(signal.GetProperty("bezeichnung"))}|{Wert(signal.GetProperty("farbe"))}").ToArray();

    private static string Wert(JsonElement feld)
    {
        if (feld.ValueKind == JsonValueKind.Null)
        {
            return "null";
        }

        return feld.GetString()!;
    }
}
