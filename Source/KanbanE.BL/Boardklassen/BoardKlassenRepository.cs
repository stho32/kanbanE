using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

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

    private const string ZaehleZeilen = """
        SELECT COUNT(*)
          FROM dbo.BoardKlasse
         WHERE BoardId = @BoardId;
        """;
    private const string LiesZeile = """
        SELECT bk.KlasseId, bk.Bezeichnung, bk.Farbe
          FROM dbo.BoardKlasse bk
          JOIN dbo.Klasse      k ON k.Id = bk.KlasseId
         WHERE bk.BoardId = @BoardId
           AND k.Schluessel = @Schluessel;
        """;
    // Die Bezeichnung ist je Board eindeutig ohne Groß- und Kleinschreibung (Spaltenkollation CI_AS_SC); ausser lässt die eigene Zeile bei einer Änderung aus.
    private const string HatBezeichnung = """
        SELECT COUNT(*)
          FROM dbo.BoardKlasse
         WHERE BoardId = @BoardId
           AND Bezeichnung = @Bezeichnung
           AND KlasseId <> @AusserKlasseId;
        """;
    // Position = Anlegereihenfolge: hinter der letzten Zeile des Boards (die Sperre der Boardzeile hält andere Schreiber fern).
    private const string LegeZeileAn = """
        INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT @BoardId, @KlasseId, @Bezeichnung, @Farbe, ISNULL(MAX(Position), 0) + 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.BoardKlasse
              WHERE BoardId = @BoardId;
        """;
    private const string AendereZeile = """
        UPDATE dbo.BoardKlasse
           SET Bezeichnung = @Bezeichnung, Farbe = @Farbe, GeaendertAm = @Jetzt, GeaendertVonBenutzerId = @BenutzerId
         WHERE BoardId = @BoardId
           AND KlasseId = @KlasseId;
        """;
    private const string EntferneZeile = """
        DELETE dbo.BoardKlasse
         WHERE BoardId = @BoardId
           AND KlasseId = @KlasseId;
        """;

    // Duplizieren (ADR-0082 Entscheidung 6): Wahl und Zeilen der Vorlage, je eine mengenorientierte Anweisung, die Wahl zuerst (der zusammengesetzte Fremdschlüssel verlangt sie);
    // ohne Wahlzeile der Vorlage entsteht keine, die Kopie folgt dann wie die Vorlage der Vorgabe. Gleiche KlasseId, neue BoardId und Audit der Kopie.
    private const string KopiereWahl = """
        INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
             SELECT @BoardId, w.Quelle, @Jetzt, @BenutzerId
               FROM dbo.BoardKlassenwahl w
              WHERE w.BoardId = @VorlageId;
        """;
    private const string KopiereZeilen = """
        INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT @BoardId, bk.KlasseId, bk.Bezeichnung, bk.Farbe, bk.Position, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.BoardKlasse bk
              WHERE bk.BoardId = @VorlageId;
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

    internal Task<int> KlassenwahlKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(KopiereWahl, ParameterDerKopie(vorlageId, boardId, benutzerId, jetzt), ct);

    internal Task<int> KlassenKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(KopiereZeilen, ParameterDerKopie(vorlageId, boardId, benutzerId, jetzt), ct);

    internal async Task<int> ZaehleZeilenAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        (await tx.LiesAsync(ZaehleZeilen, [new("@BoardId", boardId)], leser => leser.GetInt32(0), ct)).Single();

    internal async Task<Boardklassenzeile?> LiesZeileAsync(SqlTransaktion tx, int boardId, string schluessel, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesZeile, [new("@BoardId", boardId), new("@Schluessel", schluessel)],
            leser => new Boardklassenzeile(leser.GetInt32(0), leser.GetString(1), leser.GetString(2)), ct);
        return zeilen.Count == 0 ? null : zeilen[0];
    }

    internal async Task<bool> HatBezeichnungAsync(SqlTransaktion tx, int boardId, string bezeichnung, int ausserKlasseId, CancellationToken ct) =>
        (await tx.LiesAsync(HatBezeichnung, [new("@BoardId", boardId), new("@Bezeichnung", bezeichnung), new("@AusserKlasseId", ausserKlasseId)],
            leser => leser.GetInt32(0), ct)).Single() > 0;

    internal Task LegeZeileAnAsync(SqlTransaktion tx, int boardId, int klasseId, string bezeichnung, string farbe, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(LegeZeileAn, ParameterDerZeile(boardId, klasseId, bezeichnung, farbe, benutzerId, jetzt), ct);

    internal Task AendereZeileAsync(SqlTransaktion tx, int boardId, int klasseId, string bezeichnung, string farbe, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(AendereZeile, ParameterDerZeile(boardId, klasseId, bezeichnung, farbe, benutzerId, jetzt), ct);

    internal Task EntferneZeileAsync(SqlTransaktion tx, int boardId, int klasseId, CancellationToken ct) =>
        tx.FuehreAusAsync(EntferneZeile, [new("@BoardId", boardId), new("@KlasseId", klasseId)], ct);

    internal Task LoescheZeilenAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        tx.FuehreAusAsync(LoescheZeilen, [new("@BoardId", boardId)], ct);

    internal Task LoescheWahlAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        tx.FuehreAusAsync(LoescheWahl, [new("@BoardId", boardId)], ct);

    private static Abfrageparameter[] ParameterDerZeile(int boardId, int klasseId, string bezeichnung, string farbe, int benutzerId, DateTimeOffset jetzt) =>
        [new("@BoardId", boardId), new("@KlasseId", klasseId), new("@Bezeichnung", bezeichnung), new("@Farbe", farbe), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];

    private static Abfrageparameter[] ParameterDerKopie(int vorlageId, int boardId, int benutzerId, DateTimeOffset jetzt) =>
        [new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];

    private static Abfrageparameter[] ParameterDerWahl(int boardId, Klassenquelle quelle, int benutzerId, DateTimeOffset jetzt) =>
        [new("@BoardId", boardId), new("@Quelle", Klassenquellen.Wort(quelle)), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
}

// Eine eigene Klasse eines Boards in der Sprache des Schreibwegs: Identität, Bezeichnung, Farbe.
internal sealed record Boardklassenzeile(int KlasseId, string Bezeichnung, string Farbe);
