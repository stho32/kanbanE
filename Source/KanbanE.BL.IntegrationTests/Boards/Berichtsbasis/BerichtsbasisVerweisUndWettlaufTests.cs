using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Berichtsbasis;

// B1325, B1324, B1328 (R00130; Angriffsmatrix I0080 G1–G3, H1–H3, I1–I8): „Erledigt heißt“ hält die Spalte fest (Register), Setzen und Entfernen treffen einander nie ungeprüft, und das Duplizieren
// trägt die Einstellung auf die neue Spalte.
[TestFixture]
public sealed class BerichtsbasisVerweisUndWettlaufTests
{
    private const int Laeufe = 50;
    private static readonly DateOnly Erster = new(2026, 11, 1);

    [Test]
    public async Task Wenn_Erledigt_heisst_eine_Spalte_haelt_dann_ist_Entfernen_409_in_Verwendung_und_nach_dem_Zuruecksetzen_geht_es()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var pruefung = await welt.SpalteAsync("Prüfung");
        var arbeit = await welt.SpalteAsync("In Arbeit");
        await welt.SetzeErledigtHeisstAsync(pruefung);
        var vorher = await welt.Spalten.ZeilenallerTabellenAsync();

        var gehalten = await welt.Spalten.EntferneAsync(pruefung);

