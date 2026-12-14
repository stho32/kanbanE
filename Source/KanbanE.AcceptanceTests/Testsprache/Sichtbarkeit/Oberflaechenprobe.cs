using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Matrix Teil 7 (U1–U7, U12) und R00136 F0104: jb hat kein Recht auf „Personal“. Jede Sicht wird geladen und mit dem Domscan abgesucht; als mi findet derselbe
// Scan den Marker in jeder Sicht (sonst wäre er blind).
internal sealed class Oberflaechenprobe(Sichtbarkeitswelt welt)
{
    private const string Suchfeld = "board-suche";

    private static readonly IReadOnlyList<string> Sichten = ["Boardübersicht", "Archiv", "Board Entwicklung", "Aufgabenfenster Entwicklung#3", "Einrichten Termine", "Einrichten Berichte", "Umschalter mit Suche"];

    private string Adresse(string sicht, bool alsPersonal)
    {
        var slug = alsPersonal ? Marker.Slug : Marker.Entwicklung;
        var aufgabe = alsPersonal ? welt.Aufgaben[$"{Marker.Slug}#1"] : welt.Aufgaben[$"{Marker.Entwicklung}#3"];
        return sicht switch
        {
            "Boardübersicht" => "/#/boards",
            "Archiv" => "/#/archiv",
            "Aufgabenfenster Entwicklung#3" => $"/#/board/{slug}/aufgabe/{aufgabe}",
            "Einrichten Termine" => $"/#/board/{slug}/termine",
            "Einrichten Berichte" => $"/#/board/{slug}/berichte",
            _ => $"/#/board/{slug}"
        };
    }

    // U1, U2, U15: acht Sichten (sieben als Liste, dazu die Adressen von „Personal“) als jb, je Sicht gelesene Elemente > 0 und kein Fund.
    public async Task<IReadOnlyList<string>> PruefeAlsJbAsync()
    {
        var befunde = new List<string>();
        await using var seite = await welt.Basis.GegebenJbImBrowserAufBoardAsync(Marker.Entwicklung);
        foreach (var sicht in Sichten)
        {
            await OeffneAsync(seite, sicht, alsPersonal: false);
            befunde.AddRange(await FundeAsync(seite, sicht, "jb"));
        }

        var verglichen = new List<(string Personal, string Unbekannt, string Name)>
        {
            (Adresse("Board Entwicklung", true), "/#/board/gibt-es-nicht", "Board von Personal"),
            (Adresse("Aufgabenfenster Entwicklung#3", true), $"/#/board/gibt-es-nicht/aufgabe/{Guid.NewGuid()}", "Aufgabe von Personal")
        };
        foreach (var (personal, unbekannt, name) in verglichen)
        {
            await seite.Seite.GotoAsync(seite.Basisadresse + personal);
            await Task.Delay(900);
            var textP = await Domscan.SichtbarerTextAsync(seite.Seite);
            befunde.AddRange((await FundeAsync(seite, name, "jb")).Where(befund => !befund.Contains("Fund an location", StringComparison.Ordinal)));
            await seite.Seite.GotoAsync(seite.Basisadresse + unbekannt);
            await Task.Delay(900);
            var textU = await Domscan.SichtbarerTextAsync(seite.Seite);
            if (textP != textU)
            {
                befunde.Add($"U3 {name}: Seite ungleich der für eine nicht vorhandene Adresse — «{textP}» gegen «{textU}»");
            }

            if (!textP.Contains("nicht gefunden", StringComparison.OrdinalIgnoreCase))
            {
                befunde.Add($"U3 {name}: erwartet den Hinweis „… nicht gefunden“, war «{textP}»");
            }
        }

        TestContext.Out.WriteLine($"Domscan jb: {Sichten.Count + verglichen.Count} Sichten abgesucht.");
        if (Sichten.Count + verglichen.Count != 9)
        {
            befunde.Add($"erwartet 9 abgesuchte Sichten, es waren {Sichten.Count + verglichen.Count}");
        }

        return befunde;
    }

