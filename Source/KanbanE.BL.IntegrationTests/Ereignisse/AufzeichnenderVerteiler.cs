using System.Collections.Concurrent;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests;

internal sealed class AufzeichnenderVerteiler(string verbindung) : IEreignisverteiler
{
    public ConcurrentQueue<(GeschriebenesEreignis Ereignis, bool WarSichtbar)> Meldungen { get; } = new();

    public async Task MeldenAsync(GeschriebenesEreignis ereignis)
    {
        // Eine unbestätigte Zeile darf den Beleg weder liefern noch die aufrufende Transaktion blockieren.
        var tabelle = "dbo.BoardEreignis";
        if (ereignis.AufgabeId is not null)
        {
            tabelle = "dbo.AufgabeEreignis";
        }

        var sichtbar = await Datenbank.ZaehleAsync(verbindung, $"""
            SELECT COUNT(*)
              FROM {tabelle} WITH (READPAST, READCOMMITTEDLOCK)
             WHERE Nr = {ereignis.Nr};
            """);
        Meldungen.Enqueue((ereignis, sichtbar == 1));
    }
}
