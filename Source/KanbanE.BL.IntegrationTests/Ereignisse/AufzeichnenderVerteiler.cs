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
        var spalte = "Nr";
        if (ereignis.AufgabeId is not null)
        {
            tabelle = "dbo.AufgabeEreignis";
        }

        // Der Spaltenwechsel einer Karte steht in seiner eigenen Tabelle.
        if (ereignis.Art == "aufgabe.bewegt")
        {
            tabelle = "dbo.Spaltenwechsel";
        }

        // Die Meldung eines Kommentars trägt seine Id als Nummer, eine Ereigniszeile gibt es nicht.
        if (ereignis.Art == "aufgabe.kommentiert")
        {
            tabelle = "dbo.AufgabeKommentar";
            spalte = "Id";
        }

        var sichtbar = await Datenbank.ZaehleAsync(verbindung, $"""
            SELECT COUNT(*)
              FROM {tabelle} WITH (READPAST, READCOMMITTEDLOCK)
             WHERE {spalte} = {ereignis.Nr};
            """);
        Meldungen.Enqueue((ereignis, sichtbar == 1));
    }
}
