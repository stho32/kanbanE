using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00061 K2 und K4 (B0690): Aufgabentitel und Labels folgen der einen Einzeilerregel, beim Anlegen und beim Ändern.
[TestFixture]
[Category("Akzeptanz")]
public sealed class EinzeilerregelAufgabenTests
{
    private const string ZuErledigen = "Zu erledigen";

    [TestCase(" \u3164Termin abstimmen\u3164 ", "Termin abstimmen")]
    [TestCase("\u2801\u2800\u2803 Blindenschrift", "\u2801\u2800\u2803 Blindenschrift")]
    public async Task Wenn_mi_einen_Titel_mit_Fuellzeichen_anlegt_dann_bleiben_sie_nur_in_der_Mitte(string titel, string speicherform)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var koerper = JsonSerializer.Serialize(new { titel, board = "entwicklung" });

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(mi, koerper);

        var angelegt = AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#1", speicherform, ZuErledigen);

        // Rücklesen der neu vergebenen Kennung aus der Einzelsicht: gespeichert ist die Speicherform, nicht nur die Antwort darauf.
        var gelesen = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/aufgaben/" + angelegt.Id, Cookie: mi));
        Assert.That(gelesen.Status, Is.EqualTo(200), gelesen.Inhalt);
        using var dokument = JsonDocument.Parse(gelesen.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("titel").GetString(), Is.EqualTo(speicherform));
    }

    [Test]
    public async Task Wenn_mi_eine_Aufgabe_mit_LRM_oder_Nullbreite_anlegt_dann_400_titel_ungueltig_und_eine_Emoji_Folge_mit_ZWJ_entsteht_unveraendert()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var bestand = await fall.BestandAsync();

        var mitLrm = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"Login\u200ereparieren","board":"entwicklung"}""");
        var mitNullbreite = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"Login\u200b","board":"entwicklung"}""");
        var mitRlm = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"Login\u200f","board":"entwicklung"}""");

        AufgabeAnlegen.DannWurdeAbgewiesen(mitLrm, 400, "titel.ungueltig");
        AufgabeAnlegen.DannWurdeAbgewiesen(mitNullbreite, 400, "titel.ungueltig");
        AufgabeAnlegen.DannWurdeAbgewiesen(mitRlm, 400, "titel.ungueltig");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand));
        var familie = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"\ud83d\udc68\u200d\ud83d\udc69 Familienansicht","board":"entwicklung"}""");
        AufgabeAnlegen.DannIstAngelegt(familie, "entwicklung#1", "\U0001F468\u200D\U0001F469 Familienansicht", ZuErledigen);
    }

    // Offene Frage aus dem Security-Review #208, PO E1: Nichtzeichen (auch U+10FFFF) sind in einzeiligen Feldern erlaubt.
    [Test]
    public async Task Wenn_mi_einen_Titel_mit_dem_Nichtzeichen_U_10FFFF_anlegt_dann_entsteht_die_Aufgabe_mit_genau_diesem_Titel()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"a\udbff\udfff","board":"entwicklung"}""");

        AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#1", "a\U0010FFFF", ZuErledigen);
    }

    [Test]
    public async Task Wenn_mi_Titel_oder_Label_mit_LRM_RLM_oder_Nullbreite_aendert_dann_400_mit_dem_Feldcode_und_die_Aufgabe_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var faelle = new (string Koerper, string Code)[]
        {
            ("""{"titel":"Login\u200ereparieren"}""", "titel.ungueltig"),
            ("""{"titel":"Login\u200b"}""", "titel.ungueltig"),
            ("""{"labels":["ui\u200f"]}""", "labels.ungueltig"),
            ("""{"labels":["ok","\u200dui"]}""", "labels.ungueltig"),
            ("""{"labels":["ui\t"]}""", "labels.ungueltig")
        };

        foreach (var (koerper, code) in faelle)
        {
            var antwort = await fall.WennRohGesendetWirdAsync(mi, fall.Login, koerper);
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, $"{{\"fehler\":\"{code}\"}}")), koerper);
        }

        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo("1|Login reparieren|<keine>|<keine>|<keine>|0"));
        var probe = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = "Probe", labels = new[] { "Probe" }, version = 1 });
        AufgabeLesen.DannStehenDieFelder(probe, "Probe", null, ["Probe"], null, 2);
    }

    // Muss 1 des Security-Reviews #193: U+FFFE im Titel oder Label führt nicht zu 500, sondern wird angenommen (PO E1).
    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_mi_das_Nichtzeichen_U_FFFE_in_Titel_oder_Label_sendet_dann_201_oder_200_in_NFC_und_nur_das_Nichtzeichen_allein_ist_400(bool alsEscape)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var marke = alsEscape ? "\\ufffe" : ((char)0xFFFE).ToString();
        var nichtzeichen = ((char)0xFFFE).ToString();
        (string Gesendet, string Erwartet)[] faelle =
        [
            ("a" + marke, "a" + nichtzeichen),
            (marke + "Alpha", nichtzeichen + "Alpha"),
            ("Cafe\\u0301" + marke, "Caf\u00E9" + nichtzeichen)
        ];

        var titel = new List<string>();
        var labels = new List<string>();
        foreach (var (gesendet, erwartet) in faelle)
        {
            var neu = await fall.WennRohGesendetWirdAsync(mi, fall.Login, $$"""{"titel":"{{gesendet}}"}""");
            Assert.That(neu.Status, Is.EqualTo(200), neu.Inhalt);
            titel.Add(JsonDocument.Parse(neu.Inhalt).RootElement.GetProperty("titel").GetString()!);
            var etikett = await fall.WennRohGesendetWirdAsync(mi, fall.Login, $$"""{"labels":["{{gesendet}}"]}""");
            Assert.That(etikett.Status, Is.EqualTo(200), etikett.Inhalt);
            labels.Add(JsonDocument.Parse(etikett.Inhalt).RootElement.GetProperty("labels")[0].GetString()!);
            Assert.That(erwartet, Is.Not.Empty);
        }

        Assert.That(titel, Is.EqualTo(faelle.Select(f => f.Erwartet)));
        Assert.That(labels, Is.EqualTo(faelle.Select(f => f.Erwartet)));
        var allein = await fall.WennRohGesendetWirdAsync(mi, fall.Login, $$"""{"titel":"{{marke}}"}""");
        Assert.That((allein.Status, allein.Inhalt), Is.EqualTo((400, "{\"fehler\":\"titel.ungueltig\"}")));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_mi_eine_Aufgabe_mit_dem_Nichtzeichen_U_FFFE_im_Titel_anlegt_dann_entsteht_sie_in_NFC(bool alsEscape)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var marke = alsEscape ? "\\ufffe" : ((char)0xFFFE).ToString();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(mi, $$"""{"titel":"Cafe\u0301{{marke}}","board":"entwicklung"}""");

        AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#1", "Caf\u00E9" + (char)0xFFFE, ZuErledigen);
    }
}