    // U5, U14: als mi derselbe Scan auf „Personal“ — in jeder Sicht mindestens ein Fund, sonst ist er blind.
    public async Task<IReadOnlyList<string>> PruefePositivkontrolleAlsMiAsync()
    {
        var befunde = new List<string>();
        await using var seite = await welt.Basis.GegebenMiImBrowserAufBoardAsync(Marker.Entwicklung);
        foreach (var sicht in new[] { "Boardübersicht", "Board Entwicklung", "Aufgabenfenster Entwicklung#3", "Einrichten Termine", "Einrichten Berichte", "Umschalter mit Suche" })
        {
            var alsPersonal = sicht != "Boardübersicht" && sicht != "Umschalter mit Suche";
            await OeffneAsync(seite, sicht, alsPersonal);
            var funde = await Domscan.TasteAsync(seite.Seite, Marker.Suchwerte, Suchfeld);
            if (funde.Count == 0)
            {
                befunde.Add($"Positivkontrolle mi: {sicht} zeigt nichts von „Personal“ — der Scan wäre blind");
            }
        }

        return befunde;
    }

    // U12 (Probesicht des Abtasters): ein Marker in Text, Attribut, data-Attribut und Vorlage wird an seinem Ort gefunden; ohne Marker 0 Funde.
    public async Task<IReadOnlyList<string>> PruefeAbtasterAnDerProbesichtAsync()
    {
        var befunde = new List<string>();
        await using var seite = await welt.Basis.GegebenMiImBrowserAufBoardAsync(Marker.Entwicklung);
        var kontext = seite.Seite.Context;
        var mit = $"<!DOCTYPE html><html><head><title>t</title></head><body><p>nichts</p><img alt=\"{Marker.Text}\"><span data-info=\"{Marker.Text}\"></span><template><b>{Marker.Text}</b></template><button aria-label=\"{Marker.Text}\">x</button></body></html>";
        const string ohne = "<!DOCTYPE html><html><head><title>t</title></head><body><p>nichts</p></body></html>";
        await kontext.RouteAsync("**/probe/mit", route => route.FulfillAsync(new() { ContentType = "text/html", Body = mit }));
        await kontext.RouteAsync("**/probe/ohne", route => route.FulfillAsync(new() { ContentType = "text/html", Body = ohne }));
        await seite.Seite.GotoAsync(seite.Basisadresse + "/probe/mit");
        var treffer = await Domscan.TasteAsync(seite.Seite, [Marker.Text]);
        foreach (var ort in new[] { "<img alt>", "<span data-info>", "template", "<button aria-label>" })
        {
            if (!treffer.Any(fund => fund.Ort == ort))
            {
                befunde.Add($"Probesicht: Fund an {ort} fehlt, gefunden: {string.Join(", ", treffer.Select(fund => fund.Ort))}");
            }
        }

        await seite.Seite.GotoAsync(seite.Basisadresse + "/probe/ohne");
        var keine = await Domscan.TasteAsync(seite.Seite, [Marker.Text]);
        if (keine.Count != 0)
        {
            befunde.Add($"Probesicht ohne Marker: {keine.Count} Funde, erwartet 0");
        }

        return befunde;
    }

