using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Personen.Zustand;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Anmeldungseinrichten;

// Testwelt der Angriffsmatrix I0206 (Ids fallen nicht mit Kürzeln zusammen): sa 1 (Anmeldename superadmin), mi 2, jb 3, entw 4 und arch 5 (Agenten),
// hk 6 (abgebildeter Mensch, stillgelegt), tk 7 (Benutzer gelöscht, Person stillgelegt, Anmeldename tk), fuell 8, Agent „7“ 9,
// pk „Paula Koch“ 10 (abgebildet, zuständig an „Login reparieren“ und „Testfall schreiben“), qa 11 (abgebildet, zweites Ziel).
internal sealed class Anmeldungswelt : IAsyncDisposable
{
    private readonly Zustandswelt _basis;

    private Anmeldungswelt(Zustandswelt basis)
    {
        _basis = basis;
    }

    public string Verbindung => _basis.Verbindung;

    public AngemeldeterBenutzer Superadmin => _basis.Superadmin;

    public AngemeldeterBenutzer SuperadminMitKey => Superadmin with { Zugang = Zugangsart.Key };

    public AngemeldeterBenutzer Mi => _basis.Mi;

    public AngemeldeterBenutzer Jb => _basis.Jb;

    public GestellteUhr Uhr => _basis.Uhr;

    public static async Task<Anmeldungswelt> AnlegenAsync()
    {
        var basis = await Zustandswelt.AnlegenAsync();
        try
        {
            await Datenbank.FuehreAusAsync(basis.Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                     VALUES (N'pk', N'Paula Koch', 1, SYSDATETIMEOFFSET(), {basis.Mi.Id}),
                            (N'qa', N'Quentin Ahlers', 1, SYSDATETIMEOFFSET(), {basis.Mi.Id});

                UPDATE dbo.Person
                   SET StillgelegtAm = SYSDATETIMEOFFSET()
                 WHERE Kuerzel = N'hk';
                """);
            await basis.LegeAufgabeAnAsync("Login reparieren", "pk");
            await basis.LegeAufgabeAnAsync("Testfall schreiben", "pk", "mi");
            return new Anmeldungswelt(basis);
        }
        catch
        {
            await basis.DisposeAsync();
            throw;
        }
    }

    public Task<int> PersonIdAsync(string kuerzel) => _basis.PersonIdAsync(kuerzel);

    public Task<T> InTransaktionAsync<T>(Func<SqlTransaktion, Task<T>> aktion) => _basis.InTransaktionAsync(aktion);

    public Task<int> AnzahlPersonenAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.Person;");

    public Task<int> AnzahlBenutzerzeilenAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.Benutzer;");

    public Task<int> AnzahlBenutzerzeilenAnAsync(string kuerzel) => Datenbank.ZaehleAsync(Verbindung, $"""
        SELECT COUNT(*)
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE p.Kuerzel = N'{kuerzel}';
        """);

    public async Task<string> BenutzerzeileAnAsync(string kuerzel) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(b.Anmeldename, '|', b.IstSuperadmin, '|', b.MussPasswortAendern, '|', b.AngelegtVonBenutzerId, '|', FORMAT(b.AngelegtAm, 'O'),
                          '|', ISNULL(FORMAT(b.GeloeschtAm, 'O'), 'offen'), '|', b.PasswortHash)
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE p.Kuerzel = N'{kuerzel}';
            """) ?? "";

    public async Task<string> PersonenzeileAsync(string kuerzel) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Id, '|', Kuerzel, '|', Name, '|', Art, '|', AngelegtVonBenutzerId, '|', ISNULL(FORMAT(StillgelegtAm, 'O'), 'aktiv'))
              FROM dbo.Person
             WHERE Kuerzel = N'{kuerzel}';
            """) ?? "";

    public async Task<string> ZustaendigeAsync(string titel) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(p.Kuerzel, ',') WITHIN GROUP (ORDER BY p.Kuerzel)
              FROM dbo.AufgabeZustaendige z
              JOIN dbo.Aufgabe            a ON a.Id = z.AufgabeId
              JOIN dbo.Person             p ON p.Id = z.PersonId
             WHERE a.Titel = N'{titel}';
            """) ?? "";

