using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardInfoTastaturImBrowserTests
{
    private const string Limits = "# Limits\n\n[Limits](https://example.org/limits)";
    private const string Doku = "[Doku](https://example.org/doku)";
    private static readonly string Codezeile = new('x', 200);
    private const string NeuerAbsatz = "Stand 3.12.";

    [Test]
    public async Task K1_Wenn_Jb_mit_Tab_liest_dann_erreicht_und_scrollt_er_beide_Huellen()
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        await board.SetzeInfotextPerSkriptAsync(BreiterInfotext());
        await using var jb = await board.GegebenJbImBrowserAsync();
        await jb.Aufgabenfenster.SetzeBreiteAsync(1280);
        var info = jb.Boardinfo;
        await info.BlendeEinAsync();
        await info.ZeigtLageAsync("rechts", 320);
        await info.ZeigtUeberschriftAsync("Limits");

        await info.TabbtZuLimitsAsync();
        await info.TabbtZurTabelleAsync();
        await info.PfeilRechtsScrolltDieFokussierteHuelleAsync();
        await info.TabbtZuDokuAsync();
        await info.TabbtZumCodeblockAsync();
        await info.PfeilRechtsScrolltDieFokussierteHuelleAsync();
        await info.ZeigtKeinenSeitenueberlaufAsync();
    }

    [Test]
    public async Task K1_Wenn_nur_ein_Link_im_Text_steht_dann_folgt_kein_weiterer_Tab_Halt_im_Text()
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        await board.SetzeInfotextPerSkriptAsync(Limits);
        await using var jb = await board.GegebenJbImBrowserAsync();
        var info = jb.Boardinfo;
        await info.BlendeEinAsync();
        await info.ZeigtUeberschriftAsync("Limits");

        await info.TabbtZuLimitsAsync();
        await info.TabbtAusDemInfotextAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task K2_Wenn_Jb_am_Telefon_liest_dann_bleibt_die_Codezeile_ganz_und_scrollbar(bool mitLeerzeichen)
    {
        var zeile = Codezeile;
        if (mitLeerzeichen)
            zeile = string.Join(' ', Enumerable.Repeat("xyzx", 40)) + "x";
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        await board.SetzeInfotextPerSkriptAsync($"{Limits}\n\n```\n{zeile}\n```");
        await using var jb = await board.GegebenJbImBrowserAsync();
        await jb.Aufgabenfenster.SetzeBreiteAsync(320);
        await jb.Boardinfo.BlendeEinAsync();
        await jb.Boardinfo.ZeigtUngebrocheneScrollbareCodezeileAsync(zeile);
    }

    [TestCase(320, "unten", true)]
    [TestCase(1280, "rechts", true)]
    [TestCase(320, "unten", false)]
    [TestCase(1280, "rechts", false)]
    public async Task K3_Wenn_Mi_die_Tabelle_scrollt_dann_bleibt_das_Fenster_gleich_breit(int fensterbreite, string lage, bool mitLink)
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        await board.SetzeInfotextPerSkriptAsync(BreiterInfotext(mitLink));
        await using var mi = await board.GegebenMiImBrowserAsync();
        await mi.Aufgabenfenster.SetzeBreiteAsync(fensterbreite);
        var info = mi.Boardinfo;
        await info.BlendeEinAsync();
        await info.ZeigtLageAsync(lage, 320);
        await info.ZeigtUeberschriftAsync("Limits");

        await info.ZeigtTabelleOhneSeitenueberlaufAsync(mitLink);
    }

    [TestCase("Limits")]
    [TestCase("Tabelle")]
    [TestCase("Zweiter Doku-Link")]
    public async Task K4_Wenn_das_Skript_Info_aktualisiert_dann_bleibt_Jbs_Fokus_am_selben_Inhalt(string fokusziel)
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        var text = BreiterInfotext() + "\n\n" + Doku;
        await board.SetzeInfotextPerSkriptAsync(text);
        await using var jb = await board.GegebenJbImBrowserAsync();
        var info = jb.Boardinfo;
        await info.BlendeEinAsync();
        await info.ZeigtTextAsync("Wert19");
        await info.TabbtZuLimitsAsync();
        Func<Task> fokusPruefen = info.ZeigtFokusAufLimitsAsync;
        if (fokusziel is "Tabelle" or "Zweiter Doku-Link")
        {
            await info.TabbtZurTabelleAsync();
            fokusPruefen = info.ZeigtFokusAufTabelleAsync;
        }
        if (fokusziel == "Zweiter Doku-Link")
        {
            await info.TabbtZuDokuAsync();
            await info.TabbtZumCodeblockAsync();
            await info.TabbtZuDokuAsync(2);
            fokusPruefen = () => info.ZeigtFokusAufDokuAsync(2);
        }

        await board.SetzeInfotextPerSkriptAsync(text + "\n\n" + NeuerAbsatz, board.Superadmin);
        await info.ZeigtTextAsync(NeuerAbsatz);
        await fokusPruefen();
    }

    [Test]
    public async Task K5_Wenn_der_Link_verschwindet_dann_faellt_Jbs_Fokus_auf_den_Infotext()
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        await board.SetzeInfotextPerSkriptAsync(Limits);
        await using var jb = await board.GegebenJbImBrowserAsync();
        var info = jb.Boardinfo;
        await info.BlendeEinAsync();
        await info.ZeigtUeberschriftAsync("Limits");
        await info.TabbtZuLimitsAsync();

        await board.SetzeInfotextPerSkriptAsync(NeuerAbsatz, board.Superadmin);
        await info.ZeigtTextAsync(NeuerAbsatz);
        await info.ZeigtFokusAufInfotextAsync();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task K5_Wenn_das_Skript_Info_aktualisiert_dann_springt_Jbs_Fokus_nicht_in_den_Infotext(bool fokusAufInfoKnopf)
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        await board.SetzeInfotextPerSkriptAsync(Limits);
        await using var jb = await board.GegebenJbImBrowserAsync();
        var info = jb.Boardinfo;
        await info.BlendeEinAsync();
        await info.ZeigtUeberschriftAsync("Limits");
        Func<Task> fokusPruefen;
        if (fokusAufInfoKnopf)
        {
            await info.FokussiereInfoKnopfAsync();
            fokusPruefen = info.ZeigtFokusAufInfoKnopfAsync;
        }
        else
        {
            await info.FokussiereBoardtitelAsync();
            fokusPruefen = info.ZeigtFokusAufBoardtitelAsync;
        }
        await fokusPruefen();

        await board.SetzeInfotextPerSkriptAsync(NeuerAbsatz, board.Superadmin);
        await info.ZeigtTextAsync(NeuerAbsatz);
        await fokusPruefen();
    }

    [Test]
    public async Task K6_Wenn_Mi_Info_und_Beschreibung_liest_dann_haben_beide_dieselbe_Tabfolge_und_halten_das_Linkvorkommen()
    {
        await using var board = await AufgabeLesen.GegebenDieTestweltAsync();
        var text = BreiterInfotext() + "\n\n" + Doku;
        await board.SetzeInfotextPerSkriptAsync(text);
        await board.GegebenDieBeschreibungAsync(board.Login, text);
        await using var leseseite = await board.GegebenMiImBrowserAsync();
        await using var aufgabenseite = await board.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(board.Login));
        var info = leseseite.Boardinfo;
        var beschreibung = aufgabenseite.Beschreibung;
        await info.BlendeEinAsync();
        await info.ZeigtTextAsync("Wert19");
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WarteBisDerStromOffenIstAsync();
        await info.TabbtZuLimitsAsync();
        await info.TabbtZurTabelleAsync();
        await info.TabbtZuDokuAsync();
        await info.TabbtZumCodeblockAsync();
        await info.TabbtZuDokuAsync(2);
        await beschreibung.TabbtZumZweitenDokuLinkUeberBeideHuellenAsync();
        await info.ZeigtKeinenSeitenueberlaufAsync();
        Assert.That(await beschreibung.ScrolltDasFensterWaagerechtAsync(), Is.False);

        var neueFassung = NeuerAbsatz + "\n\n" + text;
        await board.SetzeInfotextPerSkriptAsync(neueFassung, board.Superadmin);
        await board.WennDerSuperadminSpeichertAsync(board.Login, neueFassung);
        await info.ZeigtTextAsync(NeuerAbsatz);
        await beschreibung.ZeigtStandAsync(3);
        await info.ZeigtFokusAufDokuAsync(2);
        await beschreibung.ZeigtFokusAufZweitemDokuLinkAsync();
    }

    private static string BreiterInfotext(bool mitLink = true)
    {
        var spalten = string.Join(" | ", Enumerable.Range(1, 20).Select(nummer => "Spalte " + nummer));
        var trenner = string.Join(" | ", Enumerable.Repeat("---", 20));
        var werte = string.Join(" | ", Enumerable.Range(1, 19).Select(nummer => "Wert" + nummer));
        var letzterWert = "Wert20";
        if (mitLink)
            letzterWert = Doku;
        return $"{Limits}\n\n| {spalten} |\n| {trenner} |\n| {werte} | {letzterWert} |\n\n```\n{Codezeile}\n```";
    }
}
