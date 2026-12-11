using KanbanE.AcceptanceTests.Testsprache.Agenten;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K5 (I0032, F0063, B1110), Matrix G1, G3, C10: der Kopfwert steht in keiner Protokollzeile, die Abweisung steht mit ihrem Code, die handelnde Person als Id;
// ein ungültiger Kopf wird vor dem Ereignisstrom abgewiesen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentProtokollTests
{
    [Test]
    public async Task G1_Wenn_ein_Kopf_mit_Marke_gesendet_wird_dann_steht_die_Marke_in_keiner_Zeile_und_die_Abweisung_mit_ihrem_Code()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var marken = new[] { "zzmarke1", "ZZMARKE2", "zzmarke3,x", "zzmarke4" + new string('x', 4000) };

        foreach (var marke in marken)
        {
            var antwort = await fall.WerAsync(marke);
            Assert.That(antwort.Status, Is.GreaterThanOrEqualTo(400), marke[..8]);
        }

        var konsole = fall.Keys.Instanz.Konsolenausgabe();
        var datei = fall.Keys.Instanz.Dateiprotokoll();
        Assert.That(konsole, Has.None.Contains("zzmarke").IgnoreCase, "Konsole");
        Assert.That(datei.Select(zeile => zeile.Roh), Has.None.Contains("zzmarke").IgnoreCase, "Protokolldatei");
        var abweisungen = fall.Keys.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => zeile.Text("grund")).ToList();
        Assert.That(abweisungen, Has.Count.GreaterThanOrEqualTo(2), "Positivkontrolle: die Abweisungen stehen im Protokoll");
        Assert.That(abweisungen, Has.Member("wer.unbekannt").And.Member("wer.ungueltig"));
    }

    [Test]
    public async Task G3_Wenn_entw_ueber_den_Key_ruft_dann_traegt_die_Antwortzeile_die_Person_als_Id()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var entw = await fall.PersonIdAsync("entw");
        var mi = await fall.PersonIdAsync("mi");

        await fall.WerAsync("entw");
        await fall.WerAsync();

        var zeilen = fall.Keys.Instanz.Dateiprotokoll().Where(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("pfad") == "/api/wer" && zeile.Hat("handelnde"))
            .Select(zeile => zeile.Zahl("handelnde")).ToList();
        Assert.That(zeilen, Is.EqualTo(new int?[] { entw, mi }), "erst als entw, dann ohne Kopf als mi; nie Kürzel oder Name");
    }

    [Test]
    public async Task C10_Wenn_der_Ereignisstrom_mit_ungueltigem_Kopf_gerufen_wird_dann_kommt_die_Abweisung_statt_eines_Stroms()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var erwartet = new[] { ("xyz", 403, "wer.unbekannt"), ("jb", 403, "wer.keine-vertretung"), ("ENTW", 400, "wer.ungueltig"), ("zz", 403, "wer.stillgelegt") };

        foreach (var (kopf, status, code) in erwartet)
        {
            var antwort = await fall.Keys.Instanz.SendeRohMitMethodeAsync("GET", "/api/ereignisse?board=entwicklung",
                [$"Authorization: {fall.Factory}", $"{AlsAgent.Kopf}: {kopf}", "Accept: text/event-stream"]);

            Assert.That(antwort.Status, Is.EqualTo(status), kopf);
            Assert.That(System.Text.Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo($"{{\"fehler\":\"{code}\"}}"), kopf);
        }
    }
}
