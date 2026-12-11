using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K14 (I0032, F0066, B1125): das Aufgabenfenster zeigt bei Kommentar und Fortschritt „entw · über Key von mi“ und bei eigenen Kommentaren nur das Kürzel.
// Browser nur für das Browser-Eigene: Darstellung, DOM-Sicherheit und Breite. Artboard D0011 #ueber-key-von.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AlsAgentImBrowserTests
{
    private const string Agentenname = "Entwicklungskoordination <b>x</b>";

    [TestCase(1120)]
    [TestCase(360)]
    public async Task K14_Wenn_mi_die_Aufgabe_oeffnet_dann_stehen_bei_Kommentar_und_Fortschritt_des_Agenten_das_Kuerzel_und_ueber_Key_von_mi_als_Text(int breite)
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await welt.GegebenEinAgentHandeltUeberDenKeyVonMiAsync(welt.Login, Agentenname);

        await using var seite = await welt.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(welt.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.ZeigtAnzahlAsync(2);
        await kommentare.SetzeFenstergroesseAsync(breite, 800);

        var texte = await kommentare.UrheberTexteAsync();
        Assert.That(texte, Has.Length.EqualTo(2), "je ein Zusatz an Fortschritt und dem Kommentar des Agenten, keiner am eigenen Kommentar");
        Assert.That(texte.Count(text => text.StartsWith("Gesetzt von entw · über Key von mi") && text.Contains("Mira Imhof") && text.Contains(Agentenname)), Is.EqualTo(1));
        Assert.That(texte.Count(text => text.StartsWith("entw · über Key von mi") && text.Contains("Mira Imhof") && text.Contains(Agentenname)), Is.EqualTo(1));
        var namen = await kommentare.UrheberNamenAsync();
        Assert.That(namen, Is.EquivalentTo(new[]
        {
            "Gesetzt von entw, " + Agentenname + "; über Key von mi, Mira Imhof",
            "Kommentar von entw, " + Agentenname + "; über Key von mi, Mira Imhof"
        }));
        var koepfe = await kommentare.KoepfeAsync();
        Assert.That(koepfe[1], Does.StartWith("mi Mira Imhof").And.Not.Contain("über Key von"), "der eigene Kommentar nennt nur mi");
        Assert.That(await kommentare.ElementeImFensterAsync("b"), Is.Zero, "der Agentenname erscheint als Text, nie als Markup");
        Assert.That(await kommentare.HatWaagerechtesScrollenAsync(), Is.False, $"bei {breite} px gibt es kein waagerechtes Scrollen");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }
}
