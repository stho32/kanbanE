using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Kommentare;

// Testwelt aus R00049: mi bearbeitet „Entwicklung“, jb ist dort eingeladen; „Login reparieren“ liegt auf „Entwicklung“ und „Personal“,
// „Gehalt prüfen“ nur auf „Personal“ (Superadmin).
internal sealed class Kommentarwelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Zehn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    private Kommentarwelt(Aufgabenlesewelt lese, Guid login, Guid gehalt)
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

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public static async Task<Kommentarwelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
            var login = await lese.LegeAnAsync(lese.Entwicklung, "Login reparieren", "In Arbeit");
            await lese.LegeAuchAufAsync(lese.Personal, "In Arbeit", login);
            var gehalt = await lese.LegeAnAsync(lese.Personal, "Gehalt prüfen", "Zu erledigen");
            lese.Welt.Uhr.Jetzt = Zehn;
            return new Kommentarwelt(lese, login, gehalt);
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public void StelleUhr(DateTimeOffset jetzt) => Lese.Welt.Uhr.Jetzt = jetzt;

    public Task<Kommentarergebnis> KommentiertAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string text, Kommentarhaken? haken = null) =>
        new Kommentieren(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Kommentarhaken.Keine)
            .AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), text);

    public static Kommentar Angehaengt(Kommentarergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Kommentarergebnis.KommentarAngehaengt>());
        return ((Kommentarergebnis.KommentarAngehaengt)ergebnis).Kommentar;
    }

    public string[] Meldungen() =>
        Verteiler.Meldungen.Select(meldung =>
            $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

    public async Task<string[]> GespeicherteAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Text, '|', BenutzerId, '|', PersonId, '|', FORMAT(Zeitpunkt, 'yyyy-MM-ddTHH:mm:sszzz')), '~')
                   WITHIN GROUP (ORDER BY Id)
              FROM dbo.AufgabeKommentar
             WHERE AufgabeId = '{aufgabe}';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public Task<int> AnzahlAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeKommentar;");

    public async Task<string> StandAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Version, '|', FORMAT(GeaendertAm, 'yyyy-MM-ddTHH:mm:ss.fffffffzzz'), '|', GeaendertVonBenutzerId)
              FROM dbo.Aufgabe
             WHERE Id = '{aufgabe}';
            """))!;

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
