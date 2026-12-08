using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0039 B0975 (R00099 US-5): in hell, erzwungenem Dunkel und System mit emuliertem Dunkel hält jeder sichtbare Textknoten von Kopfzeile, Board, Aufgabenfenster,
// Kontomenü, Anzeige und Anmeldeseite mindestens 4,5:1 gegen die Fläche seiner Vorfahren. Der Befund nennt Ansicht, Thema, Text und Wert.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class TextkontrastBeiderThemenTests
{
    private const double Mindestkontrast = 4.5;
    private const int Breite = 1280;

    [Test]
    public async Task Jeder_sichtbare_Text_der_Hauptansichten_haelt_45_zu_1_in_allen_drei_Themen()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await welt.GegebenDieTeilaufgabenAsync(welt.Login, Testsprache.Benutzer.AnmeldenUndAbmelden.Mi, "Prüfen", 2);
        var befunde = new List<string>();
        var gemessen = 0;
        await using (var mi = await welt.GegebenMiImBrowserAsync())
        {
            gemessen += await TasteAbAsync("Kopfzeile und Board", mi, befunde);
            await mi.OeffneKontomenueFuerMessungAsync();
            gemessen += await TasteAbAsync("Kontomenü", mi, befunde);
            await mi.OeffneAnzeigeAsync();
            gemessen += await TasteAbAsync("Anzeige", mi, befunde);
            await mi.OeffneAsync(AufgabeLesen.Fensteradresse(welt.Login));
            gemessen += await TasteAbAsync("Aufgabenfenster", mi, befunde);
            await mi.OeffneAsync(AufgabeLesen.Brett);
            await mi.MeldeAbAsync();
            gemessen += await TasteAbAsync("Anmeldeseite", mi, befunde);
        }

        Assert.That(gemessen, Is.GreaterThan(150), "Positivkontrolle: die Abtastung hat Texte gefunden, sonst misst sie nichts");
        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    [Test]
    public async Task Positivkontrolle_ein_hellgrauer_Text_auf_weissem_Grund_faellt_in_der_Abtastung_durch()
    {
        await using var welt = await Testsprache.Benutzer.AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await welt.WennEinMenschDieOberflaecheOeffnetAsync("/");

        var vorher = (await seite.Feldkontrast.MissAlleTextknotenAsync()).Min(k => k.Kontrast);
        await seite.FuegeTextEinAsync("Zu blasser Text", "#cccccc", "#ffffff");
        var knoten = (await seite.Feldkontrast.MissAlleTextknotenAsync()).Single(k => k.Text == "Zu blasser Text");

        Assert.That(vorher, Is.GreaterThanOrEqualTo(Mindestkontrast));
        Assert.That(knoten.Kontrast, Is.EqualTo(1.6).Within(0.1));
        Assert.That(knoten.Kontrast, Is.LessThan(Mindestkontrast));
    }

    private static async Task<int> TasteAbAsync(string ansicht, Anmeldeseite seite, List<string> befunde)
    {
        var gemessen = 0;
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await seite.Feldkontrast.StelleDarstellungEinAsync(thema, Breite);
            var knoten = await seite.Feldkontrast.MissAlleTextknotenAsync();
            gemessen += knoten.Length;
            foreach (var zu in knoten.Where(k => k.Kontrast < Mindestkontrast))
            {
                befunde.Add($"{ansicht} · {thema} · „{zu.Text}“ ({zu.Ort}): {zu.Kontrast:0.00}:1 < {Mindestkontrast}");
            }
        }

        return gemessen;
    }
}
