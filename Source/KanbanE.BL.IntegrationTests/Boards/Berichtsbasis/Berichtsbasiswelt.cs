using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Berichtsbasis;

// Die Welt der Berichtsbasis (R00130): „Entwicklung“ mit den Spalten „Zu erledigen“, „Prüfung“, „Erledigt“ (Mi: Administratorin, Jb: eingeladen), die zwei Handlungen,
// die Lesestelle und ein aufzeichnender Verteiler. Zustand, den die Tests brauchen, entsteht ohne die Handlungen selbst, damit sie einander nicht voraussetzen.
internal sealed class Berichtsbasiswelt : IAsyncDisposable
{
    private Berichtsbasiswelt(Spaltenwelt spalten)
    {
        Spalten = spalten;
        Zugang = new Berichtsbasiszugang(spalten.Verbindung);
        Verteiler = spalten.Verteiler;
        RechnenAb = new RechnenAbSetzen(Zugang, spalten.Welt.Uhr, Verteiler);
        ErledigtHeisst = new ErledigtHeisstSetzen(Zugang, spalten.Welt.Uhr, Verteiler);
        Lesestelle = new Boardberichtsbasis(spalten.Verbindung);
    }

    public Spaltenwelt Spalten { get; }

    public Boardwelt Welt => Spalten.Welt;

    public Board Board => Spalten.Board;

    public string Verbindung => Spalten.Verbindung;

    public Berichtsbasiszugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public RechnenAbSetzen RechnenAb { get; }

    public ErledigtHeisstSetzen ErledigtHeisst { get; }

    public Boardberichtsbasis Lesestelle { get; }

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public static async Task<Berichtsbasiswelt> MitBoardAsync()
    {
        var spalten = await Spaltenwelt.MitBoardAsync();
        var hatPruefung = await Datenbank.ZaehleAsync(spalten.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE BoardId = {spalten.Board.Id} AND EntferntAm IS NULL AND Name = N'Prüfung';") == 1;
        if (!hatPruefung)
        {
            Assert.That(await spalten.LegeAnAsync("Prüfung", 1), Is.TypeOf<Spaltenergebnis.Angelegt>(), "Spalte „Prüfung“ vor der Abschlussspalte");
        }

        spalten.Verteiler.Meldungen.Clear();
        return new Berichtsbasiswelt(spalten);
    }

    public Task<int> SpalteAsync(string name) => Spalten.IdAsync(name);

    public async Task<Einstellungszugriff.Erlaubt> ErlaubtAsync(AngemeldeterBenutzer benutzer) =>
        (Einstellungszugriff.Erlaubt)await Zugang.PruefeAsync(benutzer, Board.Slug, default);

    public async Task<Berichtsbasisergebnis> SetzeRechnenAbAsync(DateOnly? datum, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await RechnenAb.AusfuehrenAsync(wer, await ErlaubtAsync(wer), datum, default);
    }

    public async Task<Berichtsbasisergebnis> SetzeErledigtHeisstAsync(int? spalteId, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await ErledigtHeisst.AusfuehrenAsync(wer, await ErlaubtAsync(wer), spalteId, default);
    }

    public Task<int> ZeilenAsync() => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardBerichtsbasis WHERE BoardId = {Board.Id};");

    public Task<int> VerlaufAsync(string art) => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {Board.Id} AND Art = '{art}';");

    public async Task<string> VerlaufswerteAsync(string art) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(ISNULL(AlterWert, N'-'), N'>', ISNULL(NeuerWert, N'-')), N';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE BoardId = {Board.Id}
               AND Art = '{art}';
            """))!;

    // Die Zeile der Einstellung als „Datum|Spalte“ (leer als -), für „nichts geschrieben“ und „nur die eigene Spalte geschrieben“.
    public async Task<string> ZeileAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(ISNULL(CONVERT(VARCHAR(10), RechnenAb, 23), '-'), '|', ISNULL(CONVERT(VARCHAR(10), ErledigtSpalteId), '-'), '|', CONVERT(VARCHAR(40), GeaendertAm, 126))
              FROM dbo.BoardBerichtsbasis
             WHERE BoardId = {Board.Id};
            """) ?? "keine";

    public ValueTask DisposeAsync() => Spalten.DisposeAsync();
}
