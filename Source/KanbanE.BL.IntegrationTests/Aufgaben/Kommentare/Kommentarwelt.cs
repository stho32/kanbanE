using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse.Nachtragen;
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

    // R00120 (I0241): ein Kommentar mit dem Wunsch `zeitpunkt`; die Uhr ist die gestellte der Welt oder eine eigene (zählende).
    public Task<Kommentarergebnis> NachtragAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string text, DateTimeOffset zeitpunkt,
        Kommentarhaken? haken = null, TimeProvider? uhr = null) =>
        new Kommentieren(Verbindung, uhr ?? Lese.Welt.Uhr, Verteiler, haken ?? Kommentarhaken.Keine)
            .AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), text, new Nachtragswunsch(zeitpunkt));

    // Eine übernommene Aufgabe: `aufgabe.angelegt` trägt den fachlichen Zeitpunkt, Aufgabe.AngelegtAm die Schreibzeit (die gestellte Uhr) — die Grenze eines
    // Nachtrags muss aus der Historienzeile kommen (Angriffsmatrix I0241 D5). Angelegt vom Superadmin, der überall Administrator ist.
    public async Task<Guid> LegeUebernommeneAufgabeAnAsync(string titel, DateTimeOffset angelegt, Board? board = null)
    {
        var ziel = board ?? Lese.Entwicklung;
        var anlegen = new AufgabeAnlegen(Verbindung, Lese.Welt.Uhr, new KanbanE.BL.Ereignisse.LeererEreignisverteiler(), Guid.NewGuid);
        var ergebnis = await anlegen.AusfuehrenAsync(Superadmin, new Aufgabenanfrage(titel, ziel.Slug, [], null, new Nachtragswunsch(angelegt)));
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id;
    }

    // Setzt die Stufe eines Benutzers auf einem Board: 0 entzieht, 1 eingeladen, 2 bearbeiten, 3 Administrator.
    public async Task SetzeStufeAsync(Board board, AngemeldeterBenutzer benutzer, byte stufe)
    {
        await Lese.Welt.EntziehAsync(board, benutzer);
        if (stufe > 0)
        {
            await Lese.Welt.GewaehreAsync(board, benutzer, stufe);
        }
    }

    public Task ArchiviereAsync(Board board) => Datenbank.FuehreAusAsync(Verbindung, $"""
        UPDATE dbo.Board
           SET ArchiviertAm = SYSDATETIMEOFFSET(),
               ArchiviertVonBenutzerId = {Superadmin.Id}
         WHERE Id = {board.Id};
        """);

    public async Task<Kommentarseite> SeiteAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, int limit = 50, long? frueher = null)
    {
        var ergebnis = await new KommentareLesen(Verbindung).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), new Kommentarseitenwahl(limit, frueher));
        Assert.That(ergebnis, Is.TypeOf<Kommentarleseergebnis.KommentarseiteGelesen>());
        return ((Kommentarleseergebnis.KommentarseiteGelesen)ergebnis).Seite;
    }

    public static Kommentar[] Alle(Kommentarseite seite) =>
        Enumerable.Range(0, seite.Kommentare.Kommentaranzahl).Select(index => seite.Kommentare[index]).ToArray();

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
