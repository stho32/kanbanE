using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// R00099 Nacharbeit (UX M1): die Fläche „Anzeige“ richtet sich am Viewport aus, nicht an der Breite des Kontobereichs; mit und ohne Board.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class AnzeigeAmTelefonImBrowserTests
{
    [Test]
    public async Task Bei_320_und_360_px_sind_mit_und_ohne_Board_in_beiden_Themen_alle_drei_Wahlen_und_Schliessen_direkt_antippbar(
        [Values(320, 360)] int breite, [Values(false, true)] bool mitBoard, [Values(false, true)] bool dunkel)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        if (mitBoard)
        {
            await fall.WennMiPerApiAnlegtAsync("Entwicklung");
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: true, IstDunkel: dunkel));
        await seite.SetzeBreiteAsync(breite);
        await seite.OeffneAnzeigeAsync();

        var messung = await seite.MissAnzeigeFlaecheAsync();

        Assert.That(messung.Ziele.Select(z => z.Name), Is.EqualTo(new[] { "System", "Hell", "Dunkel", "Schließen" }));
        Assert.That(messung.Dokumentbreite, Is.EqualTo(messung.Viewportbreite), "kein seitlicher Überlauf");
        Assert.That(messung.Zielgroesse, Is.EqualTo(48), "Touch: grobe Zeigerführung");
        foreach (var ziel in messung.Ziele)
        {
            Assert.That(ziel.Links, Is.GreaterThanOrEqualTo(0), ziel.Name);
            Assert.That(ziel.Rechts, Is.LessThanOrEqualTo(messung.Viewportbreite), ziel.Name);
            Assert.That(ziel.Oben, Is.GreaterThanOrEqualTo(0), ziel.Name);
            Assert.That(ziel.Unten, Is.LessThanOrEqualTo(messung.Viewporthoehe), ziel.Name);
            Assert.That(ziel.Trifft, Is.True, $"{ziel.Name}: ein Tipp in die Mitte trifft das Ziel");
            Assert.That(ziel.Breite, Is.GreaterThanOrEqualTo(messung.Zielgroesse), $"{ziel.Name}: Breite");
            Assert.That(ziel.Hoehe, Is.GreaterThanOrEqualTo(messung.Zielgroesse), $"{ziel.Name}: Höhe");
        }
    }
}
