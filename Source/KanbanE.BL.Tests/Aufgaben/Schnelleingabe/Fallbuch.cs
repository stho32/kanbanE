using KanbanE.BL.Aufgaben.Schnelleingabe;

namespace KanbanE.BL.Tests.Aufgaben.Schnelleingabe;

// Die Welt des Fallbuchs: wer „besteht“, wenn die Auflösung gefragt wird. Heute ist Dienstag, der 15.12.2026.
internal static class Fallbuch
{
    public static readonly DateOnly Heute = new(2026, 12, 15);

    public static Nachschlag Welt { get; } = new(
        new Dictionary<string, Kuerzeltreffer>
        {
            ["jb"] = new("jb", 2, "Jana Beispiel", false),
            ["mi"] = new("mi", 1, "Mia Beispiel", false),
            ["pk"] = new("pk", 3, "Paul K.", true)
        },
        new Dictionary<string, ErkannteKlasse> { ["bug"] = new(5, "bug", "Fehler", "#c62828") },
        new Dictionary<string, int> { ["kd"] = 7, ["due"] = 8 });

    public static Schnelleingabebild Bild(string roh, Nachschlag? nachschlag = null, DateOnly? heute = null)
    {
        var rohtext = Schnelleingaberohtext.Pruefe(roh);
        Assert.That(rohtext.Ausgang, Is.EqualTo(Rohtextausgang.Gueltig), "der Fall muss die Tür des Rohtexts passieren");
        return Schnelleingabebildner.Bilde(Schnelleingabezerlegung.Zerlege(rohtext.Speicherform!), nachschlag ?? Welt, heute ?? Heute);
    }
}
