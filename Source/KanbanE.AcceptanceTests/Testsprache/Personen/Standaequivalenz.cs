using System.Collections.Immutable;
using System.Text;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

internal enum Wechselakteur
{
    Superadmin,
    Mi,
    Key,
    Keiner
}

// Eine Zeile der Angriffsmatrix mit Wechsel: Ziel ist die Person bzw. Anwendung, deren Stand „richtig“ heißt (bei 404-Zeilen irgendeine).
internal sealed record Wechselzeile(string Name, string Ziel, string Pfad, string Koerper, Wechselakteur Akteur, ImmutableArray<string> Koepfe, int Status);

// Eine Testwelt, in der Wechselzeilen laufen: für Personen und für Anwendungen dieselbe Form, damit die Äquivalenzprobe nicht auseinanderläuft.
internal interface IWechselwelt
{
    string StandVon(string ziel);

    Task<Rohantwort> WechselAsync(Wechselzeile zeile, string? stand);

    // Was sich zwischen zwei gleich initialisierten Welten vergleichen lässt: Kürzel, Registerzeilen, Zeilenzahlen — keine Zeitstempel, keine Kennungen.
    Task<string> GestaltAsync();

    // Alles, was eine Abweisung nicht ändern darf, innerhalb derselben Welt Zeichen für Zeichen.
    Task<string> ExakterZustandAsync();
}

// Angriffsmatrix I0199 G19 und I0201 G9 (Allquantor): jede Wechselzeile einmal ohne und einmal mit dem eigenen Stand, in zwei gleich initialisierten Welten
// nacheinander in derselben Reihenfolge. Gleicher Status, byte-gleicher Rumpf, gleiche Köpfe, gleiche Zustandsänderung — der Stand ändert nur dort etwas,
// wo er fremd ist.
internal static class Standaequivalenz
{
    public static async Task PruefeAsync(IWechselwelt ohneStand, IWechselwelt mitStand, IReadOnlyList<Wechselzeile> zeilen)
    {
        Assert.That(await mitStand.GestaltAsync(), Is.EqualTo(await ohneStand.GestaltAsync()), "beide Welten sind gleich initialisiert");
        foreach (var zeile in zeilen)
        {
            var vorherOhne = await ohneStand.ExakterZustandAsync();
            var vorherMit = await mitStand.ExakterZustandAsync();

            var ohne = await ohneStand.WechselAsync(zeile, null);
            var mit = await mitStand.WechselAsync(zeile, mitStand.StandVon(zeile.Ziel));

            Assert.That((ohne.Status, mit.Status), Is.EqualTo((zeile.Status, zeile.Status)), $"{zeile.Name}: Status ohne und mit Stand");
            Assert.That(mit.Koerper, Is.EqualTo(ohne.Koerper), $"{zeile.Name}: Rumpf byte-gleich ({Encoding.UTF8.GetString(ohne.Koerper)})");
            Assert.That(mit.VergleichbareKopfzeilen, Is.EqualTo(ohne.VergleichbareKopfzeilen), $"{zeile.Name}: Köpfe");
            Assert.That(await mitStand.GestaltAsync(), Is.EqualTo(await ohneStand.GestaltAsync()), $"{zeile.Name}: gleiche Zustandsänderung");
            var istGeschrieben = zeile.Status == 200;
            Assert.That(await ohneStand.ExakterZustandAsync() != vorherOhne, Is.EqualTo(istGeschrieben), $"{zeile.Name}: ohne Stand geschrieben");
            Assert.That(await mitStand.ExakterZustandAsync() != vorherMit, Is.EqualTo(istGeschrieben), $"{zeile.Name}: mit Stand geschrieben");
        }
    }

    // Das Kürzel im Pfad in allen Verkleidungen (P1–P5 beider Matrizen): je 404, nie das Ziel. Ab zwei Zeichen.
    public static IReadOnlyList<(string Name, string Pfad)> PfadVarianten(string kuerzel) =>
    [
        ("Großbuchstaben", kuerzel.ToUpperInvariant()),
        ("Leerzeichen hinten", kuerzel + "%20"),
        ("Leerzeichen vorn", "%20" + kuerzel),
        ("Plus hinten", kuerzel + "+"),
        ("Tabulator", kuerzel + "%09"),
        ("geschütztes Leerzeichen", kuerzel + "%C2%A0"),
        ("Nullbreitenzeichen", kuerzel + "%E2%80%8B"),
        ("Vollbreite", string.Concat(kuerzel.Select(zeichen => Uri.EscapeDataString(char.ConvertFromUtf32(0xFF41 + (zeichen - 'a')))))),
        ("kombinierender Akzent", kuerzel + "%CC%81"),
        ("doppelt kodiert", $"{kuerzel[0]}%25{Convert.ToHexString([(byte)kuerzel[1]]).ToLowerInvariant()}"),
        ("Schrägstrich", kuerzel + "%2F"),
        ("neun Zeichen", kuerzel.PadRight(9, 'x'))
    ];

