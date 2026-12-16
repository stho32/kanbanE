using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;

namespace KanbanE.AcceptanceTests.Testsprache.Superadmin;

// I0128 B1851, Angriffsmatrix I0128 Abschnitt C (A00144 S1–S6 um die Spalten „eigene“ und „fremde Aufgabe ohne Board“): jeder Weg mit Wirkung `aufgabe` erbt die Regel.
// Spalten: G1 (eigene Aufgabe auf einem Board), O1 (eigene ohne Board), O2 (ohne Board, angelegt von jb), unbekannt, SA. Die Wege sind die 17 Aufgabenwege von `Aufrufe`
// (Schreibwege, Lesewege, Nachtrag); mi ruft mit Sitzung und mit eigenem Key.
internal sealed partial class AufgabenOhneAktivesBoard
{
    private const int NachtragIndex = 11;
    private const int MindestErfolge = 12;

    private sealed record Wegspalte(Fall Fall, string Name);

    // C1, C2, C4, C7: Schreib- und Lesewege an eigener und fremder Aufgabe ohne Board, mit Sitzung oder Key.
    public async Task<IReadOnlyList<Abweichung>> PruefeAufgabenwegeAsync(bool ueberKey)
    {
        var abweichungen = new List<Abweichung>();
        var rufe = await RuferAsync(ueberKey);
        var g1 = await BaueFallAsync("Wege-G1");
        var o1 = await BaueFallAsync("Wege-O1");
        await EntferneAllePlatzzeilenAsync(o1.Aufgabe);
        var o2 = await BaueFallAsync("Wege-O2");
        await EntferneAllePlatzzeilenAsync(o2.Aufgabe);
        var jb = await Datenbankleser.BenutzerIdAsync(Welt.Verbindung, AufgabeAnlegen.Jb);
        await Superadminzugang.FuehreAusAsync(Welt.Verbindung, $"UPDATE dbo.Aufgabe SET AngelegtVonBenutzerId = {jb} WHERE Id = '{o2.Aufgabe}';");
        var unbekannt = new Fall("gibt-es-nicht", Guid.NewGuid(), Guid.NewGuid(), 1);

        // C2: die fremde Aufgabe ohne Board antwortet byte-gleich der unbekannten GUID; nichts ändert sich.
        var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var amFremden = await AntwortenAsync(rufe, o2);
        var amUnbekannten = await AntwortenAsync(rufe, unbekannt);
        var nachher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        Assert.That(vorher.Abweichungen(nachher), Is.Empty, "C2: mi ändert die fremde Aufgabe ohne Board nicht");
        var aufrufe = Aufrufe(o2).Take(Aufgabenwege).ToList();
        Assert.That(aufrufe, Has.Count.EqualTo(Aufgabenwege));
        Assert.That(amUnbekannten.Count(bild => bild.Status == 404), Is.EqualTo(Aufgabenwege), "Positivkontrolle C2: die unbekannte GUID bekommt auf allen Wegen 404");
        for (var index = 0; index < Aufgabenwege; index++)
        {
            if (amFremden[index] != amUnbekannten[index])
            {
                abweichungen.Add(new($"{aufrufe[index].Methode} {aufrufe[index].Name}", $"C2: fremde Aufgabe ohne Board {amFremden[index]}, unbekannte GUID {amUnbekannten[index]}"));
            }
        }

        // C1, C4: die eigene Aufgabe ohne Board antwortet wie die eigene auf einem Board; Ausnahme der Nachtrag (sie sieht, darf nicht: 403).
        var amEigenenAufBoard = await AntwortenAsync(rufe, g1);
        var amEigenenOhneBoard = await AntwortenAsync(rufe, o1);
        Assert.That(amEigenenAufBoard.Count(bild => bild.IstGelungen), Is.GreaterThanOrEqualTo(MindestErfolge), $"Positivkontrolle C1: Wege an G1 gelingen: {string.Join(", ", amEigenenAufBoard)}");
        for (var index = 0; index < Aufgabenwege; index++)
        {
            var erwartet = index == NachtragIndex ? new Antwortbild(403, amEigenenOhneBoard[index].Fehler) : amEigenenAufBoard[index];
            if (amEigenenOhneBoard[index].Status != erwartet.Status || (index == NachtragIndex && amEigenenOhneBoard[index].Status != 403))
            {
                abweichungen.Add(new($"{aufrufe[index].Methode} {aufrufe[index].Name}",
                    $"C1: eigene Aufgabe ohne Board {amEigenenOhneBoard[index]}, erwartet {erwartet.Status} (eigene auf einem Board: {amEigenenAufBoard[index]})"));
            }
        }

        return abweichungen;
    }

    // C5: der Superadmin liest und ändert die fremde und die eigene Aufgabe ohne Board wie jede andere.
    public async Task<IReadOnlyList<Abweichung>> PruefeSuperadminAnAufgabenOhneBoardAsync()
    {
        var abweichungen = new List<Abweichung>();
        foreach (var titel in new[] { "Wege-SA-1", "Wege-SA-2" })
        {
            var fall = await BaueFallAsync(titel);
            await EntferneAllePlatzzeilenAsync(fall.Aufgabe);
            var lesen = await sa.MitSitzungAsync("GET", $"/api/aufgaben/{fall.Aufgabe}", null);
            var fortschritt = await sa.MitSitzungAsync("PUT", $"/api/aufgaben/{fall.Aufgabe}/fortschritt", Koerper(new { prozent = 7, kurzstatus = "sa" }));
            if (lesen.Status != 200 || fortschritt.Status is < 200 or >= 300)
            {
                abweichungen.Add(new(titel, $"C5: sa liest {lesen.Status} und ändert {fortschritt.Status}"));
            }
        }

        return abweichungen;
    }

