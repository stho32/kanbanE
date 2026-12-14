using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Superadmin;

// R00137 US-2 (Angriffsmatrix I0093 S3): jeder lesende Weg mit Wirkung „board“, „aufgabe“ oder „sichtbare“ aus GET /api/endpunkte, für „Personal“ als sa (ohne
// Rechtezeile) und als mi (Administratorin) gerufen, in der Marker-Welt aus I0090. Verglichen wird gegen mi, nicht gegen „Marker da“: Wege wie `…/rechte` tragen
// keinen Marker und antworten trotzdem richtig. Den offenen Ereignisstrom lesen die Stromfälle.
internal sealed class Lesewegeabtastung(Sichtbarkeitswelt welt)
{
    private const string Slugfeld = "\"slug\":\"zqx7personal\"";
    private string _bearer = "";

    public async Task<Lesewegeabtastung> BereiteAsync()
    {
        var key = await new ApiKeyApi(welt.Instanz).LegeAnAsync("sa-key", welt.Superadmin);
        Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
        _bearer = $"Bearer {BenutzerAnlegen.TextfeldAus(key, "schluessel")}";
        return this;
    }

    public async Task<IReadOnlyList<Leseweg>> WegeAsync()
    {
        var alle = await Lesewege.LiesAsync(welt);
        var menge = alle.Where(weg => weg.Wirkung is "board" or "aufgabe" or "sichtbare").ToList();
        Assert.That(menge, Has.Count.GreaterThanOrEqualTo(15), "Untergrenze: die Beschreibung nennt mindestens 15 Lesewege (10 board, 2 aufgabe, 3 sichtbare)");
        return menge;
    }

    private const string Aufgabenliste = "/api/aufgaben";

    // Pfad eines Wegs für „Personal“; die Mengenwege fragen mit der Suche nach dem Marker.
    public static string Pfad(Leseweg weg, Sichtbarkeitswelt welt)
    {
        if (weg.Wirkung == "sichtbare" && weg.Muster == Aufgabenliste)
        {
            return weg.Muster + "?limit=200";
        }

        if (weg.Wirkung == "sichtbare")
        {
            return weg.Muster + "?q=" + Marker.Text;
        }

        return Lesewege.Pfad(weg, Adressziel.Personal(welt, false));
    }

    public async Task<IReadOnlyList<string>> VergleicheAsync(bool mitKey)
    {
        var abweichungen = new List<string>();
        var wegeMitMarker = 0;
        foreach (var weg in (await WegeAsync()).Where(weg => weg.Muster != "/api/ereignisse"))
        {
            var pfad = Pfad(weg, welt);
            var alsMi = await welt.LiesAsync(pfad, welt.Mi);
            if (alsMi.Status != 200)
            {
                abweichungen.Add($"{weg.Name}: Positivkontrolle als mi erwartet 200, war {alsMi.Status} {alsMi.Inhalt}");
                continue;
            }

            Apiantwort alsSa;
            if (mitKey && !weg.NimmtKey)
            {
                alsSa = await welt.LiesAsync(pfad, null, _bearer);
                abweichungen.AddRange(PruefeSitzungswegMitKey(weg, alsSa));
                continue;
            }

            if (mitKey)
            {
                alsSa = await welt.LiesAsync(pfad, null, _bearer);
            }
            else
            {
                alsSa = await welt.LiesAsync(pfad, welt.Superadmin);
            }

            var zugang = mitKey ? "sa mit Key" : "sa mit Sitzung";
            if (alsSa.Status != alsMi.Status)
            {
                abweichungen.Add($"{weg.Name}: {zugang} bekommt {alsSa.Status} {alsSa.Inhalt}, mi bekommt {alsMi.Status}");
                continue;
            }

            var beiMi = Zaehle(alsMi);
            var beiSa = Zaehle(alsSa);
            if (beiSa != beiMi)
            {
                abweichungen.Add($"{weg.Name}: {zugang} sieht {beiSa} Fundstellen des Markers, mi sieht {beiMi}");
            }

            if (beiMi > 0)
            {
                wegeMitMarker++;
            }

            abweichungen.AddRange(PruefeMengenweg(weg, alsMi, alsSa, zugang));
        }

        if (wegeMitMarker < 8)
        {
            abweichungen.Add($"Positivkontrolle: nur {wegeMitMarker} Wege zeigen mi den Marker, erwartet mindestens acht — der Scan wäre blind");
        }

        return abweichungen;
    }

    // S3.3 Gegenprobe: jb bekommt für „Personal“ je Weg 404 wie für ein Ziel, das es nicht gibt, und sieht keinen Marker — der Vergleich misst also Unterschiede.
    public async Task<IReadOnlyList<string>> PruefeGegenprobeJbAsync()
    {
        var abweichungen = new List<string>();
        var abgewiesen = 0;
        foreach (var weg in (await WegeAsync()).Where(weg => weg.Wirkung is "board" or "aufgabe" && weg.Muster != "/api/ereignisse"))
        {
            var alsJb = await welt.LiesAsync(Pfad(weg, welt), welt.JbSitzung);
            if (alsJb.Status == 404 && Zaehle(alsJb) == 0)
            {
                abgewiesen++;
                continue;
            }

            abweichungen.Add($"{weg.Name}: jb bekommt {alsJb.Status} mit {Zaehle(alsJb)} Fundstellen, erwartet 404 ohne Marker");
        }

        Assert.That(abgewiesen, Is.GreaterThanOrEqualTo(11), "Positivkontrolle: mindestens elf Board- und Aufgabenwege sind für jb abgewiesen");
        return abweichungen;
    }

