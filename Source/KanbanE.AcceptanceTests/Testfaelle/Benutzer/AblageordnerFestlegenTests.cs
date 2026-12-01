using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

public sealed class AblageordnerFestlegenTests
{
    [Test]
    public async Task EinVorhandenerOrdnerSchliesstDieEinrichtungAb()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var (cookie, ordner) = await EingerichteteInstanz.RichteEinAsync(einrichtung.Instanz);

        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("abgeschlossen"));
        Assert.That((await einrichtung.WennEinClientRuftAsync("GET", "/api/boards", cookie)).Status, Is.EqualTo(200));
        Assert.That(Directory.GetFileSystemEntries(ordner), Is.Empty);
        Assert.That(einrichtung.Konsolenprotokoll().Count(zeile =>
            zeile.Ereignis == "einrichtung.ablage-festgelegt" && zeile.Text("ordner") == ordner), Is.EqualTo(1));
    }

    [Test]
    public async Task OhneVermerkBleibtDerBetriebGesperrt()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);

        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        var boards = await einrichtung.WennEinClientRuftAsync("GET", "/api/boards", cookie);
        Assert.That(boards.Status, Is.EqualTo(409));
        Assert.That(SuperadminFestlegen.FehlercodeAus(boards), Is.EqualTo("einrichtung.ablage-fehlt"));
        Assert.That((await einrichtung.WerBinIchAsync(cookie)).Status, Is.EqualTo(200));
    }

    [Test]
    public async Task FehlausgaengeLassenDenSchrittOffen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);
        var testordner = einrichtung.Instanz.NeuerAblageordner();
        var datei = Path.Combine(testordner, "datei.txt");
        await File.WriteAllTextAsync(datei, "Bestand");
        foreach (var (pfad, fehler) in new[]
        {
            ("ablage/relativ", "ablage.pfad-ungueltig"),
            (Path.Combine(testordner, "fehlt"), "ablage.nicht-vorhanden"),
            (datei, "ablage.kein-ordner"),
            (einrichtung.Instanz.Logordner, "ablage.nicht-erlaubt")
        })
        {
            var antwort = await EingerichteteInstanz.SendeAblageAsync(einrichtung.Instanz, pfad, cookie);
            Assert.That(antwort.Status, Is.EqualTo(400));
            Assert.That(SuperadminFestlegen.FehlercodeAus(antwort), Is.EqualTo(fehler));
            Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        }

        var erfolg = await EingerichteteInstanz.SendeAblageAsync(einrichtung.Instanz, testordner, cookie);
        Assert.That(erfolg.Status, Is.EqualTo(200));
        using var inhalt = JsonDocument.Parse(erfolg.Inhalt);
        Assert.That(inhalt.RootElement.GetProperty("pfad").GetString(), Is.EqualTo(testordner));
        Assert.That(await File.ReadAllTextAsync(datei), Is.EqualTo("Bestand"));
    }
}
