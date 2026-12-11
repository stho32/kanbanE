using System.Text.Json;
using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00088 K11 (F0029, B0862, B0864) über den API-Treiber gegen das echte Programm; Zeilen der Angriffsmatrix I0229 R1–R5 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class TeilaufgabeRueckverweisUeberDieApiTests
{
    [Test]
    public async Task K11_R2_Wenn_mi_die_ausgegliederte_Aufgabe_liest_dann_nennt_ausgegliedertAus_Kennung_Nummer_und_Titel_und_folgt_der_Umbenennung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var neu = AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen");
        var neuId = neu.GetProperty("id").GetString()!;
        Assert.That(neu.ToString(), Does.Not.Contain("Rechnung prüfen"), "die Antwort des Ausgliederns verrät den Titel der Quelle nicht");

        var gelesen = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, neuId));
        var quelle = gelesen.GetProperty("ausgegliedertAus");
        Assert.That(AufgabeLesen.Felder(quelle), Is.EqualTo(new[] { "id", "nummer", "titel" }));
        Assert.That((quelle.GetProperty("id").GetString(), quelle.GetProperty("titel").GetString()), Is.EqualTo((fall.Rechnung.ToString(), "Rechnung prüfen")));
        Assert.That(AufgabeLesen.Felder(quelle.GetProperty("nummer")), Is.EqualTo(new[] { "anzeige", "art", "kreis", "nummer" }), "vier Felder seit #25 (R00100): art kommt zu kreis, nummer, anzeige hinzu");
        Assert.That(quelle.GetProperty("nummer").GetProperty("art").GetString(), Is.EqualTo("eigen"));
        Assert.That(quelle.GetProperty("nummer").GetProperty("anzeige").GetString(), Is.EqualTo("entwicklung#2"));

        var stand = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).GetProperty("version").GetInt32();
        var umbenannt = await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { titel = "Rechnung absichern", version = stand });
        Assert.That(umbenannt.Status, Is.EqualTo(200), umbenannt.Inhalt);
        var danach = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, neuId)).GetProperty("ausgegliedertAus");
        Assert.That(danach.GetProperty("titel").GetString(), Is.EqualTo("Rechnung absichern"), "der Rückverweis folgt der Umbenennung der Quelle");
        var ohne = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        Assert.That(ohne.TryGetProperty("ausgegliedertAus", out _), Is.False, "eine nie ausgegliederte Aufgabe hat das Feld nicht");
    }

    [Test]
    public async Task R1_R3_Wenn_der_Leser_kein_Board_der_Quelle_sieht_dann_gleicht_die_Antwort_byte_fuer_byte_der_einer_nie_ausgegliederten_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var neu = AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen");
        var neuId = Guid.Parse(neu.GetProperty("id").GetString()!);
        var kontrolle = JsonDocument.Parse((await fall.WennEinClientAnlegtAsync(mi, "B")).Inhalt).RootElement.GetProperty("id").GetGuid();
        Assert.That(AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(jb, neuId.ToString())).TryGetProperty("ausgegliedertAus", out _), Is.True, "Positivkontrolle: jb sieht Entwicklung und damit die Quelle");
        await fall.GegebenDieAufgabeIstVomBoardGenommenAsync(fall.Rechnung, "entwicklung");

        var ohneSicht = await fall.WennGelesenWirdAsync(jb, neuId.ToString());
        var nieAusgegliedert = await fall.WennGelesenWirdAsync(jb, kontrolle.ToString());

        Assert.That(AufgabeLesen.DannIstGelesen(ohneSicht).TryGetProperty("ausgegliedertAus", out _), Is.False, "das Feld fehlt");
        Assert.That(Gleichgemacht(ohneSicht.Inhalt, neuId.ToString()), Is.EqualTo(Gleichgemacht(nieAusgegliedert.Inhalt, kontrolle.ToString())),
            "bis auf Kennung und Nummer byte-gleich zu einer nie ausgegliederten Aufgabe mit denselben Feldern");
        Assert.That(ohneSicht.Inhalt, Does.Not.Contain("Rechnung prüfen").And.Not.Contain(fall.Rechnung.ToString()), "weder Titel noch Kennung der Quelle");
        Assert.That(AufgabeLesen.VergleichbareKopfzeilen(ohneSicht).Where(zeile => !zeile.StartsWith("content-length", StringComparison.Ordinal)),
            Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(nieAusgegliedert).Where(zeile => !zeile.StartsWith("content-length", StringComparison.Ordinal))));
        var board = await fall.WennDasBoardGelesenWirdAsync(jb, "entwicklung");
        Assert.That(board.Inhalt, Does.Not.Contain("ausgegliedertAus"), "die Boardsicht trägt den Rückverweis nie");
    }

    [Test]
    public async Task R4_Wenn_ein_Client_ausgegliedertAus_sendet_dann_setzt_kein_Weg_einen_Rueckverweis()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var neu = AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen");
        var neuId = neu.GetProperty("id").GetString()!;
        var fremdeQuelle = fall.Login.ToString();

        var angelegt = await fall.WennRohAngelegtWirdAsync(mi, $"{{\"titel\":\"Frei\",\"board\":\"entwicklung\",\"ausgegliedertAus\":{{\"id\":\"{fremdeQuelle}\"}},\"quelle\":\"{fremdeQuelle}\"}}");
        var geschrieben = await fall.WennRohGesendetWirdAsync(mi, Guid.Parse(neuId), $"{{\"version\":1,\"ausgegliedertAus\":{{\"id\":\"{fremdeQuelle}\"}},\"quelle\":\"{fremdeQuelle}\"}}");

        if (angelegt.Status == 201)
        {
            var frei = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("id").GetString()!;
            Assert.That(AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, frei)).TryGetProperty("ausgegliedertAus", out _), Is.False);
        }

        Assert.That(geschrieben.Status, Is.AnyOf(200, 400));
        var danach = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, neuId)).GetProperty("ausgegliedertAus");
        Assert.That(danach.GetProperty("id").GetString(), Is.EqualTo(fall.Rechnung.ToString()), "der Rückverweis führt nie auf eine Aufgabe, die der Schreiber nicht ausgegliedert hat");
    }

    private static string Gleichgemacht(string antwort, string kennung)
    {
        var knoten = JsonNode.Parse(antwort)!.AsObject();
        knoten.Remove("id");
        knoten.Remove("nummer");
        return knoten.ToJsonString().Replace(kennung, "K", StringComparison.Ordinal);
    }

    private static string Kennung(Apiantwort antwort) =>
        AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("text").GetString()!, false, 1));
}