    // U7 (B1377): jb darf „Personal“ bearbeiten und hat es offen; nach dem Entzug zeigt die Sicht ohne Neuladen den Hinweis „Zugriff verloren“ und nichts von „Personal“,
    // und die nächste Navigation dorthin gleicht der zu einem Board, das es nicht gibt.
    public async Task<IReadOnlyList<string>> PruefeEntzugBeiOffenerSichtAsync()
    {
        var befunde = new List<string>();
        await Aufgabenbestand.GewaehreAsync(welt.Verbindung, Marker.Slug, "jb", 2);
        await using var seite = await welt.Basis.GegebenJbImBrowserAufBoardAsync(Marker.Slug);
        var vorher = await Domscan.SichtbarerTextAsync(seite.Seite);
        if (!vorher.Contains(Marker.Text, StringComparison.OrdinalIgnoreCase))
        {
            befunde.Add($"Vorbedingung: jb sieht „Personal“ mit Recht nicht: «{vorher}»");
        }

        await Task.Delay(2500);
        var entzug = await welt.SendeAsync("DELETE", $"/api/boards/{Marker.Slug}/rechte/jb", null, welt.Mi);
        if (entzug.Status != 204)
        {
            return [$"der Entzug scheiterte: {entzug.Status} {entzug.Inhalt}"];
        }

        var erschienen = false;
        for (var versuch = 0; versuch < 40 && !erschienen; versuch++)
        {
            await Task.Delay(250);
            erschienen = (await Domscan.SichtbarerTextAsync(seite.Seite)).Contains("Zugriff verloren", StringComparison.OrdinalIgnoreCase);
        }

        var danach = await Domscan.SichtbarerTextAsync(seite.Seite);
        if (!erschienen)
        {
            befunde.Add($"U7: nach dem Entzug erscheint kein Hinweis „Zugriff verloren“: «{danach}»");
        }

        if (danach.Contains(Marker.Text, StringComparison.OrdinalIgnoreCase))
        {
            befunde.Add($"U7: nach dem Entzug steht noch „Personal“ im sichtbaren Text: «{danach}»");
        }

        // Bekannt und nicht Teil des Kriteriums (nur der sichtbare Teil zählt): versteckte Verweise „Einrichten“ und „Rechte“ sowie die Schlüssel des Browser-Speichers
        // behalten nach dem Entzug den Slug, den das Konto vorher rechtmäßig kannte (Matrix U8, Sollte; Bericht, Härtung). Der Befund steht im Bericht, nicht als Ausnahme hier.

        await seite.Seite.GotoAsync("about:blank");
        await seite.Seite.GotoAsync(seite.Basisadresse + $"/#/board/{Marker.Slug}");
        await Task.Delay(900);
        var navigiert = await Domscan.SichtbarerTextAsync(seite.Seite);
        await seite.Seite.GotoAsync(seite.Basisadresse + "/#/board/gibt-es-nicht");
        await Task.Delay(900);
        var unbekannt = await Domscan.SichtbarerTextAsync(seite.Seite);
        if (navigiert != unbekannt)
        {
            befunde.Add($"U7: die Navigation nach dem Entzug gleicht nicht der zu einem Board, das es nicht gibt: «{navigiert}» gegen «{unbekannt}»");
        }

        return befunde;
    }

    private async Task OeffneAsync(Anmeldeseite seite, string sicht, bool alsPersonal)
    {
        await seite.Seite.GotoAsync(seite.Basisadresse + Adresse(sicht, alsPersonal));
        await Task.Delay(900);
        if (sicht == "Umschalter mit Suche")
        {
            await seite.Seite.Locator("#board-umschalter").ClickAsync();
            await seite.Seite.Locator("#" + Suchfeld).FillAsync(Marker.Text);
            await Task.Delay(900);
        }
    }

    private static async Task<IEnumerable<string>> FundeAsync(Anmeldeseite seite, string sicht, string wer)
    {
        var elemente = await seite.Seite.EvaluateAsync<int>("() => document.querySelectorAll('*').length");
        var funde = await Domscan.TasteAsync(seite.Seite, Marker.Suchwerte, Suchfeld);
        var befunde = funde.Select(fund => $"{wer} {sicht}: Fund an {fund.Ort}: «{fund.Wert}»").ToList();
        if (elemente < 10)
        {
            befunde.Add($"{wer} {sicht}: nur {elemente} Elemente gelesen, die Sicht ist leer");
        }

        TestContext.Out.WriteLine($"Domscan {wer} {sicht}: {elemente} Elemente, {funde.Count} Funde.");
        return befunde;
    }
}
