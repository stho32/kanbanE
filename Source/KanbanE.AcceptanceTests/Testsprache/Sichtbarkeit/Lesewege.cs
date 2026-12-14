using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

internal sealed record Leseweg(string Muster, string Wirkung, string? Mindeststufe, string Zugangsgrenze)
{
    public string Name => $"GET {Muster}";

    public bool NimmtKey => Zugangsgrenze == "auch-key";
}

// Die Menge der lesenden Wege liest der Test aus GET /api/endpunkte (R00136, Kriterium „Erster Test“): ein Weg, der dort fehlt, wird nie abgetastet, ein
// Weg ohne Wirkung scheitert schon am Start. Nie aus einer Liste im Test.
internal static class Lesewege
{
    public static async Task<IReadOnlyList<Leseweg>> LiesAsync(Sichtbarkeitswelt welt)
    {
        var liste = await welt.LiesAsync("/api/endpunkte", null);
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        TestContext.Out.WriteLine($"Kurzform GET /api/endpunkte: {System.Text.Encoding.UTF8.GetByteCount(liste.Inhalt)} B");
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var wege = new List<Leseweg>();
        foreach (var eintrag in dokument.RootElement.GetProperty("endpunkte").EnumerateArray())
        {
            var istLesend = eintrag.GetProperty("methode").GetString() == "GET";
            if (!istLesend)
            {
                continue;
            }

            string? stufe = null;
            if (eintrag.TryGetProperty("mindeststufe", out var mindeststufe))
            {
                stufe = mindeststufe.GetString();
            }

            Assert.That(eintrag.TryGetProperty("wirkung", out var wirkung), Is.True, $"GET {eintrag.GetProperty("pfad").GetString()} nennt keine Wirkung");
            wege.Add(new Leseweg(BeschreibungApi.OhneRoutenbedingung(eintrag.GetProperty("pfad").GetString()!), wirkung.GetString()!, stufe,
                eintrag.GetProperty("zugangsgrenze").GetString()!));
        }

        return wege;
    }

    // Setzt die Pfadteile eines Wegs ein; Kennungen, die der Weg nicht trägt, bleiben unbenutzt.
    public static string Pfad(Leseweg weg, Adressziel ziel) => weg.Muster
        .Replace("{slug}", Uri.EscapeDataString(ziel.Board), StringComparison.Ordinal)
        .Replace("{id}", ziel.Spalte.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
        .Replace("{guid}", ziel.Aufgabe, StringComparison.Ordinal)
        .Replace("{kreis}", ziel.Kreis, StringComparison.Ordinal)
        .Replace("{nummer}", ziel.Nummer, StringComparison.Ordinal)
        .Replace("{kuerzel}", weg.Muster.Contains("anwendungen", StringComparison.Ordinal) ? "kd" : "mi", StringComparison.Ordinal);
}

// Was ein Weg als Ziel bekommt: das Board, die Aufgabe (Guid oder Kreisadresse) und die Spalte.
internal sealed record Adressziel(string Board, string Aufgabe, int Spalte, string Kreis = "", string Nummer = "")
{
    public static Adressziel Entwicklung(Sichtbarkeitswelt welt) =>
        new(Marker.Entwicklung, welt.Aufgaben[$"{Marker.Entwicklung}#3"].ToString(), welt.Spalte, Marker.Entwicklung, "3");

    // Die Adresse von „Personal“: Slug, Guid der Aufgabe nur auf „Personal“ und ihre Kreisadresse (Matrix E2: `<kreis>#<nr>`, nie `ZQX-1`).
    public static Adressziel Personal(Sichtbarkeitswelt welt, bool alsKreisadresse) =>
        new(Marker.Slug, alsKreisadresse ? $"{Marker.Slug}%231" : welt.Aufgaben[$"{Marker.Slug}#1"].ToString(), welt.PersonalSpalte, Marker.Slug, "1");

    // Die Vergleichsadressen, die es nicht gibt: dieselbe Form wie die von „Personal“.
    public static Adressziel Unbekannt(bool alsKreisadresse, bool kreisGibtEsNicht = false)
    {
        if (!alsKreisadresse)
        {
            return new("gibt-es-nicht", Guid.NewGuid().ToString(), 1, "gibt-es-nicht", "1");
        }

        if (kreisGibtEsNicht)
        {
            return new("gibt-es-nicht", "gibt-es-nicht%231", 1, "gibt-es-nicht", "1");
        }

        return new("gibt-es-nicht", $"{Marker.Entwicklung}%23999", 1, Marker.Entwicklung, "999");
    }
}
