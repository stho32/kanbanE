using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Fever;
using KanbanE.BL.IntegrationTests.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Fever;

// Die Welt der Fever-Einstellungen (R00131): „Entwicklung“ (Mi: Administratorin, Jb: eingeladen), die Handlung, die Lesestelle und ein aufzeichnender Verteiler.
internal sealed class Feverwelt : IAsyncDisposable
{
    private Feverwelt(Spaltenwelt spalten)
    {
        Spalten = spalten;
        Zugang = new Feverzugang(spalten.Verbindung);
        Verteiler = spalten.Verteiler;
        Setzen = new FeverSetzen(Zugang, spalten.Welt.Uhr, Verteiler);
        Lesestelle = new Boardfever(spalten.Verbindung);
    }

    public Spaltenwelt Spalten { get; }

    public Boardwelt Welt => Spalten.Welt;

    public Board Board => Spalten.Board;

    public string Verbindung => Spalten.Verbindung;

    public Feverzugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public FeverSetzen Setzen { get; }

    public Boardfever Lesestelle { get; }

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public static async Task<Feverwelt> MitBoardAsync()
    {
        var spalten = await Spaltenwelt.MitBoardAsync();
        spalten.Verteiler.Meldungen.Clear();
        return new Feverwelt(spalten);
    }

    public async Task<Einstellungszugriff.Erlaubt> ErlaubtAsync(AngemeldeterBenutzer benutzer) =>
        (Einstellungszugriff.Erlaubt)await Zugang.PruefeAsync(benutzer, Board.Slug, default);

    public async Task<Feverergebnis> SetzeAsync(Feveraenderung aenderung, AngemeldeterBenutzer? benutzer = null, FeverSetzen? handlung = null)
    {
        var wer = benutzer ?? Mi;
        return await (handlung ?? Setzen).AusfuehrenAsync(wer, await ErlaubtAsync(wer), aenderung, default);
    }

    public Task<int> ZeilenAsync() => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {Board.Id};");

    public Task<int> VerlaufAsync(string art) => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {Board.Id} AND Art = '{art}';");

    public async Task<string> VerlaufswerteAsync(string art) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(ISNULL(AlterWert, N'-'), N'>', ISNULL(NeuerWert, N'-')), N';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE BoardId = {Board.Id}
               AND Art = '{art}';
            """))!;

    // Die Zeile als „Spalte=Wert|…“ (leer als -) samt Änderungsstempel, für „nichts geschrieben“ und „nur die eigenen Spalten geschrieben“.
    public async Task<string> ZeileAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(ISNULL(CONVERT(VARCHAR(10), Puffer), '-'), '|', ISNULL(CONVERT(VARCHAR(10), Perzentil), '-'), '|', ISNULL(CONVERT(VARCHAR(10), Wochentage), '-'), '|',
                          ISNULL(CONVERT(VARCHAR(10), GelbVon), '-'), '-', ISNULL(CONVERT(VARCHAR(10), GelbBis), '-'), '|', ISNULL(CONVERT(VARCHAR(10), RotVon), '-'), '-', ISNULL(CONVERT(VARCHAR(10), RotBis), '-'), '|',
                          ISNULL(CONVERT(VARCHAR(10), Aufloesung), '-'), '|', ISNULL(CONVERT(VARCHAR(10), Zieltermin, 23), '-'), '|', CONVERT(VARCHAR(40), GeaendertAm, 126))
              FROM dbo.BoardFever
             WHERE BoardId = {Board.Id};
            """) ?? "keine";

    public static Feveraenderung Aenderung(Feverangabe<int>? puffer = null, Feverangabe<int>? perzentil = null, Feverangabe<int>? wochentage = null, Feverangabe<Feverzone>? gelb = null,
        Feverangabe<Feverzone>? rot = null, Feverangabe<int>? aufloesung = null, Feverangabe<DateOnly>? zieltermin = null) =>
        new(puffer ?? default, perzentil ?? default, wochentage ?? default, gelb ?? default, rot ?? default, aufloesung ?? default, zieltermin ?? default);

    public ValueTask DisposeAsync() => Spalten.DisposeAsync();
}