    // C3: der Sammelweg meldet den ersten unzulässigen Eintrag mit Index, gleich für fremd und unbekannt; alles oder nichts; [O1, G1] gelingt.
    public async Task<IReadOnlyList<Abweichung>> PruefeSammelwegAsync()
    {
        var abweichungen = new List<Abweichung>();
        var g1 = await BaueFallAsync("Sammeln-G1");
        var o1 = await BaueFallAsync("Sammeln-O1");
        await EntferneAllePlatzzeilenAsync(o1.Aufgabe);
        var o2 = await BaueFallAsync("Sammeln-O2");
        await EntferneAllePlatzzeilenAsync(o2.Aufgabe);
        var jb = await Datenbankleser.BenutzerIdAsync(Welt.Verbindung, AufgabeAnlegen.Jb);
        await Superadminzugang.FuehreAusAsync(Welt.Verbindung, $"UPDATE dbo.Aufgabe SET AngelegtVonBenutzerId = {jb} WHERE Id = '{o2.Aufgabe}';");
        var unbekannt = Guid.NewGuid();
        const string Feld = "\"titel\":\"Neu\"";

        async Task<Apiantwort> Sammle(params Guid[] aufgaben) =>
            await Welt.RufeAlsMiAsync("PATCH", "/api/aufgaben", AufgabeLesen.Sammelkoerper(aufgaben.Select(aufgabe => (aufgabe, Feld)).ToArray()));

        var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var fremdAnZweiter = await Sammle(g1.Aufgabe, o2.Aufgabe);
        var unbekanntAnZweiter = await Sammle(g1.Aufgabe, unbekannt);
        var fremdAnErster = await Sammle(o2.Aufgabe, unbekannt);
        var unbekanntAnErster = await Sammle(unbekannt, o2.Aufgabe);
        var eigeneUndFremde = await Sammle(o1.Aufgabe, o2.Aufgabe);
        var eigeneUndUnbekannte = await Sammle(o1.Aufgabe, unbekannt);
        var nachher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        if (fremdAnZweiter.Status != 404 && fremdAnZweiter.Status != 400 && fremdAnZweiter.Status != 422)
        {
            abweichungen.Add(new("PATCH /api/aufgaben", $"C3: [G1, O2] antwortet {fremdAnZweiter.Status}: {fremdAnZweiter.Inhalt}"));
        }

        Gleich(abweichungen, "[G1, O2] gegen [G1, unbekannt]", fremdAnZweiter, unbekanntAnZweiter);
        Gleich(abweichungen, "[O2, unbekannt] gegen [unbekannt, O2]", fremdAnErster, unbekanntAnErster);
        Gleich(abweichungen, "[O1, O2] gegen [O1, unbekannt]", eigeneUndFremde, eigeneUndUnbekannte);
        Assert.That(fremdAnZweiter.Inhalt, Does.Contain("\"eintrag\":1"), "C3: der Fehler trägt den Index des ersten unzulässigen Eintrags");
        Assert.That(fremdAnErster.Inhalt, Does.Contain("\"eintrag\":0"), "C3: Index 0");
        Assert.That(vorher.Abweichungen(nachher), Is.Empty, "C3: alles oder nichts, die Aufgaben vor dem unzulässigen Eintrag bleiben unverändert");

        var gelingt = await Sammle(o1.Aufgabe, g1.Aufgabe);
        if (gelingt.Status is < 200 or >= 300)
        {
            abweichungen.Add(new("PATCH /api/aufgaben", $"C3: [O1, G1] misslingt mit {gelingt.Status}: {gelingt.Inhalt}"));
        }

        return abweichungen;
    }

    private static void Gleich(List<Abweichung> abweichungen, string name, Apiantwort links, Apiantwort rechts)
    {
        if (links.Status != rechts.Status || links.Inhalt != rechts.Inhalt)
        {
            abweichungen.Add(new("PATCH /api/aufgaben", $"C3: {name} unterscheiden sich: {links.Status} {links.Inhalt} gegen {rechts.Status} {rechts.Inhalt}"));
        }
    }

    private async Task<IReadOnlyList<Antwortbild>> AntwortenAsync(Func<string, string, string?, Task<Apiantwort>> rufe, Fall fall)
    {
        var bilder = new List<Antwortbild>();
        foreach (var aufruf in Aufrufe(fall).Take(Aufgabenwege))
        {
            bilder.Add(Antwortbild.Von(await rufe(aufruf.Methode, aufruf.Pfad, aufruf.Koerper)));
        }

        return bilder;
    }

    private async Task<Func<string, string, string?, Task<Apiantwort>>> RuferAsync(bool ueberKey)
    {
        if (!ueberKey)
        {
            return (methode, pfad, koerper) => Welt.RufeAlsMiAsync(methode, pfad, koerper);
        }

        var key = await new ApiKeyApi(Welt.Instanz).LegeAnAsync("mi-key", await Welt.Welt.MiAsync());
        Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
        var bearer = $"Bearer {BenutzerAnlegen.TextfeldAus(key, "schluessel")}";
        return (methode, pfad, koerper) => Welt.RufeAsync(methode, pfad, koerper, null, bearer);
    }
}
