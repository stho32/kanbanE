using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00107 K1 (I0238, B1061): Key und Sitzung bekommen dieselben Rahmen.
internal sealed partial class KeyAufrufe
{
    // K1, C7: Key- und Sitzungsstrom bekommen Feld für Feld dieselben Rahmen; was für mi unsichtbar ist, kommt bei keinem an.
    public async Task DannBekommenKeyUndSitzungDieselbenRahmenAsync()
    {
        var mi = await MiAsync();
        using var mitKey = await OeffneStromAsync(Factory, null);
        using var mitSitzung = await OeffneStromAsync(null, mi);
        Assert.That(mitKey.IstOffen && mitSitzung.IstOffen, Is.True, "beide Ströme sind offen");
        Assert.That(mitKey.Kopfzeilen, Has.None.StartWith("set-cookie"));

        var info = await _welt.WennInfoGesetztWirdAsync(Superadmin, """{"text":"Abschnitt für den Agenten"}""");
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        var infoAmKey = await LiesEreignisAsync(mitKey);
        var infoAnDerSitzung = await LiesEreignisAsync(mitSitzung);
        Assert.That(infoAmKey.Art, Is.EqualTo("info.geaendert"));
        Assert.That(infoAmKey, Is.EqualTo(infoAnDerSitzung));
        PruefeWeckruf(infoAmKey.Daten, "info.geaendert");

        var anlage = await new AufgabeApi(Instanz).LegeAnAsync(mi, "Karte für den Strom", AufgabeAnlegen.Board, spalte: Entwicklung.Spalte);
        Assert.That(anlage.Status, Is.EqualTo(201), anlage.Inhalt);
        var anlageAmKey = await LiesEreignisAsync(mitKey);
        Assert.That(anlageAmKey, Is.EqualTo(await LiesEreignisAsync(mitSitzung)));
        PruefeWeckruf(anlageAmKey.Daten, anlageAmKey.Art);

        var fremd = await _welt.WennInfoGesetztWirdAsync(Superadmin, """{"text":"Nur Personal"}""", Personal);
        Assert.That(fremd.Status, Is.EqualTo(200), fremd.Inhalt);
        foreach (var strom in new[] { mitKey, mitSitzung })
        {
            await LiesHerzschlagAsync(strom);
            await LiesHerzschlagAsync(strom);
        }
    }
}