    // S3.4, S2.11: der Strom von „Personal“ erreicht sa (mit Sitzung und mit Key) wie mi — je Handlung von mi genau eine Zeile, auf das Ereignis gewartet, nie im Raster.
    public async Task<IReadOnlyList<string>> PruefeStromAsync()
    {
        var abweichungen = new List<string>();
        foreach (var (name, sitzung, bearer) in new (string, string?, string?)[] { ("sa mit Sitzung", welt.Superadmin, null), ("sa mit Key", null, _bearer), ("mi", welt.Mi, null) })
        {
            using var strom = await welt.Instanz.OeffneStromAsync($"/api/ereignisse?board={Marker.Slug}", sitzung, bearer, 20);
            if (strom.Status != 200)
            {
                abweichungen.Add($"{name}: der Strom von „Personal“ öffnet nicht: {strom.Status} {strom.Inhalt}");
                continue;
            }

            for (var runde = 1; runde <= 2; runde++)
            {
                var angelegt = await welt.ReicheAsync("POST", "/api/aufgaben", new { titel = $"{Marker.Text} Strom {name} {runde}", board = Marker.Slug });
                var guid = angelegt.GetProperty("id").GetGuid();
                var zeile = await strom.LiesNaechstenAsync();
                var istRichtig = zeile is { Art: "aufgabe.angelegt" } && zeile.Daten.Contains(guid.ToString(), StringComparison.OrdinalIgnoreCase);
                if (!istRichtig)
                {
                    abweichungen.Add($"{name}, Handlung {runde}: erwartet genau die Zeile aufgabe.angelegt zu {guid}, war {zeile?.Art} {zeile?.Daten}");
                }
            }
        }

        return abweichungen;
    }

    // Jede Fundstelle des Markers und der Sentinel im Rumpf, ohne Beachtung von Groß- und Kleinschreibung.
    public static int Zaehle(Apiantwort antwort)
    {
        var summe = 0;
        foreach (var wert in Marker.Suchwerte)
        {
            var rest = antwort.Inhalt;
            var stelle = rest.IndexOf(wert, StringComparison.OrdinalIgnoreCase);
            while (stelle >= 0)
            {
                summe++;
                rest = rest[(stelle + wert.Length)..];
                stelle = rest.IndexOf(wert, StringComparison.OrdinalIgnoreCase);
            }
        }

        return summe;
    }

    private static IEnumerable<string> PruefeSitzungswegMitKey(Leseweg weg, Apiantwort alsSa)
    {
        var istRichtig = alsSa.Status == 403 && Sichtbarkeitsprobe.Fehlercode(alsSa) == "anmeldung.sitzung-erforderlich";
        if (!istRichtig)
        {
            yield return $"{weg.Name}: sa mit Key bekommt {alsSa.Status} {alsSa.Inhalt}, erwartet 403 anmeldung.sitzung-erforderlich (Weg nur mit Sitzung)";
        }
    }

    // Die Mengenwege nennen „Personal“ genau einmal (Liste, Suche), die Übersicht trägt die Rolle „über Superadmin“, das Archiv nennt es nicht.
    private static IEnumerable<string> PruefeMengenweg(Leseweg weg, Apiantwort alsMi, Apiantwort alsSa, string zugang)
    {
        // Die Aufgabenliste trägt den Slug je Aufgabe und Board, nicht einmal je Liste: sie hat ihren eigenen Vergleich (Sichtbarkeitstest und Liste über die Schnittstelle).
        if (weg.Wirkung != "sichtbare" || weg.Muster == Aufgabenliste)
        {
            yield break;
        }

        var erwartet = weg.Muster == "/api/archivierte-boards" ? 0 : 1;
        var beiSa = Zaehle(alsSa, Slugfeld);
        var beiMi = Zaehle(alsMi, Slugfeld);
        if (beiSa != erwartet || beiMi != erwartet)
        {
            yield return $"{weg.Name}: „Personal“ steht bei {zugang} {beiSa}-mal, bei mi {beiMi}-mal, erwartet je {erwartet}";
        }

        if (weg.Muster != "/api/board-uebersicht")
        {
            yield break;
        }

        var eintrag = Eintrag(alsSa);
        var istUeberSuperadmin = eintrag.GetProperty("ueberSuperadmin").GetBoolean() && eintrag.GetProperty("rolle").GetString() == "administrator";
        if (!istUeberSuperadmin)
        {
            yield return $"{weg.Name}: die Übersicht nennt für {zugang} nicht die Rolle „über Superadmin“: {eintrag}";
        }

        if (Eintrag(alsMi).GetProperty("ueberSuperadmin").GetBoolean())
        {
            yield return $"{weg.Name}: die Übersicht nennt für mi „über Superadmin“, sie ist Administratorin mit Zeile";
        }
    }

    private static JsonElement Eintrag(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("boards").EnumerateArray()
            .Single(eintrag => eintrag.GetProperty("slug").GetString() == Marker.Slug).Clone();
    }

    private static int Zaehle(Apiantwort antwort, string text) => (antwort.Inhalt.Length - antwort.Inhalt.Replace(text, "", StringComparison.Ordinal).Length) / text.Length;
}
