using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// Befund B1 (Code-Review #21): verwaist „durch dieses Löschen“ sind nur Boards, auf denen der Gelöschte Administrator war (R00037,
// Kriterium „Liste“) — ein Board, das schon vorher ohne Administrator war, wird beim Löschen eines bloßen Mitglieds nicht genannt.
// Je Fall: Antwort, Ereigniswert von jb und Zeile von jb in der Liste.
[TestFixture]
public sealed class VerwaistDurchDiesesLoeschenTests
{
    [TestCase(Boardstufe.Bearbeiten)]
    [TestCase(Boardstufe.Eingeladen)]
    public async Task Wenn_erst_tk_und_dann_das_Mitglied_jb_geloescht_wird_dann_verwaist_Altsystem_nur_durch_tk(Boardstufe stufeVonJb)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var altsystem = await welt.LegeBoardAnAsync(welt.Tk, "Altsystem");
        await welt.GibAsync(altsystem, welt.Jb, stufeVonJb);

        var tk = await LoescheAsync(welt, "tk");
        var jb = await LoescheAsync(welt, "jb");

        Assert.That(Ids(tk.VerwaisteBoards), Is.EqualTo(new[] { altsystem.Id }), "Positivkontrolle: tk verwaist Altsystem");
        Assert.That(Ids(jb.VerwaisteBoards), Is.Empty);
        Assert.That(await VerwaisteIdsImEreignisVonJbAsync(welt), Is.EqualTo("[]"));
        Assert.That(await TitelInDerZeileVonJbAsync(welt), Is.Empty, "die Zeile von jb trägt keinen Hinweis");
        Assert.That(await TitelInDerZeileAsync(welt, "tk"), Is.EqualTo(new[] { "Altsystem" }), "der Hinweis steht bei tk");
    }

    [Test]
    public async Task Wenn_tk_und_jb_beide_Administrator_von_B_sind_dann_verwaist_B_erst_durch_das_zweite_Loeschen()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var b = await welt.LegeBoardAnAsync(welt.Tk, "B");
        await welt.GibAsync(b, welt.Jb, Boardstufe.Administrator);

        var tk = await LoescheAsync(welt, "tk");
        var jb = await LoescheAsync(welt, "jb");

        Assert.That(Ids(tk.VerwaisteBoards), Is.Empty);
        Assert.That(Ids(jb.VerwaisteBoards), Is.EqualTo(new[] { b.Id }));
        Assert.That(await VerwaisteIdsImEreignisVonJbAsync(welt), Is.EqualTo($"[{b.Id}]"));
        Assert.That(await TitelInDerZeileVonJbAsync(welt), Is.EqualTo(new[] { "B" }));
    }

    [Test]
    public async Task Wenn_jb_Administrator_von_A_und_Mitglied_des_schon_verwaisten_C_ist_dann_nennt_sein_Loeschen_nur_A()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var a = await welt.LegeBoardAnAsync(welt.Jb, "A");
        var c = await welt.LegeBoardAnAsync(welt.Tk, "C");
        await welt.GibAsync(c, welt.Jb, Boardstufe.Bearbeiten);
        var tk = await LoescheAsync(welt, "tk");

        var jb = await LoescheAsync(welt, "jb");

        Assert.That(Ids(tk.VerwaisteBoards), Is.EqualTo(new[] { c.Id }), "Positivkontrolle: C ist durch tk verwaist");
        Assert.That(Ids(jb.VerwaisteBoards), Is.EqualTo(new[] { a.Id }));
        Assert.That(await VerwaisteIdsImEreignisVonJbAsync(welt), Is.EqualTo($"[{a.Id}]"));
        Assert.That(await TitelInDerZeileVonJbAsync(welt), Is.EqualTo(new[] { "A" }));
    }

    private static async Task<Loeschergebnis.Geloescht> LoescheAsync(Rechtewelt welt, string kuerzel)
    {
        var ergebnis = await new BenutzerLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr))
            .LoescheAsync(welt.Sa, kuerzel, default);
        return (Loeschergebnis.Geloescht)ergebnis;
    }

    private static List<int> Ids(VerwaisteBoards verwaiste)
    {
        var ids = new List<int>();
        foreach (var board in verwaiste)
        {
            ids.Add(board.Id);
        }

        return ids;
    }

    private static async Task<string> VerwaisteIdsImEreignisVonJbAsync(Rechtewelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT JSON_QUERY(NeuerWert, '$.verwaisteBoardIds')
              FROM dbo.BenutzerEreignis
             WHERE Art                   = 'benutzer.geloescht'
               AND BetroffenerBenutzerId = {welt.Jb.Id};
            """))!;

    private static Task<List<string>> TitelInDerZeileVonJbAsync(Rechtewelt welt) => TitelInDerZeileAsync(welt, "jb");

    private static async Task<List<string>> TitelInDerZeileAsync(Rechtewelt welt, string kuerzel)
    {
        var auflisten = new BenutzerAuflisten(new BenutzerverzeichnisRepository(welt.Verbindung), new VerwaisteBoardsRepository(welt.Verbindung));
        var ergebnis = await auflisten.AuflistenAsync(welt.Sa, Abfragewert.Aus([kuerzel]), Abfragewert.Aus(["1"]), Abfragewert.Aus(["40"]), default);
        var titel = new List<string>();
        foreach (var eintrag in ((Auflistungsergebnis.Aufgelistet)ergebnis).Liste)
        {
            if (eintrag.Kuerzel != kuerzel)
            {
                continue;
            }

            foreach (var board in eintrag.VerwaisteBoards!)
            {
                titel.Add(board.Titel);
            }
        }

        return titel;
    }
}
