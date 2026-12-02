namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public Aufgabenfenster Aufgabenfenster => new(_seite, _kontext);

    // Wechselt nur das Fragment der Adresse, ohne die Seite neu zu laden (wie ein Link innerhalb der Anwendung).
    public async Task OeffneHashAsync(string hash) => await _seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);

    public Task HebeAlleUmleitungenAufAsync() => _seite.UnrouteAllAsync();

    public Task WarteAufAnmeldeseiteAsync() => WarteAufEinenDerZustaendeAsync(["anmelden"]);
}
