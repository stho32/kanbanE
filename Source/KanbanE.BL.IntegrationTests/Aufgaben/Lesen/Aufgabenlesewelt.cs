using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

// Testwelt der Angriffsmatrix I0099: mi bearbeitet „Entwicklung“, „Personal“ gehört dem Superadmin; Aufgaben legt die Anwendung an,
// zweite Plätze und viele Zuständige stellt die Testumgebung her.
internal sealed class Aufgabenlesewelt : IAsyncDisposable
{
    private readonly Boardwelt _welt;

    private Aufgabenlesewelt(Boardwelt welt, Board entwicklung, Board personal)
    {
        _welt = welt;
        Entwicklung = entwicklung;
        Personal = personal;
    }

    public Boardwelt Welt => _welt;

    public Board Entwicklung { get; }

    public Board Personal { get; }

    public static async Task<Aufgabenlesewelt> AnlegenAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        try
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, """
                UPDATE dbo.Person
                   SET Name = CASE Kuerzel WHEN N'mi' THEN N'Mira Imhof' WHEN N'jb' THEN N'Jonas Bauer' ELSE Name END;
                """);
            var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
            var personal = await LegeBoardAnAsync(welt, "Personal");
            return new Aufgabenlesewelt(welt, entwicklung, personal);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public static async Task<Board> LegeBoardAnAsync(Boardwelt welt, string titel)
    {
        var anlegen = new BoardAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var ergebnis = await anlegen.AusfuehrenAsync(welt.Superadmin, titel);
        return ((Boardanlageergebnis.Angelegt)ergebnis).Board;
    }

    public async Task<Guid> LegeAnAsync(Board board, string titel, string spalte, params string[] zustaendige)
    {
        var anlegen = new AufgabeAnlegen(_welt.Verbindung, _welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var anleger = _welt.Mi;
        var gehoertDemSuperadmin = board.Id != Entwicklung.Id;
        if (gehoertDemSuperadmin)
        {
            anleger = _welt.Superadmin;
        }

        var anfrage = new Aufgabenanfrage(titel, board.Slug, zustaendige, Boardwelt.Spalte(board, spalte).Id);
        var ergebnis = await anlegen.AusfuehrenAsync(anleger, anfrage);
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id;
    }

    public Task LegeAuchAufAsync(Board board, string spalte, Guid aufgabe) => _welt.PlatziereAsync(board, spalte, 4096, aufgabe);

    // Eine Aufgabe auf gar keinem Board. Angelegt hat sie standardmäßig der Superadmin: ihr Anleger sieht sie (ADR-0123 Nachtrag), also ist mi für sie ein Dritter, wie diese Tests ihn meinen.
    // Mit `vonMi` ist mi der Anleger (Aufgabe ohne Board „von mir“).
    public async Task<Guid> LegeOhnePlatzAnAsync(string titel, bool vonMi = false)
    {
        var id = Guid.NewGuid();
        var anleger = vonMi ? _welt.Mi.Id : _welt.Superadmin.Id;
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ('{id}', N'{titel}', SYSDATETIMEOFFSET(), {anleger}, SYSDATETIMEOFFSET(), {anleger});
            """);
        return id;
    }

    public async Task GibBeschreibungAsync(Guid aufgabe, string text, int version)
    {
        await using var sql = new Microsoft.Data.SqlClient.SqlConnection(_welt.Verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
                 VALUES (@AufgabeId, @Text);

            UPDATE dbo.Aufgabe
               SET Version = @Version
             WHERE Id = @AufgabeId;
            """;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Text", text);
        befehl.Parameters.AddWithValue("@Version", version);
        await befehl.ExecuteNonQueryAsync();
    }

    // Registriert eine Anwendung über die Testumgebung (das Register selbst prüft I0024) und gibt ihre Id zurück.
    public async Task<int> RegistriereAsync(string kuerzel, string name)
    {
        return (int)(await Datenbank.LiesWertAsync(_welt.Verbindung, $"""
            DECLARE @Anwendungen TABLE (Id INT NOT NULL);

            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 OUTPUT INSERTED.Id INTO @Anwendungen
                 VALUES ('{kuerzel}', N'{name}', SYSDATETIMEOFFSET(), {_welt.Superadmin.Id});

            SELECT Id
              FROM @Anwendungen;
            """))!;
    }

    // Herkunft über die Testumgebung, damit das Lesen ohne den Schreibweg geprüft wird (B0538).
    public async Task GibHerkunftAsync(Guid aufgabe, int anwendungId, params string[] verweise)
    {
        await using var sql = new Microsoft.Data.SqlClient.SqlConnection(_welt.Verbindung);
        await sql.OpenAsync();
        foreach (var verweis in verweise)
        {
            await using var befehl = sql.CreateCommand();
            befehl.CommandText = """
                INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
                     VALUES (@AufgabeId, @AnwendungId, @Verweis);
                """;
            befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
            befehl.Parameters.AddWithValue("@AnwendungId", anwendungId);
            befehl.Parameters.AddWithValue("@Verweis", verweis);
            await befehl.ExecuteNonQueryAsync();
        }
    }

    public static string[] Herkunft(Aufgabenbild bild)
    {
        var herkunft = new List<string>();
        foreach (var angabe in bild.Herkunft)
        {
            herkunft.Add($"{angabe.Kuerzel}:{angabe.Verweis}");
        }

        return herkunft.ToArray();
    }

    public async Task GibZustaendigeAsync(Guid aufgabe, int anzahl)
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            WITH zahlen AS
                 (
                     SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Zahl
                       FROM sys.all_objects
                 )
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 SELECT CONCAT(N'z', FORMAT(Zahl, '000')), CONCAT(N'Zuständige ', Zahl), 1, SYSDATETIMEOFFSET()
                   FROM zahlen
                  WHERE NOT EXISTS
                        (
                            SELECT 1
                              FROM dbo.Person p
                             WHERE p.Kuerzel = CONCAT(N'z', FORMAT(Zahl, '000'))
                        );

            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
                 SELECT TOP ({anzahl}) '{aufgabe}', Id
                   FROM dbo.Person
                  WHERE Kuerzel LIKE N'z[0-9][0-9][0-9]'
                  ORDER BY Kuerzel;
            """);
    }

    public async Task GibLabelsAsync(Guid aufgabe, int anzahl)
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            WITH zahlen AS
                 (
                     SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Zahl
                       FROM sys.all_objects
                 )
            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT '{aufgabe}', Zahl, CONCAT(N'l', Zahl), CONCAT(N'L', Zahl)
                   FROM zahlen;
            """);
    }

    public Task<Aufgabenleseergebnis> LiestAsync(KanbanE.BL.Benutzer.AngemeldeterBenutzer benutzer, string kennung) =>
        new AufgabeLesen(_welt.Verbindung, _welt.Uhr).AusfuehrenAsync(benutzer, kennung);

    public static Aufgabenbild Gelesen(Aufgabenleseergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenleseergebnis.AufgabeGelesen>());
        return ((Aufgabenleseergebnis.AufgabeGelesen)ergebnis).Aufgabe;
    }

    public static Lesemass Mass(Aufgabenleseergebnis ergebnis) => ergebnis switch
    {
        Aufgabenleseergebnis.AufgabeGelesen gelesen => gelesen.Lesemass,
        Aufgabenleseergebnis.KeineSichtbareAufgabe nicht => nicht.Lesemass,
        _ => throw new InvalidOperationException("Ein ungültiger Aufruf liest nichts und hat kein Maß.")
    };

    public static string[] Boards(Aufgabenbild bild)
    {
        var boards = new List<string>();
        foreach (var platz in bild.Boards)
        {
            boards.Add($"{platz.Slug}|{platz.Boardtitel}|{platz.Spaltenname}");
        }

        return boards.ToArray();
    }

    public static string[] Boardtitel(Aufgabenbild bild)
    {
        var titel = new List<string>();
        foreach (var platz in bild.Boards)
        {
            titel.Add(platz.Boardtitel);
        }

        return titel.ToArray();
    }

    public static string[] Zustaendige(Aufgabenbild bild)
    {
        var zustaendige = new List<string>();
        foreach (var zustaendiger in bild.Zustaendige)
        {
            zustaendige.Add($"{zustaendiger.Kuerzel}|{zustaendiger.Name}");
        }

        return zustaendige.ToArray();
    }

    // „kuerzel|name|stillgelegt“ in der Reihenfolge der Leseantwort (R00096).
    public static string[] ZustaendigeMitStatus(Aufgabenbild bild)
    {
        var zustaendige = new List<string>();
        foreach (var zustaendiger in bild.Zustaendige)
        {
            zustaendige.Add($"{zustaendiger.Kuerzel}|{zustaendiger.Name}|{zustaendiger.Stillgelegt}");
        }

        return zustaendige.ToArray();
    }

    public ValueTask DisposeAsync() => _welt.DisposeAsync();
}
