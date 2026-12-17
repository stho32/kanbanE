using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// Testwelt aus R00145: mi (in den Stories „st“) und jb („tk“) bearbeiten „Entwicklung“, ei ist dort eingeladen, hu ist ein weiterer Mensch mit bearbeiten, fr hat kein Recht,
// sa ist Superadmin ohne Boardrecht. Agenten: entw und reviewer arbeiten mit dem Key von mi, rev mit dem Key von jb. login liegt auf „Entwicklung“, gehalt nur auf „Personal“.
internal sealed class Reservierungswelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Jetzt = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);

    private Reservierungswelt(Aufgabenlesewelt lese, Guid login, Guid gehalt)
    {
        Lese = lese;
        Login = login;
        Gehalt = gehalt;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
    }

    public Aufgabenlesewelt Lese { get; }

    public Guid Login { get; }

    public Guid Gehalt { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public GestellteUhr Uhr => Lese.Welt.Uhr;

    public AngemeldeterBenutzer St => Lese.Welt.Mi;

    public AngemeldeterBenutzer Tk => Lese.Welt.Jb;

    public AngemeldeterBenutzer Sa => Lese.Welt.Superadmin;

    public AngemeldeterBenutzer Entw { get; private set; } = null!;

    public AngemeldeterBenutzer Reviewer { get; private set; } = null!;

    public AngemeldeterBenutzer Rev { get; private set; } = null!;

    public AngemeldeterBenutzer Hu { get; private set; } = null!;

    public AngemeldeterBenutzer Ei { get; private set; } = null!;

    public AngemeldeterBenutzer Fr { get; private set; } = null!;

    public static async Task<Reservierungswelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            var welt = lese.Welt;
            await welt.EntziehAsync(lese.Entwicklung, welt.Mi);
            await welt.GewaehreAsync(lese.Entwicklung, welt.Mi, 2);
            await welt.GewaehreAsync(lese.Entwicklung, welt.Jb, 2);
            var login = await lese.LegeAnAsync(lese.Entwicklung, "Login reparieren", "Zu erledigen");
            var gehalt = await lese.LegeAnAsync(lese.Personal, "Gehalt prüfen", "Zu erledigen");
            welt.Uhr.Jetzt = Jetzt;
            var fall = new Reservierungswelt(lese, login, gehalt);
            await fall.LegeBenutzerAnAsync();
            return fall;
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public Reservierungshalter Halter(AngemeldeterBenutzer benutzer, string instanz) => new(benutzer.Id, instanz);

    public AufgabeReservieren Reservieren(Reservierungshaken? haken = null, ReservierungRepository? ablage = null) =>
        new(Verbindung, Uhr, Verteiler, haken ?? Reservierungshaken.Keine, ablage ?? new ReservierungRepository());

    public AufgabeFreigeben Freigeben(Reservierungshaken? haken = null) =>
        new(Verbindung, Uhr, Verteiler, haken ?? Reservierungshaken.Keine, new ReservierungRepository());

    public Task<Reservierungsergebnis> ReserviertAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string? instanz, Reservierungshaken? haken = null,
        ReservierungRepository? ablage = null) =>
        Reservieren(haken, ablage ?? new ReservierungRepository(haken ?? Reservierungshaken.Keine)).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), Kennung(instanz));

    public Task<Freigabeergebnis> GibtFreiAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string? instanz, Reservierungshaken? haken = null,
        DateTimeOffset? gesehenerBeginn = null) =>
        Freigeben(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), Kennung(instanz), gesehenerBeginn);

    public async Task<Aufgabenbild> LiestAsync(AngemeldeterBenutzer benutzer, Guid aufgabe) =>
        Aufgabenlesewelt.Gelesen(await Lese.LiestAsync(benutzer, aufgabe.ToString()));

    public Task<int> ZeilenAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeReservierung;");

    public Task<int> HistorieAsync(string art) =>
        Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art = N'{art}';");

    public async Task<string> ZeileAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT ISNULL(CONCAT(BenutzerId, '|', PersonId, '|', Instanz, '|', FORMAT(Beginn, 'yyyy-MM-ddTHH:mm:ss.fffffffzzz')), N'keine')
              FROM (SELECT 1 AS x) d
              LEFT JOIN dbo.AufgabeReservierung r ON 1 = 1;
            """))!;

    // Legt die Zeile unmittelbar an, mit dem Beginn auf die Zehntelmikrosekunde (datetimeoffset(7)) und dem Offset des Aufrufers.
    public Task LegeZeileAnAsync(Guid aufgabe, AngemeldeterBenutzer halter, string instanz, DateTimeOffset beginn) =>
        Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
                 VALUES ('{aufgabe}', {halter.Id}, {halter.HandelndePersonId}, N'{instanz}',
                         CAST('{beginn.ToString("yyyy-MM-dd HH:mm:ss.fffffff zzz", System.Globalization.CultureInfo.InvariantCulture)}' AS DATETIMEOFFSET(7)));
            """);

    public Task LoescheZeilenAsync() => Datenbank.FuehreAusAsync(Verbindung, "DELETE FROM dbo.AufgabeReservierung;");

    public Task SetzeBeginnAsync(Guid aufgabe, DateTimeOffset beginn) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.AufgabeReservierung SET Beginn = '{beginn:yyyy-MM-dd HH:mm:ss.fffffff zzz}' WHERE AufgabeId = '{aufgabe}';");

    public async Task<string> AufgabenstandAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT CONCAT(Version, '|', GeaendertAm) FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"))!;

    public Task<Guid> NeueAufgabeAsync() => Lese.LegeAnAsync(Lese.Entwicklung, "Nebenaufgabe", "Zu erledigen");

    // Füllt die Tabelle auf insgesamt „anzahl“ Zeilen fremder Aufgaben auf, damit die Befehlszahl gegen die Größe gemessen werden kann.
    public async Task FuelleAsync(int anzahl)
    {
        var vorhanden = await ZeilenAsync();
        for (var i = vorhanden; i < anzahl; i++)
        {
            var aufgabe = await NeueAufgabeAsync();
            await Datenbank.FuehreAusAsync(Verbindung, $"""
                INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
                     VALUES ('{aufgabe}', {Tk.Id}, {Rev.HandelndePersonId}, 'fremd-{i}', SYSDATETIMEOFFSET());
                """);
        }
    }

    public static Instanzkennung? Kennung(string? instanz)
    {
        if (instanz is null)
        {
            return null;
        }

        return new Instanzkennung(instanz);
    }

    public ValueTask DisposeAsync() => Lese.DisposeAsync();

    private async Task LegeBenutzerAnAsync()
    {
        var welt = Lese.Welt;
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                 VALUES (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET(), {St.Id}),
                        (N'reviewer', N'Prüfer', 2, SYSDATETIMEOFFSET(), {St.Id}),
                        (N'rev', N'Nachtprüfer', 2, SYSDATETIMEOFFSET(), {Tk.Id}),
                        (N'hu', N'Hanna Ulm', 1, SYSDATETIMEOFFSET(), NULL),
                        (N'ei', N'Eva Ingold', 1, SYSDATETIMEOFFSET(), NULL),
                        (N'fr', N'Frieda Roth', 1, SYSDATETIMEOFFSET(), NULL);

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET()
                   FROM dbo.Person p
                  WHERE p.Kuerzel IN (N'hu', N'ei', N'fr');
            """);
        Hu = await MenschAsync("hu");
        Ei = await MenschAsync("ei");
        Fr = await MenschAsync("fr");
        await welt.GewaehreAsync(Lese.Entwicklung, Hu, 2);
        await welt.GewaehreAsync(Lese.Entwicklung, Ei, 1);
        Entw = await AgentAsync(St, "entw", "Entwickler");
        Reviewer = await AgentAsync(St, "reviewer", "Prüfer");
        Rev = await AgentAsync(Tk, "rev", "Nachtprüfer");
    }

    private async Task<AngemeldeterBenutzer> MenschAsync(string kuerzel)
    {
        var zeile = (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(b.Id, '|', p.Id)
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE b.Anmeldename = N'{kuerzel}';
            """))!;
        var teile = zeile.Split('|');
        return new AngemeldeterBenutzer(int.Parse(teile[0]), kuerzel, kuerzel, false, Sitzungswert.IdHashVon("sitzung"), false, int.Parse(teile[1]), Zugangsart.Sitzung);
    }

    private async Task<AngemeldeterBenutzer> AgentAsync(AngemeldeterBenutzer eigentuemer, string kuerzel, string name)
    {
        var id = await Datenbank.ZaehleAsync(Verbindung, $"SELECT Id FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';");
        return eigentuemer with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid(), Handelnde = new Handelnder(id, kuerzel, name, Personenart.Agent) };
    }
}
