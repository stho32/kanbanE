using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Personen.Zustand;

// Testwelt der Angriffsmatrix I0134: sa (Superadmin), mi und jb (aktive Benutzer), Agenten entw „Entwickler“ (Id 4) und arch, abgebildeter Mensch
// hk „Hanna Kurz“, tk „Tom Klein“ (Benutzer gelöscht, Person stillgelegt), Agent „7“ — Id 9, damit Id und Kürzel auseinanderfallen.
internal sealed class Zustandswelt : IAsyncDisposable
{
    public const string Spalte = "Zu erledigen";

    private readonly Aufgabenlesewelt _aufgaben;

    private Zustandswelt(Aufgabenlesewelt aufgaben)
    {
        _aufgaben = aufgaben;
    }

    public string Verbindung => _aufgaben.Welt.Verbindung;

    public AngemeldeterBenutzer Superadmin => _aufgaben.Welt.Superadmin;

    public AngemeldeterBenutzer Mi => _aufgaben.Welt.Mi;

    public AngemeldeterBenutzer Jb => _aufgaben.Welt.Jb;

    public GestellteUhr Uhr => _aufgaben.Welt.Uhr;

    public Board Entwicklung => _aufgaben.Entwicklung;

    public static async Task<Zustandswelt> AnlegenAsync()
    {
        var aufgaben = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await Datenbank.FuehreAusAsync(aufgaben.Welt.Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                     VALUES (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET(), {aufgaben.Welt.Mi.Id}),
                            (N'arch', N'Architekt', 2, SYSDATETIMEOFFSET(), {aufgaben.Welt.Mi.Id}),
                            (N'hk', N'Hanna Kurz', 1, SYSDATETIMEOFFSET(), NULL),
                            (N'tk', N'Tom Klein', 1, SYSDATETIMEOFFSET(), NULL),
                            (N'fuell', N'Füllperson', 2, SYSDATETIMEOFFSET(), {aufgaben.Welt.Mi.Id}),
                            (N'7', N'Agent Sieben', 2, SYSDATETIMEOFFSET(), {aufgaben.Welt.Mi.Id});

                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm, GeloeschtAm)
                     SELECT p.Id, N'tk', 'test', 0, 0, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET()
                       FROM dbo.Person p
                      WHERE p.Kuerzel = N'tk';

                UPDATE dbo.Person
                   SET StillgelegtAm = SYSDATETIMEOFFSET()
                 WHERE Kuerzel = N'tk';
                """);
            return new Zustandswelt(aufgaben);
        }
        catch
        {
            await aufgaben.DisposeAsync();
            throw;
        }
    }

    public Task<Guid> LegeAufgabeAnAsync(string titel, params string[] zustaendige) =>
        _aufgaben.LegeAnAsync(Entwicklung, titel, Spalte, zustaendige);

    public async Task<Aufgabenanlageergebnis> VersucheAufgabeAsync(AngemeldeterBenutzer anleger, string titel, params string[] zustaendige)
    {
        var anfrage = new Aufgabenanfrage(titel, Entwicklung.Slug, zustaendige, Boardwelt.Spalte(Entwicklung, Spalte).Id);
        return await NeuerAnleger().AusfuehrenAsync(anleger, anfrage);
    }

    public AufgabeAnlegen NeuerAnleger() => new(Verbindung, Uhr, new LeererEreignisverteiler(), Guid.NewGuid);

    // Aufgaben, Nummernzähler und Aufgabenereignisse: was ein abgewiesenes Anlegen nie berühren darf.
    public async Task<string> AnlagestandAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, """
            SELECT CONCAT((SELECT COUNT(*) FROM dbo.Aufgabe), '|', (SELECT COUNT(*) FROM dbo.AufgabeZustaendige), '|',
                          (SELECT ISNULL(SUM(Letzte), 0) FROM dbo.Nummernkreis), '|', (SELECT COUNT(*) FROM dbo.AufgabeEreignis));
            """) ?? "";

    public Task<T> InTransaktionAsync<T>(Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(Verbindung, sql => sql.InTransaktionAsync(aktion, default));

    public async Task<int> PersonIdAsync(string kuerzel) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';"))!;

    public async Task<string> ZeileDerPersonAsync(string kuerzel) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Kuerzel, '|', Name, '|', Art, '|', ISNULL(FORMAT(StillgelegtAm, 'O'), 'aktiv'))
              FROM dbo.Person
             WHERE Kuerzel = N'{kuerzel}';
            """) ?? "";

    public async Task<string> EreignisseAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, """
            SELECT STRING_AGG(CONCAT(PersonId, '|', Art, '|', FORMAT(Zeitpunkt, 'O'), '|', BenutzerId), ';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.PersonEreignis;
            """) ?? "";

    public async Task<int> AnzahlEreignisseAsync() => await Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.PersonEreignis;");

    public ValueTask DisposeAsync() => _aufgaben.DisposeAsync();
}
