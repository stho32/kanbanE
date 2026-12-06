using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed partial class NativeDisabledTests
{
    [Test]
    public void Wenn_Oberflaechenskripte_disabled_setzen_dann_nur_in_den_bekannten_Zustaenden_ohne_Senden()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var wwwroot = Path.Combine(wurzel, "KanbanE.Web", "wwwroot");
        var funde = Directory.EnumerateFiles(wwwroot, "*.js", SearchOption.AllDirectories)
            .SelectMany(pfad => FindeDisabledZuweisungen(wwwroot, pfad))
            .ToArray();

        Assert.That(funde, Is.EquivalentTo(ErlaubteZuweisungen), "Sendewege nutzen sperreBeimSenden statt nativem disabled.");
    }

    private static IEnumerable<(string Datei, string Zeile)> FindeDisabledZuweisungen(string wwwroot, string pfad)
    {
        var datei = Path.GetRelativePath(wwwroot, pfad);
        var quelltext = File.ReadAllText(pfad);
        foreach (Match zuweisung in DisabledZuweisung().Matches(quelltext))
        {
            yield return (datei, zuweisung.Value.Trim());
        }
    }

    [GeneratedRegex(@"^[^\r\n]*\.\s*disabled\s*=(?!=)[^\r\n]*", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex DisabledZuweisung();

    private static (string Datei, string Zeile)[] ErlaubteZuweisungen =>
    [
        ("maske-bausteine.js", "knopfDomElement.disabled = istGesperrt;"),
        ("aufgabe-herkunft.js", "auswahlDomElement.disabled = istGesperrt && document.activeElement !== auswahlDomElement;"),
        ("kuerzel-aendern.js", """element("kuerzel-pruefen").disabled = false;"""),
        ("kuerzel-aendern.js", """element("kuerzel-aendern").disabled = true;"""),
        ("kuerzel-aendern.js", """element("kuerzel-abbrechen").disabled = false;"""),
        ("kuerzel-aendern.js", """element("kuerzel-aendern").disabled = !hakenDomElement.checked;"""),
        ("kuerzel-aendern.js", """element("kuerzel-aendern").disabled = true;"""),
        ("api-keys.js", "neuDomElement.disabled = true;"),
        ("api-keys.js", """neuDomElement.disabled = sichtbar !== "keys-leer" && sichtbar !== "keys-liste";"""),
        ("api-keys.js", """element("keys-anlegen").disabled = true;"""),
        ("api-keys.js", """element("keys-anlegen").disabled = false;"""),
        ("board-rechte.js", """optionDomElement.disabled = istLetzterAdministrator && stufe !== "administrator";"""),
        ("ablage.js", "feld.disabled = istGesperrt;"),
        ("ablage.js", "knopf.disabled = istGesperrt;"),
        ("einrichtung.js", "elementDomElement.disabled = true;"),
        ("einrichtung.js", "knopf.disabled = true;"),
        ("anmeldung.js", "eintrag.disabled = laeuft;")
    ];
}
