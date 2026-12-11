using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Felder über die API ändern“ (R00045 K1–K4, B0519): die Vorgabe führt bug („Fehler“) und feature („Funktion“).
internal sealed partial class AufgabeLesen
{
    public async Task GegebenDieVorgabeBugUndFeatureAsync()
    {
        var klassen = new KlassenApi(_welt.Instanz);
        foreach (var klasse in new[] { new Klassenzeile("bug", "Fehler", "red"), new Klassenzeile("feature", "Funktion", "#b04a8c") })
        {
            var angelegt = await klassen.LegeAnAsync(Superadmin, klasse);
            Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        }
    }

    // R00045: entwicklung#1 liegt auch auf „Personal“; die Testumgebung stellt den zweiten Platz her, bis I0129 den Weg bietet.
    public Task GegebenLoginLiegtAuchAufPersonalAsync() => Zweitplatz.PlatziereAuchAsync(_welt.Testdatenbank, Login, "personal", "Zu erledigen");

    public async Task GegebenMiSiehtPersonalMitTitelAsync(string titel)
    {
        var boards = new BoardApi(_welt.Instanz);
        var entwicklung = await boards.SetzeTitelAsync("entwicklung", Superadmin, """{"titel":"Bau"}""");
        BoardApi.PruefeTitelantwort(entwicklung, "entwicklung", "Bau");
        var personal = await boards.SetzeTitelAsync("personal", Superadmin, JsonSerializer.Serialize(new { titel }));
        BoardApi.PruefeTitelantwort(personal, "personal", titel);
        await Aufgabenbestand.GewaehreAsync(_welt.Testdatenbank, "personal", "mi", 1);
    }

    // Angriffsmatrix I0101 MP: Recht an der Aufgabe über „Personal“, auf „Entwicklung“ nur eingeladen.
    public Task GegebenJbBearbeitetPersonalAsync() => Aufgabenbestand.GewaehreAsync(_welt.Testdatenbank, "personal", AufgabeAnlegen.Jb, 2);

    public async Task<int> WennDerSuperadminDieFelderSetztAsync(Guid aufgabe, object felder)
    {
        var antwort = await WennFelderGesendetWerdenAsync(Superadmin, aufgabe, felder);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("version").GetInt32();
    }

    public Task<string> SpaltenwechselVonAsync(Guid aufgabe) => Felderbestand.SpaltenwechselAsync(_welt.Testdatenbank, aufgabe);

    public async Task GegebenDerSuperadminEntferntDieKlasseAsync(string schluessel)
    {
        var entfernt = await new KlassenApi(_welt.Instanz).EntferneAsync(Superadmin, schluessel);
        Assert.That(entfernt.Status, Is.EqualTo(204), entfernt.Inhalt);
    }

    public async Task GegebenDerSuperadminLegtDieKlasseWiederAnAsync(string schluessel, string bezeichnung, string farbe)
    {
        var angelegt = await new KlassenApi(_welt.Instanz).LegeAnAsync(Superadmin, new Klassenzeile(schluessel, bezeichnung, farbe));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    public Task<Apiantwort> ListeDerKlassenAsync() => new KlassenApi(_welt.Instanz).ListeAsync(Superadmin);

    public Task<Apiantwort> WennFelderGesendetWerdenAsync(string? cookie, Guid aufgabe, object felder) =>
        WennGeaendertWirdAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(felder));

    public Task<Apiantwort> WennRohGesendetWirdAsync(string? cookie, Guid aufgabe, string koerper) =>
        WennGeaendertWirdAsync(cookie, aufgabe.ToString(), koerper);

    public Task<string> FelderbestandVonAsync(Guid aufgabe) => Felderbestand.BestandAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> FelderhistorieVonAsync(Guid aufgabe) => Felderbestand.HistorieAsync(_welt.Testdatenbank, aufgabe);

    public Task<int> KlasseIdAsync(string schluessel) => Felderbestand.KlasseIdAsync(_welt.Testdatenbank, schluessel);

    public Task<Apiantwort> WennBewegtWirdAsync(string cookie, string board, string aufgabe, int spalte) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, $"/api/boards/{board}/bewegen",
            $"{{\"aufgabe\":\"{aufgabe}\",\"spalte\":{spalte}}}", "application/json", cookie, KoerperbytesLesen: true));

    public Task<int> SpalteAsync(string board, string spalte) => _welt.SpalteAsync(board, spalte);

    public static JsonElement DannStehenDieFelder(Apiantwort antwort, string titel, string? klasse, string[] labels, string? faellig, int version)
    {
        var aufgabe = DannIstGelesen(antwort);
        Assert.That(aufgabe.GetProperty("titel").GetString(), Is.EqualTo(titel));
        var gelesenKlasse = aufgabe.GetProperty("klasse");
        string? schluessel = null;
        if (gelesenKlasse.ValueKind == JsonValueKind.Object)
        {
            schluessel = gelesenKlasse.GetProperty("schluessel").GetString();
        }

        Assert.That(schluessel, Is.EqualTo(klasse));
        Assert.That(aufgabe.GetProperty("labels").EnumerateArray().Select(label => label.GetString()), Is.EqualTo(labels));
        Assert.That(TextOderNull(aufgabe.GetProperty("faellig")), Is.EqualTo(faellig));
        Assert.That(aufgabe.GetProperty("version").GetInt32(), Is.EqualTo(version));
        return aufgabe;
    }

    public static string? TextOderNull(JsonElement wert)
    {
        if (wert.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return wert.GetString();
    }
}
