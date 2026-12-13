using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Termine;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Termine;

// B1314 (ADR-0084 Entscheidung 6; Angriffsmatrix I0079 G1–G10): die Kopie eines Boards trägt die Termine — gleiche Werte, neue Ids, Version 1, Audit des Kopierers —, die Vorlage bleibt byte-gleich.
[TestFixture]
public sealed class TermineBeimDuplizierenTests
{
    [Test]
    public async Task Wenn_die_Vorlage_Termine_hat_dann_traegt_die_Kopie_dieselben_Werte_mit_neuen_Ids_Version_1_und_dem_Audit_des_Kopierers_und_die_Vorlage_bleibt_gleich()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick", version: 4);
        await welt.FuegeEinAsync("Review", "2020-01-02", "blue", "gepunktet", "duenn", version: 2);
        var vorher = await welt.ZustandAsync();

        var kopie = await DupliziereAsync(welt, "Kopie");

        var liste = (await welt.Lesen.LiesAsync(kopie.Id)).ToArray();
        Assert.That(liste.Select(t => (t.Name, t.Datum, t.Farbe, t.Linie, t.Staerke, t.Version)), Is.EqualTo(new[]
        {
            ("Review", "2020-01-02", "blue", "gepunktet", "duenn", 1), ("Release", "2026-12-15", "red", "gestrichelt", "dick", 1)
        }), "auch der vergangene Termin bleibt; die Version beginnt bei 1");
        var vorlageIds = (await welt.Lesen.LiesAsync(welt.Board.Id)).Select(t => t.Id);
        Assert.That(liste.Select(t => t.Id).Intersect(vorlageIds), Is.Empty, "neue Ids");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung,
            $"SELECT COUNT(*) FROM dbo.BoardTermin WHERE BoardId = {kopie.Id} AND AngelegtVonBenutzerId = {welt.Mi.Id} AND GeaendertVonBenutzerId = {welt.Mi.Id};"), Is.EqualTo(2));
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Select(t => t.Version), Is.EquivalentTo(new[] { 4, 2 }), "die Vorlage bleibt unverändert");
        Assert.That(await welt.ZustandAsync(), Does.StartWith(vorher), "die Zeilen der Vorlage sind byte-gleich");
    }

    [Test]
    public async Task Wenn_die_Vorlage_20_Termine_hat_dann_traegt_die_Kopie_20_und_ein_21_ist_dort_zu_viele()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(20);

        var kopie = await DupliziereAsync(welt, "Kopie 20");
        var einundzwanzigster = await welt.LegeAnAsync("kopie-20", "Zu viel");

        Assert.That((await welt.Lesen.LiesAsync(kopie.Id)).Anzahl, Is.EqualTo(20));
        Assert.That(einundzwanzigster, Is.EqualTo(new Terminergebnis.ZuViele(kopie.Id)));
    }

    [Test]
    public async Task Wenn_die_Vorlage_keine_Termine_hat_dann_hat_die_Kopie_keine()
    {
        await using var welt = await Termine.WeltAsync();

        var kopie = await DupliziereAsync(welt, "Kopie leer");

        Assert.That((await welt.Lesen.LiesAsync(kopie.Id)).Anzahl, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Kopie_geaendert_wird_dann_bleibt_die_Vorlage_und_umgekehrt()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");
        var kopie = await DupliziereAsync(welt, "Kopie getrennt");
        var kopieId = (await welt.Lesen.LiesAsync(kopie.Id)).Single().Id;

        await welt.AendereAsync("kopie-getrennt", kopieId, "Release", "2026-12-20", "green", "durchgezogen", "mittel", 1);
        await welt.EntferneAsync("entwicklung", await welt.IdVonAsync("Release"));

        Assert.That((await welt.Lesen.LiesAsync(kopie.Id)).Single().Datum, Is.EqualTo("2026-12-20"));
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Anzahl, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Vorlage_beim_Kopieren_zwischen_zwei_Schritten_geaendert_werden_will_dann_wartet_die_Aenderung_und_die_Kopie_bleibt_ein_ganzer_Stand()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler())
        {
            Haken = async (_, _) =>
            {
                amHaken.TrySetResult();
                await frei.Task;
            }
        };

        var kopieren = duplizieren.AusfuehrenAsync(welt.Mi, "entwicklung", "Kopie im Wettlauf");
        await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var aendern = welt.LegeAnAsync("entwicklung", "Danach");
        var wartet = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, aendern);
        frei.SetResult();
        var kopie = ((Kopierergebnis.Dupliziert)await kopieren).Board;
        await aendern;

        Assert.That(wartet, Is.True, "das Setzen wartet auf die Sperre der Vorlagenzeile");
        Assert.That((await welt.Lesen.LiesAsync(kopie.Id)).Select(t => t.Name), Is.EqualTo(new[] { "Release" }), "der Stand von vor dem Setzen");
    }

    private static async Task<Board> DupliziereAsync(Termine welt, string titel)
    {
        var ausgang = await new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Mi, "entwicklung", titel);
        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        return ((Kopierergebnis.Dupliziert)ausgang).Board;
    }
}
