using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Klassenvorgabe.Boardklassen;

// Die beiden Tabellen der Klassen eines Boards (ADR-0082 Entscheidung 1): Wahlzeile mit der Quelle und die eigenen Zeilen. Geschrieben wird nur hier und nur unter der Sperre der
// Boardzeile (Boardeinstellungszugang); jede Anweisung ist mengenorientiert, die Kopie der Vorgabe ist genau eine.
internal sealed class BoardKlassenRepository
{
    private const string LiesQuelle = """
        SELECT Quelle
          FROM dbo.BoardKlassenwahl
         WHERE BoardId = @BoardId;
        """;
    private const string LegeWahlAn = """
        INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
             VALUES (@BoardId, @Quelle, @Jetzt, @BenutzerId);
        """;
    private const string SetzeQuelle = """
        UPDATE dbo.BoardKlassenwahl
           SET Quelle = @Quelle, GesetztAm = @Jetzt, GesetztVonBenutzerId = @BenutzerId
         WHERE BoardId = @BoardId;
        """;
    private const string LoescheWahl = """
        DELETE dbo.BoardKlassenwahl
         WHERE BoardId = @BoardId;
        """;
    private const string LoescheZeilen = """
        DELETE dbo.BoardKlasse
         WHERE BoardId = @BoardId;
        """;
    // „Beginnt als Kopie der Vorgabe“: Identität, Bezeichnung, Farbe und Position in einer Anweisung (ADR-0082 Entscheidung 2); keine Bindung danach.
    private const string KopiereVorgabe = """
        INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT @BoardId, v.KlasseId, v.Bezeichnung, v.Farbe, v.Position, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.Klassenvorgabe v;
        """;

    // Ohne Wahlzeile folgt das Board der Vorgabe; sonst gilt die Quelle aus der Spalte.
    internal async Task<Klassenquelle> LiesQuelleAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var quellen = await tx.LiesAsync(LiesQuelle, [new("@BoardId", boardId)], leser => leser.GetString(0), ct);
        if (quellen.Count == 0)
        {
            return Klassenquelle.Vorgabe;
        }

        return Klassenquellen.Lies(quellen[0]) ?? throw new InvalidOperationException("Die Quelle der Klassen in der Datenbank ist unbekannt.");
    }

    internal async Task<IReadOnlyList<Klasse>> LiesListeAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var listen = await WirksameKlassen.LiesAsync(tx, [boardId], ct);
        return [.. listen.Single().Klassen.Select(klasse => new Klasse(klasse.Schluessel, klasse.Bezeichnung, klasse.Farbe))];
    }

    internal Task LegeWahlAnAsync(SqlTransaktion tx, int boardId, Klassenquelle quelle, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(LegeWahlAn, ParameterDerWahl(boardId, quelle, benutzerId, jetzt), ct);

    internal Task SetzeQuelleAsync(SqlTransaktion tx, int boardId, Klassenquelle quelle, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(SetzeQuelle, ParameterDerWahl(boardId, quelle, benutzerId, jetzt), ct);

    internal Task KopiereVorgabeAsync(SqlTransaktion tx, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(KopiereVorgabe, [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)], ct);

    internal Task LoescheZeilenAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        tx.FuehreAusAsync(LoescheZeilen, [new("@BoardId", boardId)], ct);

    internal Task LoescheWahlAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        tx.FuehreAusAsync(LoescheWahl, [new("@BoardId", boardId)], ct);

    private static Abfrageparameter[] ParameterDerWahl(int boardId, Klassenquelle quelle, int benutzerId, DateTimeOffset jetzt) =>
        [new("@BoardId", boardId), new("@Quelle", Klassenquellen.Wort(quelle)), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
}
