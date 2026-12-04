using System.Text.Json;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.Tests.Aufgaben.Teilaufgaben;

// B0597 (R00051 K2; Angriffsmatrix I0104 T1, T2): die Einzeilerregel mit 500 Codepunkten. Die Eingabetabelle Textregelfaelle.json gilt für Server
// und Browser: dieselbe Datei prüft hier die Regel und in TeilaufgabenImBrowserTests (T2) das Browser-Modul — jede Zeile gleich.
[TestFixture]
public sealed class TeilaufgabentextregelTests
{
    private sealed record Fall(string Name, string Text, bool Gueltig, int? Laenge);

    [Test]
    public void T2_Wenn_die_gemeinsame_Tabelle_geprueft_wird_dann_entscheidet_der_Server_je_Zeile_wie_die_Tabelle_sagt()
    {
        var faelle = LiesFaelle();

        Assert.That(faelle, Has.Count.GreaterThanOrEqualTo(20), "Positivkontrolle: die Tabelle ist geladen");
        foreach (var fall in faelle)
        {
            var ergebnis = Teilaufgabentextregel.Pruefe(fall.Text);
            Assert.That(ergebnis is not null, Is.EqualTo(fall.Gueltig), fall.Name);
            if (fall.Gueltig)
            {
                Assert.That(ergebnis!.EnumerateRunes().Count(), Is.EqualTo(fall.Laenge), fall.Name);
            }
        }
    }

    [Test]
    public void Wenn_der_Text_ein_einzelnes_Ersatzzeichen_traegt_dann_ist_er_ungueltig()
    {
        Assert.That(Teilaufgabentextregel.Pruefe(new string((char)0xD83D, 1)), Is.Null);
        Assert.That(Teilaufgabentextregel.Pruefe("a" + new string((char)0xDE00, 1)), Is.Null);
        Assert.That(Teilaufgabentextregel.Pruefe(null), Is.Null);
    }

    [Test]
    public void Wenn_der_Text_getrimmt_wird_dann_ist_das_Ergebnis_die_Speicherform()
    {
        Assert.That(Teilaufgabentextregel.Pruefe("  [Doku](https://x)  "), Is.EqualTo("[Doku](https://x)"));
        Assert.That(Teilaufgabentextregel.Pruefe("é"), Is.EqualTo("é"), "NFC");
    }

    public static IReadOnlyList<(string Name, string Text, bool Gueltig)> TabelleFuerDenBrowser() =>
        LiesFaelle().Select(fall => (fall.Name, fall.Text, fall.Gueltig)).ToArray();

    private static List<Fall> LiesFaelle()
    {
        var pfad = Path.Combine(AppContext.BaseDirectory, "Textregelfaelle.json");
        var inhalt = File.ReadAllText(pfad);
        return JsonSerializer.Deserialize<List<Fall>>(inhalt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}
