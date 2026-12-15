using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// Testwelt aus A00166 „Erster Test“: Board „Entwicklung“ mit „Zu erledigen“ (A, B, C in dieser Folge von oben), „In Arbeit“ (leer), „Erledigt“. Die Benutzer sind die der Reservierungswelt.
internal sealed class Ziehwelt : IAsyncDisposable
{
    private Ziehwelt(Reservierungswelt welt, Guid a, Guid b, Guid c)
    {
        Welt = welt;
        A = a;
        B = b;
        C = c;
    }

    public Reservierungswelt Welt { get; }

    public Guid A { get; }

    public Guid B { get; }

    public Guid C { get; }

    public string Slug => Welt.Lese.Entwicklung.Slug;

    public static async Task<Ziehwelt> AnlegenAsync()
    {
        var welt = await Reservierungswelt.AnlegenAsync();
        try
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE BoardId = {welt.Lese.Entwicklung.Id};");
            var a = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "A", "Zu erledigen");
            var b = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "B", "Zu erledigen");
            var c = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "C", "Zu erledigen");
            var fall = new Ziehwelt(welt, a, b, c);
            await fall.OrdneAsync(a, b, c);
            return fall;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public AufgabeZiehen Ziehen(Zughaken? haken = null, IZugregeln? regeln = null, ReservierungRepository? reservierungen = null) =>
        new(Welt.Verbindung, Welt.Uhr, Welt.Verteiler, haken ?? Zughaken.Keine, regeln ?? new KeineZugregeln(), reservierungen ?? new ReservierungRepository());

    public Task<Ziehergebnis> ZiehtAsync(AngemeldeterBenutzer benutzer, string von, string? nach, string? instanz, string? slug = null, Zughaken? haken = null,
        ReservierungRepository? reservierungen = null) =>
        Ziehen(haken, null, reservierungen).AusfuehrenAsync(benutzer, slug ?? Slug, new Ziehanfrage(von, nach), Reservierungswelt.Kennung(instanz));

    // Legt `anzahl` Karten mit einem Befehl in `spalte` des Boards „Entwicklung“ an (Position ab `ab`, aufsteigend in dieser Folge), je mit `zustaendige` Zuständigen
    // (Personen z001…) und, wenn gegeben, einer lebenden fremden Reservierung (Benutzer und Person des Halters, Beginn = Jetzt). Die Kennungen kommen in der Folge der Positionen.
    public async Task<Guid[]> LegeKartenAnAsync(string spalte, int anzahl, long ab, int zustaendige = 0, AngemeldeterBenutzer? fremderHalter = null)
    {
        var kennungen = Enumerable.Range(0, anzahl).Select(_ => Guid.NewGuid()).ToArray();
        var json = System.Text.Json.JsonSerializer.Serialize(kennungen.Select((kennung, stelle) => new { i = stelle, id = kennung }));
        var board = Welt.Lese.Entwicklung;
        var spalteId = SpalteId(spalte);
        var st = Welt.St.Id;
        await Datenbank.FuehreAusAsync(Welt.Verbindung, $"""
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT j.Id, CONCAT(N'K{spalte[0]}', j.I), SYSDATETIMEOFFSET(), {st}, SYSDATETIMEOFFSET(), {st}
                   FROM OPENJSON(N'{json}') WITH (I INT '$.i', Id UNIQUEIDENTIFIER '$.id') j;

            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT {board.Id}, {spalteId}, {ab} + j.I * 16, j.Id
                   FROM OPENJSON(N'{json}') WITH (I INT '$.i', Id UNIQUEIDENTIFIER '$.id') j;
            """);
        if (zustaendige > 0)
        {
            await Datenbank.FuehreAusAsync(Welt.Verbindung, $"""
                WITH zahlen AS
                     (
                         SELECT TOP (20) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Zahl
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
                     SELECT j.Id, p.Id
                       FROM OPENJSON(N'{json}') WITH (I INT '$.i', Id UNIQUEIDENTIFIER '$.id') j
                      CROSS JOIN (SELECT TOP ({zustaendige}) Id FROM dbo.Person WHERE Kuerzel LIKE N'z[0-9][0-9][0-9]' ORDER BY Kuerzel) p;
                """);
        }

        if (fremderHalter is not null)
        {
            var beginn = Reservierungswelt.Jetzt.ToString("yyyy-MM-dd HH:mm:ss.fffffff zzz", System.Globalization.CultureInfo.InvariantCulture);
            await Datenbank.FuehreAusAsync(Welt.Verbindung, $"""
                INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
                     SELECT j.Id, {fremderHalter.Id}, {fremderHalter.HandelndePersonId}, CONCAT(N'fremd-', j.I), CAST('{beginn}' AS DATETIMEOFFSET(7))
                       FROM OPENJSON(N'{json}') WITH (I INT '$.i', Id UNIQUEIDENTIFIER '$.id') j;
                """);
        }

        return kennungen;
    }

    // Entfernt die Karten A, B und C aus dem Platz des Boards (die Welt hat danach keine Karte in „Entwicklung“, bis `LegeKartenAnAsync` sie füllt).
    public Task RaeumeDieKartenAbAsync() =>
        Datenbank.FuehreAusAsync(Welt.Verbindung, $"DELETE FROM dbo.Platz WHERE BoardId = {Welt.Lese.Entwicklung.Id};");

    private int SpalteId(string spalte) => KanbanE.BL.IntegrationTests.Boards.Boardwelt.Spalte(Welt.Lese.Entwicklung, spalte).Id;

    // Legt die Karten in der angegebenen Folge von oben in „Zu erledigen“ (zuerst aus dem Weg, damit keine Zwischenstellung einen Platz doppelt belegt).
    public async Task OrdneAsync(params Guid[] karten)
    {
        var board = Welt.Lese.Entwicklung.Id;
        var liste = string.Join(", ", karten.Select(karte => $"'{karte}'"));
        await Datenbank.FuehreAusAsync(Welt.Verbindung, $"UPDATE dbo.Platz SET Position = Position + 1000000000000 WHERE BoardId = {board} AND AufgabeId IN ({liste});");
        for (var i = 0; i < karten.Length; i++)
        {
            await Datenbank.FuehreAusAsync(Welt.Verbindung, $"""
                UPDATE dbo.Platz
                   SET Position = {(i + 1) * 1024L},
                       SpalteId = (SELECT Id FROM dbo.Spalte WHERE BoardId = {board} AND Name = N'Zu erledigen' AND EntferntAm IS NULL)
                 WHERE AufgabeId = '{karten[i]}' AND BoardId = {board};
                """);
        }
    }

    public async Task<string> SpalteAsync(Guid karte) =>
        (string)(await Datenbank.LiesWertAsync(Welt.Verbindung, $"""
            SELECT s.Name
              FROM dbo.Platz p
              JOIN dbo.Spalte s ON s.Id = p.SpalteId
             WHERE p.AufgabeId = '{karte}' AND p.BoardId = {Welt.Lese.Entwicklung.Id};
            """))!;

    public async Task<string> ObersteAsync(string spalte) =>
        (string)(await Datenbank.LiesWertAsync(Welt.Verbindung, $"""
            SELECT TOP (1) a.Titel
              FROM dbo.Platz p
              JOIN dbo.Spalte s ON s.Id = p.SpalteId
              JOIN dbo.Aufgabe a ON a.Id = p.AufgabeId
             WHERE s.Name = N'{spalte}' AND p.BoardId = {Welt.Lese.Entwicklung.Id}
             ORDER BY p.Position;
            """))!;

    public Task<int> StandAsync(Guid karte) => Datenbank.ZaehleAsync(Welt.Verbindung, $"SELECT Version FROM dbo.Aufgabe WHERE Id = '{karte}';");

    public Task<int> ZustaendigeAsync(Guid karte) => Datenbank.ZaehleAsync(Welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{karte}';");

    public Task<int> WechselAsync() => Datenbank.ZaehleAsync(Welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel;");

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