    // Ein neues Kürzel in allen ungültigen Formen (N1): je 400.
    public static IReadOnlyList<(string Name, string Neu)> UngueltigeKuerzel(string gueltig) =>
    [
        ("Großbuchstaben", gueltig.ToUpperInvariant()),
        ("Leerzeichen hinten", gueltig + " "),
        ("Leerzeichen vorn", " " + gueltig),
        ("Bindestrich", gueltig[0] + "-" + gueltig[1..]),
        ("Tabulator", gueltig + "\t"),
        ("Vollbreite", string.Concat(gueltig.Select(zeichen => char.ConvertFromUtf32(0xFF41 + (zeichen - 'a'))))),
        ("kyrillisches о", gueltig[..^1] + "о"),
        ("Nullbreitenzeichen", gueltig + "​"),
        ("leer", ""),
        ("neun Zeichen", gueltig.PadRight(9, 'x'))
    ];

    // Körper, die nicht als Wechsel gelesen werden (N3, N5): je 400.
    public static IReadOnlyList<(string Name, string Koerper)> UnlesbareKoerper(string neu) =>
    [
        ("Typ von neu", """{"neu":5,"bestaetigt":true}"""),
        ("Liste statt Wert", $$"""{"neu":["{{neu}}"],"bestaetigt":true}"""),
        ("neu null", """{"neu":null,"bestaetigt":true}"""),
        ("neu fehlt", """{"bestaetigt":true}"""),
        ("Liste als Körper", "[]"),
        ("kein JSON", "kein json"),
        ("bestätigt fehlt", $$"""{"neu":"{{neu}}"}"""),
        ("bestätigt false", $$"""{"neu":"{{neu}}","bestaetigt":false}"""),
        ("bestätigt null", $$"""{"neu":"{{neu}}","bestaetigt":null}"""),
        ("bestätigt als Text", $$"""{"neu":"{{neu}}","bestaetigt":"true"}"""),
        ("bestätigt als Zahl", $$"""{"neu":"{{neu}}","bestaetigt":1}"""),
        ("bestätigt in Liste", $$"""{"neu":"{{neu}}","bestaetigt":[true]}"""),
        ("bestätigt als Objekt", $$$"""{"neu":"{{{neu}}}","bestaetigt":{}}""")
    ];

    // Die Zeilen, die für Personen wie Anwendungen gleich gelten (A, P, N); die Welt ergänzt ihre eigenen.
    public static List<Wechselzeile> GemeinsameZeilen(string ziel, string neuGueltig, string ungueltigGrundform, string vergebenes, string unbekannt)
    {
        var zeilen = new List<Wechselzeile>();

        void Fuege(string name, string pfad, string koerper, int status, Wechselakteur akteur = Wechselakteur.Superadmin, params string[] koepfe) =>
            zeilen.Add(new Wechselzeile(name, ziel, pfad, koerper, akteur, [.. koepfe], status));

        var gueltig = KuerzelApi.Bestaetigt(neuGueltig);
        Fuege("unbekannt", unbekannt, gueltig, 404);
        foreach (var (name, pfad) in PfadVarianten(ziel))
        {
            Fuege($"Pfad: {name}", pfad, gueltig, 404);
        }

        foreach (var (name, neu) in UngueltigeKuerzel(ungueltigGrundform))
        {
            Fuege($"neu ungültig: {name}", ziel, KuerzelApi.Bestaetigt(neu), 400);
        }

        Fuege("neu unverändert", ziel, KuerzelApi.Bestaetigt(ziel), 400);
        Fuege("neu vergeben", ziel, KuerzelApi.Bestaetigt(vergebenes), 409);
        foreach (var (name, koerper) in UnlesbareKoerper(neuGueltig))
        {
            Fuege($"Körper: {name}", ziel, koerper, 400);
        }

        Fuege("ohne Recht", ziel, gueltig, 403, Wechselakteur.Mi);
        Fuege("Key", ziel, gueltig, 403, Wechselakteur.Key);
        Fuege("ohne Anmeldung", ziel, gueltig, 401, Wechselakteur.Keiner);
        Fuege("fremde Herkunft", ziel, gueltig, 403, Wechselakteur.Superadmin, "Origin: https://boese.example");
        Fuege("Inhaltstyp", ziel, gueltig, 415, Wechselakteur.Superadmin, "Content-Type: text/plain");
        Fuege("zu groß", ziel, new string(' ', 16385), 413);
        return zeilen;
    }
}
