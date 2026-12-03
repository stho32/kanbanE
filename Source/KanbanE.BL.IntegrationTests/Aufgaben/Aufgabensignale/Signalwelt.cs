using System.Text.Json;
using KanbanE.BL.Aufgaben.Aufgabensignale;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Signale;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aufgabensignale;

// Testwelt aus R00050: mi bearbeitet „Entwicklung“, jb ist dort eingeladen; entwicklung#1 „Login reparieren“ liegt auf „Entwicklung“
// und „Personal“, entwicklung#2 nur auf „Entwicklung“; eingerichtet sind fragen und wartet.
internal sealed class Signalwelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Jetzt = new(2026, 12, 3, 9, 30, 0, TimeSpan.Zero);

    private Signalwelt(Aufgabenlesewelt lese, Guid login, Guid zweite)
    {
        Lese = lese;
        Login = login;
        Zweite = zweite;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
        Pflege = new SignalePflegen(new SignalRepository(lese.Welt.Verbindung), lese.Welt.Uhr, Logger.None);
    }

    public Aufgabenlesewelt Lese { get; }

    public Guid Login { get; }

    public Guid Zweite { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public SignalePflegen Pflege { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public static async Task<Signalwelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
            var login = await lese.LegeAnAsync(lese.Entwicklung, "Login reparieren", "Zu erledigen");
            var zweite = await lese.LegeAnAsync(lese.Entwicklung, "Login prüfen", "Zu erledigen");
            await lese.LegeAuchAufAsync(lese.Personal, "In Arbeit", login);
            var welt = new Signalwelt(lese, login, zweite);
            await welt.RichteEinAsync("fragen", "Ich habe Fragen", "violet");
            await welt.RichteEinAsync("wartet", "Wartet auf Systemressourcen", "grey");
            lese.Welt.Uhr.Jetzt = Jetzt;
            return welt;
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public async Task RichteEinAsync(string schluessel, string bezeichnung, string farbe)
    {
        var ergebnis = await Pflege.AnlegenAsync(Superadmin, schluessel, bezeichnung, farbe);
        Assert.That(ergebnis.Fehlercode, Is.Null, schluessel);
    }

    public async Task EntferneAsync(string schluessel)
    {
        var ergebnis = await Pflege.EntfernenAsync(Superadmin, schluessel);
        Assert.That(ergebnis.Fehlercode, Is.Null, schluessel);
    }

    public Task<Aufgabensignalergebnis> SetztAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string element, Aufgabensignalhaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), element, Aufgabensignalrichtung.Setzen);

    public Task<Aufgabensignalergebnis> NimmtZurueckAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string element,
        Aufgabensignalhaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), element, Aufgabensignalrichtung.Zuruecknehmen);

    private AufgabensignalAendern Interactor(Aufgabensignalhaken? haken) =>
        new(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Aufgabensignalhaken.Keine);

    public string[] Meldungen() =>
        Verteiler.Meldungen.Select(meldung =>
            $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Art, '|', ISNULL(NeuerWert, '<null>'), '|', ISNULL(AlterWert, '<null>'), '|', BenutzerId, '|', PersonId, '|',
                                     ISNULL(CAST(BoardId AS VARCHAR(12)), '<null>')), '~')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}'
               AND Art = 'aufgabe.signal';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public async Task<string[]> GetrageneAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(s.Schluessel, '~') WITHIN GROUP (ORDER BY s.Schluessel)
              FROM dbo.AufgabeSignal a
              JOIN dbo.Signal        s ON s.Id = a.SignalId
             WHERE a.AufgabeId = '{aufgabe}';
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

    public async Task<int> IdAsync(string schluessel) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Signal WHERE Schluessel = '{schluessel}';"))!;

    // Viele getragene Signale stellt die Testumgebung her: Identitäten ohne Einrichtung (wie nach Einrichten, Setzen, Entfernen).
    public async Task GibSignaleAsync(Guid aufgabe, int anzahl)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Signal (Schluessel)
                 SELECT CONCAT('v', FORMAT(n.Nummer, '00'), '-', LEFT(REPLACE(CAST(NEWID() AS VARCHAR(36)), '-', ''), 8))
                   FROM (SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY object_id) AS Nummer FROM sys.all_objects) n;

            INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
                 SELECT '{aufgabe}', s.Id
                   FROM dbo.Signal s
                  WHERE s.Schluessel LIKE 'v%'
                    AND NOT EXISTS (SELECT 1 FROM dbo.AufgabeSignal x WHERE x.SignalId = s.Id);
            """);
    }

    public Task<int> ZeilenAsync(string tabelle) => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM {tabelle};");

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

    public static Aufgabenbild Geaendert(Aufgabensignalergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabensignalergebnis.SignalGeaendert>());
        return ((Aufgabensignalergebnis.SignalGeaendert)ergebnis).Aufgabe;
    }

    public static Aufgabenbild Unveraendert(Aufgabensignalergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabensignalergebnis.SignalUnveraendert>());
        return ((Aufgabensignalergebnis.SignalUnveraendert)ergebnis).Aufgabe;
    }

    public static string Signale(Aufgabenbild bild)
    {
        var schluessel = new List<string>();
        foreach (var signal in bild.Signale)
        {
            schluessel.Add(signal.Schluessel);
        }

        return string.Join(",", schluessel);
    }

    public static string Wert(int signalId) => JsonSerializer.Serialize(new { signalId });

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
