using System.Globalization;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// Der Vertrag des Stands (If-Match) ist für Personen und Anwendungen derselbe (Angriffsmatrix I0199 G12–G16, I0201 G3–G4, E9):
// eine Quelle für die Angaben, die nie das Ziel meinen, damit die beiden Wege nicht auseinanderlaufen.
internal static class Standvertrag
{
    // Ein Kopf If-Match je Angabe.
    public static IReadOnlyList<string> UnlesbareAngaben(string namensraum, int id, string fremderNamensraum) =>
    [
        "*",
        "",
        $"\"{namensraum}-0\"",
        $"\"{namensraum}--{id}\"",
        $"\"{namensraum}-+{id}\"",
        $"\"{namensraum}-0{id}\"",
        $"\"{namensraum}-{id} \"",
        $"\"{namensraum}- {id}\"",
        $"\"{namensraum}-{id}x\"",
        $"\"{namensraum}-{id}.0\"",
        $"\"{namensraum}-99999999999\"",
        $"\"{char.ToUpperInvariant(namensraum[0])}{namensraum[1..]}-{id}\"",
        $"\"{namensraum.ToUpperInvariant()}-{id}\"",
        $"{namensraum}-{id}",
        $"\"{namensraum}-{id}",
        $"W/\"{namensraum}-{id}\"",
        $"w/\"{namensraum}-{id}\"",
        $"\"{id}\"",
        $"\"{namensraum}-{Ziffern(id, 0x0660)}\"",
        $"\"{namensraum}-{Ziffern(id, 0xFF10)}\"",
        $"\"{fremderNamensraum}-{id}\"",
        $"\"{namensraum}-{id}\" ",
        $"\"{namensraum}-{id}\" ​",
        $"\"{namensraum}-{id}\"Ã©"
    ];

    // Mehrere Angaben in einer Zeile: nur die genaue Zeichenkette zählt (E7).
    public static IReadOnlyList<string> Listen(string namensraum, int id, int andereId) =>
    [
        $"\"{namensraum}-{id}\", \"{namensraum}-{id}\"",
        $"\"{namensraum}-{id}\", \"{namensraum}-{andereId}\"",
        $"\"{namensraum}-{andereId}\", \"{namensraum}-{id}\"",
        $"\"{namensraum}-{id}\","
    ];

    // Zwei Köpfe If-Match, jeder für sich lesbar.
    public static IReadOnlyList<string[]> ZweiKoepfe(string namensraum, int id, int andereId) =>
    [
        [$"If-Match: \"{namensraum}-{id}\"", $"If-Match: \"{namensraum}-{id}\""],
        [$"If-Match: \"{namensraum}-{id}\"", $"If-Match: \"{namensraum}-{andereId}\""],
        [$"If-Match: \"{namensraum}-{andereId}\"", $"If-Match: \"{namensraum}-{id}\""]
    ];

    private static string Ziffern(int id, int nullziffer) =>
        string.Concat(id.ToString(CultureInfo.InvariantCulture).Select(ziffer => char.ConvertFromUtf32(nullziffer + (ziffer - '0'))));
}