    public async Task<string> EreignisseAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, """
            SELECT STRING_AGG(CONCAT(BetroffenerBenutzerId, '|', BenutzerId, '|', Art, '|', NeuerWert, '|', FORMAT(Zeitpunkt, 'O')), ';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BenutzerEreignis;
            """) ?? "";

    public Task<int> AnzahlEreignisseAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.BenutzerEreignis;");

    // Was ein abgewiesener Aufruf nie berühren darf: Zeilenzahl und Prüfsumme je Tabelle.
    public async Task<string> StandAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, """
            SELECT CONCAT('Benutzer ', COUNT_BIG(*), '/', ISNULL(CHECKSUM_AGG(CHECKSUM(Id, PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, GeloeschtAm)), 0),
                          ' Person ', (SELECT COUNT_BIG(*) FROM dbo.Person), '/', (SELECT ISNULL(CHECKSUM_AGG(CHECKSUM(Id, Kuerzel, Name, Art, StillgelegtAm, AngelegtVonBenutzerId)), 0) FROM dbo.Person),
                          ' Ereignis ', (SELECT COUNT_BIG(*) FROM dbo.BenutzerEreignis),
                          ' Sitzung ', (SELECT COUNT_BIG(*) FROM dbo.Sitzung),
                          ' Key ', (SELECT COUNT_BIG(*) FROM dbo.ApiKey),
                          ' Recht ', (SELECT COUNT_BIG(*) FROM dbo.BoardRecht),
                          ' Zustaendige ', (SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige))
              FROM dbo.Benutzer;
            """) ?? "";

    public async Task<int> NeueSitzungenKeysUndRechteAnAsync(string kuerzel) =>
        await Datenbank.ZaehleAsync(Verbindung, $"""
            SELECT (SELECT COUNT(*) FROM dbo.Sitzung s JOIN dbo.Benutzer b ON b.Id = s.BenutzerId JOIN dbo.Person p ON p.Id = b.PersonId WHERE p.Kuerzel = N'{kuerzel}')
                 + (SELECT COUNT(*) FROM dbo.ApiKey k JOIN dbo.Benutzer b ON b.Id = k.BenutzerId JOIN dbo.Person p ON p.Id = b.PersonId WHERE p.Kuerzel = N'{kuerzel}')
                 + (SELECT COUNT(*) FROM dbo.BoardRecht r JOIN dbo.Benutzer b ON b.Id = r.BenutzerId JOIN dbo.Person p ON p.Id = b.PersonId WHERE p.Kuerzel = N'{kuerzel}');
            """);

    // Die vier Invarianten der Matrix nach jeder Zeile: kein Agent mit Benutzer, keine Stillgelegte mit offenem Benutzer,
    // höchstens eine Benutzerzeile je Person, genau ein Superadmin.
    public async Task PruefeInvariantenAsync()
    {
        var verletzt = await Datenbank.ZaehleAsync(Verbindung, """
            SELECT (SELECT COUNT(*) FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id WHERE p.Art = 2)
                 + (SELECT COUNT(*) FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id WHERE p.StillgelegtAm IS NOT NULL AND b.GeloeschtAm IS NULL)
                 + (SELECT COUNT(*) FROM (SELECT PersonId FROM dbo.Benutzer GROUP BY PersonId HAVING COUNT(*) > 1) mehrfach)
                 + (SELECT CASE WHEN COUNT(*) = 1 THEN 0 ELSE 1 END FROM dbo.Benutzer WHERE IstSuperadmin = 1);
            """);
        Assert.That(verletzt, Is.EqualTo(0), "Invariante der Matrix verletzt: Agent mit Benutzer, Stillgelegte mit offenem Benutzer, doppelte Benutzerzeile oder kein einziger Superadmin");
    }

    public ValueTask DisposeAsync() => _basis.DisposeAsync();
}
