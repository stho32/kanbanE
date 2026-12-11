using System.Collections.Immutable;
using System.Text;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Matrix H5: die Anwendung bietet h2 an HTTPS an (ALPN, Kestrel-Standard); der Parser des Ziels ist derselbe, die Probe belegt es mit Rohrahmen.
internal sealed partial class FalscheMethode
{
    private static readonly ImmutableArray<string> KeinePunktsegmenteUeberH2 =
        ["...", "..;", "%252e%252e", "%2e%2e%2f", "//", "%2%65%2e", ".a", "a..", "..%3f", "a.b"];

    public async Task DannWeistH2DieselbenFormenAbWieHttp1Async()
    {
        var vorher = await ZustandAsync();
        var adresse = new Uri(Instanz.Adresse);
        var befunde = new List<string>();
        var ziele = new List<(string Methode, string Pfad)> { ("GET", "/x/%2e%2e/api/boards/entwicklung"), ("GET", "/.."), ("GET", Spaltenweg + "%2e%2e?x=1") };
        ziele.AddRange(Punktformen.Select(form => ("GET", Spaltenweg + form)));
        ziele.AddRange(Punktformen.Select(form => ("DELETE", Spaltenweg + form)));
        foreach (var (methode, pfad) in ziele.OrderBy(ziel => ziel.Methode == "DELETE"))
        {
            var antwort = await Instanz.SendeHttp2RohAsync(adresse, methode, pfad);
            var istRichtig = antwort.Status == 400 && antwort.Koerper == PfadUngueltig;
            if (!istRichtig)
            {
                befunde.Add($"h2 {methode} {pfad}: {antwort.Status} {antwort.Koerper}");
            }
        }

        var mi = await MiAsync();
        foreach (var form in KeinePunktsegmenteUeberH2)
        {
            var h1 = await RufeRohAsync("GET", "/" + form, mi);
            var h2 = await Instanz.SendeHttp2RohAsync(adresse, "GET", "/" + form);
            var hatKoerperZumVergleich = h1.Status is 400 or 404;
            var istGleich = h1.Status == h2.Status && (!hatKoerperZumVergleich || Encoding.UTF8.GetString(h1.Koerper) == h2.Koerper);
            if (!istGleich)
            {
                befunde.Add($"GET /{form}: HTTP/1.1 {h1.Status}, h2 {h2.Status}");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
    }
}
