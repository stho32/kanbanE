using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    // R00157: die Spaltenwechsel eines Boards; `abfrage` ist der Rest nach dem Pfad (leer oder mit „?“), unverändert wie gesendet.
    public Task<Apiantwort> WennDieSpaltenwechselGelesenWerdenAsync(string? cookie, string slug, string abfrage = "", string? autorisierung = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}/spaltenwechsel{abfrage}", Cookie: cookie, Autorisierung: autorisierung, KoerperbytesLesen: true));
}
