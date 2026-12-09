using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardWechselnImBrowserTests
{
    internal static IEnumerable<TestCaseData> SuchausgaengeUndSchliesswege =>
        Variantenraster.Erzeuge(Enum.GetValues<Suchrolle>(), Suchausgangsklasse.Fuer,
            (Suchrolle rolle, Suchschliessweg weg, Suchausgang ausgang) => new TestCaseData(ausgang, weg, rolle));

    private static IEnumerable<TestCaseData> KnappeAnsichten()
    {
        Ansicht[] ansichten = [new(320, 500, true), new(360, 500, true), new(414, 500, true), new(1280, 500, false)];
        foreach (var ansicht in ansichten)
        {
            yield return new TestCaseData(ansicht, false);
            yield return new TestCaseData(ansicht, true);
        }
    }

    [Test]
    public async Task Wenn_mi_Boards_benutzt_hat_dann_beginnt_der_Umschalter_mit_dem_juengsten()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync("Planung Entwicklung");
        await fall.GegebenMiWarZuletztAufAsync("entwicklung", imBrowser: false);
        await fall.GegebenMiWarZuletztAufAsync("gentest", imBrowser: false);
        await fall.GegebenMiWarZuletztAufAsync("planung-entwicklung", imBrowser: false);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/planung-entwicklung");

        await seite.Boardwechsel.OeffneAsync();

        await seite.Boardwechsel.ZeigtBoardsAsync("Planung Entwicklung", "Gentest", "Entwicklung");
    }

    [Test]
    public async Task Wenn_mi_sucht_und_Pfeil_und_Enter_drueckt_dann_oeffnet_das_zweite_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync("Planung Entwicklung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");

        await seite.Boardwechsel.OeffneAsync();
        await seite.Boardwechsel.SucheAsync("ent");
        await seite.Boardwechsel.ZeigtBoardsAsync("Entwicklung", "Gentest", "Planung Entwicklung");
        await seite.Boardwechsel.WaehleZweitenTrefferAsync();

        await seite.Boardsicht.AdresseEndetAufAsync("/#/board/gentest");
        await seite.Boardsicht.UeberschriftIstFokussiertAsync("Gentest");
    }

    [Test]
    public async Task Wenn_mi_12_Boards_benutzt_hat_dann_sieht_er_10_und_der_Superadmin_keine_Auffuellung()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.Gegeben1000BoardsVonDenenMi40SiehtAsync();
        await using var mi = await fall.WennMiImBrowserOeffnetAsync("/#/board/suchbestand-0012");
        await mi.Boardwechsel.OeffneAsync();
        var juengsteNutzungen = Enumerable.Range(3, 10).Reverse();
        var reihenfolge = juengsteNutzungen.Select(Boardsuchbestand.Titel).ToArray();
        await mi.Boardwechsel.ZeigtBoardsAsync(reihenfolge);
        await mi.Boardwechsel.ZeigtHinweisAsync("Weitere über die Suche");
        await mi.Boardwechsel.SuchfeldHatFokusAsync();

        await using var sa = await fall.WennSuperadminImBrowserOeffnetAsync("/#/");
        await sa.Boardwechsel.OeffneAsync();
        await sa.Boardwechsel.ZeigtHinweisAsync("Noch kein Board benutzt. Suche nach einem Namen.");
        await sa.Boardwechsel.ZeigtBoardsAsync();
        await sa.Boardwechsel.SucheAsync("Geschützt 0041");
        await sa.Boardwechsel.ZeigtBoardsAsync("Geschützt 0041");
    }

    [Test]
    public async Task Wenn_mi_die_erste_Option_waehlt_dann_bleibt_die_Adresse_und_Titel_sind_Text_auch_bei_320_Pixeln()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        const string markup = "<b>x</b>";
        var lang = new string('W', 99) + "x";
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync(markup);
        await fall.GegebenMiHatAngelegtAsync(lang);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/gentest");
        var wechsel = seite.Boardwechsel;
        await wechsel.SetzeSchmalenViewportAsync();
        await wechsel.OeffneAsync();
        await wechsel.SucheAsync("ww");
        await wechsel.ZeigtBoardsAsync(lang);
        Assert.That(await wechsel.OptionenPassenInDenViewportAsync(), Is.True);
        await wechsel.SucheAsync(markup);
        await wechsel.ZeigtBoardsAsync(markup);
        await wechsel.KeineHtmlElementeInOptionenAsync();
        await wechsel.SucheAsync("ent");
        await wechsel.ZeigtBoardsAsync("Entwicklung", "Gentest");
        await wechsel.TasteAsync("ArrowUp");
        await wechsel.TasteAsync("Enter");
        await seite.Boardsicht.AdresseEndetAufAsync("/#/board/entwicklung");
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");

        await wechsel.OeffneAsync();
        await wechsel.SucheAsync("ent");
        await wechsel.ZeigtBoardsAsync("Entwicklung", "Gentest");
        await wechsel.TasteAsync("Enter");
        await wechsel.IstGeschlossenAsync();
        await wechsel.UmschalterHatFokusAsync();
        await seite.Boardsicht.AdresseEndetAufAsync("/#/board/entwicklung");
    }

    [TestCaseSource(nameof(SuchausgaengeUndSchliesswege))]
    public async Task Wenn_eine_Suche_antwortet_und_das_Popover_verlassen_wird_dann_bleibt_der_Fokus_stabil(
        Suchausgang ausgang, Suchschliessweg weg, Suchrolle rolle)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        const string boardadresse = "/#/board/entwicklung";
        await using var seite = await (rolle switch
        {
            Suchrolle.Mi => fall.WennMiImBrowserOeffnetAsync(boardadresse),
            Suchrolle.Superadmin => fall.WennSuperadminImBrowserOeffnetAsync(boardadresse),
            _ => throw new ArgumentOutOfRangeException(nameof(rolle), rolle, null)
        });
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");

        await seite.Boardwechsel.PruefeAusgangUndSchliesswegAsync(ausgang, weg);
    }

    [Test]
    public async Task Wenn_eine_Folgeseite_die_letzte_ist_dann_haengt_sie_Treffer_an_und_der_Fokus_kehrt_zurueck()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.Gegeben1000BoardsVonDenenMi40SiehtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/suchbestand-0012");
        var wechsel = seite.Boardwechsel;
        await wechsel.OeffneAsync();
        await wechsel.SucheAsync("Freigabe");
        await wechsel.ZeigtBoardsAsync(Enumerable.Range(1, 20).Select(Boardsuchbestand.Titel).ToArray());
        await wechsel.ZeigtHinweisAsync("20 Treffer angezeigt");
        await wechsel.TasteAsync("Tab");
        await wechsel.WeitereTrefferHatFokusAsync();

        await wechsel.TasteAsync("Enter");

        await wechsel.ZeigtBoardsAsync(Enumerable.Range(1, 40).Select(Boardsuchbestand.Titel).ToArray());
        await wechsel.ZeigtHinweisAsync("40 Treffer angezeigt");
        await wechsel.SuchfeldHatFokusAsync();

        await wechsel.SucheAsync("   ");
        await wechsel.ZeigtHinweisAsync("Weitere über die Suche");
        await wechsel.SuchfeldHatFokusAsync();
    }

    [Test]
    public async Task Wenn_mi_Personal_sucht_dann_bleibt_es_verborgen_und_bei_ungueltiger_Sitzung_folgt_die_Anmeldung()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenJbHatAngelegtAsync("Personal");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        await fall.WarteAufNutzungenAsync("mi", 1);
        var wechsel = seite.Boardwechsel;
        await wechsel.OeffneAsync();
        await wechsel.ZeigtBoardsAsync("Entwicklung");

        foreach (var text in new[] { "Personal", "personal" })
        {
            await wechsel.SucheAsync(text);
            await wechsel.ZeigtHinweisAsync("Keine Treffer");
            await wechsel.ZeigtBoardsAsync();
            await wechsel.SuchfeldHatFokusAsync();
        }

        await wechsel.WeiseSucheWegenFehlenderSitzungAbAsync();
        await wechsel.SucheAsync("ent");
        await wechsel.ZeigtAnmeldungAsync();
        await wechsel.IstGeschlossenAsync();
    }

    [TestCaseSource(nameof(KnappeAnsichten))]
    public async Task Wenn_der_Bildschirm_niedrig_ist_dann_bleiben_Suche_Status_und_Boardaktionen_ohne_Seitenscrollen_bedienbar(
        Ansicht ansicht, bool mitDuplizieren)
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.Gegeben1000BoardsVonDenenMi40SiehtAsync();
        var board = 12;
        if (mitDuplizieren)
        {
            board = 11;
        }
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/" + Boardsuchbestand.Slug(board), ansicht.Darstellung);
        var wechsel = seite.Boardwechsel;
        await wechsel.SetzeAnsichtAsync(ansicht);
        await wechsel.OeffneAsync();
        await wechsel.SucheAsync("Freigabe");
        await wechsel.ZeigtBoardsAsync(Enumerable.Range(1, 20).Select(Boardsuchbestand.Titel).ToArray());
        await wechsel.ZeigtHinweisAsync("20 Treffer angezeigt");

        Assert.That(await wechsel.NichtBedienbareStellenAsync(mitWeiterenTreffern: true, mitDuplizieren), Is.Empty, "20 Treffer, Weitere Treffer angeboten");
        var listenhoehe = await wechsel.HoeheDerTrefferlisteAsync();
        Assert.That(listenhoehe, Is.GreaterThanOrEqualTo(96), "die Trefferliste behält mindestens zwei Zeilen");
        var wischen = await wechsel.WischeUeberDieListeAsync();
        Assert.That(wischen.ListeScrollTop, Is.GreaterThan(0), "die Wischgeste scrollt die Liste");
        Assert.That(wischen.SeiteScrollY, Is.EqualTo(0), "die Seite scrollt nicht mit");
        Assert.That(wischen.PopoverObenNachher, Is.EqualTo(wischen.PopoverObenVorher), "das Popover bleibt stehen");
        Assert.That(await wechsel.NichtBedienbareStellenAsync(mitWeiterenTreffern: true, mitDuplizieren), Is.Empty, "nach dem Wischen");

        await wechsel.ZweiteSeiteAnfordernAsync();
        await wechsel.ZeigtHinweisAsync("40 Treffer angezeigt");
        Assert.That(await wechsel.NichtBedienbareStellenAsync(mitWeiterenTreffern: false, mitDuplizieren), Is.Empty, "40 Treffer, letzte Seite");
    }

    [Test]
    public async Task Wenn_mehr_als_100_Zeichen_eingefuegt_werden_dann_haelt_das_Suchfeld_100_und_die_Suche_laeuft()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var wechsel = seite.Boardwechsel;
        await wechsel.OeffneAsync();
        Assert.That(await wechsel.MaximaleLaengeDesSuchfeldesAsync(), Is.EqualTo("100"));

        foreach (var (laenge, zeichen) in new[] { (100, 'W'), (101, 'X'), (150, 'Y') })
        {
            await wechsel.SucheAsync(new string(zeichen, laenge));
            await wechsel.ZeigtHinweisAsync("Keine Treffer");
            Assert.That(await wechsel.LaengeDesSuchtextesAsync(), Is.EqualTo(100), $"{laenge} Zeichen eingefügt");
        }

        await wechsel.SucheAsync(string.Concat(Enumerable.Repeat("🚀", 60)));
        await wechsel.ZeigtHinweisAsync("Keine Treffer");
        await wechsel.SucheAsync("ent");
        await wechsel.ZeigtBoardsAsync("Entwicklung");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Pfeil_und_Enter_direkt_nach_dem_Tippen_kommen_dann_oeffnet_das_zweite_Board_sobald_die_Antwort_da_ist(
        bool antwortHaengt)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync("Planung Entwicklung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var wechsel = seite.Boardwechsel;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await wechsel.AntworteAufSucheAsync(async (_, _, route) =>
        {
            if (antwortHaengt)
            {
                await freigabe.Task;
            }

            await route.ContinueAsync();
        });
        try
        {
            await wechsel.OeffneAsync();
            await wechsel.SucheUndWaehleZweitenTrefferOhnePauseAsync("ent");
            freigabe.TrySetResult();

            await seite.Boardsicht.AdresseEndetAufAsync("/#/board/gentest");
            await seite.Boardsicht.UeberschriftIstFokussiertAsync("Gentest");
            await wechsel.IstGeschlossenAsync();
        }
        finally
        {
            freigabe.TrySetResult();
            await wechsel.LoeseAntwortenAsync();
        }
    }
}
