using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Termine;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Termine;

// B1309–B1311 (ADR-0084 Entscheidung 5; Angriffsmatrix I0079 F1–F9): die Wettläufe mit Haken statt Wartezeit. Der erste Aufruf hält am Haken, nachdem er geprüft und bevor er schreibt;
// der zweite muss auf die Sperre der Boardzeile warten (sonst sähe er den alten Stand) und liest danach den Stand des ersten.
[TestFixture]
public sealed class TermineWettlaufTests
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(20);

    [Test]
    public async Task Wenn_19_Termine_stehen_und_zwei_gleichzeitig_setzen_dann_gewinnt_der_erste_der_zweite_ist_zu_viele_und_es_sind_20()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(19);
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var (erster, danach, wartete) = await ErsterAmHakenAsync(welt,
            haken => new TerminAnlegen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, "Erster", "2026-12-15", "red", "gestrichelt", "dick", default),
            async () => await welt.LegeAnAsync("entwicklung", "Zweiter", benutzer: zweiter));

        Assert.That(wartete, Is.True, "der zweite wartet auf die Sperre der Boardzeile, solange der erste zwischen Zählen und Schreiben hängt");
        Assert.That((erster, danach), Is.EqualTo(((Terminergebnis)new Terminergebnis.Angelegt(welt.Board.Id, ((Terminergebnis.Angelegt)erster).Termin), new Terminergebnis.ZuViele(welt.Board.Id))));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(20));
    }

    [TestCase(5)]
    [TestCase(20)]
    public async Task Wenn_19_Termine_stehen_und_k_gleichzeitig_setzen_dann_gewinnt_genau_einer_und_es_sind_20_ohne_Verklemmung(int k)
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(19);

        for (var runde = 0; runde < 3; runde++)
        {
            var ausgaenge = await Task.WhenAll(Enumerable.Range(0, k).Select(nr => Task.Run(() => welt.LegeAnAsync("entwicklung", $"Lauf {runde} Nr. {nr}"))));

            var erfolge = ausgaenge.OfType<Terminergebnis.Angelegt>().Count();
            var zuViele = ausgaenge.OfType<Terminergebnis.ZuViele>().Count();
            Assert.That((erfolge, zuViele), Is.EqualTo((1, k - 1)), $"Runde {runde}");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(20));
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE TOP (1) FROM dbo.BoardTermin WHERE BoardId = {welt.Board.Id};");
        }
    }

    [Test]
    public async Task Wenn_20_Termine_stehen_und_Setzen_und_Entfernen_zusammentreffen_dann_gilt_je_Reihenfolge_ein_ganzer_Stand_und_nie_mehr_als_20()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(20);
        var id = await welt.IdVonAsync("Termin 5");
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var (entfernt, gesetzt, _) = await ErsterAmHakenAsync(welt,
            haken => new TerminEntfernen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, id, 1, default),
            async () => await welt.LegeAnAsync("entwicklung", "Neu", benutzer: zweiter));

        Assert.That(entfernt, Is.TypeOf<Terminergebnis.Entfernt>());
        Assert.That(gesetzt, Is.TypeOf<Terminergebnis.Angelegt>(), "Entfernen zuerst: 19 + 1");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(20));
    }

    [Test]
    public async Task Wenn_zwei_Sitzungen_denselben_Termin_mit_Version_1_aendern_dann_gewinnt_der_erste_ganz_und_der_zweite_ist_veraltet()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var zweiter = await ZweiteAdministratorinAsync(welt);
        welt.Verteiler.Meldungen.Clear();

        var (erster, danach, wartete) = await ErsterAmHakenAsync(welt,
            haken => new TerminAendern(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, id, "Release", "2026-12-19", "red", "gepunktet", "duenn", 1, default),
            async () => await welt.AendereAsync("entwicklung", id, "Release", "2026-12-20", "blue", "durchgezogen", "mittel", 1, zweiter));

        Assert.That(wartete, Is.True);
        Assert.That(((Terminergebnis.Geaendert)erster).Termin, Is.EqualTo(new Termin(id, "Release", "2026-12-19", "red", "gepunktet", "duenn", 2)));
        Assert.That(danach, Is.EqualTo(new Terminergebnis.Veraltet(welt.Board.Id)));
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Single(), Is.EqualTo(new Termin(id, "Release", "2026-12-19", "red", "gepunktet", "duenn", 2)), "die Werte des Gewinners ganz, keine Mischung");
        Assert.That((await welt.EreignisseAsync("board.termin-geaendert")).Count, Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwei_gleichzeitig_denselben_Namen_in_verschiedener_Schreibweise_setzen_dann_gewinnt_einer_und_nie_gibt_es_zwei()
    {
        await using var welt = await Termine.WeltAsync();
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var (erster, danach, _) = await ErsterAmHakenAsync(welt,
            haken => new TerminAnlegen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, "Release", "2026-12-15", "red", "gestrichelt", "dick", default),
            async () => await welt.LegeAnAsync("entwicklung", "release", benutzer: zweiter));

        Assert.That(erster, Is.TypeOf<Terminergebnis.Angelegt>());
        Assert.That(danach, Is.EqualTo(new Terminergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwei_Termine_gleichzeitig_auf_denselben_neuen_Namen_umbenannt_werden_dann_gewinnt_einer_und_der_andere_bekommt_name_vergeben()
    {
        await using var welt = await Termine.WeltAsync();
        var a = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "A")).Termin.Id;
        var b = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "B")).Termin.Id;
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var (erster, danach, _) = await ErsterAmHakenAsync(welt,
            haken => new TerminAendern(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, a, "X", "2026-12-15", "red", "gestrichelt", "dick", 1, default),
            async () => await welt.AendereAsync("entwicklung", b, "x", "2026-12-15", "red", "gestrichelt", "dick", 1, zweiter));

        Assert.That(erster, Is.TypeOf<Terminergebnis.Geaendert>());
        Assert.That(danach, Is.EqualTo(new Terminergebnis.NameVergeben(welt.Board.Id)));
    }

    [Test]
    public async Task Wenn_Aendern_und_Entfernen_zusammentreffen_dann_ist_je_Reihenfolge_der_Stand_ganz_und_die_Zeile_steht_nie_wieder_auf()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var (entfernt, geaendert, _) = await ErsterAmHakenAsync(welt,
            haken => new TerminEntfernen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, id, 1, default),
            async () => await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1, zweiter));

        Assert.That(entfernt, Is.TypeOf<Terminergebnis.Entfernt>());
        Assert.That(geaendert, Is.EqualTo(new Terminergebnis.TerminUnbekannt(welt.Board.Id)));
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "nie ein Wiederauferstehen");
        Assert.That((await welt.EreignisseAsync("board.termin-geaendert")).Count, Is.Zero);
    }

    // Befund Muss (79, Datenverlust): wer den Stand 1 sah, entfernt die inzwischen geänderte Zeile nicht — das Entfernen ist veraltet, die Zeile bleibt, es gibt nur das Ereignis der Änderung.
    [Test]
    public async Task Wenn_Aendern_zuerst_laeuft_dann_weist_das_Entfernen_mit_dem_alten_Stand_ab_und_die_geaenderte_Zeile_bleibt()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var (geaendert, entfernt, _) = await ErsterAmHakenAsync(welt,
            haken => new TerminAendern(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1, default),
            async () => await welt.EntferneAsync("entwicklung", id, zweiter, 1));

        Assert.That(geaendert, Is.TypeOf<Terminergebnis.Geaendert>());
        Assert.That(entfernt, Is.EqualTo(new Terminergebnis.Veraltet(welt.Board.Id)));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "die geänderte Zeile bleibt");
        Assert.That((await welt.EreignisseAsync("board.termin-entfernt")).Count, Is.Zero);

        var aktuell = await welt.EntferneAsync("entwicklung", id, zweiter, 2);
        Assert.That(aktuell, Is.TypeOf<Terminergebnis.Entfernt>(), "Gegenprobe: der aktuelle Stand entfernt");
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_zwei_gleichzeitig_denselben_Termin_entfernen_dann_gibt_es_genau_ein_204_ein_404_ein_Ereignis_und_einen_Weckruf()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var zweiter = await ZweiteAdministratorinAsync(welt);
        welt.Verteiler.Meldungen.Clear();

        var (erster, danach, _) = await ErsterAmHakenAsync(welt,
            haken => new TerminEntfernen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, id, 1, default),
            async () => await welt.EntferneAsync("entwicklung", id, zweiter));

        Assert.That(erster, Is.TypeOf<Terminergebnis.Entfernt>());
        Assert.That(danach, Is.EqualTo(new Terminergebnis.TerminUnbekannt(welt.Board.Id)));
        Assert.That((await welt.EreignisseAsync("board.termin-entfernt")).Count, Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_Board_waehrend_des_Setzens_archiviert_wird_dann_wartet_das_Archivieren_und_der_Termin_steht_ganz()
    {
        await using var welt = await Termine.WeltAsync();
        var archivieren = default(Task);

        var (erster, _, wartete) = await ErsterAmHakenAsync(welt,
            haken => new TerminAnlegen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, "Release", "2026-12-15", "red", "gestrichelt", "dick", default),
            async () =>
            {
                archivieren = Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {welt.Mi.Id} WHERE Id = {welt.Board.Id};");
                await archivieren;
                return new Terminergebnis.SitzungErforderlich();
            });

        Assert.That(wartete, Is.True, "das Archivieren wartet auf die Sperre der Boardzeile");
        Assert.That(erster, Is.TypeOf<Terminergebnis.Angelegt>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Handlungen_in_allen_Paaren_gleichzeitig_laufen_dann_gibt_es_keine_Verklemmung_und_keinen_Fehler()
    {
        await using var welt = await Termine.WeltAsync();
        var zweiter = await ZweiteAdministratorinAsync(welt);
        var ids = new List<int>();
        for (var nr = 0; nr < 6; nr++)
        {
            ids.Add(((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", $"Basis {nr}")).Termin.Id);
        }

        for (var lauf = 0; lauf < 25; lauf++)
        {
            var aufgaben = new List<Task<Terminergebnis>>
            {
                Task.Run(() => welt.LegeAnAsync("entwicklung", $"Neu {lauf}")),
                Task.Run(() => welt.LegeAnAsync("entwicklung", $"Neu {lauf}", benutzer: zweiter)),
                Task.Run(() => welt.AendereAsync("entwicklung", ids[lauf % 6], $"Basis {lauf % 6}", "2026-12-20", "red", "gestrichelt", "dick", lauf == 0 ? 1 : null)),
                Task.Run(() => welt.EntferneAsync("entwicklung", ids[(lauf + 1) % 6], zweiter)),
                Task.Run(() => welt.Lesen.LiesAsync(welt.Board.Id).ContinueWith(_ => (Terminergebnis)new Terminergebnis.SitzungErforderlich()))
            };

            Assert.DoesNotThrowAsync(async () => await Task.WhenAll(aufgaben).WaitAsync(Frist));
        }
    }

    // Der erste Aufruf hält am Haken (nach der Prüfung, vor dem Schreiben), der zweite läuft los, muss warten (Beleg in der Datenbank) und läuft nach dem Freigeben des ersten zu Ende.
    private static async Task<(Terminergebnis Erster, Terminergebnis Zweiter, bool ZweiterWartete)> ErsterAmHakenAsync(Termine welt,
        Func<Func<string, CancellationToken, Task>, Task<Terminergebnis>> starteErster, Func<Task<Terminergebnis>> starteZweiter)
    {
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = Task.Run(() => starteErster(async (_, ct) =>
        {
            amHaken.TrySetResult();
            await frei.Task.WaitAsync(ct);
        }));
        await amHaken.Task.WaitAsync(Frist);
        var zweiter = Task.Run(starteZweiter);
        var wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter);
        frei.SetResult();
        return (await erster.WaitAsync(Frist), await zweiter.WaitAsync(Frist), wartete);
    }

    // Eine zweite Administratorin desselben Boards mit eigener Sitzung (hier: ein zweiter Benutzer mit der Stufe Administrator).
    private static async Task<AngemeldeterBenutzer> ZweiteAdministratorinAsync(Termine welt)
    {
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 3);
        return welt.Welt.Jb;
    }
}
