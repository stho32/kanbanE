using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

internal sealed record Ausweis(string Name, string? Sitzung, string? Bearer);

// Der Sichtbarkeitstest (ADR-0089, R00136, Angriffsmatrix I0090): jb hat kein Recht auf „Personal“. Gelesen wird jede Ausgabe — Rumpf und Köpfe — und nach
// dem Marker abgesucht und mit der Welt ohne „Personal“ verglichen. Die Menge der Wege kommt aus der Beschreibung, nie aus einer Liste hier.
internal sealed partial class Sichtbarkeitsprobe(Sichtbarkeitswelt mit, Sichtbarkeitswelt? ohne)
{
    private const string RechtFehlt = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private static readonly IReadOnlyDictionary<Guid, string> KeineNamen = new Dictionary<Guid, string>();

    // Diese beiden Wege tragen weder den Marker noch einen Sentinel im Rumpf (Personen und Stufen, keine Texte): ihre Positivkontrolle ist der Status 200.
    private static readonly IReadOnlyList<string> OhneMarkerImRumpf = ["/api/boards/{slug}/rechte", "/api/boards/{slug}/loeschfolgen", "/api/boards/{slug}/transkripte"];

    // Zusatzangaben, gültige und ungültige: dieselbe Anfrage an „Personal“ und an eine nicht vorhandene Adresse muss dieselbe Antwort bekommen (Drei Amigos).
    private static readonly IReadOnlyList<string> Zusatzangaben = ["", "?q=zqx7personal", "?limit=0", "?nach=m%C3%BCll", "?kartenProSpalte=9999", "?seite=99"];

    private Sichtbarkeitswelt Ohne => ohne ?? throw new InvalidOperationException("Diese Probe braucht die Welt ohne „Personal“.");

    public static IEnumerable<Ausweis> Ausweise(Sichtbarkeitswelt welt, bool nimmtKey)
    {
        yield return new Ausweis("jb mit Sitzung", welt.JbSitzung, null);
        yield return new Ausweis("ae mit Sitzung", welt.AeSitzung, null);
        yield return new Ausweis("fr mit Sitzung", welt.FrSitzung, null);
        yield return new Ausweis("jb mit Key", null, welt.JbBearer);
        yield return new Ausweis("ae mit Key", null, welt.AeBearer);
        _ = nimmtKey;
    }

    public static Task<Apiantwort> RufeAsync(Sichtbarkeitswelt welt, string pfad, Ausweis ausweis) => welt.LiesAsync(pfad, ausweis.Sitzung, ausweis.Bearer);

    public static string Fehlercode(Apiantwort antwort)
    {
        var istJson = antwort.Inhalt.StartsWith('{');
        if (!istJson)
        {
            return "";
        }

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var hatFehler = dokument.RootElement.TryGetProperty("fehler", out var fehler);
        if (!hatFehler)
        {
            return "";
        }

        return fehler.GetString() ?? "";
    }

