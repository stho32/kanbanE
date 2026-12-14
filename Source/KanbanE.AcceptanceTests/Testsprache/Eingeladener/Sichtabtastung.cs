using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;

namespace KanbanE.AcceptanceTests.Testsprache.Eingeladener;

// Angriffsmatrix I0089 Teil U: die Oberfläche bietet dem Eingeladenen auf keiner der zehn Sichten eine Aktion zum Ändern an. Beobachtet wird, was der Server
// zu sehen bekommt, nicht ein Selektor: der Abtaster bedient alles, was sichtbar ist, und zählt die schreibenden Aufrufe.
internal sealed class Sichtabtastung(Eingeladenenwelt welt)
{
    private static readonly ImmutableArray<string> BegleitaufrufeJeder =
    [
        @"^POST /api/boards/[^/]+/benutzt$", @"^PATCH /api/wer/vorlieben$", @"^(POST|DELETE) /api/sitzung$"
    ];

    private static readonly ImmutableArray<string> ErlaubteAufrufeDesEingeladenen = [.. BegleitaufrufeJeder, @"^POST /api/boards$"];

    private static readonly (string Name, Func<Wegziel, string> Adresse)[] Sichten =
    [
        ("Board", ziel => $"/#/board/{ziel.Slug}"),
        ("Aufgabenfenster", ziel => $"/#/board/{ziel.Slug}/aufgabe/{ziel.Aufgabe}"),
        ("Boardübersicht aktiv", _ => "/#/boards"),
        ("Boardübersicht archiviert", _ => "/#/archiv"),
        ("Einrichten Allgemein", ziel => $"/#/board/{ziel.Slug}/allgemein"),
        ("Einrichten Spalten", ziel => $"/#/board/{ziel.Slug}/spalten"),
        ("Einrichten Rechte", ziel => $"/#/board/{ziel.Slug}/rechte"),
        ("Einrichten Klassen", ziel => $"/#/board/{ziel.Slug}/klassen"),
        ("Einrichten Termine", ziel => $"/#/board/{ziel.Slug}/termine"),
        ("Einrichten Berichte", ziel => $"/#/board/{ziel.Slug}/berichte")
    ];

    public async Task PruefeEingeladenenAufAllenSichtenAsync()
    {
        var ziel = await BereiteZielAsync();
        await using var seite = await welt.Welt.GegebenJbImBrowserAufBoardAsync(ziel.Slug);
        var abtaster = await Sichtabtaster.BereiteAsync(seite.Seite, ErlaubteAufrufeDesEingeladenen);
        var befunde = new List<Sichtbefund>();
        foreach (var (name, adresse) in Sichten)
        {
            befunde.Add(await abtaster.TasteAbAsync(name, () => seite.Seite.GotoAsync(seite.Basisadresse + adresse(ziel)), false));
        }

        Melde("jb", befunde);
        Assert.That(befunde, Has.Count.EqualTo(10), "zehn Sichten");
        Assert.That(befunde.Where(befund => befund.BedienteElemente == 0).Select(befund => befund.Sicht), Is.Empty, "auf jeder Sicht wurde mindestens ein Element bedient");
        Assert.That(befunde.SelectMany(befund => befund.Schreibaufrufe.Select(aufruf => $"{befund.Sicht}: {aufruf}")), Is.Empty,
            "der Eingeladene löst auf keiner Sicht einen schreibenden Aufruf aus");
    }

    public async Task PruefePositivkontrolleAlsAdministratorinAsync()
    {
        var befunde = new List<Sichtbefund>();
        foreach (var (name, adresse) in Sichten)
        {
            var ziel = await BereiteZielAsync();
            await using var seite = await welt.Welt.GegebenMiImBrowserAufBoardAsync(ziel.Slug);
            var istArchivsicht = name == "Boardübersicht archiviert";
            if (istArchivsicht)
            {
                await ziel.ReicheAsync("PUT", $"/api/boards/{ziel.Slug}/archivierung", null);
            }

            var abtaster = await Sichtabtaster.BereiteAsync(seite.Seite, BegleitaufrufeJeder);
            befunde.Add(await abtaster.TasteAbAsync(name, () => seite.Seite.GotoAsync(seite.Basisadresse + adresse(ziel)), true));
        }

        Melde("mi", befunde);
        var ohneSchreibaufruf = befunde.Where(befund => befund.Schreibaufrufe.Count == 0).Select(befund => befund.Sicht);
        Assert.That(ohneSchreibaufruf, Is.Empty, "die Administratorin löst auf jeder Sicht mindestens einen schreibenden Aufruf aus");
    }

