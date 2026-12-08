using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// B0984 (R00100 „Arbeit begrenzt“; Angriffsmatrix I0025 B1, B8): die Liste der Kreise kommt mit höchstens 20 Boards je Seite in einer festen Zahl von Abfragen und nur für
// den Superadmin mit Sitzung.
[TestFixture]
public sealed class NummernkreisListeLesenTests
{
    [Test]
    public async Task Wenn_der_Superadmin_liest_dann_stehen_die_globalen_Kreise_mit_Stand_und_Boards_nach_Titel_und_kein_eigener_Kreis_darunter()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Vertrieb");
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeBoardAnAsync("Geheim");
        await welt.LegeKreisAnAsync("NUM");
        await welt.LegeKreisAnAsync("AB");
        await welt.StelleUmAsync("vertrieb", "NUM");
        await welt.StelleUmAsync("einkauf", "NUM");
        await welt.LegeAufgabeAnAsync("einkauf");

        var liste = await new NummernkreisListeLesen(welt.Verbindung).AusfuehrenAsync(welt.Sa, 1);

        Assert.That(liste.Ausgang, Is.EqualTo(Nummernkreislesen.Gelesen));
        Assert.That(liste.Kreise.Select(kreis => (kreis.Praefix, kreis.Letzte, kreis.Naechste, kreis.BoardZahl, string.Join("+", kreis.Boards.Select(board => board.Slug)))),
            Is.EqualTo(new[] { ("AB", 0L, 1L, 0, ""), ("NUM", 1L, 2L, 2, "einkauf+vertrieb") }));
        Assert.That(liste.Kreise[1].Boards[0].Titel, Is.EqualTo("Einkauf"));
    }

    [Test]
    public async Task Wenn_mi_oder_der_Key_des_Superadmins_liest_dann_ist_es_KeinRecht_ohne_Befehl()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeKreisAnAsync("NUM");
        var lesen = new NummernkreisListeLesen(welt.Verbindung);
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var vonMi = await lesen.AusfuehrenAsync(welt.Mi, 1);
        var vomKey = await lesen.AusfuehrenAsync(welt.SaMitKey, 1);

        Assert.That(new[] { vonMi.Ausgang, vomKey.Ausgang }, Is.All.EqualTo(Nummernkreislesen.KeinRecht));
        Assert.That(new[] { vonMi.Kreise.Count, vomKey.Kreise.Count }, Is.All.Zero);
        Assert.That(befehle.Stand - vorher, Is.Zero);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(300)]
    public async Task Wenn_ein_Kreis_0_1_oder_300_Boards_hat_dann_sind_es_immer_zwei_Abfragen_und_hoechstens_20_Boards_je_Seite(int boards)
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var kreis = await welt.LegeKreisAnAsync("NUM");
        await LegeBoardsAnAsync(welt, kreis.Id, boards);
        var lesen = new NummernkreisListeLesen(welt.Verbindung);
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var liste = await lesen.AusfuehrenAsync(welt.Sa, 1);

        Assert.That(befehle.Stand - vorher, Is.EqualTo(2), "unabhängig von der Zahl der Boards");
        Assert.That((liste.Kreise.Single().BoardZahl, liste.Kreise.Single().Boards.Count), Is.EqualTo((boards, Math.Min(boards, 20))));
    }

    [Test]
    public async Task Wenn_ein_Kreis_45_Boards_hat_dann_liefert_die_dritte_Seite_die_letzten_fuenf_und_eine_Seite_dahinter_keine()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var kreis = await welt.LegeKreisAnAsync("NUM");
        await LegeBoardsAnAsync(welt, kreis.Id, 45);
        var lesen = new NummernkreisListeLesen(welt.Verbindung);

        var zweite = await lesen.AusfuehrenAsync(welt.Sa, 2);
        var dritte = await lesen.AusfuehrenAsync(welt.Sa, 3);
        var vierte = await lesen.AusfuehrenAsync(welt.Sa, 4);

        Assert.That(zweite.Kreise.Single().Boards.Select(board => board.Titel), Is.EqualTo(Enumerable.Range(21, 20).Select(index => $"Board {index:D3}")));
        Assert.That(dritte.Kreise.Single().Boards, Has.Count.EqualTo(5));
        Assert.That(vierte.Kreise.Single().Boards, Is.Empty);
        Assert.That(vierte.Kreise.Single().BoardZahl, Is.EqualTo(45));
    }

    private static Task LegeBoardsAnAsync(Nummernkreiswelt welt, int kreisId, int anzahl) => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
        WITH zahlen AS
             (
                 SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
                   FROM sys.all_objects a
                  CROSS JOIN sys.all_objects b
             )
        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT CONCAT('kb-', z.i), CONCAT(N'Board ', FORMAT(z.i, 'D3')), {kreisId}, SYSDATETIMEOFFSET(), {welt.Sa.Id}, SYSDATETIMEOFFSET(), {welt.Sa.Id}
               FROM zahlen z;
        """);
}
