using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

public sealed partial class BoardtitelImBrowserTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_eine_Folgeseite_einen_Zwilling_bringt_dann_werden_beide_Seiten_neu_beschriftet_ohne_neue_Fokusregel(bool zwilling)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Lager Halle");
        var weitereTitel = Enumerable.Range(1, 19).Select(nummer => $"Lager {nummer:00}").ToArray();
        foreach (var titel in weitereTitel)
        {
            await fall.GegebenMiHatAngelegtAsync(titel);
        }
        await fall.GegebenMiHatAngelegtAsync("Nord Lager");
        await fall.GegebenMiHatUmbenanntAsync("lager-halle", "Halle");
        var zweiterTitel = "Depot";
        string[] adressenNachDemLaden = [];
        if (zwilling)
        {
            zweiterTitel = "Halle";
            adressenNachDemLaden = ["lager-halle", "nord-lager"];
        }
        await fall.GegebenMiHatUmbenanntAsync("nord-lager", zweiterTitel);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var wechsel = seite.Boardwechsel;

        await wechsel.OeffneAsync();
        await wechsel.SucheAsync("lager");
        await wechsel.ZeigtHinweisAsync("20 Treffer angezeigt");
        await wechsel.ZeigtBoardMitAdresseAsync("Halle", null);
        await wechsel.TasteAsync("ArrowDown");
        await wechsel.AktiveOptionIstGanzSichtbarAsync(1);
        await wechsel.TasteAsync("Tab");
        await wechsel.WeitereTrefferHatFokusAsync();

        await wechsel.TasteAsync("Enter");

        await wechsel.ZeigtHinweisAsync("21 Treffer angezeigt");
        await wechsel.ZeigtBoardMitAdresseAsync("Halle", adressenNachDemLaden.ElementAtOrDefault(0));
        await wechsel.ZeigtBoardMitAdresseAsync(zweiterTitel, adressenNachDemLaden.ElementAtOrDefault(1));
        await wechsel.NurDieseAdressenAsync(adressenNachDemLaden);
        await wechsel.SuchfeldHatFokusAsync();
        await wechsel.AktiveOptionIstGanzSichtbarAsync(0);
    }
}
