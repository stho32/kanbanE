using KanbanE.BL.Aufgaben;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Schluessel.SchluesselWelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schluessel;

// R00146 B1499 (I0039), Angriffsmatrix I0039 C: der Wettlauf entscheidet der Primärschlüssel; der Verlierer läuft genau einmal neu und antwortet mit dem Treffer, nie 500.
[TestFixture]
public sealed class SchluesselWettlaufTests
{
    [Test]
    public async Task Wenn_ein_anderer_zwischen_Suche_und_Einfuegen_denselben_Schluessel_anlegt_dann_antwortet_der_Verlierer_nach_genau_einer_Wiederholung_mit_dem_Treffer()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var gewinner = Anlegen(welt);
        Aufgabenanlageergebnis? vomGewinner = null;
        var haken = 0;
        var verlierer = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), Guid.NewGuid)
        {
            NachDerSchluesselsuche = async () =>
            {
                haken++;
                vomGewinner = await gewinner.AusfuehrenAsync(welt.Mi, Anfrage("Gewinner", "k4"));
            }
        };

        var ergebnis = await verlierer.AusfuehrenAsync(welt.Mi, Anfrage("Verlierer", "k4"));

        var treffer = Getroffen(ergebnis);
        Assert.That(treffer.NachWettlauf, Is.True);
        Assert.That(treffer.Aufgabe.Id, Is.EqualTo(Angelegt(vomGewinner!).Id));
        Assert.That(treffer.Aufgabe.Titel, Is.EqualTo("Gewinner"));
        Assert.That(haken, Is.EqualTo(1), "die Wiederholung findet beim ersten Suchen den Treffer und läuft nicht in den Haken");
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 1, 1, 1, 1, 1, 1, 1 }), "vom Verlierer steht nichts, auch kein Nummernsprung");
    }

    // Die Doppelniederlage ist künstlich erzwungen: der Haken nimmt dem Gewinner nach seinem Commit die Nummer (die Suche verbindet über den Nummernkreis und findet ihn dann nicht),
    // der Schlüssel des Gewinners bleibt stehen; so verliert die einzige Wiederholung erneut am Primärschlüssel (Angriffsmatrix I0039 C7, M5).
    [Test]
    public async Task Wenn_auch_die_Wiederholung_am_Schluessel_scheitert_dann_ist_es_ein_Fehler_ohne_Schluesselwert_und_ohne_SqlException_nie_eine_Schleife()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var gewinner = Anlegen(welt);
        var haken = 0;
        var verlierer = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), Guid.NewGuid)
        {
            NachDerSchluesselsuche = async () =>
            {
                haken++;
                if (haken > 1)
                {
                    return;
                }

                var karte = Angelegt(await gewinner.AusfuehrenAsync(welt.Mi, Anfrage("Gewinner", "geheim-k4"))).Id;
                await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Aufgabe SET NummernkreisId = NULL, Nummer = NULL WHERE Id = '{karte}';");
            }
        };

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => verlierer.AusfuehrenAsync(welt.Mi, Anfrage("Verlierer", "geheim-k4")));

        Assert.That(haken, Is.EqualTo(2), "genau eine Wiederholung, keine dritte");
        Assert.That(fehler!.InnerException, Is.Null, "die SqlException trägt den Schlüsselwert und wird nicht weitergereicht");
        Assert.That(fehler.ToString(), Does.Not.Contain("geheim-k4"));
        Assert.That((await BestandAsync(welt))[0], Is.EqualTo(1), "vom Verlierer steht nichts");
    }

    [Test]
    public async Task Wenn_zwanzig_gleichzeitig_denselben_Schluessel_senden_dann_gibt_es_eine_Karte_mit_Nummer_42_und_alle_antworten_mit_ihr_und_die_naechste_ist_43()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Nummernkreis SET Letzte = 41 WHERE Kennung = N'entwicklung';");
        var anlegen = Anlegen(welt);
        var start = new TaskCompletionSource();

        var versuche = Enumerable.Range(0, 20).Select(async nummer =>
        {
            await start.Task;
            return await anlegen.AusfuehrenAsync(welt.Mi, Anfrage($"Karte {nummer}", "k4"));
        }).ToArray();
        start.SetResult();
        var ergebnisse = await Task.WhenAll(versuche);

        Assert.That(ergebnisse.OfType<Aufgabenanlageergebnis.AufgabeAngelegt>().Count(), Is.EqualTo(1), "genau einer legt an");
        Assert.That(ergebnisse.OfType<Aufgabenanlageergebnis.SchluesselGetroffen>().Count(), Is.EqualTo(19), "alle anderen treffen, kein Fehler");
        var karten = ergebnisse.Select(ergebnis => ergebnis switch
        {
            Aufgabenanlageergebnis.AufgabeAngelegt angelegt => (angelegt.Aufgabe.Id, angelegt.Aufgabe.Nummer),
            _ => (Getroffen(ergebnis).Aufgabe.Id, Getroffen(ergebnis).Aufgabe.Nummer)
        }).Distinct().ToList();
        Assert.That(karten, Has.Count.EqualTo(1));
        Assert.That(karten[0].Nummer, Is.EqualTo(42));
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 1, 1, 1, 1, 1, 42, 1 }), "eine Karte, ein Historieneintrag, ein Zähler 42");
        var naechste = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Nächste", "k5")));
        Assert.That(naechste.Nummer, Is.EqualTo(43), "keine Lücke im Nummernkreis");
    }
}
