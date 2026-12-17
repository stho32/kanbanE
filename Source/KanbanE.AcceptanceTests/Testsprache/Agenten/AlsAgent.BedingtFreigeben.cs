using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00165 (I0074, F0152): Freigeben mit dem gesehenen Beginn. Die Sprache liest den Beginn aus der Antwort des Servers (nie neu formatiert) und schickt ihn
// kodiert zurück; die rohe Form (RohAsync) sendet einen Abfrageteil genau so, wie ein Angreifer ihn schreibt.
internal sealed partial class AlsAgent
{
    public async Task<string> GesehenerBeginnAsync(Guid aufgabe)
    {
        var gelesen = await LiesAufgabeAsync(aufgabe, Factory);
        return gelesen.GetProperty("reservierung").GetProperty("beginn").GetString()!;
    }

    public Task<Apiantwort> GibFreiMitBeginnAsync(Guid aufgabe, string? bearer, string? cookie, string? wer, string beginn, params string[] instanzen) =>
        _keys.RufeAsync("DELETE", $"{ReservierungsPfad(aufgabe)}?beginn={Uri.EscapeDataString(beginn)}", bearer, cookie, zusatzkoepfe: Koepfe(wer, instanzen));

    public Task<(int Status, string Inhalt)> GibFreiMitAbfrageteilAsync(string aufgabe, string abfrageteil, string? bearer, params string[] kopfzeilen) =>
        RohPfadAsync("DELETE", $"/api/aufgaben/{aufgabe}/reservierung?{abfrageteil}", bearer, kopfzeilen);

    // Ein Zeitpunkt vor „vor“ der echten Uhr mit genau den Ticks hinter der Sekunde, geschrieben mit dem Versatz.
    public static DateTimeOffset BeginnMitTicks(TimeSpan vor, long ticksHinterDerSekunde, TimeSpan versatz)
    {
        var sekunde = DateTimeOffset.UtcNow - vor;
        return new DateTimeOffset(sekunde.UtcTicks - sekunde.UtcTicks % TimeSpan.TicksPerSecond + ticksHinterDerSekunde, TimeSpan.Zero).ToOffset(versatz);
    }

    // Setzt den Beginn der Zeile in der Test-Datenbank (datetimeoffset(7)) auf genau diesen Zeitpunkt mit seinem Versatz.
    public async Task SetzeBeginnAsync(Guid aufgabe, DateTimeOffset beginn)
    {
        var text = beginn.ToString("yyyy-MM-dd HH:mm:ss.fffffff zzz", System.Globalization.CultureInfo.InvariantCulture);
        await LiesTextAsync($"UPDATE dbo.AufgabeReservierung SET Beginn = CAST('{text}' AS DATETIMEOFFSET(7)) WHERE AufgabeId = '{aufgabe}'; SELECT 0");
    }

    public static string Fehlercode(string inhalt) => JsonDocument.Parse(inhalt).RootElement.GetProperty("fehler").GetString()!;
}
