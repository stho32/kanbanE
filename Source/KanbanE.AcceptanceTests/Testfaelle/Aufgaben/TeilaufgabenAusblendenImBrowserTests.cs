using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenAusblendenImBrowserTests
{
    [Test]
    public async Task K1_Wenn_mi_ausblendet_dann_bleiben_Zaehler_und_Lage_je_Aufgabe_ohne_Serveranfrage_erhalten()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "C", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Login, "G", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtAusgeblendetAsync(0);
        await liste.ZaehleFetchAufrufeAsync();

        await liste.SchalteAusblendenAsync();
        await liste.AusblendenIstAsync(true);
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtZeilenAsync("A");
        await liste.ZaehlerZeigtAsync("2/3");
        await liste.ZeigtAusgeblendetAsync(2);
        Assert.That(await liste.FetchAufrufeAsync(), Is.Zero);
        await liste.ZeigtAnsageAsync("");

        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await seite.Aufgabenfenster.IstZuAsync();
        await seite.MeldeAbAsync();
        await fall.MeldeSuperadminImSelbenBrowserAnAsync(seite);
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await liste.ZeigtZeilenAsync("A");
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
        await liste.ZeigtZeilenAsync("G");
        await liste.AusblendenIstAsync(false);
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await liste.ZeigtAusgeblendetAsync(2);
        await liste.BlendeEinAsync();
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtAusgeblendetAsync(0);
        Assert.That(await liste.GespeicherteAusblendlageAsync(), Is.Empty);
    }

    [Test]
    public async Task K1_Wenn_jb_nur_liest_dann_kann_er_auch_mit_Leertaste_alle_Zeilen_ausblenden()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("B");

        await liste.SchalteAusblendenPerLeertasteAsync();
        await liste.AusblendenIstAsync(true);
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtZeilenAsync();
        await liste.ZaehlerZeigtAsync("1/1");
        await liste.ZeigtAusgeblendetAsync(1);
        await liste.HatKeineEingabeAsync();
    }

    [Test]
    public async Task K1_Wenn_mi_den_Schalter_antippt_dann_wechselt_die_Anzeige_in_beide_Richtungen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung));
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("B");

        await liste.TippeAusblendschalterAsync();
        await liste.ZeigtAusgeblendetAsync(1);
        await liste.AusblendschalterHatFokusAsync();
        await liste.TippeAusblendschalterAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.ZeigtAusgeblendetAsync(0);
    }

    [Test]
    public async Task K2_Wenn_die_Lage_unbrauchbar_ist_dann_bleibt_alles_sichtbar_und_bei_Speicherfehler_wirkt_der_Schalter_lokal()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;

        foreach (var roh in new[] { new string('x', 1024 * 1024), "kein json", "{}", "[1,null]", $"[\"{fall.Rechnung}\",\"abc\"]" })
        {
            await liste.SetzeAusblendlageRohAsync(roh);
            await seite.NeuLadenAsync();
            await liste.ZeigtZeilenAsync("B");
            await liste.AusblendenIstAsync(false);
            await liste.SchalteAusblendenAsync();
            await liste.ZeigtAusgeblendetAsync(1);
        }

        var bisher = Enumerable.Range(0, 200).Select(_ => Guid.NewGuid()).ToArray();
        await liste.SetzeAusblendlageRohAsync(JsonSerializer.Serialize(bisher));
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.SchalteAusblendenAsync();
        Assert.That(await liste.GespeicherteAusblendlageAsync(), Is.EqualTo(bisher.Skip(1).Append(fall.Rechnung)));
        await liste.VerweigereAusblendspeicherAsync();
        await liste.BlendeEinAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtAusgeblendetAsync(1);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    private static async Task<string> LegeTeilaufgabeAnAsync(AufgabeLesen fall, Guid aufgabe, string text, bool erledigt = false)
    {
        var mi = await fall.MiAsync();
        var antwort = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, aufgabe, text);
        var kennung = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, text, false, 1));
        if (erledigt)
        {
            var haken = await fall.WennTeilaufgabeGeaendertWirdAsync(mi, aufgabe, kennung, """{"erledigt":true}""");
            AufgabeLesen.DannIstDieTeilaufgabe(haken, 200, text, true, 2);
        }

        return kennung;
    }

    private static async Task WarteAufSchreibungenAsync(Teilaufgabenabschnitt liste, int anzahl)
    {
        await Assert.ThatAsync(() => Task.FromResult(liste.Abgeschlossen), Is.EqualTo(anzahl).After(10000, 50));
    }
}
