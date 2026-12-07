using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Zuständige über die API“ (R00096 K1–K3, B0943) in der Testwelt aus R00042: Login reparieren (zuständig mi) liegt
// zusätzlich auf „Personal“, „Login prüfen“ nur auf „Entwicklung“; die Personen entw, ck, vl, pk und acht8888 legt die Testumgebung an
// (wie nach I0133). Das Kürzel geht roh hinaus: Treiber mit wörtlichem Request-Target (Angriffsmatrix I0106, „L2 roh“).
internal sealed partial class AufgabeLesen
{
    public Guid Zweite { get; private set; }

    private bool _menschenMitBenutzer;

    // menschenMitBenutzer: ck und vl haben eine Anmeldung (die Oberfläche nennt sie „Mensch“, nicht „abgebildet“); die Anwendung stellt solche Personen nicht
    // still (409 person.hat-benutzer), darum setzt die Testumgebung ihren Zustand wie nach dem Löschen des Benutzers.
    public static async Task<AufgabeLesen> GegebenDieZustaendigenweltAsync(bool menschenMitBenutzer = false)
    {
        var fall = await GegebenDieTestweltAsync();
        try
        {
            await Zweitplatz.PlatziereAuchAsync(fall._welt.Testdatenbank, fall.Login, "personal", "Erledigt");
            fall._menschenMitBenutzer = menschenMitBenutzer;
            string? clara = null;
            string? vincent = null;
            if (menschenMitBenutzer)
            {
                clara = "clara.kentner";
                vincent = "vincent.lohr";
            }

            Verzeichnisperson[] personen =
            [
                new("entw", "Entwickler", "agent"), new("ck", "Clara Kentner", "human", clara), new("vl", "Vincent Lohr", "human", vincent),
                new("pk", "Prüfer Karl", "agent"), new("acht8888", "Achtzeichen", "agent")
            ];
            await Personenverzeichnisbestand.LegeAnAsync(fall._welt.Testdatenbank, personen);
            await Personenverzeichnisbestand.BenenneAsync(fall._welt.Testdatenbank, "jb", "Jonas Bauer");
            fall.Zweite = await fall.GegebenDieAufgabeAufEntwicklungAsync("Login prüfen");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public static string Zustaendigenweg(Guid aufgabe, string rohesKuerzel) => $"{Pfadanfang}{aufgabe}/zustaendige/{rohesKuerzel}";

    public Task<Rohantwort> WennZustaendigeGesetztWirdAsync(string? cookie, Guid aufgabe, string rohesKuerzel, params string[] kopfzeilen) =>
        WennHerkunftGerufenWirdAsync("PUT", cookie, Zustaendigenweg(aufgabe, rohesKuerzel), kopfzeilen);

    public Task<Rohantwort> WennZustaendigeEntferntWirdAsync(string? cookie, Guid aufgabe, string rohesKuerzel, params string[] kopfzeilen) =>
        WennHerkunftGerufenWirdAsync("DELETE", cookie, Zustaendigenweg(aufgabe, rohesKuerzel), kopfzeilen);

    // „Version|Zuständige|Historienzeilen der Art|Historienzeilen aller Arten“
    public Task<string> ZustaendigenbestandVonAsync(Guid aufgabe) => Zustaendigenbestand.BestandAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> ZustaendigenhistorieVonAsync(Guid aufgabe) => Zustaendigenbestand.HistorieAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> ZustaendigeKuerzelVonAsync(Guid aufgabe) => Zustaendigenbestand.KuerzelAsync(_welt.Testdatenbank, aufgabe);

    public Task<int> PersonenanzahlAsync() => Zustaendigenbestand.PersonenAsync(_welt.Testdatenbank);

    public Task<int> PersonIdVonKuerzelAsync(string kuerzel) => Zustaendigenbestand.PersonIdAsync(_welt.Testdatenbank, kuerzel);

    public Task GegebenDieAufgabeHatZustaendigeAsync(Guid aufgabe, int anzahl) => Zustaendigenbestand.GibAsync(_welt.Testdatenbank, aufgabe, anzahl);

    // Personen q1…qn, noch an keiner Aufgabe: Kandidaten für gleichzeitiges Setzen.
    public Task GegebenWeiterePersonenAsync(int anzahl) =>
        Personenverzeichnisbestand.LegeAnAsync(_welt.Testdatenbank, Personenverzeichnisbestand.Nummeriert("Weitere", "q", anzahl, "agent"));

    public Task GegebenDiePersonAsync(string kuerzel, string name) =>
        Personenverzeichnisbestand.LegeAnAsync(_welt.Testdatenbank, [new(kuerzel, name, "agent")]);

    public async Task WennDerSuperadminStilllegtAsync(string kuerzel)
    {
        var hatBenutzer = _menschenMitBenutzer && kuerzel is "ck" or "vl";
        if (hatBenutzer)
        {
            await Zustaendigenbestand.LegeStillAsync(_welt.Testdatenbank, kuerzel);
            return;
        }

        var still = await _welt.Instanz.SendeAsync(ZustandApi.Setze(kuerzel, ZustandApi.Stillgelegt, Superadmin));
        Assert.That(still.Status, Is.EqualTo(200), still.Inhalt);
    }

    public async Task WennDerSuperadminDasKuerzelWechseltAsync(string bisher, string neu)
    {
        var folgen = await _welt.Instanz.SendeAsync(KuerzelApi.Folgen(bisher, neu, Superadmin));
        Assert.That(folgen.Status, Is.EqualTo(200), folgen.Inhalt);
        var wechsel = await _welt.Instanz.SendeAsync(KuerzelApi.Wechsel(bisher, KuerzelApi.Bestaetigt(neu), Superadmin));
        Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);
    }

    public async Task<IReadOnlyList<Protokollzeile>> Zustaendigenzeilen(int erfolgreiche)
    {
        await _welt.ProtokollEnthaeltAsync(_ => ZustaendigeZeilen().Count >= erfolgreiche);
        return ZustaendigeZeilen();
    }

    private IReadOnlyList<Protokollzeile> ZustaendigeZeilen() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.zustaendige").ToList();

    public static JsonElement DannTraegtDieAufgabeDieZustaendigen(Rohantwort antwort, int version, params string[] zustaendige)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), Text(antwort));
        Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
        using var json = JsonDocument.Parse(antwort.Koerper);
        var aufgabe = json.RootElement.Clone();
        Assert.That(aufgabe.GetProperty("version").GetInt32(), Is.EqualTo(version), Text(antwort));
        Assert.That(Zustaendige(aufgabe), Is.EqualTo(zustaendige));
        return aufgabe;
    }

    // „kuerzel|name|stillgelegt“ in der Reihenfolge der Leseantwort.
    public static string[] Zustaendige(JsonElement aufgabe) =>
        aufgabe.GetProperty("zustaendige").EnumerateArray().Select(zustaendiger =>
            $"{zustaendiger.GetProperty("kuerzel").GetString()}|{zustaendiger.GetProperty("name").GetString()}|{zustaendiger.GetProperty("stillgelegt").GetBoolean().ToString().ToLowerInvariant()}")
            .ToArray();
}
