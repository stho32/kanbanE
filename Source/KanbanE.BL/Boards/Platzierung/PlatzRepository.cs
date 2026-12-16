using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;
using System.Diagnostics.Metrics;

namespace KanbanE.BL.Boards.Platzierung;

// Einziger Schreiber von dbo.Platz. Werte der Folge PlatzOben sind 0 oder kleiner und fallen; eine Neuordnung
// einer Spalte (Bewegen-Slices) vergibt nur Werte über 0 — so steht eine neu angelegte Karte vor allen anderen.
// Die drei Lesungen des Bewegens (Bisheriger Platz, Nachbarn, Höchste Position) sperren wie vor READ_COMMITTED_SNAPSHOT (READCOMMITTEDLOCK, ADR-0031):
// Wer die Mitte zweier Nachbarn bildet, muss ein offenes Anlegen in der Lücke sehen oder auf sein Ende warten, sonst trifft er dessen Wert (2627).
internal sealed class PlatzRepository
{
    private static readonly Meter Messungen = new("KanbanE.Platzierung");
    private static readonly Counter<long> Neuordnungen = Messungen.CreateCounter<long>("kanbanE.platz.neuordnungen");

    private static readonly string ZaehleLoeschfolgen = $$"""
        SELECT COUNT(*),
               COUNT(
                   CASE
                       WHEN rest.Anzahl = 0
                       THEN 1
                   END)
          FROM dbo.Platz p
         CROSS APPLY
               (
                   SELECT COUNT(*) AS Anzahl
                     FROM dbo.Platz r
                     JOIN dbo.Board b ON b.Id = r.BoardId
                    WHERE r.AufgabeId = p.AufgabeId
                      AND r.BoardId <> p.BoardId
                      AND {{Boardzustand.NichtGeloescht("b")}}
               ) rest
         WHERE p.BoardId = @BoardId;
        """;