        Assert.That(gehalten, Is.EqualTo(new Spaltenergebnis.InVerwendung(welt.Board.Id)));
        Assert.That(await welt.Spalten.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "nichts geschrieben");
        Assert.That(await welt.Spalten.EntferneAsync(arbeit), Is.TypeOf<Spaltenergebnis.Entfernt>(), "eine Spalte, auf die niemand zeigt, lässt sich entfernen");
        await welt.SetzeErledigtHeisstAsync(null);
        Assert.That(await welt.Spalten.EntferneAsync(pruefung), Is.TypeOf<Spaltenergebnis.Entfernt>(), "nach dem Zurücksetzen hält nichts mehr");
    }

    [Test]
    public async Task Wenn_nur_Rechnen_ab_gesetzt_ist_dann_haelt_das_keine_Spalte()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        await welt.SetzeRechnenAbAsync(Erster);

        Assert.That(await welt.Spalten.EntferneAsync(await welt.SpalteAsync("Prüfung")), Is.TypeOf<Spaltenergebnis.Entfernt>());
    }

    [Test]
    public async Task Wenn_Setzen_zuerst_die_Spalte_gesucht_hat_dann_wartet_das_Entfernen_und_wird_409_je_50_Laeufe_ohne_Verklemmung()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = ((Spaltenergebnis.Angelegt)await welt.Spalten.LegeAnAsync($"Wettlauf {lauf}", 1)).SpalteId;
            var gesucht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var setzen = new ErledigtHeisstSetzen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, async (schritt, ct) =>
            {
                gesucht.TrySetResult();
                await frei.Task.WaitAsync(ct);
            });
            var setzer = Task.Run(async () => await setzen.AusfuehrenAsync(welt.Mi, await welt.ErlaubtAsync(welt.Mi), spalte, default));
            await gesucht.Task.WaitAsync(TimeSpan.FromSeconds(10));

            var entferner = Task.Run(() => welt.Spalten.EntferneAsync(spalte));
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, entferner), Is.True, $"Lauf {lauf}: das Entfernen wartet auf die Sperre der Boardzeile");
            frei.SetResult();

            Assert.That(await setzer.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Berichtsbasisergebnis.Gesetzt>(), $"Lauf {lauf}");
            Assert.That(await entferner.WaitAsync(TimeSpan.FromSeconds(10)), Is.EqualTo(new Spaltenergebnis.InVerwendung(welt.Board.Id)), $"Lauf {lauf}");
            Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE Id = {spalte} AND EntferntAm IS NOT NULL;"), Is.Zero, $"Lauf {lauf}: die Spalte lebt");
            await welt.SetzeErledigtHeisstAsync(null);
            Assert.That(await welt.Spalten.EntferneAsync(spalte), Is.TypeOf<Spaltenergebnis.Entfernt>(), $"Lauf {lauf}: aufgeräumt");
        }
    }

    [Test]
    public async Task Wenn_das_Entfernen_zuerst_gezaehlt_hat_dann_wartet_Setzen_und_findet_die_Spalte_nicht_mehr_je_50_Laeufe_ohne_Verklemmung()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = ((Spaltenergebnis.Angelegt)await welt.Spalten.LegeAnAsync($"Wettlauf {lauf}", 1)).SpalteId;
            var gezaehlt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var entfernen = new SpalteEntfernen(welt.Spalten.Zugang, welt.Welt.Uhr, welt.Verteiler, Spaltenverweise.Bestand, null, async ct =>
            {
                gezaehlt.TrySetResult();
                await frei.Task.WaitAsync(ct);
            });
            var entferner = Task.Run(async () => await entfernen.AusfuehrenAsync(welt.Mi, await welt.Spalten.ErlaubtAsync(welt.Mi), spalte, default));
            await gezaehlt.Task.WaitAsync(TimeSpan.FromSeconds(10));

            var setzer = Task.Run(() => welt.SetzeErledigtHeisstAsync(spalte));
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, setzer), Is.True, $"Lauf {lauf}: Setzen wartet auf die Sperre der Boardzeile");
            frei.SetResult();

            Assert.That(await entferner.WaitAsync(TimeSpan.FromSeconds(10)), Is.EqualTo(new Spaltenergebnis.Entfernt(welt.Board.Id, spalte)), $"Lauf {lauf}");
            Assert.That(await setzer.WaitAsync(TimeSpan.FromSeconds(10)), Is.EqualTo(new Berichtsbasisergebnis.SpalteUnbekannt(welt.Board.Id)), $"Lauf {lauf}");
            Assert.That(await welt.ZeilenAsync(), Is.Zero, $"Lauf {lauf}: keine Zeile verweist auf die entfernte Spalte");
        }
    }

    [Test]
    public async Task Wenn_beide_Einstellungen_zugleich_auf_einem_Board_ohne_Zeile_gesetzt_werden_dann_entsteht_genau_eine_Zeile_mit_beiden_Werten_in_beiden_Reihenfolgen()
    {
        for (var lauf = 0; lauf < 6; lauf++)
        {
            await using var welt = await Berichtsbasiswelt.MitBoardAsync();
            var pruefung = await welt.SpalteAsync("Prüfung");
            var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Func<string, CancellationToken, Task> haken = async (schritt, ct) =>
            {
                amHaken.TrySetResult();
                await frei.Task.WaitAsync(ct);
            };
            var datumZuerst = lauf % 2 == 0;
            var erster = datumZuerst
                ? Task.Run(async () => await new RechnenAbSetzen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, haken).AusfuehrenAsync(welt.Mi, await welt.ErlaubtAsync(welt.Mi), Erster, default))
                : Task.Run(async () => await new ErledigtHeisstSetzen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, haken).AusfuehrenAsync(welt.Mi, await welt.ErlaubtAsync(welt.Mi), pruefung, default));
            await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));

            var zweiter = datumZuerst ? Task.Run(() => welt.SetzeErledigtHeisstAsync(pruefung)) : Task.Run(() => welt.SetzeRechnenAbAsync(Erster));
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter), Is.True, $"Lauf {lauf}: der zweite wartet auf die Boardsperre");
            frei.SetResult();

            Assert.That(await erster.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Berichtsbasisergebnis.Gesetzt>(), $"Lauf {lauf}");
            Assert.That(await zweiter.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Berichtsbasisergebnis.Gesetzt>(), $"Lauf {lauf}");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), $"Lauf {lauf}: eine Zeile, kein Primärschlüsselfehler");
            Assert.That((await welt.ZeileAsync()).Split('|').Take(2), Is.EqualTo(new[] { "2026-11-01", pruefung.ToString() }), $"Lauf {lauf}: beide Werte stehen");
            Assert.That(await welt.VerlaufAsync("board.rechnen-ab-gesetzt") + await welt.VerlaufAsync("board.erledigt-heisst-gesetzt"), Is.EqualTo(2), $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Wenn_ein_Board_mit_beiden_Einstellungen_dupliziert_wird_dann_zeigt_die_Kopie_auf_ihre_eigene_mittlere_Spalte_und_die_Vorlage_bleibt()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var pruefung = await welt.SpalteAsync("Prüfung");
        await welt.SetzeRechnenAbAsync(Erster);
        await welt.SetzeErledigtHeisstAsync(pruefung);
        var vorher = await welt.ZeileAsync();

        var kopie = await DupliziereAsync(welt, "Kopie");

        var kopienPruefung = (int)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Id FROM dbo.Spalte WHERE BoardId = {kopie.Id} AND Name = N'Prüfung' AND EntferntAm IS NULL;"))!;
        var stand = await welt.Lesestelle.LiesAsync(kopie.Id);
        Assert.That(kopienPruefung, Is.Not.EqualTo(pruefung), "eine neue Spalte, nie die der Vorlage");
        Assert.That(stand, Is.EqualTo(new Berichtsbasisstand(Erster, kopienPruefung, "Prüfung", true, stand!.Abschlussspalte)));
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(vorher), "die Vorlage bleibt byte-gleich");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardBerichtsbasis WHERE BoardId = {kopie.Id} AND AngelegtVonBenutzerId = {welt.Mi.Id} AND GeaendertVonBenutzerId = {welt.Mi.Id};"),
            Is.EqualTo(1), "Audit der Kopie");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {kopie.Id} AND Art IN ('board.rechnen-ab-gesetzt', 'board.erledigt-heisst-gesetzt');"),
            Is.Zero, "die Kopie beginnt ohne diese Ereignisse");
    }

    [Test]
    public async Task Wenn_die_Vorlage_nur_ein_Datum_hat_dann_traegt_die_Kopie_nur_das_Datum()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        await welt.SetzeRechnenAbAsync(Erster);

        var kopie = await DupliziereAsync(welt, "Kopie Datum");

        var stand = await welt.Lesestelle.LiesAsync(kopie.Id);
        Assert.That((stand!.RechnenAb, stand.Gesetzt), Is.EqualTo(((DateOnly?)Erster, false)));
    }

    [Test]
    public async Task Wenn_die_Vorlage_nur_eine_Spalte_hat_dann_traegt_die_Kopie_diese_Spalte_als_neue_ohne_Datum()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        await welt.SetzeErledigtHeisstAsync(await welt.SpalteAsync("In Arbeit"));

        var kopie = await DupliziereAsync(welt, "Kopie Spalte");

        var stand = await welt.Lesestelle.LiesAsync(kopie.Id);
        Assert.That((stand!.RechnenAb, stand.Gesetzt, stand.ErledigtSpalteName), Is.EqualTo(((DateOnly?)null, true, "In Arbeit")));
    }

    [Test]
    public async Task Wenn_die_Vorlage_keine_Zeile_oder_eine_Zeile_ohne_Wert_hat_dann_hat_die_Kopie_keine_Zeile()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var ohneZeile = await DupliziereAsync(welt, "Kopie ohne Zeile");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardBerichtsbasis (BoardId, RechnenAb, ErledigtSpalteId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({welt.Board.Id}, NULL, NULL, SYSDATETIMEOFFSET(), {welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);

        var ohneWert = await DupliziereAsync(welt, "Kopie ohne Wert");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardBerichtsbasis WHERE BoardId IN ({ohneZeile.Id}, {ohneWert.Id});"), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Vorlage_waehrend_des_Kopierens_gesetzt_wird_dann_wartet_Setzen_und_die_Kopie_bleibt_ein_Stand()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var pruefung = await welt.SpalteAsync("Prüfung");
        await welt.SetzeRechnenAbAsync(Erster);
        var amSchritt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler())
        {
            Haken = async (schritt, ct) =>
            {
                if (schritt == "nach-der-berichtsbasis")
                {
                    amSchritt.TrySetResult();
                    await frei.Task.WaitAsync(ct);
                }
            }
        };
        var kopieren = Task.Run(() => duplizieren.AusfuehrenAsync(welt.Mi, welt.Board.Slug, "Kopie Wettlauf"));
        await amSchritt.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var setzer = Task.Run(() => welt.SetzeErledigtHeisstAsync(pruefung));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, setzer), Is.True, "Setzen wartet auf die Sperre der Vorlage");
        frei.SetResult();

        var kopie = ((Kopierergebnis.Dupliziert)await kopieren.WaitAsync(TimeSpan.FromSeconds(10))).Board;
        Assert.That(await setzer.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Berichtsbasisergebnis.Gesetzt>());
        var stand = await welt.Lesestelle.LiesAsync(kopie.Id);
        Assert.That((stand!.RechnenAb, stand.Gesetzt), Is.EqualTo(((DateOnly?)Erster, false)), "die Kopie trägt den Stand vor dem Setzen");
    }

    private static async Task<KanbanE.BL.Boards.Board> DupliziereAsync(Berichtsbasiswelt welt, string titel)
    {
        var ausgang = await new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Mi, welt.Board.Slug, titel);
        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        return ((Kopierergebnis.Dupliziert)ausgang).Board;
    }
}