    // Matrix Teil 2 (S1–S16, N1–N4, G): die Adresse von „Personal“ bekommt je Weg, Ausweis und Zusatzangabe dieselbe Antwort wie eine Adresse, die es nicht gibt;
    // nie 403 „Recht fehlt“; mi bekommt für dieselbe Adresse 200 (Positivkontrolle, sonst misst das Paar nichts).
    public async Task PruefeAdressenAsync()
    {
        var alle = await Lesewege.LiesAsync(mit);
        var wege = alle.Where(weg => weg.Wirkung is "board" or "aufgabe" && weg.Muster != "/api/ereignisse").ToList();
        Assert.That(wege, Has.Count.GreaterThanOrEqualTo(11), "Positivkontrolle: die Beschreibung nennt mindestens elf Board- und Aufgabenwege (den Strom ausgenommen)");
        var befunde = new List<string>();
        var proben = 0;
        foreach (var weg in wege)
        {
            foreach (var (personal, unbekannt, name) in Adresspaare(weg))
            {
                foreach (var ausweis in Ausweise(mit, weg.NimmtKey))
                {
                    foreach (var zusatz in Zusatzangaben)
                    {
                        var antwortP = await RufeAsync(mit, Lesewege.Pfad(weg, personal) + zusatz, ausweis);
                        var antwortU = await RufeAsync(mit, Lesewege.Pfad(weg, unbekannt) + zusatz, ausweis);
                        proben++;
                        befunde.AddRange(PruefeGleiche(weg, ausweis, $"{name}{zusatz}", antwortP, antwortU));
                    }
                }

                var hatKontrolle = !name.StartsWith("Spalte von Personal", StringComparison.Ordinal);
                if (hatKontrolle)
                {
                    befunde.AddRange(await PruefePositivkontrolleAsync(weg, personal, unbekannt, name));
                }
            }
        }

        TestContext.Out.WriteLine($"Adressen: {wege.Count} Wege, {proben} Paare aus Adresse von „Personal“ und nicht vorhandener Adresse.");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    private IEnumerable<string> PruefeGleiche(Leseweg weg, Ausweis ausweis, string fall, Apiantwort antwortP, Apiantwort antwortU)
    {
        var verrat = Markerscan.Funde(antwortP, Marker.Suchwerte);
        if (verrat.Count > 0)
        {
            yield return $"{weg.Name} {ausweis.Name} {fall}: Marker in der Antwort ({string.Join(", ", verrat)})";
        }

        foreach (var unterschied in Antwortvergleich.Unterschiede(weg.Name, antwortP, antwortU, KeineNamen, KeineNamen))
        {
            yield return $"{ausweis.Name} {fall}: {unterschied}";
        }

        var verlangtSitzung = ausweis.Bearer is not null && !weg.NimmtKey;
        if (verlangtSitzung)
        {
            var istRichtig = antwortP.Status == 403 && Fehlercode(antwortP) == SitzungErforderlich;
            if (!istRichtig)
            {
                yield return $"{weg.Name} {ausweis.Name}: erwartet 403 {SitzungErforderlich} (Weg nur mit Sitzung), war {antwortP.Status} {antwortP.Inhalt}";
            }

            yield break;
        }

        var verratenWegenRecht = antwortP.Status == 403 && Fehlercode(antwortP) == RechtFehlt;
        if (verratenWegenRecht)
        {
            yield return $"{weg.Name} {ausweis.Name} {fall}: 403 {RechtFehlt} verrät, dass es das Ziel gibt";
        }

        var istErwartet = antwortP.Status is 404 or 400;
        if (!istErwartet)
        {
            yield return $"{weg.Name} {ausweis.Name} {fall}: erwartet 404 (oder 400 für eine ungültige Zusatzangabe), war {antwortP.Status} {antwortP.Inhalt}";
        }
    }

    private async Task<IEnumerable<string>> PruefePositivkontrolleAsync(Leseweg weg, Adressziel personal, Adressziel unbekannt, string name)
    {
        var befunde = new List<string>();
        var miAuf = await RufeAsync(mit, Lesewege.Pfad(weg, personal), new Ausweis("mi", mit.Mi, null));
        var miAufUnbekannt = await RufeAsync(mit, Lesewege.Pfad(weg, unbekannt), new Ausweis("mi", mit.Mi, null));
        if (miAuf.Status != 200)
        {
            befunde.Add($"{weg.Name} {name}: Positivkontrolle als mi erwartet 200, war {miAuf.Status} {miAuf.Inhalt}");
            return befunde;
        }

        var unterscheidetSich = Antwortvergleich.Unterschiede(weg.Name, miAuf, miAufUnbekannt, KeineNamen, KeineNamen).Count > 0;
        if (!unterscheidetSich)
        {
            befunde.Add($"{weg.Name} {name}: Gegenprobe als mi — die Adresse von „Personal“ und die nicht vorhandene Antwort sind gleich, das Paar misst nichts");
        }

        var erwartetMarker = !OhneMarkerImRumpf.Contains(weg.Muster);
        if (erwartetMarker && Markerscan.Funde(miAuf, Marker.Suchwerte).Count == 0)
        {
            befunde.Add($"{weg.Name} {name}: Positivkontrolle als mi — kein Marker im Rumpf, der Scan wäre blind: {miAuf.Inhalt}");
        }

        return befunde;
    }

    // Je Weg die Paare (Adresse von „Personal“, Vergleichsadresse): Boardadresse; Guid; Kreisadresse gegen unbekannte Nummer und gegen unbekannten Kreis (E2).
    private IEnumerable<(Adressziel Personal, Adressziel Unbekannt, string Name)> Adresspaare(Leseweg weg)
    {
        var traegtKreisUndNummer = weg.Muster.Contains("{kreis}", StringComparison.Ordinal);
        if (traegtKreisUndNummer)
        {
            yield return (Adressziel.Personal(mit, true), Adressziel.Unbekannt(true), "Kreis und Nummer gegen unbekannte Nummer");
            yield return (Adressziel.Personal(mit, true), Adressziel.Unbekannt(true, kreisGibtEsNicht: true), "Kreis und Nummer gegen unbekannten Kreis");
            yield break;
        }

        var traegtAufgabe = weg.Muster.Contains("{guid}", StringComparison.Ordinal);
        if (traegtAufgabe)
        {
            yield return (Adressziel.Personal(mit, false), Adressziel.Unbekannt(false), "Guid");
            var nimmtKreisadresse = weg.Muster == "/api/aufgaben/{guid}";
            if (!nimmtKreisadresse)
            {
                yield break;
            }

            yield return (Adressziel.Personal(mit, true), Adressziel.Unbekannt(true), "Kreisadresse gegen unbekannte Nummer");
            yield return (Adressziel.Personal(mit, true), Adressziel.Unbekannt(true, kreisGibtEsNicht: true), "Kreisadresse gegen unbekannten Kreis");
            yield break;
        }

        yield return (Adressziel.Personal(mit, false), Adressziel.Unbekannt(false), "Slug");
        var traegtSpalte = weg.Muster.Contains("{id}", StringComparison.Ordinal);
        if (traegtSpalte)
        {
            // S5: die Spalte von „Personal“ unter dem Slug von „Entwicklung“ ist wie eine Spaltennummer, die es nicht gibt.
            yield return (new Adressziel(Marker.Entwicklung, "", mit.PersonalSpalte), new Adressziel(Marker.Entwicklung, "", 999999), "Spalte von Personal unter Entwicklung");
        }
    }

    // Matrix F1–F3, N7, N8: jeder lesende Weg der Beschreibung, mit gültigem Ziel aus „Entwicklung“, nach dem Marker abgesucht und mit der Welt ohne „Personal“
    // verglichen — unabhängig von der Wirkung, die der Weg nennt.
    public async Task PruefeMarkerscanUndDifferenzAsync()
    {
        var wege = await Lesewege.LiesAsync(mit);
        var wegeOhne = await Lesewege.LiesAsync(Ohne);
        Assert.That(wege.Select(weg => weg.Name), Is.EquivalentTo(wegeOhne.Select(weg => weg.Name)), "beide Welten nennen dieselben Wege");
        Assert.That(wege, Has.Count.GreaterThanOrEqualTo(wege.Count(weg => weg.Wirkung.Length > 0)), "jeder lesende Weg trägt eine Wirkung");
        Assert.That(wege.GroupBy(weg => weg.Wirkung).ToDictionary(gruppe => gruppe.Key, gruppe => gruppe.Count()),
            Is.EqualTo(Beschreibungspruefung.LesewegeJeWirkung), "die Zahl der Wege je Wirkung entspricht dem Inventar (A00144)");
        var befunde = new List<string>();
        var aufgerufen = 0;
        var zielMit = Adressziel.Entwicklung(mit);
        var zielOhne = Adressziel.Entwicklung(Ohne);
        foreach (var weg in wege.Where(IstAbtastbar))
        {
            foreach (var ausweis in Ausweise(mit, weg.NimmtKey).Where(ausweis => ausweis.Bearer is null || weg.NimmtKey))
            {
                var ausweisOhne = new Ausweis(ausweis.Name, ausweis.Sitzung is null ? null : SitzungDerAnderenWelt(ausweis), ausweis.Bearer is null ? null : BearerDerAnderenWelt(ausweis));
                var antwortMit = await RufeAsync(mit, Lesewege.Pfad(weg, zielMit), ausweis);
                var antwortOhne = await RufeAsync(Ohne, Lesewege.Pfad(weg, zielOhne), ausweisOhne);
                aufgerufen++;
                foreach (var fund in Markerscan.Funde(antwortMit, Marker.Suchwerte))
                {
                    befunde.Add($"{weg.Name} {ausweis.Name}: Marker gefunden — {fund}");
                }

                var gehoertDerInstanz = weg.Wirkung == "anonym";
                if (gehoertDerInstanz)
                {
                    continue;
                }

                foreach (var unterschied in Antwortvergleich.Unterschiede(weg.Name, antwortMit, antwortOhne, mit.Guidnamen(), Ohne.Guidnamen()))
                {
                    befunde.Add($"{ausweis.Name}: {unterschied}");
                }
            }
        }

        befunde.AddRange(await PruefePositivkontrolleDesScansAsync(wege));
        TestContext.Out.WriteLine($"Markerscan und Differenz: {wege.Count} lesende Wege, {aufgerufen} Aufrufe in je zwei Welten.");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    // Der Ereignisstrom bleibt offen und gehört in die Stromprobe; alle anderen lesenden Wege liefern eine endliche Antwort.
    private static bool IstAbtastbar(Leseweg weg) => weg.Muster != "/api/ereignisse";

    private string SitzungDerAnderenWelt(Ausweis ausweis) => ausweis.Name.StartsWith("jb", StringComparison.Ordinal) ? Ohne.JbSitzung
        : ausweis.Name.StartsWith("ae", StringComparison.Ordinal) ? Ohne.AeSitzung : Ohne.FrSitzung;

    private string BearerDerAnderenWelt(Ausweis ausweis) => ausweis.Name.StartsWith("jb", StringComparison.Ordinal) ? Ohne.JbBearer : Ohne.AeBearer;

    // F3: derselbe Scan als mi findet den Marker (sonst ist er blind); K6: Termine, Berichtsbasis und Fever von „Personal“ nennen die Sentinel.
    private async Task<IEnumerable<string>> PruefePositivkontrolleDesScansAsync(IReadOnlyList<Leseweg> wege)
    {
        var befunde = new List<string>();
        var mi = new Ausweis("mi", mit.Mi, null);
        var funde = 0;
        foreach (var weg in wege.Where(weg => IstAbtastbar(weg) && weg.Wirkung is "board" or "aufgabe" or "sichtbare" && !OhneMarkerImRumpf.Contains(weg.Muster)))
        {
            var ziel = weg.Wirkung == "aufgabe" || weg.Muster.Contains("{slug}", StringComparison.Ordinal) ? Adressziel.Personal(mit, false) : Adressziel.Entwicklung(mit);
            var antwort = await RufeAsync(mit, Lesewege.Pfad(weg, ziel), mi);
            var hatFund = Markerscan.Funde(antwort, Marker.Suchwerte).Count > 0;
            if (hatFund)
            {
                funde++;
            }
            else if (weg.Wirkung != "sichtbare")
            {
                befunde.Add($"{weg.Name}: als mi auf „Personal“ kein Marker — der Scan wäre für diesen Weg blind (Status {antwort.Status})");
            }
        }

        if (funde < 8)
        {
            befunde.Add($"Positivkontrolle: nur {funde} Wege zeigen mi den Marker, erwartet mindestens acht");
        }

        return befunde;
    }
}
