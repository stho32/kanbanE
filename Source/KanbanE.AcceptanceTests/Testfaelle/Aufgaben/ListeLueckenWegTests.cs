using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00171 (Angriffsmatrix I0096 A8, B4, C4): die Wer-Kopf-Fehler, das archivierte und das gelöschte Board und der langsame Körper am Weg POST /api/aufgaben/mehrere.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ListeLueckenWegTests
{
    private const string Pfad = "/api/aufgaben/mehrere";

    [Test]
    public async Task A8_Wenn_der_Wer_Kopf_falsch_ist_dann_antwortet_die_Liste_wie_der_Einzelweg_vor_Recht_und_Koerper_und_nichts_entsteht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.Keys.ZustandAsync();
        var board = fall.Keys.Entwicklung.Slug;
        var gueltig = KeyAufrufe.Koerper(new { board, aufgaben = new[] { "Liste" } });
        var ungueltig = KeyAufrufe.Koerper(new { board, aufgaben = new[] { "" } });
        string[][] koepfe = [["nobody"], ["jb"], ["xyz"], ["entw", "nobody"], ["entw", "entw"], ["ENTW"], ["en tw"]];

        foreach (var kopf in koepfe)
        {
            var beschreibung = string.Join(" + ", kopf);
            var einzel = await fall.LegeAufgabeAnAsync("Nie", kopf);
            var mitGueltig = await fall.RufeAsync("POST", Pfad, gueltig, kopf);
            var mitUngueltig = await fall.RufeAsync("POST", Pfad, ungueltig, kopf);

            Assert.That(einzel.Status, Is.GreaterThanOrEqualTo(400), $"{beschreibung}: der Einzelweg weist ab: {einzel.Inhalt}");
            Assert.That((mitGueltig.Status, mitGueltig.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), $"{beschreibung}: gültiger Körper byte-gleich dem Einzelweg");
            Assert.That((mitUngueltig.Status, mitUngueltig.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), $"{beschreibung}: der Kopf geht dem Körper vor");
        }

        var ohneKopf = await fall.RufeAsync("POST", Pfad, gueltig);
        Assert.That(ohneKopf.Status, Is.EqualTo(201), "Kontrolle: ohne Kopf gelingt die Liste " + ohneKopf.Inhalt);
        var gezaehlt = await fall.Keys.ZustandAsync();
        Assert.That(gezaehlt, Is.Not.EqualTo(vorher), "nur die Kontrolle ohne Kopf hat etwas angelegt");
    }

    [TestCase("archiviert")]
    [TestCase("geloescht")]
    public async Task B4_Wenn_das_Board_archiviert_oder_geloescht_ist_dann_antwortet_die_Liste_wie_der_Einzelweg_und_nichts_entsteht(string zustand)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var sql = zustand == "archiviert"
            ? "UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = (SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi') WHERE Slug = N'entwicklung';"
            : "UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug = N'entwicklung';";
        await Superadminzugang.FuehreAusAsync(fall.Verbindung, sql);
        var vorher = await fall.AufgabenGesamtAsync();

        var einzel = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(mi, "Nie");
        var liste = await fall.WennEineListeGesendetWirdAsync(mi, AufgabeLesen.Liste("entwicklung", "A", "B"));

        Assert.That(einzel.Status, Is.GreaterThanOrEqualTo(400), einzel.Inhalt);
        Assert.That((liste.Status, liste.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), "dieselbe Antwort wie am Einzelweg auf dasselbe Board");
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher), "nichts auf dem Board");
    }

    [Test]
    public async Task C4_Wenn_der_Koerper_ueber_HTTP_1_1_troepfelt_dann_408_zu_langsam_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var lieferung = Koerpertransport.MitInhaltslaenge(AufgabeLesen.Listenpfad, mi, "{\"board\":\"entwicklung\",\"aufgaben\":[\"A\"", 100_000, 1, "POST");

        var antwort = await fall.Instanz.LiefereKoerperAsync(lieferung);

        Assert.That(antwort.Status, Is.EqualTo(408), antwort.RohAntwort);
        Assert.That(antwort.Koerper.Trim(), Is.EqualTo("""{"fehler":"anfrage.zu-langsam"}"""));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task C4_Wenn_der_Koerper_ueber_HTTP_2_troepfelt_dann_408_zu_langsam_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var koerper = Encoding.UTF8.GetBytes(new string(' ', 16_000) + AufgabeLesen.Liste("entwicklung", "A"));

        var status = await fall.Instanz.SendeHttp2TroepfelndAsync(Pfad, koerper, 60, 100, 0, budgetInSekunden: 40, cookie: mi);

        Assert.That(status, Is.EqualTo(408), "408 zu langsam binnen der Frist");
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }
}
