using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Anwendungen;

// Die Tabelle der Bindungen eines Boards an Anwendungen (ADR-0083 Entscheidung 1): geschrieben wird nur hier und nur unter der Sperre der Boardzeile (Anwendungsbindungszugang) und der
// Anwendungszeile (Sperrfolge Boardzeile → Anwendung → Bindungszeile). Jede Bindung wird mit BoardId und AnwendungId gesucht; das Kürzel kommt nur beim Lesen aus dem Register.
internal sealed class BoardAnwendungRepository
{
    // Die eine Folge: Kürzel binär (ADR-0083 Entscheidung 4); das Kürzel ist das aktuelle aus dem Register, nie ein gespeicherter Text.
    private const string LiesListe = """
        SELECT a.Kuerzel, a.Name
          FROM dbo.BoardAnwendung ba
          JOIN dbo.Anwendung a ON a.Id = ba.AnwendungId
         WHERE ba.BoardId = @BoardId
         ORDER BY a.Kuerzel COLLATE Latin1_General_BIN2;
        """;
    // Wer die Bindung setzt oder löst, hält die Anwendungszeile (Primärschlüssel) bis zum Commit, ehe er sie ansieht (Wettlauf mit dem Entfernen der Anwendung).
    private const string LiesIdFuerKuerzel = """
        SELECT Id
          FROM dbo.Anwendung
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel);
        """;
    private const string LiesGebunden = """
        SELECT COUNT(*)
          FROM dbo.BoardAnwendung WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
         WHERE BoardId = @BoardId
           AND AnwendungId = @AnwendungId;
        """;
    private const string Binde = """
        INSERT INTO dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId)
             VALUES (@BoardId, @AnwendungId, @Jetzt, @BenutzerId);
        """;
    private const string Loese = """
        DELETE dbo.BoardAnwendung
         WHERE BoardId = @BoardId
           AND AnwendungId = @AnwendungId;
        """;
    // Duplizieren (ADR-0083 Entscheidung 6): alle Bindungen der Vorlage in einer Anweisung; die Anwendungen der Vorlage hat der Aufrufer vorher gesperrt.
    private const string Kopiere = """
        INSERT INTO dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId)
             SELECT @BoardId, v.AnwendungId, @Jetzt, @BenutzerId
               FROM dbo.BoardAnwendung v
              WHERE v.BoardId = @VorlageId;
        """;
    private const string SperreAnwendungenDerVorlage = """
        SELECT a.Id
          FROM dbo.BoardAnwendung v
          JOIN dbo.Anwendung a WITH (UPDLOCK, HOLDLOCK, FORCESEEK) ON a.Id = v.AnwendungId
         WHERE v.BoardId = @VorlageId
         ORDER BY a.Id;
        """;

    internal static string ListenAnweisung => LiesListe;

    internal static GebundeneAnwendung LiesZeile(Microsoft.Data.SqlClient.SqlDataReader leser) => new(leser.GetString(0), leser.GetString(1));

    internal async Task<int?> LiesAnwendungIdAsync(SqlTransaktion tx, string kuerzel, CancellationToken ct)
    {
        var ids = await tx.LiesAsync(LiesIdFuerKuerzel, [new("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        return ids.Count == 0 ? null : ids[0];
    }

    // Das Kürzel wird unter der Sperre der Anwendung noch einmal geprüft: wechselt oder entfällt es zwischen Auflösung und Sperre, ist die Anwendung unter diesem Kürzel unbekannt (I0201).
    internal async Task<int?> SperreAnwendungAsync(SqlTransaktion tx, string kuerzel, CancellationToken ct)
    {
        var id = await LiesAnwendungIdAsync(tx, kuerzel, ct);
        if (id is not int gefunden)
        {
            return null;
        }

        var istDa = await Anwendungsregister.AnwendungRepository.SperreAsync(tx, gefunden, ct);
        if (!istDa)
        {
            return null;
        }

        var danach = await LiesAnwendungIdAsync(tx, kuerzel, ct);
        return danach == gefunden ? gefunden : null;
    }

    internal async Task<Anwendungsbindungsliste> LiesAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        new(await tx.LiesAsync(LiesListe, [new("@BoardId", boardId)], LiesZeile, ct));

    internal async Task<bool> IstGebundenAsync(SqlTransaktion tx, int boardId, int anwendungId, CancellationToken ct) =>
        (await tx.LiesAsync(LiesGebunden, [new("@BoardId", boardId), new("@AnwendungId", anwendungId)], leser => leser.GetInt32(0), ct)).Single() == 1;

    internal Task<int> BindeAsync(SqlTransaktion tx, int boardId, int anwendungId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(Binde, [new("@BoardId", boardId), new("@AnwendungId", anwendungId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)], ct);

    internal async Task<bool> LoeseAsync(SqlTransaktion tx, int boardId, int anwendungId, CancellationToken ct) =>
        await tx.FuehreAusAsync(Loese, [new("@BoardId", boardId), new("@AnwendungId", anwendungId)], ct) == 1;

    internal async Task BindungenKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        await tx.LiesAsync(SperreAnwendungenDerVorlage, [new("@VorlageId", vorlageId)], leser => leser.GetInt32(0), ct);
        await tx.FuehreAusAsync(Kopiere, [new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)], ct);
    }
}
