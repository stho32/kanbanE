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
            .SelectMany(pfad => FindeDisabledZuweisungenInDatei(wwwroot, pfad))
            .ToArray();

        Assert.That(funde, Is.EquivalentTo(ErlaubteZuweisungen), "Sendewege nutzen sperreBeimSenden statt nativem disabled.");
    }

    [TestCase("knopf.disabled = sendet;")]
    [TestCase("knopf.disabled /* weil gesendet wird */ = sendet;")]
    [TestCase("knopf.disabled /* weil\ngesendet wird */ = sendet;")]
    [TestCase("knopf.disabled // weil gesendet wird\n  = sendet;")]
    [TestCase("knopf . disabled\n= sendet;")]
    public void Wenn_eine_Quelle_disabled_zuweist_dann_wird_sie_auch_mit_Kommentar_vor_dem_Gleichheitszeichen_erkannt(string quelltext)
    {
        var funde = FindeDisabledZuweisungen("neu.js", quelltext).ToArray();

        Assert.That(funde, Has.Length.EqualTo(1), quelltext);
    }

    [TestCase("if (knopf.disabled === sendet) return;")]
    [TestCase("if (knopf.disabled /* Zustand */ == sendet) return;")]
    [TestCase("const gesperrt = knopf.disabled;")]
    public void Wenn_eine_Quelle_disabled_nur_liest_dann_ist_es_keine_Zuweisung(string quelltext)
    {
        Assert.That(FindeDisabledZuweisungen("neu.js", quelltext), Is.Empty, quelltext);
    }

    private static IEnumerable<(string Datei, string Zeile)> FindeDisabledZuweisungenInDatei(string wwwroot, string pfad)
    {
        var datei = Path.GetRelativePath(wwwroot, pfad);
        return FindeDisabledZuweisungen(datei, File.ReadAllText(pfad));
    }

    private static IEnumerable<(string Datei, string Zeile)> FindeDisabledZuweisungen(string datei, string quelltext)
    {
        foreach (Match zuweisung in DisabledZuweisung().Matches(quelltext))
        {
            yield return (datei, zuweisung.Value.Trim());
        }
    }

    // Zwischen `disabled` und `=` dürfen Leerraum und Kommentare (Block und Zeile) stehen.
    [GeneratedRegex(@"^[^\r\n]*\.\s*disabled(?:\s|/\*[\s\S]*?\*/|//[^\r\n]*)*=(?!=)[^\r\n]*", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex DisabledZuweisung();

    private static (string Datei, string Zeile)[] ErlaubteZuweisungen =>
    [
        ("maske-bausteine.js", "knopfDomElement.disabled = istGesperrt;"),
        ("aufgabe-herkunft.js", "auswahlDomElement.disabled = istGesperrt && document.activeElement !== auswahlDomElement;"),
        ("board-loeschen.js", "sendenDomElement.disabled = true;"),
        ("board-loeschen.js", "sendenDomElement.disabled = !bestaetigt;"),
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
        ("anmeldung.js", "eintrag.disabled = laeuft;"),
        // Freigeben-Knöpfe im Reservierungsfenster stehen in keinem Formular; während einer Freigabe sind alle gesperrt.
        ("board-reservierungen.js", "knopfDomElement.disabled = true;")
    ];
}
