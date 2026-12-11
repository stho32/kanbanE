using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed partial class BoardtitelImBrowserTests
{
    [Test]
    public async Task Wenn_mi_zwei_Bau_sieht_dann_sind_Adresse_Name_Reihenfolge_und_Boardwahl_eindeutig()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatZweiBauAsync();
        await fall.GegebenMiHatAngelegtAsync("Test");
        var weitereTitel = new[] { "Baum", "Baum A", "Baum B", "Baum C", "Baum D", "Baum E" };
        foreach (var titel in weitereTitel)
        {
            await fall.GegebenMiHatAngelegtAsync(titel);
        }
        foreach (var slug in new[] { "test", "personal", "entwicklung" })
        {
            await fall.GegebenMiWarZuletztAufAsync(slug, imBrowser: false);
        }
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var wechsel = seite.Boardwechsel;

        await wechsel.OeffneAsync();

        await wechsel.ZeigtBoardsMitAdressenAsync(("Bau", "entwicklung"), ("Bau", "personal"), ("Test", null));
        await wechsel.SucheAsync("bau");
        (string, string?)[] erwartet = [("Bau", "entwicklung"), ("Bau", "personal"), .. weitereTitel.Select(titel => (titel, (string?)null))];
        await wechsel.ZeigtBoardsMitAdressenAsync(erwartet);
        await wechsel.AktiveOptionIstGanzSichtbarAsync(0);
        for (var index = 1; index < erwartet.Length; index++)
        {
            await wechsel.TasteAsync("ArrowDown");
            await wechsel.AktiveOptionIstGanzSichtbarAsync(index);
        }
        for (var index = erwartet.Length - 2; index >= 1; index--)
        {
            await wechsel.TasteAsync("ArrowUp");
            await wechsel.AktiveOptionIstGanzSichtbarAsync(index);
        }
        await wechsel.TasteAsync("Enter");
        await seite.Boardsicht.AdresseEndetAufAsync("/#/board/personal");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_ein_Zwilling_nicht_in_der_Liste_steht_dann_zaehlt_er_nicht(bool miSiehtPersonal)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatUmbenanntAsync("entwicklung", "Bau");
        await fall.GegebenJbHatAngelegtAsync("Baustelle");
        await fall.GegebenJbHatUmbenanntAsync("baustelle", "Bau");
        if (miSiehtPersonal)
        {
            await fall.GegebenMiHatAngelegtAsync("Personal");
            await fall.GegebenMiHatUmbenanntAsync("personal", "bau");
        }
        await fall.GegebenMiWarZuletztAufAsync("entwicklung", imBrowser: false);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var wechsel = seite.Boardwechsel;

        await wechsel.OeffneAsync();
        await wechsel.ZeigtBoardsMitAdressenAsync(("Bau", null));
        await wechsel.SucheAsync("bau");

        if (miSiehtPersonal)
        {
            await wechsel.ZeigtHinweisAsync("2 Treffer angezeigt");
            await wechsel.ZeigtBoardsMitAdressenAsync(("Bau", "entwicklung"), ("bau", "personal"));
        }
        else
        {
            await wechsel.ZeigtHinweisAsync("1 Treffer angezeigt");
            await wechsel.ZeigtBoardsMitAdressenAsync(("Bau", null));
        }
    }

    [Test]
    public async Task Wenn_die_Antwort_noch_aussteht_dann_waehlt_der_vorgemerkte_Pfeil_den_zweiten_Bau()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatZweiBauAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var wechsel = seite.Boardwechsel;
        var anfrage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await wechsel.AntworteAufSucheAsync(async (_, _, route) =>
        {
            anfrage.TrySetResult();
            await freigabe.Task;
            await BoardwechselImBrowser.AntworteMitZweiBauAsync(route);
        });
        try
        {
            await wechsel.OeffneAsync();
            await wechsel.SucheAsync("bau");
            await anfrage.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await wechsel.TasteAsync("ArrowDown");
            freigabe.SetResult();

            await wechsel.ZeigtBoardsMitAdressenAsync(("Bau", "entwicklung"), ("Bau", "personal"));
            await wechsel.AktiveOptionIstGanzSichtbarAsync(1);
            await wechsel.SuchfeldHatFokusAsync();
            await wechsel.TasteAsync("Enter");
            await seite.Boardsicht.AdresseEndetAufAsync("/#/board/personal");
        }
        finally
        {
            freigabe.TrySetResult();
            await wechsel.LoeseAntwortenAsync();
        }
    }
}
