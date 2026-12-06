using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
public sealed partial class FeldansichtenInventarTests
{
    [Test]
    public void Wenn_eine_Quelldatei_Felder_erzeugt_dann_hat_sie_einen_Abtastweg()
    {
        var dateien = Oberflaechenquellen.JavascriptUndMarkup();
        var felddateien = FindeFelddateien(dateien).ToArray();
        var zuordnung = FeldrandAbtastung.Quelldateien();
        Assert.That(felddateien, Does.Contain("index.html"), "Positivkontrolle: das ausgelieferte HTML enthält Eingabefelder.");
        Assert.That(felddateien.Except(zuordnung.Keys), Is.Empty, "Feldquelle ohne Abtastansicht");

        var angemeldeteAnsichten = FeldrandAbtastung.AlsSuperadmin().Concat(FeldrandAbtastung.AlsMitarbeiterin(Guid.Empty, Guid.Empty));
        var namenDerAnsichten = angemeldeteAnsichten.Select(ansicht => ansicht.Name);
        var alleNamen = namenDerAnsichten.Concat(new[] { "Anmeldung", "Einrichtung: Superadmin", "Einrichtung: Ablageordner", "Passwortpflicht" });
        var zugeordneteAnsichten = zuordnung.Values.SelectMany(namen => namen);
        Assert.That(zugeordneteAnsichten.Except(alleNamen), Is.Empty, "Zuordnung ohne Browserweg");
    }

    [Test]
    public void Wenn_neue_Dateien_Felder_erzeugen_dann_nennt_der_Waechter_sie()
    {
        (string Name, string Inhalt)[] dateien =
        [
            ("probe.js", "document.createElement('input')"),
            ("maske.html", "<TEXTAREA\n  id='kommentar'></TEXTAREA>"),
            ("wahl.mjs", "document.createElement ( `select` )"),
            ("rolle.js", """html`<div role="searchbox"></div>`"""),
            ("ohne.js", "document.createElement('button')")
        ];
        Assert.That(FindeFelddateien(dateien), Is.EquivalentTo(new[] { "probe.js", "maske.html", "wahl.mjs", "rolle.js" }));
    }

    private static IEnumerable<string> FindeFelddateien(IEnumerable<(string Name, string Inhalt)> dateien) =>
        dateien.Where(datei => Felderzeugung().IsMatch(datei.Inhalt)).Select(datei => datei.Name);

    // Inventar, kein Ersatz für die Laufzeitmessung. Es fängt neue Quellen ab, die der Browserweg noch gar nicht öffnet.
    [GeneratedRegex(@"<(?:input|textarea|select)\b|\.createElement\s*\(\s*(['""`])(?:input|textarea|select)\1|\brole\s*=\s*['""]?(?:textbox|searchbox|combobox)\b|\bcontenteditable\s*=\s*['""]?true\b", RegexOptions.IgnoreCase)]
    private static partial Regex Felderzeugung();
}

internal static class Oberflaechenquellen
{
    public static IEnumerable<(string Name, string Inhalt)> JavascriptUndMarkup([CallerFilePath] string quelldatei = "")
    {
        var wurzel = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(quelldatei)!, "../../../KanbanE.Web/wwwroot"));
        var dateien = Directory.EnumerateFiles(wurzel, "*", SearchOption.AllDirectories);
        var quelldateien = dateien.Where(pfad => Path.GetExtension(pfad) is ".html" or ".js" or ".mjs");
        return quelldateien.Select(pfad => (Path.GetRelativePath(wurzel, pfad), File.ReadAllText(pfad)));
    }
}
