using KanbanE.AcceptanceTests.Testsprache.Start;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Auslieferung;

[TestFixture]
[Category("Akzeptanz")]
[Category("AuslieferungStart")]
public class AuslieferungStartTests
{
    private const string Passwort = "Probe-Geheimnis-42";
    private const string UnerreichbareDatenbank = "Server=127.0.0.1,1;User ID=startprobe;Password=" + Passwort + ";Connect Timeout=2;Connect Retry Count=0";

    [Test]
    public async Task Wenn_der_Port_belegt_ist_dann_wird_der_Start_mit_Portnummer_verweigert()
    {
        using var belegung = Testport.Binde();
        belegung.Lausche();

        var ausgang = await Startfehler.WennKanbanEStartet(UnerreichbareDatenbank, belegung.Nummer);

        ausgang.DannVerweigertKanbanEDenStart(4, $"Port {belegung.Nummer} ");
    }

    [Test]
    public async Task Wenn_die_Datenbank_nicht_erreichbar_ist_dann_wird_der_Start_ohne_das_Passwort_verweigert()
    {
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;
        await using var konfiguration = Testkonfiguration.Schreibe(UnerreichbareDatenbank, "127.0.0.1", port);

        var ausgang = await Startverweigerung.StarteAsync(konfiguration);

        ausgang.DannVerweigertKanbanEDenStart(5, "Datenbank nicht erreichbar: ");
        ausgang.DannBleibtGeheim(Passwort);
        var protokoll = string.Join('\n', Protokollleser.DateiZeilen(konfiguration.Logordner));
        Assert.That(protokoll, Does.Contain("start.verweigert").And.Not.Contain(Passwort));
        Assert.That(FreierPort.IstErreichbar(port), Is.False);
    }
}