    public async Task PruefeAbtasterAnDerProbesichtAsync()
    {
        await using var seite = await welt.Welt.GegebenMiImBrowserAufEntwicklungAsync();
        var kontext = seite.Seite.Context;
        await kontext.RouteAsync("**/api/probe", route => route.FulfillAsync(new RouteFulfillOptions { Status = 201, ContentType = Json, Body = "{}" }));
        await kontext.RouteAsync("**/probe/mit", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = ProbeSeite(false) }));
        await kontext.RouteAsync("**/probe/ohne", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = ProbeSeite(true) }));
        var abtaster = await Sichtabtaster.BereiteAsync(seite.Seite, []);

        var sichtbar = await abtaster.TasteAbAsync("Probe mit Knopf", () => seite.Seite.GotoAsync(seite.Basisadresse + "/probe/mit"), false);
        var versteckt = await abtaster.TasteAbAsync("Probe ohne Knopf", () => seite.Seite.GotoAsync(seite.Basisadresse + "/probe/ohne"), false);

        Assert.That(sichtbar.Schreibaufrufe, Has.Count.EqualTo(1), "ein sichtbarer Knopf löst genau einen schreibenden Aufruf aus");
        Assert.That(versteckt.Schreibaufrufe, Is.Empty, "ein versteckter Knopf wird nicht bedient");
    }

    private static string ProbeSeite(bool versteckt)
    {
        var attribut = "";
        if (versteckt)
        {
            attribut = " hidden";
        }

        return $"<!DOCTYPE html><html><body><button type=\"button\"{attribut} onclick=\"fetch('/api/probe', {{ method: 'POST' }})\">Ändern</button></body></html>";
    }

    private async Task<Wegziel> BereiteZielAsync()
    {
        var ziel = await welt.NeuesZielAsync();
        await ziel.ReicheAsync("POST", ziel.Aufgabenpfad + "/kommentare", Koerper(new { text = "Ein Kommentar" }));
        await ziel.LegeTeilaufgabeAnAsync("Eine Teilaufgabe");
        await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + "/zustaendige/mi", null);
        await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + $"/herkunft/{Anwendung}:probe", null);
        await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + $"/signale/{Signal}", null);
        await ziel.ReicheAsync("PUT", ziel.Aufgabenpfad + "/fortschritt", Koerper(new { prozent = 50, kurzstatus = "Läuft" }));
        return ziel;
    }

    private static void Melde(string wer, IReadOnlyList<Sichtbefund> befunde)
    {
        TestContext.Out.WriteLine($"Abtastung als {wer}: {befunde.Count} Sichten.");
        foreach (var befund in befunde)
        {
            TestContext.Out.WriteLine($"  {befund.Sicht}: {befund.BedienteElemente} Elemente bedient, {befund.GedrueckteKuerzel} Kürzel gedrückt, {befund.Schreibaufrufe.Count} schreibende Aufrufe {string.Join(", ", befund.Schreibaufrufe.Distinct())} :: {befund.Sichtkopf}");
        }
    }

    public async Task PruefeFenstertastenAsync()
    {
        var ziel = await welt.NeuesZielAsync();
        await using var jb = await welt.Welt.GegebenJbImBrowserAufBoardAsync(ziel.Slug);
        await using var mi = await welt.Welt.GegebenMiImBrowserAufBoardAsync(ziel.Slug);
        await jb.PruefeFenstertastenNachRechtAsync(false);
        await mi.PruefeFenstertastenNachRechtAsync(true);
    }
}
