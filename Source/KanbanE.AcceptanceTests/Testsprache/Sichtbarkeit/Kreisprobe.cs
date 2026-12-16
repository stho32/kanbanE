using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Testsprache zu R00158 (Angriffsmatrix I0260): eine Aufgabe der Welt mit geteilten Aufgaben unter ihrem Weltnamen lesen und die Nummer, den Kreis und die Boards aus der Antwort holen.
internal static class Kreisprobe
{
    public static async Task<JsonElement> LiesAufgabeAsync(Sichtbarkeitswelt welt, string weltname, Ausweis ausweis)
    {
        var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, $"/api/aufgaben/{welt.Aufgaben[weltname]}", ausweis);
        Assert.That(antwort.Status, Is.EqualTo(200), $"{ausweis.Name} liest {weltname}: {antwort.Inhalt}");
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    // Die Anzeige der Nummer („zqx7personal#2“); null, wenn die Nummer fehlt.
    public static string? Anzeige(JsonElement aufgabeOderQuelle)
    {
        var nummer = aufgabeOderQuelle.GetProperty("nummer");
        if (nummer.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return nummer.GetProperty("anzeige").GetString();
    }

    public static string[] Boards(JsonElement aufgabe) =>
        aufgabe.GetProperty("boards").EnumerateArray().Select(board => board.GetProperty("slug").GetString()!).ToArray();
}