    internal async Task<Loeschfolgen> ZaehleLoeschfolgenAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var zahlen = await tx.LiesAsync(ZaehleLoeschfolgen, [new("@BoardId", boardId)],
            leser => new Loeschfolgen(leser.GetInt32(0), leser.GetInt32(1)), ct);
        return zahlen.Single();
    }

    private static readonly string SperreBoard = $$"""
        SELECT Id
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string LiesZielspalte = """
        SELECT Id, Name
          FROM dbo.Spalte WITH (HOLDLOCK)
         WHERE BoardId = @BoardId
           AND Id = @SpalteId
           AND EntferntAm IS NULL;
        """;

    // Alle Spalten des Boards, auch entfernte, unter Lesesperre bis zum Ende der Transaktion (wie LiesZielspalte): kein Entfernen, Umbenennen und Anlegen einer Spalte läuft
    // zwischen der Wahl der Spalten eines Zuges und seinem Platzwechsel (ADR-0078 Entscheidung 5, Angriffsmatrix D10).
    private const string LiesSpaltenDesBoards = """
        SELECT Id, Name, Position, CAST(CASE WHEN EntferntAm IS NULL THEN 0 ELSE 1 END AS BIT)
          FROM dbo.Spalte WITH (HOLDLOCK)
         WHERE BoardId = @BoardId
         ORDER BY Position, Id;
        """;

    private static readonly string LiesBoardIdZuSlug = $$"""
        SELECT b.Id
          FROM dbo.Board b
         WHERE b.Slug = CONVERT(VARCHAR(40), @Slug)
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string LiesBisherigenPlatz = """
        SELECT s.Id, s.Name, p.Position
          FROM dbo.Platz p WITH (READCOMMITTEDLOCK)
          JOIN dbo.Spalte s ON s.Id = p.SpalteId
         WHERE p.BoardId = @BoardId
           AND p.AufgabeId = @AufgabeId;
        """;

    private const string LiesNachbarn = """
        SELECT Position
          FROM dbo.Platz WITH (READCOMMITTEDLOCK)
         WHERE BoardId = @BoardId
           AND SpalteId = @SpalteId
           AND AufgabeId <> @AufgabeId
         ORDER BY Position
        OFFSET @Ueberspringe ROWS FETCH NEXT 2 ROWS ONLY;
        """;

    private const string LiesHoechstePosition = """
        SELECT MAX(Position)
          FROM dbo.Platz WITH (READCOMMITTEDLOCK)
         WHERE BoardId = @BoardId
           AND SpalteId = @SpalteId
           AND AufgabeId <> @AufgabeId;
        """;

    private const string OrdneNeu = """
          WITH raenge AS
               (
                   SELECT Position, ROW_NUMBER() OVER (ORDER BY Position) AS Rang
                     FROM dbo.Platz
                    WHERE BoardId = @BoardId
                      AND SpalteId = @SpalteId
               )
        UPDATE raenge
           SET Position = Rang * @Raster;
        """;

    private const string ZieheFolgenwert = "SELECT NEXT VALUE FOR dbo.PlatzOben;";

    private const string Verlege = """
        UPDATE dbo.Platz
           SET SpalteId = @SpalteId, Position = @Position
         WHERE BoardId = @BoardId
           AND AufgabeId = @AufgabeId;
        """;
    private static readonly string LiesErsteSpalte = $$"""
        SELECT TOP (1) b.Id, b.Slug, k.Id, k.Kennung, s.Id, s.Name, k.Art
          FROM dbo.Board b WITH (HOLDLOCK, INDEX(PK_Board))
          JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
          JOIN dbo.Spalte s WITH (HOLDLOCK) ON s.BoardId = b.Id
         WHERE b.Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}}
           AND s.EntferntAm IS NULL
         ORDER BY s.Position;
        """;

    private static readonly string LiesGewaehlteSpalte = $$"""
        SELECT b.Id, b.Slug, k.Id, k.Kennung, s.Id, s.Name, k.Art
          FROM dbo.Board b WITH (HOLDLOCK, INDEX(PK_Board))
          JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
          JOIN dbo.Spalte s WITH (HOLDLOCK) ON s.BoardId = b.Id
         WHERE b.Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}}
           AND s.Id = @SpalteId
           AND s.EntferntAm IS NULL;
        """;

    private const string PlatziereOben = """
        INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
             VALUES (@BoardId, @SpalteId, NEXT VALUE FOR dbo.PlatzOben, @AufgabeId);
        """;

    private static readonly string LiesAktivesBoardAmAnlageort = $$"""
        SELECT b.Id
          FROM dbo.Board b WITH (HOLDLOCK, INDEX(PK_Board))
         WHERE b.Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    internal async Task<bool> IstBoardAmAnlageortAktivAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var boards = await tx.LiesAsync(LiesAktivesBoardAmAnlageort, [new("@BoardId", boardId)], leser => leser.GetInt32(0), ct);
        return boards.Count == 1;
    }

    // Die eine Antwort auf „sieht der Benutzer die Aufgabe“: nur Plätze auf nicht gelöschten Boards, die er sieht.
    private static readonly string LiesSichtbarePlaetzeDerAufgabe = $$"""
        SELECT b.Id, b.Slug, b.Titel, s.Id, s.Name,
               CAST(
                   CASE
                       WHEN EXISTS
                            (
                                SELECT 1
                                  FROM dbo.BoardRecht bearbeitbar
                                 WHERE bearbeitbar.BoardId = b.Id
                                   AND bearbeitbar.BenutzerId = @BenutzerId
                                   AND bearbeitbar.Stufe >= @Bearbeiten
                            )
                       THEN 1
                       ELSE 0
                   END AS BIT),
               CAST(
                   CASE
                       WHEN EXISTS
                            (
                                SELECT 1
                                  FROM dbo.BoardRecht administrierbar
                                 WHERE administrierbar.BoardId = b.Id
                                   AND administrierbar.BenutzerId = @BenutzerId
                                   AND administrierbar.Stufe >= @Administrator
                            )
                       THEN 1
                       ELSE 0
                   END AS BIT)
          FROM dbo.Platz  p
          JOIN dbo.Board  b ON b.Id = p.BoardId
          JOIN dbo.Spalte s ON s.BoardId = b.Id
                           AND s.Id = p.SpalteId
         WHERE p.AufgabeId = @AufgabeId
           AND {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
         ORDER BY b.Titel, b.Slug;
        """;

    // Die Mengenform von LiesSichtbarePlaetzeDerAufgabe für einen Sammelaufruf: dieselben Plätze mit denselben Rechten, für viele Aufgaben in einer Anweisung (ADR-0098 Entscheidung 8).
    private static readonly string LiesSichtbarePlaetzeJeAufgabe = $$"""
        SELECT p.AufgabeId, b.Id, b.Slug, b.Titel, s.Id, s.Name,
               CAST(
                   CASE
                       WHEN EXISTS
                            (
                                SELECT 1
                                  FROM dbo.BoardRecht bearbeitbar
                                 WHERE bearbeitbar.BoardId = b.Id
                                   AND bearbeitbar.BenutzerId = @BenutzerId
                                   AND bearbeitbar.Stufe >= @Bearbeiten
                            )
                       THEN 1
                       ELSE 0
                   END AS BIT),
               CAST(
                   CASE
                       WHEN EXISTS
                            (
                                SELECT 1
                                  FROM dbo.BoardRecht administrierbar
                                 WHERE administrierbar.BoardId = b.Id
                                   AND administrierbar.BenutzerId = @BenutzerId
                                   AND administrierbar.Stufe >= @Administrator
                            )
                       THEN 1
                       ELSE 0
                   END AS BIT)
          FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j
          JOIN dbo.Platz  p ON p.AufgabeId = j.Id
          JOIN dbo.Board  b ON b.Id = p.BoardId
          JOIN dbo.Spalte s ON s.BoardId = b.Id
                           AND s.Id = p.SpalteId
         WHERE {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
         ORDER BY p.AufgabeId, b.Titel, b.Slug;
        """;

    // Eigene Aufgaben ohne Board wie LiesEigeneAufgabeOhneBoard (dieselbe Frage, Aufgabensichtbarkeit.OhneBoardSicht), für viele Aufgaben in einer Anweisung.
    private static readonly string LiesEigeneAufgabenOhneBoard = $$"""
        SELECT a.Id
          FROM dbo.Aufgabe a
         WHERE a.Id IN (SELECT j.Id FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j)
           AND {{Aufgabensichtbarkeit.OhneBoardSicht("a")}};
        """;

    private static readonly string LiesBoardsDerAufgaben = $$"""
        SELECT p.AufgabeId, p.BoardId
          FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j
          JOIN dbo.Platz p ON p.AufgabeId = j.Id
          JOIN dbo.Board b ON b.Id = p.BoardId
         WHERE {{Boardzustand.Aktiv("b")}}
         ORDER BY p.AufgabeId, p.BoardId;
        """;

    // Für jede genannte Aufgabe die sichtbaren Plätze des Aufrufers (keine Zeile = keine Plätze) und die eigenen ohne Board (Superadmin: alle ohne Board): zwei Anweisungen, gleich viele
    // für sichtbare, unsichtbare und unbekannte Aufgaben.
    internal async Task<Dictionary<Guid, SichtbarePlaetze>> LiesSichtbareJeAufgabeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, IReadOnlyCollection<Guid> aufgaben,
        CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(aufgaben.Select(aufgabe => aufgabe.ToString("D")));
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer), new("@Bearbeiten", (byte)Boardstufe.Bearbeiten), new("@Administrator", (byte)Boardstufe.Administrator),
            new("@Aufgaben", json)
        ];
        var zeilen = await tx.LiesAsync(LiesSichtbarePlaetzeJeAufgabe, parameter,
            leser => (Aufgabe: leser.GetGuid(0), Platz: new SichtbarerPlatz(leser.GetInt32(1), leser.GetString(2), leser.GetString(3), leser.GetInt32(4), leser.GetString(5),
                leser.GetBoolean(6), leser.GetBoolean(7))), ct);
        var eigeneOhneBoard = new HashSet<Guid>();
        eigeneOhneBoard.UnionWith(await tx.LiesAsync(LiesEigeneAufgabenOhneBoard, [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@Aufgaben", json)], leser => leser.GetGuid(0), ct));

        var jeAufgabe = zeilen.GroupBy(zeile => zeile.Aufgabe).ToDictionary(gruppe => gruppe.Key, gruppe => gruppe.Select(zeile => zeile.Platz).ToList());
        return aufgaben.ToDictionary(aufgabe => aufgabe, aufgabe =>
            new SichtbarePlaetze(jeAufgabe.GetValueOrDefault(aufgabe) ?? [], eigeneOhneBoard.Contains(aufgabe) && !jeAufgabe.ContainsKey(aufgabe)));
    }

    // Meldungen gehen an jedes nicht gelöschte, nicht archivierte Board der Aufgabe, unabhängig davon, wer schreibt — hier für viele Aufgaben in einer Anweisung.
    internal async Task<Dictionary<Guid, List<int>>> LiesBoardsDerAufgabenAsync(SqlTransaktion tx, IReadOnlyCollection<Guid> aufgaben, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(aufgaben.Select(aufgabe => aufgabe.ToString("D")));
        var zeilen = await tx.LiesAsync(LiesBoardsDerAufgaben, [new("@Aufgaben", json)], leser => (Aufgabe: leser.GetGuid(0), Board: leser.GetInt32(1)), ct);
        return zeilen.GroupBy(zeile => zeile.Aufgabe).ToDictionary(gruppe => gruppe.Key, gruppe => gruppe.Select(zeile => zeile.Board).ToList());
    }

    // Die Mengenvariante für die Liste: dieselben Plätze wie LiesSichtbarePlaetzeDerAufgabe, für viele Aufgaben in einer Abfrage (die Zahl der Abfragen hängt nicht vom limit ab).
    private static readonly string LiesSichtbarePlaetzeDerAufgaben = $$"""
        SELECT p.AufgabeId, b.Slug, b.Titel, s.Id, s.Name
          FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j
          JOIN dbo.Platz  p ON p.AufgabeId = j.Id
          JOIN dbo.Board  b ON b.Id = p.BoardId
          JOIN dbo.Spalte s ON s.BoardId = b.Id
                           AND s.Id = p.SpalteId
         WHERE {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
         ORDER BY p.AufgabeId, b.Titel, b.Slug;
        """;

    internal async Task<Dictionary<Guid, List<Aufgabenboard>>> LiesSichtbareDerAufgabenAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer,
        IReadOnlyCollection<Guid> aufgaben, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(aufgaben.Select(aufgabe => aufgabe.ToString("D")));
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@Aufgaben", json)];
        var zeilen = await sql.LiesAsync(LiesSichtbarePlaetzeDerAufgaben, parameter,
            leser => (Aufgabe: leser.GetGuid(0), Board: new Aufgabenboard(leser.GetString(1), leser.GetString(2), leser.GetInt32(3), leser.GetString(4))), ct);
        var jeAufgabe = new Dictionary<Guid, List<Aufgabenboard>>();
        foreach (var (aufgabe, board) in zeilen)
        {
            if (!jeAufgabe.TryGetValue(aufgabe, out var boards))
            {
                boards = [];
                jeAufgabe[aufgabe] = boards;
            }

            boards.Add(board);
        }

        return jeAufgabe;
    }

    // Die Spalte bleibt bis zum Ende der Transaktion unter Lesesperre (S): das Entfernen sperrt sie mit XLOCK und wartet deshalb auf diese Transaktion;
    // mit UPDLOCK würde es nicht warten (U verträgt S) und könnte eine Karte in einer entfernten Spalte zurücklassen (ADR-0078 Entscheidung 5).
    public async Task<Anlageort?> LiesAnlageortAsync(SqlTransaktion transaktion, int boardId, int? spalteId, CancellationToken ct)
    {
        var sql = LiesErsteSpalte;
        List<Abfrageparameter> parameter = [new("@BoardId", boardId)];
        if (spalteId is int gewaehlt)
        {
            sql = LiesGewaehlteSpalte;
            parameter.Add(new("@SpalteId", gewaehlt));
        }

        var orte = await transaktion.LiesAsync(sql, parameter, LiesOrt, ct);
        return orte.SingleOrDefault();
    }

    // Ein Bereich der Folge in einem Aufruf (ADR-0122 Entscheidung 5): die Plätze einer Liste liegen als Block zusammen, zwei gleichzeitige Listen mischen sich nie.
    private const string ReserviereBereichOben = """
        DECLARE @Erster  SQL_VARIANT;
        DECLARE @Schritt SQL_VARIANT;

        EXEC sys.sp_sequence_get_range @sequence_name = N'dbo.PlatzOben', @range_size = @Anzahl, @range_first_value = @Erster OUTPUT, @sequence_increment = @Schritt OUTPUT;

        SELECT CAST(@Erster AS BIGINT), CAST(@Schritt AS BIGINT);
        """;

    private const string PlatziereMenge = """
        INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
             SELECT @BoardId, @SpalteId, j.Position, j.AufgabeId
               FROM OPENJSON(@Zeilen) WITH (AufgabeId UNIQUEIDENTIFIER '$.a',
                                            Position  BIGINT           '$.p') j
             OPTION (LOOP JOIN);
        """;

    // Die Positionen für `anzahl` neue Karten in Zeilenfolge: die erste Zeile liegt ganz oben (die kleinste Position), jede weitere darunter, alle über den bisherigen Karten.
    public async Task<IReadOnlyList<long>> ReserviereObenAsync(SqlTransaktion transaktion, int anzahl, CancellationToken ct)
    {
        var bereiche = await transaktion.LiesAsync(ReserviereBereichOben, [new("@Anzahl", anzahl)], leser => (Erster: leser.GetInt64(0), Schritt: leser.GetInt64(1)), ct);
        var (erster, schritt) = bereiche.Single();
        return Enumerable.Range(0, anzahl).Select(zeile => erster + (anzahl - 1 - zeile) * schritt).ToList();
    }

    public async Task PlatziereMengeAsync(SqlTransaktion transaktion, Anlageort ort, IReadOnlyList<(Guid Aufgabe, long Position)> zeilen, CancellationToken ct)
    {
        foreach (var scheibe in zeilen.Chunk(KanbanE.BL.Aufgaben.Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(scheibe.Select(zeile => new { a = zeile.Aufgabe, p = zeile.Position }));
            await transaktion.FuehreAusAsync(PlatziereMenge, [new("@BoardId", ort.BoardId), new("@SpalteId", ort.SpalteId), new("@Zeilen", json)], ct);
        }
    }

    public async Task PlatziereObenAsync(SqlTransaktion transaktion, Anlageort ort, Guid aufgabeId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", ort.BoardId), new("@SpalteId", ort.SpalteId), new("@AufgabeId", aufgabeId)];
        await transaktion.FuehreAusAsync(PlatziereOben, parameter, ct);
    }

    internal async Task<SichtbarePlaetze> LiesSichtbareDerAufgabeAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Guid aufgabeId,
        CancellationToken ct)
    {
        var plaetze = await sql.LiesAsync(LiesSichtbarePlaetzeDerAufgabe, ParameterDerSichtbarenPlaetze(benutzer, aufgabeId), LiesSichtbarenPlatz, ct);
        var istEigeneOhneBoard = plaetze.Count == 0
            && (await sql.LiesAsync(LiesEigeneAufgabeOhneBoard, [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@AufgabeId", aufgabeId)], leser => leser.GetGuid(0), ct)).Count > 0;
        return new SichtbarePlaetze(plaetze, istEigeneOhneBoard);
    }

    internal async Task<SichtbarePlaetze> LiesSichtbareDerAufgabeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Guid aufgabeId,
        CancellationToken ct)
    {
        var plaetze = await tx.LiesAsync(LiesSichtbarePlaetzeDerAufgabe, ParameterDerSichtbarenPlaetze(benutzer, aufgabeId), LiesSichtbarenPlatz, ct);
        var istEigeneOhneBoard = plaetze.Count == 0
            && (await tx.LiesAsync(LiesEigeneAufgabeOhneBoard, [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@AufgabeId", aufgabeId)], leser => leser.GetGuid(0), ct)).Count > 0;
        return new SichtbarePlaetze(plaetze, istEigeneOhneBoard);
    }

    // Ohne Board: die Aufgabe gibt es und liegt auf keinem nicht gelöschten Board — und der Aufrufer ist Superadmin oder ihr Anleger (bei nur gelöschten Boards mit verbliebenem Recht).
    // Eine Aufgabe nur auf einem archivierten Board ist es nicht: für sie bekommt jeder dieselbe Antwort (404). Die Frage steht unter derselben Sperre wie die Plätze, die Schreibwege lesen
    // sie in ihrer Transaktion; dieselbe Frage wie Aufgabensichtbarkeit.IstSichtbar (Zweig 2) und die Seite.
    private static readonly string LiesEigeneAufgabeOhneBoard = $$"""
        SELECT a.Id
          FROM dbo.Aufgabe a
         WHERE a.Id = @AufgabeId
           AND {{Aufgabensichtbarkeit.OhneBoardSicht("a")}};
        """;

    // Meldungen gehen an jedes nicht gelöschte Board der Aufgabe, unabhängig davon, wer schreibt.
    internal async Task<List<int>> LiesBoardsDerAufgabeAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct) =>
        await tx.LiesAsync(LiesBoardsDerAufgabe, [new("@AufgabeId", aufgabeId)], leser => leser.GetInt32(0), ct);

    private static readonly string LiesBoardsDerAufgabe = $$"""
        SELECT p.BoardId
          FROM dbo.Platz p
          JOIN dbo.Board b ON b.Id = p.BoardId
         WHERE p.AufgabeId = @AufgabeId
           AND {{Boardzustand.Aktiv("b")}}
         ORDER BY p.BoardId;
        """;

    private static Abfrageparameter[] ParameterDerSichtbarenPlaetze(AngemeldeterBenutzer benutzer, Guid aufgabeId) =>
        [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@AufgabeId", aufgabeId), new("@Bearbeiten", (byte)Boardstufe.Bearbeiten), new("@Administrator", (byte)Boardstufe.Administrator)];

    private static SichtbarerPlatz LiesSichtbarenPlatz(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), leser.GetInt32(3), leser.GetString(4), leser.GetBoolean(5), leser.GetBoolean(6));

    internal async Task<bool> SperreBoardAsync(SqlTransaktion tx, int board, CancellationToken ct)
    {
        var boards = await tx.LiesAsync(SperreBoard, [new("@BoardId", board)], leser => leser.GetInt32(0), ct);
        return boards.Count == 1;
    }

    // Nur zum Wählen der Sperre (die Zeile selbst sperrt SperreBoardAsync): lock-frei, ohne Sicht und Recht — die lesen die Aufrufer erst unter der Boardsperre (Angriffsmatrix B12).
    internal async Task<int?> LiesBoardIdZuSlugAsync(SqlTransaktion tx, string slug, CancellationToken ct)
    {
        var boards = await tx.LiesAsync(LiesBoardIdZuSlug, [new("@Slug", slug)], leser => leser.GetInt32(0), ct);
        if (boards.Count == 0)
        {
            return null;
        }

        return boards[0];
    }

    internal Task<List<Spaltenstand>> LiesSpaltenDesBoardsAsync(SqlTransaktion tx, int board, CancellationToken ct) =>
        tx.LiesAsync(LiesSpaltenDesBoards, [new("@BoardId", board)],
            leser => new Spaltenstand(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2), leser.GetBoolean(3)), ct);

    internal async Task<Spaltenort?> LiesZielspalteAsync(SqlTransaktion tx, int board, int spalte, CancellationToken ct)
    {
        var spalten = await tx.LiesAsync(LiesZielspalte, [new("@BoardId", board), new("@SpalteId", spalte)],
            leser => new Spaltenort(leser.GetInt32(0), leser.GetString(1)), ct);
        return spalten.SingleOrDefault();
    }

    internal async Task<Bewegungsort?> LiesOrtAsync(SqlTransaktion tx, int board, Guid aufgabe, Spaltenort ziel, CancellationToken ct)
    {
        var orte = await tx.LiesAsync(LiesBisherigenPlatz, [new("@BoardId", board), new("@AufgabeId", aufgabe)],
            leser => new Bewegungsort(new Spaltenort(leser.GetInt32(0), leser.GetString(1)), ziel, leser.GetInt64(2)), ct);
        return orte.SingleOrDefault();
    }

    internal async Task<Platznachbarn> LiesNachbarnAsync(SqlTransaktion tx, int board, Guid aufgabe, int ziel, int index, CancellationToken ct)
    {
        Abfrageparameter[] filter = [new("@BoardId", board), new("@SpalteId", ziel), new("@AufgabeId", aufgabe)];
        Abfrageparameter[] seite = [.. filter, new("@Ueberspringe", Math.Max(0, index - 1))];
        var positionen = await tx.LiesAsync(LiesNachbarn, seite, leser => leser.GetInt64(0), ct);
        if (index == 0)
        {
            return new(null, AnStelle(positionen, 0));
        }

        if (positionen.Count > 0)
        {
            return new(positionen[0], AnStelle(positionen, 1));
        }

        var letzte = await tx.LiesAsync(LiesHoechstePosition, filter, LiesOptionalePosition, ct);
        return new(letzte.Single(), null);
    }

    internal async Task NeuordnenAsync(SqlTransaktion tx, int board, int spalte, long raster, CancellationToken ct)
    {
        await tx.FuehreAusAsync(OrdneNeu, [new("@BoardId", board), new("@SpalteId", spalte), new("@Raster", raster)], ct);
        Neuordnungen.Add(1);
    }

    internal async Task<long> ZiehePlatzObenAsync(SqlTransaktion tx, CancellationToken ct)
    {
        var positionen = await tx.LiesAsync(ZieheFolgenwert, [], leser => leser.GetInt64(0), ct);
        return positionen.Single();
    }

    internal async Task VerlegeAsync(SqlTransaktion tx, int board, Guid aufgabe, int spalte, long position, CancellationToken ct)
    {
        Abfrageparameter[] filter = [new("@BoardId", board), new("@AufgabeId", aufgabe), new("@SpalteId", spalte), new("@Position", position)];
        var verlegteKarten = await tx.FuehreAusAsync(Verlege, filter, ct);
        if (verlegteKarten != 1)
        {
            throw new InvalidOperationException("Der gelesene Platz konnte nicht verlegt werden.");
        }
    }

    private static long? LiesOptionalePosition(SqlDataReader leser)
    {
        if (leser.IsDBNull(0))
        {
            return null;
        }

        return leser.GetInt64(0);
    }

    private static long? AnStelle(List<long> positionen, int index)
    {
        if (positionen.Count <= index)
        {
            return null;
        }

        return positionen[index];
    }

    private static Anlageort LiesOrt(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2), leser.GetString(3), leser.GetInt32(4), leser.GetString(5),
            Nummernkreisarten.Aus(leser.GetString(6)));
}

internal sealed record Platznachbarn(long? Links, long? Rechts);
