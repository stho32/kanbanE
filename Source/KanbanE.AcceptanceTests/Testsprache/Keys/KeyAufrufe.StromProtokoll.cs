using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00107 K13 (I0238, B1062): das Protokoll nennt Zugang und keyId, nie ein Geheimnis.
internal sealed partial class KeyAufrufe
{
    // K13, H1, H2: das Protokoll nennt Zugang und keyId, nie den Namen, den Schlüssel oder den Kopf.
    public async Task DannNenntDasProtokollZugangUndKeyIdAberKeinGeheimnisAsync()
    {
        var mi = await MiAsync();
        var markiert = "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync("markenwort-264", mi), "schluessel");
        var keyId = (await KeyIdAsync("markenwort-264")).ToString();
        using var mitKey = await OeffneStromAsync(markiert, null);
        var mitSitzung = await OeffneStromAsync(null, mi);
        await LiesHerzschlagAsync(mitKey);
        await LiesHerzschlagAsync(mitSitzung);

        await WiderrufeAsync("markenwort-264");
        await LiesBisZumEndeAsync(mitKey);
        mitSitzung.Dispose();

        Assert.That(await _welt.HatDerServerStroemeBeendetAsync(2), Is.True, "beide Ströme sind beendet");
        var zeilen = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("strom.", StringComparison.Ordinal)).ToList();
        var keyZeilen = zeilen.Where(zeile => zeile.Text("zugang") == "key").ToList();
        var sitzungszeilen = zeilen.Where(zeile => zeile.Text("zugang") == "sitzung").ToList();
        Assert.That(keyZeilen.Select(zeile => zeile.Ereignis), Is.EquivalentTo(new[] { "strom.geoeffnet", "strom.beendet" }));
        Assert.That(keyZeilen.Select(zeile => zeile.Text("keyid")?.ToLowerInvariant()), Is.All.EqualTo(keyId.ToLowerInvariant()));
        Assert.That(keyZeilen.Single(zeile => zeile.Ereignis == "strom.beendet").Text("grund"), Is.EqualTo("key"));
        Assert.That(sitzungszeilen.Select(zeile => zeile.Ereignis), Is.EquivalentTo(new[] { "strom.geoeffnet", "strom.beendet" }));
        Assert.That(sitzungszeilen.Select(zeile => zeile.Hat("keyid")), Is.All.False, "ein Sitzungsstrom trägt keine keyId");

        var alleStromzeilen = zeilen.Concat(Instanz.Dateiprotokoll().Where(zeile => zeile.Ereignis.StartsWith("strom.", StringComparison.Ordinal)))
            .Select(zeile => zeile.Roh).ToList();
        Assert.That(alleStromzeilen, Has.Count.GreaterThanOrEqualTo(4));
        foreach (var marke in new[] { "markenwort-264", Schluessel(markiert), "Authorization", "Bearer" })
        {
            Assert.That(alleStromzeilen, Has.None.Contain(marke), $"„{marke}“ steht in keiner Zeile strom.*");
        }
    }
}
