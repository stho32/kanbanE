using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.BL.Tests.Wege;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung
{
    private const string Fangweg = "/api/{**rest}";

    // R00119 / I0245: jede Stelle `{…}` in jedem Weg von GET /api/endpunkte (außer dem Fangweg) hat eine Zeile der Tabelle der Pfadwertregeln;
    // eine neue Stelle ohne Regel macht den Test rot und nennt Weg und Parameter.
    public async Task PruefeJederPfadparameterHatEineRegelAsync()
    {
        var wurzel = await _api.WeglisteWurzelAsync();
        var pfade = wurzel.GetProperty("endpunkte").EnumerateArray().Select(weg => weg.GetProperty("pfad").GetString()!)
            .Where(pfad => pfad != Fangweg).Distinct().ToArray();
        var paare = pfade.SelectMany(StellenImWeg).ToArray();
        var ohneRegel = paare.Where(paar => !Pfadwertregeln.Zeilen.Any(zeile => zeile.Wegteil == paar.Wegteil))
            .Select(paar => $"{paar.Pfad}: {paar.Parameter}");

        Assert.That(pfade, Has.None.Contain("{**"), $"außer dem Fangweg {Fangweg} hat kein Weg einen Restparameter");
        Assert.That(paare, Is.Not.Empty, "Positivkontrolle: die Liste hat Pfadparameter");
        Assert.That(paare.Length, Is.EqualTo(pfade.Sum(pfad => Regex.Count(pfad, @"\{"))), "jeder Parameter der Liste ist gezählt");
        Assert.That(ohneRegel, Is.Empty, "Pfadparameter ohne Zeile in der Tabelle der Pfadwertregeln:\n" + string.Join('\n', ohneRegel));
        var ungenutzt = Pfadwertregeln.Zeilen.Where(zeile => !paare.Any(paar => paar.Wegteil == zeile.Wegteil)).Select(zeile => zeile.Wegteil);
        Assert.That(ungenutzt, Is.Empty, "Zeilen der Tabelle ohne Weg in der Liste:\n" + string.Join('\n', ungenutzt));
        TestContext.Out.WriteLine($"{paare.Length} Pfadparameter in {pfade.Length} Wegen, jeder mit einer Regel.");
    }

    private static IEnumerable<(string Pfad, string Parameter, string Wegteil)> StellenImWeg(string pfad)
    {
        foreach (Match treffer in Regex.Matches(pfad, @"\{(?<name>[a-z]+)(:[a-z]+)?\}"))
        {
            var wegteil = Regex.Replace(pfad[..(treffer.Index + treffer.Length)], @"\{([a-z]+):[a-z]+\}", "{$1}");
            yield return (pfad, "{" + treffer.Groups["name"].Value + "}", wegteil);
        }
    }
}
