namespace KanbanE.BL.Tests.Aufgaben.Aendern;

// Angriffsmatrix I0101 LA4: Paare, die die Kollation der Datenbank, .NET und der Browser verschieden für gleich halten. Dieselbe
// Tabelle prüft die Faltregel (Unit) und das Rundlaufen durch SQL Server (Integration, als Link eingebunden).
// Erwartet ist die Zahl der Labels nach Faltschlüssel = NFC, Trim, ToUpperInvariant (Entscheidung F2-A).
public static class Labelpaare
{
    public static IEnumerable<TestCaseData> Alle()
    {
        yield return Paar("Stra\u00dfe", "STRASSE", 2, "ß hat keine einfache Großform");
        yield return Paar("\u00e9", "e\u0301", 1, "NFC fasst zusammen");
        yield return Paar("ui", "\uff55\uff49", 2, "Vollbreite bleibt verschieden");
        yield return Paar("\u3042", "\u30a2", 2, "Hiragana und Katakana");
        yield return Paar("ui", "u\u00adi", 2, "weicher Trennstrich zählt");
        yield return Paar("fi", "\ufb01", 2, "Ligatur bleibt, NFC ist keine Kompatibilitätszerlegung");
        yield return Paar("\u01c5", "\u01c6", 1, "Titelform und Kleinform haben dieselbe Großform");
        yield return Paar("\u03c3", "\u03c2", 1, "beide Sigma werden Σ");
        yield return Paar("ui", "u\u2060i", 2, "Wortverbinder zählt");
        yield return Paar("k", "\u212a", 1, "NFC macht das Kelvinzeichen zu K");
        yield return Paar("i", "\u0131", 2, "punktloses i hat invariant keine Großform I");
        yield return Paar("e", "\u00e9", 2, "Akzent zählt");
        yield return Paar("ui", "ui\u200b", 2, "Nullbreite Leerstelle zählt");
        yield return Paar("\U0001F600", "\U0001F601", 2, "verschiedene Emoji");
        yield return Paar("ui", "UI", 1, "Groß-/Kleinschreibung");
        yield return Paar("ui", " ui ", 1, "getrimmt");
    }

    private static TestCaseData Paar(string erstes, string zweites, int labels, string warum) =>
        new TestCaseData(erstes, zweites, labels).SetArgDisplayNames(warum);
}
