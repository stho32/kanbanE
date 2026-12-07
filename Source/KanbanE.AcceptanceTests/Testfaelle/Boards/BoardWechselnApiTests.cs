using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardWechselnApiTests
{
    [Test]
    public async Task Wenn_mi_40_von_1000_Boards_sieht_dann_antwortet_die_Suche_fuer_jedes_unsichtbare_wie_fuer_nichts()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.Gegeben1000BoardsVonDenenMi40SiehtAsync();
        await fall.DannFindetDerSuperadminAlle1000BoardsAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var gibtsNicht = await fall.WennNachBoardsGesuchtWirdAsync("xyz-gibtsnicht", mi);
        BoardAnsehen.DannFindetDieSuche(gibtsNicht);
        Assert.That(gibtsNicht.Inhalt, Is.EqualTo("{\"boards\":[],\"weiter\":false}"));
        var sichtbare = await fall.WennNachBoardsGesuchtWirdAsync("Freigabe", mi);
        BoardAnsehen.DannFindetDieSuche(sichtbare, Enumerable.Range(1, Boardsuchbestand.SichtbareBoards).Select(Boardsuchbestand.Slug).ToArray());

        var erstesUnsichtbares = Boardsuchbestand.SichtbareBoards + 1;
        for (var nummer = erstesUnsichtbares; nummer <= Boardsuchbestand.AlleBoards; nummer++)
        {
            var nachTitel = await fall.WennNachBoardsGesuchtWirdAsync(Boardsuchbestand.Titel(nummer), mi);
            var nachAdresse = await fall.WennNachBoardsGesuchtWirdAsync(Boardsuchbestand.Slug(nummer), mi);
            Assert.That(nachTitel.Status, Is.EqualTo(gibtsNicht.Status), $"Titel Nr. {nummer}");
            Assert.That(nachAdresse.Status, Is.EqualTo(gibtsNicht.Status), $"Adresse Nr. {nummer}");
            Assert.That(nachTitel.Inhalt, Is.EqualTo(gibtsNicht.Inhalt), $"Titel Nr. {nummer}");
            Assert.That(nachAdresse.Inhalt, Is.EqualTo(gibtsNicht.Inhalt), $"Adresse Nr. {nummer}");
        }

        var titel = Boardsuchbestand.Titel(erstesUnsichtbares);
        var slug = Boardsuchbestand.Slug(erstesUnsichtbares);
        BoardAnsehen.DannFindetDieSuche(await fall.WennNachBoardsGesuchtWirdAsync(titel, fall.Superadmin), slug);
        BoardAnsehen.DannFindetDieSuche(await fall.WennNachBoardsGesuchtWirdAsync(titel, jb), slug);
    }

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

    [Test]
    public async Task Wenn_Boardabfragen_mehrdeutig_sind_dann_bleiben_Werte_getrennt_und_Suche_hat_Vorrang()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.GegebenMiHatAngelegtAsync("Entwicklung");
        var mi = await fall.MiAsync();

        var suche = await fall.WennDieAuswahlGelesenWirdAsync(mi, "?q=a&q=b");
        var vorrang = await fall.WennDieAuswahlGelesenWirdAsync(mi, $"?q={new string('a', 101)}&seite=0");
        var seite = await fall.WennDieAuswahlGelesenWirdAsync(mi, "?seite=1&seite=2");
        var sortierung = await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=zuletzt&sortierung=zuletzt");
        var karten = await fall.WennGelesenWirdAsync("entwicklung", mi, "?kartenProSpalte=00");
        var ohneKarten = await fall.WennGelesenWirdAsync("entwicklung", mi, "?kartenProSpalte=0");
        var limit = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "Zu erledigen", mi, "?limit=01");
        var mitLimit = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "Zu erledigen", mi, "?limit=1");

        using (Assert.EnterMultipleScope())
        {
            PruefeFormfehler(suche, "suche");
            PruefeFormfehler(vorrang, "suche");
            PruefeFormfehler(seite, "seite");
            PruefeFormfehler(sortierung, "sortierung");
            PruefeFormfehler(karten, "karten-pro-spalte");
            PruefeFormfehler(limit, "limit");
            Assert.That(ohneKarten.Status, Is.EqualTo(200), ohneKarten.Inhalt);
            Assert.That(mitLimit.Status, Is.EqualTo(200), mitLimit.Inhalt);
        }
    }

    private static void PruefeFormfehler(Apiantwort antwort, string feld)
    {
        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, $"{{\"fehler\":\"lesen.{feld}-ungueltig\"}}")));
    }

    [TestCase("a")]
    [TestCase("🚀")]
    public async Task Wenn_ein_Client_sucht_dann_gelten_Sitzung_und_die_Suchformgrenzen(string zeichen)
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        var mi = await fall.MiAsync();
        var hundert = string.Concat(Enumerable.Repeat(zeichen, 100 / zeichen.Length));

        var gueltig = await fall.WennNachBoardsGesuchtWirdAsync(hundert, mi);
        var zuLang = await fall.WennNachBoardsGesuchtWirdAsync(hundert + zeichen, mi);
        var mitSortierung = await fall.WennNachBoardsGesuchtWirdAsync("ent", mi, mitSortierung: true);
        var ohneSitzung = await fall.WennNachBoardsGesuchtWirdAsync("ent", null);

        BoardAnsehen.DannFindetDieSuche(gueltig);
        Assert.That(zuLang.Status, Is.EqualTo(400), zuLang.Inhalt);
        Assert.That(zuLang.Inhalt, Is.EqualTo("{\"fehler\":\"lesen.suche-ungueltig\"}"));
        Assert.That(mitSortierung.Status, Is.EqualTo(400), mitSortierung.Inhalt);
        Assert.That(mitSortierung.Inhalt, Is.EqualTo("{\"fehler\":\"lesen.sortierung-mit-suche\"}"));
        Assert.That(ohneSitzung.Status, Is.EqualTo(401), ohneSitzung.Inhalt);
    }

    [Test]
    public async Task Wenn_Randleerraum_gekuerzt_wird_dann_gilt_eine_leere_Boardsuche_wie_keine_und_Steuerzeichen_innen_sind_ungueltig()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var mi = await fall.MiAsync();
        var gemerkt = await fall.WennEinBoardAlsBenutztGemerktWirdAsync("entwicklung", mi);
        Assert.That(gemerkt.Status, Is.EqualTo(204), gemerkt.Inhalt);

        var ohneSuche = await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=zuletzt");
        var nachTrimmen = await fall.WennDieAuswahlGelesenWirdAsync(mi, "?q=%09Entw%20");
        BoardAnsehen.DannFindetDieSuche(ohneSuche, "entwicklung");
        BoardAnsehen.DannFindetDieSuche(nachTrimmen, "entwicklung");
        foreach (var abfrage in new[] { "?sortierung=zuletzt&q=", "?sortierung=zuletzt&q=%20" })
        {
            var leer = await fall.WennDieAuswahlGelesenWirdAsync(mi, abfrage);
            Assert.That((leer.Status, leer.Inhalt), Is.EqualTo((200, ohneSuche.Inhalt)), abfrage);
        }

        foreach (var abfrage in new[] { "?q=a%09b", "?q=a%0Ab", "?q=a%07b" })
        {
            PruefeFormfehler(await fall.WennDieAuswahlGelesenWirdAsync(mi, abfrage), "suche");
        }
    }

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
