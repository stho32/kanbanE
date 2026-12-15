using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testumgebung;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 B1537 (I0076): die Farbwahl der Spalte aus der Palette — über alle 16 Namen: Wahl der Seite (Name, Farbfeld, Anzeigename), CSS-Regel `[data-farbe]`, Token `--kd-c-<name>`,
// die C#-Menge und der CHECK der Datenbank stimmen überein, ein 17. Name fehlt überall; die Farbe fließt nie in `style`; je Thema hält jede Fläche 4,5:1 zu Text und gedämpfter Schrift.
public sealed partial class SpalteneinstellungenImBrowserTests
{
    private static readonly (string Name, string Anzeige)[] Palette =
    [
        ("yellow", "Gelb"), ("amber", "Bernstein"), ("orange", "Orange"), ("red", "Rot"), ("rose", "Rosé"), ("pink", "Pink"), ("magenta", "Magenta"), ("violet", "Violett"),
        ("indigo", "Indigo"), ("blue", "Blau"), ("sky", "Himmelblau"), ("cyan", "Türkis"), ("teal", "Petrol"), ("green", "Grün"), ("lime", "Limette"), ("grey", "Grau")
    ];

    [Test]
    public async Task Wenn_die_Farbwahl_geoeffnet_wird_dann_stimmen_Seite_Regel_Token_Menge_und_CHECK_ueber_alle_16_Namen_ueberein_und_ein_17_Name_fehlt_ueberall()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        var farben = await mi.MissDieFarbwahlAsync();

        Assert.That(farben.Select(farbe => (farbe.Name, farbe.Anzeige)), Is.EqualTo(Palette), "die Wahl der Seite nennt genau die 16 Namen mit deutschem Anzeigenamen, in dieser Reihenfolge");
        Assert.That(farben.Select(farbe => farbe.HatFarbfeld), Has.All.True, "Name und Farbfeld stehen zusammen");
        foreach (var farbe in farben)
        {
            Assert.That(farbe.Token, Is.Not.Empty, $"{farbe.Name}: das Token --kd-c-{farbe.Name} ist definiert");
            Assert.That(farbe.Ton, Is.EqualTo(farbe.Token), $"{farbe.Name}: die Regel [data-farbe=\"{farbe.Name}\"] setzt genau dieses Token");
        }

        Assert.That(farben.Select(farbe => farbe.Name), Is.EquivalentTo(KanbanE.BL.Farben.Farbpalette.Namen), "Seite und C#-Menge");
        var definition = await Datenbankleser.TextAsync(welt.Einrichten.Vergabe.Verbindung, """
            SELECT STRING_AGG(definition, ' ')
              FROM sys.check_constraints
             WHERE parent_object_id = OBJECT_ID('dbo.Spalte')
               AND definition LIKE '%Farbe%';
            """);
        var imCheck = Regex.Matches(definition, "'([a-z]+)'").Select(treffer => treffer.Groups[1].Value).Distinct().ToList();
        Assert.That(imCheck, Is.EquivalentTo(farben.Select(farbe => farbe.Name)), "Seite und CHECK der Datenbank");

        const string siebzehnter = "ultraviolett";
        Assert.That(KanbanE.BL.Farben.Farbpalette.Enthaelt(siebzehnter), Is.False, "17. Name: nicht in der C#-Menge");
        Assert.That(imCheck, Does.Not.Contain(siebzehnter), "17. Name: nicht im CHECK");
        Assert.That(await mi.TokenDerFarbeAsync(siebzehnter), Is.Empty, "17. Name: kein Token");
        Assert.That(await mi.ZaehleEtikettenDerFarbeAsync(siebzehnter), Is.Zero, "17. Name: nicht in der Wahl der Seite");
        Assert.That(await mi.TokenDerFarbeAsync("green"), Is.Not.Empty, "Positivkontrolle der Messung: ein vorhandenes Token wird gelesen");

        await mi.WaehleFarbeAsync("In Arbeit", "Petrol");
        await Expect(mi.WipFeld("In Arbeit")).ToBeVisibleAsync();
        Assert.That(await mi.ZaehleStilattributeInDerListeAsync(), Is.Zero, "der Wert der Farbe fließt nie in style");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_Flaechen_der_16_Farben_gemessen_werden_dann_halten_Text_und_gedaempfte_Schrift_in_jedem_Thema_4_5_zu_1(bool dunkel)
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi", dunkel: dunkel);
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        var farben = await mi.MissDieFarbwahlAsync();

        Assert.That(farben, Has.Length.EqualTo(16), "Positivkontrolle: alle 16 Flächen wurden gemessen");
        var zuSchwach = farben.SelectMany(farbe => new[] { (farbe.Name, Schrift: "Text", Wert: farbe.KontrastText), (farbe.Name, Schrift: "gedämpft", Wert: farbe.KontrastGedaempft) })
            .Where(paar => paar.Wert < 4.5).Select(paar => $"{paar.Name}/{paar.Schrift} {paar.Wert:0.00}").ToList();
        TestContext.Out.WriteLine($"{(dunkel ? "dunkel" : "hell")}: kleinster Kontrast Text {farben.Min(farbe => farbe.KontrastText):0.00}, gedämpft {farben.Min(farbe => farbe.KontrastGedaempft):0.00}");
        Assert.That(zuSchwach, Is.Empty, "alle 32 Paare halten 4,5:1");
    }
}
