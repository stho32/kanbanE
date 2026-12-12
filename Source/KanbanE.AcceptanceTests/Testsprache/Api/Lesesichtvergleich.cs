using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Eine Instanz für die beiden Lesesichten vor und nach den abgewiesenen Anfragen.
internal sealed class Lesesichtvergleich
{
    private DateTimeOffset? _letzteProbe;
    private DateTimeOffset? _vergleichsbeginn;

    internal void Erfasse(List<string> sicht, string pfad, Apiantwort erste, Apiantwort zweite,
        DateTimeOffset beginn, DateTimeOffset ende)
    {
        if (pfad == AblageApi.Pfad)
        {
            Assert.That(zweite.Status, Is.EqualTo(erste.Status), pfad);
            var vorher = Ablageinhalt(erste, beginn, ende);
            var nachher = Ablageinhalt(zweite, beginn, ende);
            Assert.That(nachher, Is.EqualTo(vorher), pfad);
            sicht.Add($"{pfad} {erste.Status} {vorher}");
            return;
        }

        var istStabil = erste.Status == zweite.Status && erste.Inhalt == zweite.Inhalt;
        if (istStabil)
        {
            sicht.Add($"{pfad} {erste.Status} {erste.Inhalt}");
        }
    }

    private string Ablageinhalt(Apiantwort antwort, DateTimeOffset beginn, DateTimeOffset ende)
    {
        if (antwort.Status != 200)
        {
            return antwort.Inhalt;
        }

        // R00041: Auch die Instanzgesundheit kann zwischen den Lesesichten die Probe erneuern.
        _vergleichsbeginn ??= beginn;
        var ablage = JsonNode.Parse(antwort.Inhalt)!.AsObject();
        var zeit = ablage["geprueftAm"]!.GetValue<DateTimeOffset>();
        Assert.That(zeit, Is.LessThanOrEqualTo(ende));
        if (_letzteProbe is { } letzte && zeit != letzte)
        {
            Assert.That(zeit - letzte, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(60)));
            Assert.That(zeit, Is.GreaterThanOrEqualTo(_vergleichsbeginn.Value));
        }

        _letzteProbe = zeit;
        ablage.Remove("geprueftAm");
        return ablage.ToJsonString();
    }
}
