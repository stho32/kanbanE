using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

[TestFixture]
public sealed class RechteLesenTests
{
    [Test]
    public async Task Wenn_mi_die_Rechte_liest_dann_kommen_Administratoren_zuerst_dann_nach_Name_und_ich_nur_bei_ihr()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        await welt.GibAsync(board, welt.Jb, Boardstufe.Eingeladen);
        var lesen = new RechteLesen(welt.Verbindung);

        var gelesen = (Leseergebnis.Liste)await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", default);

        Assert.That((gelesen.BoardId, gelesen.Slug), Is.EqualTo((board.Id, "entwicklung")));
        var eintraege = Eintraege(gelesen.Rechte);
        Assert.That(eintraege.Select(e => (e.Name, e.Kuerzel, e.Stufe, e.Ich)), Is.EqualTo(new[]
        {
            ("Anna Berg", "ab", Boardstufe.Administrator, false),
            ("Mira Imhof", "mi", Boardstufe.Administrator, true),
            ("Jonas Bauer", "jb", Boardstufe.Eingeladen, false),
            ("Tom Kraus", "tk", Boardstufe.Bearbeiten, false)
        }));
        Assert.That(eintraege.Select(e => e.Seit), Is.All.EqualTo(Rechtewelt.Zehn));

        var alsSuperadmin = (Leseergebnis.Liste)await lesen.AusfuehrenAsync(welt.Sa, "entwicklung", default);
        Assert.That(Eintraege(alsSuperadmin.Rechte).Select(e => (e.Kuerzel, e.Ich)),
            Is.EqualTo(new[] { ("ab", false), ("mi", false), ("jb", false), ("tk", false) }), "der Superadmin steht nicht darin");
    }

    [Test]
    public async Task Wenn_gleiche_Namen_vorkommen_dann_entscheidet_das_Kuerzel()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, await welt.LegeBenutzerAnAsync("zz", "Gleich"), Boardstufe.Eingeladen);
        await welt.GibAsync(board, await welt.LegeBenutzerAnAsync("aa", "Gleich"), Boardstufe.Eingeladen);
        await welt.GibAsync(board, await welt.LegeBenutzerAnAsync("mm", "gleich"), Boardstufe.Bearbeiten);

        var gelesen = (Leseergebnis.Liste)await new RechteLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", default);

        Assert.That(Eintraege(gelesen.Rechte).Select(e => e.Kuerzel), Is.EqualTo(new[] { "mi", "aa", "mm", "zz" }));
    }

    [Test]
    public async Task Wenn_jemand_das_Board_nicht_verwaltet_dann_bekommt_er_keine_Liste()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.LegeBoardAnAsync(welt.Xa, "Marketing");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        await welt.GibAsync(board, welt.Jb, Boardstufe.Eingeladen);
        var lesen = new RechteLesen(welt.Verbindung);

        Assert.That(await lesen.AusfuehrenAsync(welt.Tk, "entwicklung", default), Is.EqualTo(new Leseergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await lesen.AusfuehrenAsync(welt.Jb, "entwicklung", default), Is.EqualTo(new Leseergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await lesen.AusfuehrenAsync(welt.Fr, "entwicklung", default), Is.EqualTo(new Leseergebnis.BoardUnbekannt()));
        Assert.That(await lesen.AusfuehrenAsync(welt.Xa, "entwicklung", default), Is.EqualTo(new Leseergebnis.BoardUnbekannt()));
        Assert.That(await lesen.AusfuehrenAsync(welt.Mi, "board-gibt-es-nicht", default), Is.EqualTo(new Leseergebnis.BoardUnbekannt()));
        Assert.That(await lesen.AusfuehrenAsync(welt.Xa, "marketing", default), Is.TypeOf<Leseergebnis.Liste>(), "Positivkontrolle");
    }

    [TestCase(1)]
    [TestCase(20)]
    [TestCase(300)]
    public async Task Wenn_die_Liste_gelesen_wird_dann_kostet_sie_die_Zeilen_des_Boards_und_einen_Namensaufruf(int berechtigte)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var anderes = await welt.LegeBoardAnAsync(welt.Xa, "Marketing");
        await welt.GibAsync(anderes, welt.Tk, Boardstufe.Bearbeiten);
        await welt.GibVielenAsync(board, berechtigte - 1);

        var gelesen = (Leseergebnis.Liste)await new RechteLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", default);

        Assert.That(gelesen.Rechte.Eintragsanzahl, Is.EqualTo(berechtigte));
        Assert.That(gelesen.Rechte.Lesemass.Abfragen, Is.EqualTo(2));
        Assert.That(gelesen.Rechte.Lesemass.GelieferteZeilen, Is.EqualTo(2 * berechtigte));
    }

    private static Rechteintrag[] Eintraege(Rechteliste liste)
    {
        var eintraege = new List<Rechteintrag>();
        foreach (var eintrag in liste)
        {
            eintraege.Add(eintrag);
        }

        return eintraege.ToArray();
    }
}
