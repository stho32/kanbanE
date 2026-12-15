using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schnelleingabe;

// Die Welt der Schnelleingabe (R00150): mi bearbeitet „Entwicklung“ (dort führt die Vorgabe `bug` „Fehler“ und `feature`), jb sieht „Entwicklung“ zunächst nicht (F), „Personal“ gehört dem
// Superadmin und führt eine eigene Liste mit `bug` „Fehler (Personal)“ und `ops`. Personen: mi, jb (aktiv), pk (stillgelegt); im Register kd und due. Heute ist Dienstag, der 15.12.2026.
internal sealed class Schnelleingabewelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Dienstag = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private Schnelleingabewelt(Aufgabenlesewelt lese, int kd)
    {
        Lese = lese;
        Kd = kd;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
    }

    public Aufgabenlesewelt Lese { get; }

    public int Kd { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public Board Entwicklung => Lese.Entwicklung;

    public static async Task<Schnelleingabewelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            var pflege = new KlassenvorgabePflegen(new KlassenRepository(lese.Welt.Verbindung), lese.Welt.Uhr, Logger.None);
            await pflege.AnlegenAsync(lese.Welt.Superadmin, "bug", "Fehler", "red");
            await pflege.AnlegenAsync(lese.Welt.Superadmin, "feature", "Funktion", "#b04a8c");
            await Datenbank.FuehreAusAsync(lese.Welt.Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                     VALUES (N'pk', N'Paul Kern', 1, SYSDATETIMEOFFSET());

                UPDATE dbo.Person
                   SET StillgelegtAm = SYSDATETIMEOFFSET()
                 WHERE Kuerzel = N'pk';

                INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
                     VALUES ({lese.Personal.Id}, 'eigene', SYSDATETIMEOFFSET(), {lese.Welt.Superadmin.Id});

                INSERT INTO dbo.Klasse (Schluessel) SELECT N'ops' WHERE NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = N'ops');

                INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                     SELECT {lese.Personal.Id}, k.Id, v.Bezeichnung, 'blue', v.Position, SYSDATETIMEOFFSET(), {lese.Welt.Superadmin.Id}, SYSDATETIMEOFFSET(), {lese.Welt.Superadmin.Id}
                       FROM dbo.Klasse k
                       JOIN (VALUES (N'bug', N'Fehler (Personal)', 1), (N'ops', N'Betrieb', 2)) v (Schluessel, Bezeichnung, Position) ON v.Schluessel = k.Schluessel;
                """);
            var kd = await lese.RegistriereAsync("kd", "kanbanD");
            await lese.RegistriereAsync("due", "Fälligkeiten");
            lese.Welt.Uhr.Jetzt = Dienstag;
            return new Schnelleingabewelt(lese, kd);
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public AufgabeAnlegen Anleger(Func<Task>? nachDemNachschlag = null) =>
        new(Verbindung, Lese.Welt.Uhr, Verteiler, Guid.NewGuid) { NachDemNachschlag = nachDemNachschlag ?? (() => Task.CompletedTask) };

    public SchnelleingabeVorschau Vorschau() => new(Verbindung, Lese.Welt.Uhr);

    public Aufgabenanfrage Anfrage(string titel, Anlagefelder? felder = null, string[]? zustaendige = null, string? board = null, string? schluessel = null) =>
        new(titel, board ?? Entwicklung.Slug, zustaendige ?? ["mi"], null, null, schluessel, felder);

    public Task<Aufgabenanlageergebnis> LegeAnAsync(string titel, Anlagefelder? felder = null, string[]? zustaendige = null, AngemeldeterBenutzer? wer = null,
        Func<Task>? nachDemNachschlag = null, string? schluessel = null) =>
        Anleger(nachDemNachschlag).AusfuehrenAsync(wer ?? Mi, Anfrage(titel, felder, zustaendige, null, schluessel));

    public Task<Aufgabenanlageergebnis> SchnellAsync(string rohtext, string[]? zustaendige = null, AngemeldeterBenutzer? wer = null, Func<Task>? nachDemNachschlag = null,
        string? schluessel = null) =>
        LegeAnAsync(rohtext, new Anlagefelder(Schnelleingabe: true), zustaendige, wer, nachDemNachschlag, schluessel);

    public Task<Vorschauergebnis> VorschauAsync(string text, AngemeldeterBenutzer? wer = null, string? board = null) =>
        Vorschau().AusfuehrenAsync(wer ?? Mi, new Vorschauanfrage(text, board ?? Entwicklung.Slug));

    public static AngelegteAufgabe Angelegt(Aufgabenanlageergebnis ergebnis) => ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe;

    public static Vorschaubild Bild(Vorschauergebnis ergebnis) => ((Vorschauergebnis.Bild)ergebnis).Inhalt;

    // Aufgaben, Zuständige, Nummernzähler, Ereignisse, Plätze, Labels, Herkunft: was ein abgewiesenes Anlegen und jede Vorschau nie berühren darf.
    public async Task<string> StandAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, """
            SELECT CONCAT((SELECT COUNT(*) FROM dbo.Aufgabe), '|', (SELECT COUNT(*) FROM dbo.AufgabeZustaendige), '|',
                          (SELECT ISNULL(SUM(Letzte), 0) FROM dbo.Nummernkreis), '|', (SELECT COUNT(*) FROM dbo.AufgabeEreignis), '|',
                          (SELECT COUNT(*) FROM dbo.Platz), '|', (SELECT COUNT(*) FROM dbo.AufgabeLabel), '|', (SELECT COUNT(*) FROM dbo.AufgabeHerkunft), '|',
                          (SELECT COUNT(*) FROM dbo.Spaltenwechsel));
            """) ?? "";

    // Titel|Version|Klasse|Fällig|Zuständige|Labels|Herkunft einer Aufgabe, aus der Datenbank gelesen.
    public async Task<string> ZeileAsync(Guid aufgabe) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(a.Titel COLLATE DATABASE_DEFAULT, '|', a.Version, '|', ISNULL(k.Schluessel COLLATE DATABASE_DEFAULT, '-'), '|', ISNULL(FORMAT(a.Faellig, 'yyyy-MM-dd'), '-'), '|',
                          ISNULL((SELECT STRING_AGG(p.Kuerzel COLLATE DATABASE_DEFAULT, ',') WITHIN GROUP (ORDER BY p.Kuerzel)
                                    FROM dbo.AufgabeZustaendige z JOIN dbo.Person p ON p.Id = z.PersonId WHERE z.AufgabeId = a.Id), '-'), '|',
                          ISNULL((SELECT STRING_AGG(l.Label COLLATE DATABASE_DEFAULT, ',') WITHIN GROUP (ORDER BY l.Position) FROM dbo.AufgabeLabel l WHERE l.AufgabeId = a.Id), '-'), '|',
                          ISNULL((SELECT STRING_AGG(CONCAT(n.Kuerzel COLLATE DATABASE_DEFAULT, ':', h.Verweis COLLATE DATABASE_DEFAULT), ',') WITHIN GROUP (ORDER BY h.Verweis)
                                    FROM dbo.AufgabeHerkunft h JOIN dbo.Anwendung n ON n.Id = h.AnwendungId WHERE h.AufgabeId = a.Id), '-'))
              FROM dbo.Aufgabe a
              LEFT JOIN dbo.Klasse k ON k.Id = a.KlasseId
             WHERE a.Id = '{aufgabe}';
            """) ?? "";

    // Art|alter Wert|neuer Wert je Ereigniszeile der Felder einer Aufgabe in der Reihenfolge des Schreibens.
    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(CONCAT(Art, '|', ISNULL(AlterWert, '<null>'), '|', ISNULL(NeuerWert, '<null>')) AS NVARCHAR(MAX)), '~') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}';
            """);
        return zeilen is string text ? text.Split('~') : [];
    }

    public async Task<int> KlasseIdAsync(string schluessel) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Klasse WHERE Schluessel = N'{schluessel}';"))!;

    public async Task LegeStillAsync(string kuerzel) =>
        await Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Person SET StillgelegtAm = SYSDATETIMEOFFSET() WHERE Kuerzel = N'{kuerzel}';");

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
