using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Ereignisse.Nachtragen;

// Gemeinsamer Aufbau der Nachtragsproben (I0041): Board „Entwicklung“ von mi (Administrator), Uhr gestellt auf Boardwelt.Zehn.
internal sealed class Nachtragswelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Fruehjahr = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private Nachtragswelt(Boardwelt welt, Board board)
    {
        Welt = welt;
        Board = board;
    }

    public Boardwelt Welt { get; }

    public Board Board { get; }

    public static async Task<Nachtragswelt> StarteAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        return new Nachtragswelt(welt, board);
    }

    public ValueTask DisposeAsync() => Welt.DisposeAsync();

    public int Spalte(string name) => Boardwelt.Spalte(Board, name).Id;

    public Task<Aufgabenanlageergebnis> LegeAnAsync(AngemeldeterBenutzer benutzer, string titel, DateTimeOffset? zeitpunkt, IEreignisverteiler? verteiler = null,
        string board = "entwicklung")
    {
        Nachtragswunsch? wunsch = null;
        if (zeitpunkt is DateTimeOffset wert)
        {
            wunsch = new Nachtragswunsch(wert);
        }

        var anlegen = new AufgabeAnlegen(Welt.Verbindung, Welt.Uhr, verteiler ?? new LeererEreignisverteiler(), Guid.NewGuid);
        return anlegen.AusfuehrenAsync(benutzer, new Aufgabenanfrage(titel, board, [], null, wunsch));
    }

    public async Task<Guid> LegeAnOhneNachtragAsync(string titel, DateTimeOffset? zeitpunkt = null)
    {
        var ergebnis = await LegeAnAsync(Welt.Mi, titel, zeitpunkt);
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id;
    }

    public static JsonElement Zug(Guid aufgabe, int spalte, string? zeitpunkt = null, int index = 0)
    {
        var koerper = new Dictionary<string, object> { ["aufgabe"] = aufgabe, ["spalte"] = spalte, ["index"] = index };
        if (zeitpunkt is not null)
        {
            koerper["zeitpunkt"] = zeitpunkt;
        }

        return JsonSerializer.SerializeToElement(koerper);
    }

    public async Task<int> ZaehleAsync(string tabelle) =>
        await Datenbank.ZaehleAsync(Welt.Verbindung, $"SELECT COUNT(*) FROM {tabelle}");

    // Eine Zeile der Historie mit genau diesen Werten (DATETIMEOFFSET vergleicht den Augenblick, nicht den Text).
    public async Task<int> ZaehleHistorieAsync(string tabelle, Guid aufgabe, DateTimeOffset zeitpunkt, DateTimeOffset geschriebenAm, bool nachgetragen,
        string zusatz = "1 = 1") =>
        await Datenbank.ZaehleAsync(Welt.Verbindung, $"""
            SELECT COUNT(*)
              FROM {tabelle}
             WHERE AufgabeId = '{aufgabe}'
               AND Zeitpunkt = '{zeitpunkt:O}'
               AND GeschriebenAm = '{geschriebenAm:O}'
               AND Nachgetragen = {(nachgetragen ? 1 : 0)}
               AND {zusatz};
            """);
}
