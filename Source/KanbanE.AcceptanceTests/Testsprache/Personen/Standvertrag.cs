using System.Globalization;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// Der Vertrag des Stands (If-Match) ist für Personen und Anwendungen derselbe (Angriffsmatrix I0199 G12–G16, I0201 G3–G4, E9):
// eine Quelle für die Angaben, die nie das Ziel meinen, damit die beiden Wege nicht auseinanderlaufen.
internal static class Standvertrag
{
    private const int UeberlangAb = 32 * 1024;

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
        $"\"{namensraum}-{id}\"\u00e9"
    ];

    // Was ein Wechsel mit dieser Angabe antworten darf (G12–G16, I0201 G4): alles Lesbare ohne Nicht-ASCII ist 412; Bytes oberhalb von ASCII lässt Kestrel
    // vor dem Programm abweisen (400) oder das Programm weist sie ab (412); eine Kopfzeile über der Grenze der Kopfgröße 431 oder 412 — nie 500, nie 200.
    public static IReadOnlyList<int> ErlaubteStatus(string angabe)
    {
        if (angabe.Length > UeberlangAb)
        {
            return [412, 431];
        }

        return angabe.All(zeichen => zeichen < 128) ? [412] : [400, 412];
    }

    // Eine Kopfzeile, die Kestrels Grenze für alle Köpfe (32 KiB) übersteigt: 412 oder 431 (I0201 G4, 40 KiB).
    public static string UeberlangeAngabe(string namensraum) => "\"" + namensraum + "-" + new string('1', 40 * 1024) + "\"";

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
