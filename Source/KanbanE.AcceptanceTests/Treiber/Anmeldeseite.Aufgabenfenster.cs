namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Beschreibungsabschnitt? _beschreibung;
    private Felderabschnitt? _felder;
    private Kommentarabschnitt? _kommentare;
    private Teilaufgabenabschnitt? _teilaufgaben;

    public Aufgabenfenster Aufgabenfenster => new(_seite, _kontext);

    public LiveKarte LiveKarte => new(_seite);

    public Beschreibungsabschnitt Beschreibung => _beschreibung ??= new Beschreibungsabschnitt(_seite);

    public Felderabschnitt Felder => _felder ??= new Felderabschnitt(_seite);

    public Ansichtsmenue Ansichten => new(_seite);
    public Kommentarabschnitt Kommentare => _kommentare ??= new Kommentarabschnitt(_seite);

    public Teilaufgabenabschnitt Teilaufgaben => _teilaufgaben ??= new Teilaufgabenabschnitt(_seite);

    public Task<Lesehalter> SteuereDieLeseantwortenAsync(bool haelt = true, int? fehlerstatus = null) => Lesehalter.StarteAsync(_seite, haelt, fehlerstatus);

    // Wechselt nur das Fragment der Adresse, ohne die Seite neu zu laden (wie ein Link innerhalb der Anwendung).
    public async Task OeffneHashAsync(string hash) => await _seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);

    public Task HebeAlleUmleitungenAufAsync() => _seite.UnrouteAllAsync();

    // Eine Antwort, die gerade angekommen ist, zeichnet die Seite in der nächsten Aufgabe: zwei Bildschritte abwarten, nie eine feste Zeit.
    public async Task WarteEinenZeichenschrittAsync() =>
        await _seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");

    public Task WarteAufAnmeldeseiteAsync() => WarteAufEinenDerZustaendeAsync(["anmelden"]);
}
