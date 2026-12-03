using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;

// B0620 (Angriffsmatrix I0199 P1–P3): unter Umgehung der Kürzelregel lösen JB, „jb “ und Vollbreite an keiner Lesestelle jb auf.
[TestFixture]
public sealed class KuerzelLesestellenBinaerTests
{
    private static readonly IReadOnlyList<string> FremdeFormen = ["JB", "jb ", "Jb", "ｊｂ"];

    [Test]
    public async Task Wenn_eine_Lesestelle_ein_Kuerzel_in_anderer_Schreibung_oder_mit_Leerzeichen_bekommt_dann_trifft_sie_niemanden()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var verlauf = new BenutzerverlaufRepository(welt.Verbindung);
        var wechsel = new KuerzelwechselRepository();
        var personen = new PersonenRepository();

        var treffer = new List<string>();
        foreach (var kuerzel in FremdeFormen.Prepend("jb"))
        {
            var gelesen = await welt.InTransaktionAsync(async tx => new[]
            {
                await anzeige.LiesAktivenNachKuerzelAsync(tx, kuerzel, default) is not null,
                await anzeige.SperreAktivenNachKuerzelAsync(tx, kuerzel, default) is not null,
                await wechsel.SperreZielAsync(tx, kuerzel, default) is not null,
                (await personen.LoeseKuerzelAufAsync(tx, [kuerzel], default)).PersonIds.Count == 1
            });
            var passwortziel = await benutzer.LiesZielAsync(kuerzel, default) is not null;
            var verlaufGelesen = await verlauf.LiesAsync(kuerzel, 1, default) is not null;
            treffer.Add($"{kuerzel}:{string.Join("", gelesen.Append(passwortziel).Append(verlaufGelesen).Select(ja => ja ? "1" : "0"))}");
        }

        Assert.That(treffer, Is.EqualTo(new[] { "jb:111111", "JB:000000", "jb :000000", "Jb:000000", "ｊｂ:000000" }), "erste Zeile: Positivkontrolle");
    }
}
