using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardWechselnApiTests
{
    // Erwartet rot bis B0175.
    [Test]
    public async Task Wenn_mi_nach_Boards_sucht_dann_kommen_nur_sichtbare_Boards_in_Trefferreihenfolge()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung Entwicklung");
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync("Entwicklung");
        await fall.GegebenJbHatAngelegtAsync("Personal");
        var mi = await fall.MiAsync();

        var treffer = await fall.WennNachBoardsGesuchtWirdAsync("ent", mi);
        var verborgen = await fall.WennNachBoardsGesuchtWirdAsync("Personal", mi);
        var nichtVorhanden = await fall.WennNachBoardsGesuchtWirdAsync("xyz-gibtsnicht", mi);
        var sichtbar = await fall.WennNachBoardsGesuchtWirdAsync("Personal", fall.Superadmin);

        BoardAnsehen.DannFindetDieSuche(treffer, "entwicklung", "gentest", "planung-entwicklung");
        BoardAnsehen.DannFindetDieSuche(verborgen);
        Assert.That(verborgen.Inhalt, Is.EqualTo(nichtVorhanden.Inhalt).And.EqualTo("{\"boards\":[],\"weiter\":false}"));
        BoardAnsehen.DannFindetDieSuche(sichtbar, "personal");
    }

    // Erwartet rot bis B0175.
    [Test]
    public async Task Wenn_ein_Client_sucht_dann_gelten_Sitzung_und_die_Suchformgrenzen()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        var mi = await fall.MiAsync();
        var hundert = string.Concat(Enumerable.Repeat("🚀", 100));

        var gueltig = await fall.WennNachBoardsGesuchtWirdAsync(hundert, mi);
        var zuLang = await fall.WennNachBoardsGesuchtWirdAsync(hundert + "🚀", mi);
        var mitSortierung = await fall.WennNachBoardsGesuchtWirdAsync("ent", mi, mitSortierung: true);
        var ohneSitzung = await fall.WennNachBoardsGesuchtWirdAsync("ent", null);

        BoardAnsehen.DannFindetDieSuche(gueltig);
        Assert.That(zuLang.Status, Is.EqualTo(400), zuLang.Inhalt);
        Assert.That(zuLang.Inhalt, Is.EqualTo("{\"fehler\":\"lesen.suche-ungueltig\"}"));
        Assert.That(mitSortierung.Status, Is.EqualTo(400), mitSortierung.Inhalt);
        Assert.That(mitSortierung.Inhalt, Is.EqualTo("{\"fehler\":\"lesen.sortierung-mit-suche\"}"));
        Assert.That(ohneSitzung.Status, Is.EqualTo(401), ohneSitzung.Inhalt);
    }

    // Erwartet rot bis B0175.
    [Test]
    public async Task Wenn_mi_gueltig_und_ungueltig_sucht_dann_steht_nur_die_Laenge_im_Protokoll()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        var mi = await fall.MiAsync();
        const string suchtext = "Zitronenfalter7";

        var akzeptiert = await fall.WennNachBoardsGesuchtWirdAsync(suchtext, mi);
        var abgewiesen = await fall.WennNachBoardsGesuchtWirdAsync(suchtext + new string('x', 101 - suchtext.Length), mi);

        BoardAnsehen.DannFindetDieSuche(akzeptiert);
        Assert.That(abgewiesen.Status, Is.EqualTo(400), abgewiesen.Inhalt);
        Assert.That(await fall.ProtokollEnthaeltAsync(AbweisungDerSuche), Is.True);
        Assert.That(await fall.ProtokollDateiEnthaeltAsync(zeilen => zeilen.Any(AbweisungDerSuche)), Is.True);
        foreach (var ausgabe in new[] { fall.Konsolenprotokoll(), fall.Dateiprotokoll() })
        {
            Assert.That(ausgabe.Any(zeile => zeile.Ereignis == "boards.gelesen" && zeile.Zahl("suche_laenge") == 15), Is.True);
            Assert.That(ausgabe.Select(zeile => zeile.Roh), Has.None.Contains(suchtext));
        }

        Assert.That(fall.Konsolenausgabe(), Has.None.Contains(suchtext));
    }

    private static bool AbweisungDerSuche(Testumgebung.Protokollzeile zeile) =>
        zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == "lesen.suche-ungueltig";
}
