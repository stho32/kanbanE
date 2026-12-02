using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// Härtung des Security-Reviews #21 (hier Muss): eine Anfrage des Gelöschten, die beim Löschen schon läuft (Board oder Key anlegen),
// hinterlässt nach dem Commit des Löschens weder ein Boardrecht noch einen gültigen Key. Haken nach dem Schritt des Löschens, der
// das jeweilige Gut schon abgeräumt hat; die Anlage läuft dort los und wird entweder blockiert oder ist fertig — beides deterministisch.
[TestFixture]
public sealed class LaufendeAnlageDesGeloeschtenTests
{
    [Test]
    public async Task Wenn_tk_ein_Board_anlegt_waehrend_sein_Loeschen_die_Rechte_schon_entzogen_hat_dann_bleibt_kein_Recht_fuer_tk()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        Task<Boardanlageergebnis>? anlage = null;
        var loeschen = MitHaken(welt, Loeschschritt.Rechte, () =>
        {
            anlage = Task.Run(() => new BoardAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Tk, "Spaet"));
            return anlage;
        });

        var geloescht = await loeschen.LoescheAsync(welt.Sa, "tk", default);
        var angelegt = await anlage!;

        Assert.That(geloescht, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(angelegt, Is.TypeOf<Boardanlageergebnis.OhneZugang>());
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(0));
        Assert.That(await ZaehleAsync(welt, "SELECT COUNT(*) FROM dbo.Board WHERE Slug = 'spaet';"), Is.EqualTo(0), "kein Board ohne Recht");
    }

    [Test]
    public async Task Wenn_tk_einen_Key_anlegt_waehrend_sein_Loeschen_die_Keys_schon_widerrufen_hat_dann_bleibt_kein_gueltiger_Key()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        Task<Keyanlegeausgang>? anlage = null;
        var loeschen = MitHaken(welt, Loeschschritt.Keys, () =>
        {
            anlage = Task.Run(() => new ApiKeyRepository(welt.Verbindung).LegeAnAsync(welt.Tk.Id,
                new Keyeintrag(Guid.NewGuid(), "spaet", Rechtewelt.Zehn, null), new string('c', 64), default));
            return anlage;
        });

        var geloescht = await loeschen.LoescheAsync(welt.Sa, "tk", default);
        var angelegt = await anlage!;

        Assert.That(geloescht, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(angelegt, Is.EqualTo(Keyanlegeausgang.OhneZugang));
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.ApiKey WHERE BenutzerId = {welt.Tk.Id} AND WiderrufenAm IS NULL;"), Is.EqualTo(0));
    }

    // Gegenrichtung: die Anlage hält die Benutzerzeile zuerst; das Löschen wartet und räumt den frischen Key bzw. das frische Recht ab.
    [Test]
    public async Task Wenn_das_Loeschen_waehrend_einer_laufenden_Keyanlage_beginnt_dann_widerruft_es_den_neuen_Key()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        Task<Loeschergebnis>? loeschen = null;
        var repository = new ApiKeyRepository(welt.Verbindung, async _ =>
        {
            loeschen = Task.Run(() => new BenutzerLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr))
                .LoescheAsync(welt.Sa, "tk", default));
            await WarteBisBlockiertOderFertigAsync(welt, loeschen);
        });

        var angelegt = await repository.LegeAnAsync(welt.Tk.Id, new Keyeintrag(Guid.NewGuid(), "frueh", Rechtewelt.Zehn, null), new string('d', 64), default);
        var geloescht = await loeschen!;

        Assert.That(angelegt, Is.EqualTo(Keyanlegeausgang.Angelegt));
        Assert.That(geloescht, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.ApiKey WHERE BenutzerId = {welt.Tk.Id} AND WiderrufenAm IS NULL;"), Is.EqualTo(0));
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.ApiKey WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(1), "Positivkontrolle: der Key entstand");
    }

    [Test]
    public async Task Wenn_ein_aktiver_Benutzer_ein_Board_und_einen_Key_anlegt_dann_gelingt_beides()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var board = await new BoardAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Tk, "Frisch");
        var key = await new ApiKeyRepository(welt.Verbindung).LegeAnAsync(welt.Tk.Id,
            new Keyeintrag(Guid.NewGuid(), "frisch", Rechtewelt.Zehn, null), new string('e', 64), default);

        Assert.That((board.GetType(), key), Is.EqualTo((typeof(Boardanlageergebnis.Angelegt), Keyanlegeausgang.Angelegt)));
    }

    private static BenutzerLoeschen MitHaken(Rechtewelt welt, Loeschschritt nach, Func<Task> starteAnlage) =>
        new(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr), new Loeschhaken(async schritt =>
        {
            if (schritt != nach)
            {
                return;
            }

            var laufend = starteAnlage();
            await WarteBisBlockiertOderFertigAsync(welt, laufend);
        }));

    // Entweder wartet die Gegenseite auf eine Sperre des Löschens (sys.dm_exec_requests), oder sie ist ohne Sperre durchgelaufen.
    private static async Task WarteBisBlockiertOderFertigAsync(Rechtewelt welt, Task laufend)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!laufend.IsCompleted)
        {
            var blockiert = await ZaehleAsync(welt,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID();");
            if (blockiert > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20), frist.Token);
        }
    }

    private static Task<int> ZaehleAsync(Rechtewelt welt, string sql) => Datenbank.ZaehleAsync(welt.Verbindung, sql);
}
