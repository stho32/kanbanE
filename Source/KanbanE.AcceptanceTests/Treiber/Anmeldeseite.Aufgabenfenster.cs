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

    public string[] SchreibendeApiAnfragen() => ApiAnfragen.Where(IstSchreibendeApiAnfrage).ToArray();

    private static bool IstSchreibendeApiAnfrage(string anfrage) =>
        anfrage.StartsWith("POST ", StringComparison.Ordinal) || anfrage.StartsWith("PATCH ", StringComparison.Ordinal) ||
        anfrage.StartsWith("PUT ", StringComparison.Ordinal) || anfrage.StartsWith("DELETE ", StringComparison.Ordinal);

    public Task<Lesehalter> SteuereDieLeseantwortenAsync(bool haelt = true, int? fehlerstatus = null) => Lesehalter.StarteAsync(_seite, haelt, fehlerstatus);

    // Nur die Lesungen dieser einen Aufgabe: Meldungen und Lesungen anderer Aufgaben stören die Zählung nicht.
    public Task<Lesehalter> SteuereDieLeseantwortenDerAufgabeAsync(Guid aufgabe) => Lesehalter.StarteAsync(_seite, aufgabe: aufgabe);

    // Zählt die Meldungen „aufgabe.geaendert“, die das Aufgabenfenster zu dieser Aufgabe erreichen (Haken am Eingang des Fensters, ohne
    // sein Verhalten zu ändern), und merkt die Lesung, die die erste Meldung ausgelöst hat; sie endet erst mit dem letzten vorgemerkten Nachlesen.
    public Task BeobachteAufgabenmeldungenAsync(Guid aufgabe) => _seite.EvaluateAsync("""
        kennung => {
            const fenster = kanbanE.aufgabenfenster;
            const beiAenderung = fenster.beiAenderung;
            window.aufgabenmeldungen = 0;
            window.ersteLesung = null;
            fenster.beiAenderung = gemeldeteKennung => {
                const lesung = beiAenderung(gemeldeteKennung);
                if (gemeldeteKennung === kennung) {
                    window.aufgabenmeldungen += 1;
                    window.ersteLesung ??= lesung;
                }

                return lesung;
            };
        }
        """, aufgabe.ToString());

    public Task WarteAufAufgabenmeldungenAsync(int anzahl) =>
        _seite.WaitForFunctionAsync("anzahl => window.aufgabenmeldungen === anzahl", anzahl);

    public Task WarteAufDasEndeDesNachlesensAsync() => _seite.EvaluateAsync("() => window.ersteLesung");

    // Wechselt nur das Fragment der Adresse, ohne die Seite neu zu laden (wie ein Link innerhalb der Anwendung).
    public async Task OeffneHashAsync(string hash) => await _seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);

    public Task HebeAlleUmleitungenAufAsync() => _seite.UnrouteAllAsync();

    // Eine Antwort, die gerade angekommen ist, zeichnet die Seite in der nächsten Aufgabe: zwei Bildschritte abwarten, nie eine feste Zeit.
    public async Task WarteEinenZeichenschrittAsync() =>
        await _seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");

    public Task WarteAufAnmeldeseiteAsync() => WarteAufEinenDerZustaendeAsync(["anmelden"]);
}
