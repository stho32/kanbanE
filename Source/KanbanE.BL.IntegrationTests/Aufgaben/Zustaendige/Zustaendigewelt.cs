using System.Text.Json;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Zustaendige;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Zustaendige;

// Testwelt aus R00096: mi bearbeitet „Entwicklung“, jb ist dort eingeladen; entwicklung#1 „Login reparieren“ (zuständig mi) liegt auf „Entwicklung“
// und „Personal“, entwicklung#2 nur auf „Entwicklung“, „Gehalt prüfen“ nur auf „Personal“. Personen: entw (Agent), ck (Mensch ohne Benutzer),
// vl (Mensch), pk (Agent), acht8888 (acht Zeichen) — angelegt über die Testumgebung.
internal sealed class Zustaendigewelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Jetzt = new(2026, 12, 7, 9, 30, 0, TimeSpan.Zero);

    private Zustaendigewelt(Aufgabenlesewelt lese, Guid login, Guid zweite, Guid gehalt)
    {
        Lese = lese;
        Login = login;
        Zweite = zweite;
        Gehalt = gehalt;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
    }

    public Aufgabenlesewelt Lese { get; }

    public Guid Login { get; }

    public Guid Zweite { get; }

    public Guid Gehalt { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public static async Task<Zustaendigewelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
            await Datenbank.FuehreAusAsync(lese.Welt.Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                     VALUES (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET(), {lese.Welt.Mi.Id}),
                            (N'ck', N'Clara Kentner', 1, SYSDATETIMEOFFSET(), NULL),
                            (N'vl', N'Vincent Lohr', 1, SYSDATETIMEOFFSET(), NULL),
                            (N'pk', N'Prüfagent', 2, SYSDATETIMEOFFSET(), {lese.Welt.Mi.Id}),
                            (N'acht8888', N'Achtzeichen', 2, SYSDATETIMEOFFSET(), {lese.Welt.Mi.Id});
                """);
            var login = await lese.LegeAnAsync(lese.Entwicklung, "Login reparieren", "Zu erledigen", "mi");
            var zweite = await lese.LegeAnAsync(lese.Entwicklung, "Login prüfen", "Zu erledigen");
            var gehalt = await lese.LegeAnAsync(lese.Personal, "Gehalt prüfen", "Zu erledigen");
            await lese.LegeAuchAufAsync(lese.Personal, "In Arbeit", login);
            lese.Welt.Uhr.Jetzt = Jetzt;
            return new Zustaendigewelt(lese, login, zweite, gehalt);
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public Task<Zustaendigenergebnis> SetztAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string kuerzel, Zustaendigenhaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), kuerzel, Zustaendigenrichtung.Setzen);

    public Task<Zustaendigenergebnis> EntferntAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string kuerzel, Zustaendigenhaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), kuerzel, Zustaendigenrichtung.Entfernen);

    private AufgabeZustaendigeAendern Interactor(Zustaendigenhaken? haken) =>
        new(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Zustaendigenhaken.Keine);

    public string[] Meldungen() =>
        Verteiler.Meldungen.Select(meldung =>
            $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

    // Zeilen der Art aufgabe.zustaendige: „Art|neuer Wert|alter Wert|Benutzer|Person“.
    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Art, '|', ISNULL(NeuerWert, '<null>'), '|', ISNULL(AlterWert, '<null>'), '|', BenutzerId, '|', PersonId), '~')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}'
               AND Art = 'aufgabe.zustaendige';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public async Task<string[]> ZustaendigeAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(p.Kuerzel, '~') WITHIN GROUP (ORDER BY p.Kuerzel)
              FROM dbo.AufgabeZustaendige z
              JOIN dbo.Person             p ON p.Id = z.PersonId
             WHERE z.AufgabeId = '{aufgabe}';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public async Task<string> StandAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Version, '|', FORMAT(GeaendertAm, 'yyyy-MM-ddTHH:mm:ss.fffffffzzz'), '|', GeaendertVonBenutzerId)
              FROM dbo.Aufgabe
             WHERE Id = '{aufgabe}';
            """))!;

    public async Task<int> PersonIdAsync(string kuerzel) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';"))!;

    public Task LegeStillAsync(string kuerzel) => Datenbank.FuehreAusAsync(Verbindung, $"""
        UPDATE dbo.Person
           SET StillgelegtAm = SYSDATETIMEOFFSET()
         WHERE Kuerzel = N'{kuerzel}';
        """);

    public Task GibZustaendigeAsync(Guid aufgabe, params string[] kuerzel) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
             SELECT '{aufgabe}', p.Id
               FROM dbo.Person p
              WHERE p.Kuerzel IN ({string.Join(", ", kuerzel.Select(eintrag => $"N'{eintrag}'"))})
                AND NOT EXISTS (SELECT 1 FROM dbo.AufgabeZustaendige x WHERE x.AufgabeId = '{aufgabe}' AND x.PersonId = p.Id);
        """);

    public Task<int> ZeilenAsync(string tabelle) => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM {tabelle};");

    // Alles, was ein abgewiesener Aufruf nicht anfassen darf: Stand, Zuständigenzeilen, Historienzeilen (jeder Art) der Aufgabe.
    public async Task<string> BestandAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(a.Version, '|', FORMAT(a.GeaendertAm, 'O'), '|',
                          (SELECT COUNT(*) FROM dbo.AufgabeZustaendige z WHERE z.AufgabeId = a.Id), '|',
                          (SELECT COUNT(*) FROM dbo.AufgabeEreignis e WHERE e.AufgabeId = a.Id))
              FROM dbo.Aufgabe a
             WHERE a.Id = '{aufgabe}';
            """))!;

    public async Task WarteBisBlockiertOderFertigAsync(Task zweiter)
    {
        var bis = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < bis && !zweiter.IsCompleted)
        {
            var wartende = await Datenbank.ZaehleAsync(Verbindung, """
                SELECT COUNT(*)
                  FROM sys.dm_exec_requests
                 WHERE blocking_session_id <> 0
                   AND database_id = DB_ID();
                """);
            if (wartende > 0)
            {
                return;
            }

            await Task.Delay(20);
        }
    }

    public static Aufgabenbild Geaendert(Zustaendigenergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Zustaendigenergebnis.ZustaendigeGeaendert>());
        return ((Zustaendigenergebnis.ZustaendigeGeaendert)ergebnis).Aufgabe;
    }

    public static Aufgabenbild Unveraendert(Zustaendigenergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Zustaendigenergebnis.ZustaendigeUnveraendert>());
        return ((Zustaendigenergebnis.ZustaendigeUnveraendert)ergebnis).Aufgabe;
    }

    // „kuerzel|name|stillgelegt“, kommagetrennt in der Reihenfolge der Leseantwort.
    public static string Zustaendige(Aufgabenbild bild) => string.Join(",", Aufgabenlesewelt.ZustaendigeMitStatus(bild));

    public static string Wert(int personId) => JsonSerializer.Serialize(new { personId });

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
