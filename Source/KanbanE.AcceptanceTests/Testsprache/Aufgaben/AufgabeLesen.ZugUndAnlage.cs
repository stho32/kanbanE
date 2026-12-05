using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine für I0070 F0023/F0025: ein Agent (Sitzung von st oder mi) bewegt, ordnet um und legt an; Zahlen und Nachlesen des Servers.
internal sealed partial class AufgabeLesen
{
    public Task<Apiantwort> WennBewegtWirdAsync(string cookie, string board, Guid aufgabe, int spalte, int? platz = null) =>
        _welt.WennEinClientBewegtAsync(cookie, board, aufgabe, spalte, platz);

    public Task<Apiantwort> WennAngelegtWirdAsync(string cookie, string titel, string board, int spalte) =>
        _welt.WennEinClientAnlegtAsync(cookie, titel, board, null, spalte);

    public Task<Apiantwort> WennDieSpalteGelesenWirdAsync(string? cookie, string board, string spalte) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{board}/spalten/{spalte}/karten?limit=50", Cookie: cookie));

    // Über die API der Rechte, damit das Rechteereignis den offenen Strom von jb beendet (nicht erst der Herzschlag).
    public Task<Apiantwort> WennMiJbDasRechtEntziehtAsync(string mi) =>
        _welt.Instanz.SendeAsync(RechteApi.Entziehe(AufgabeAnlegen.Board, AufgabeAnlegen.Jb, mi));
}
