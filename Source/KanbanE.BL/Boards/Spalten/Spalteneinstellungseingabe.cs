using System.Text.Json;

namespace KanbanE.BL.Boards.Spalten;

// Der Körper von `PATCH …/spalten/{id}/einstellungen` als geschlossene Menge: eine Änderung oder die erste Abweisung (ADR-0103 Entscheidungen 2 und 3).
// Die Form des Körpers (kein Objekt, leer, unbekanntes oder doppeltes Feld, an jeder Stelle) ist `anfrage.ungueltig`; ein bekanntes Feld mit falschem Typ oder Wert ist das Fehlerwort des Feldes,
// der erste Fehler in fester Reihenfolge wipGrenze, notiz, farbe, eigentuemer, datumstrenner. Nichts im Fehler nennt den Körper (kein Echo von Namen oder Werten).
// Alles hängt nur vom Text des Körpers ab und läuft vor jeder Abfrage und vor der Sperre.
public abstract record Spalteneinstellungseingabe
{
    public const string FormUngueltig = "anfrage.ungueltig";

    private Spalteneinstellungseingabe() { }

    public sealed record Aenderung(Spalteneinstellungsaenderung Wert) : Spalteneinstellungseingabe;
    public sealed record Abgewiesen(string Fehlercode) : Spalteneinstellungseingabe;

    public static Spalteneinstellungseingabe Lies(JsonElement koerper)
    {
        var felder = LiesFelder(koerper);
        if (felder is null)
        {
            return new Abgewiesen(FormUngueltig);
        }

        var wip = Lies(felder, Spalteneinstellungsfelder.WipGrenze, Spalteneinstellungswerte.WipUngueltig, Spalteneinstellungswerte.PruefeWipGrenze);
        var notiz = LiesNotiz(felder);
        var farbe = Lies(felder, Spalteneinstellungsfelder.Farbe, Spalteneinstellungswerte.FarbeUngueltig, Spalteneinstellungswerte.PruefeFarbe);
        var eigentuemer = Lies(felder, Spalteneinstellungsfelder.Eigentuemer, Spalteneinstellungswerte.EigentuemerUngueltig, Spalteneinstellungswerte.PruefeEigentuemer);
        var trenner = LiesTrenner(felder);

        var ersterFehler = new[] { wip.Fehler, notiz.Fehler, farbe.Fehler, eigentuemer.Fehler, trenner.Fehler }.FirstOrDefault(fehler => fehler is not null);
        if (ersterFehler is not null)
        {
            return new Abgewiesen(ersterFehler);
        }

        return new Aenderung(new Spalteneinstellungsaenderung(wip.Angabe, notiz.Angabe, farbe.Angabe, eigentuemer.Angabe, trenner.Angabe));
    }

    // null heißt: die Form des Körpers ist ungültig. Gelesen wird mit einem Durchlauf, der doppelte Schlüssel an jeder Stelle sieht (TryGetProperty sähe nur einen).
    private static Dictionary<string, JsonElement>? LiesFelder(JsonElement koerper)
    {
        var istObjekt = koerper.ValueKind == JsonValueKind.Object;
        if (!istObjekt || HatDoppelteSchluessel(koerper))
        {
            return null;
        }

        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var eigenschaft in koerper.EnumerateObject())
        {
            var istBekannt = Spalteneinstellungsfelder.Alle.Contains(eigenschaft.Name);
            if (!istBekannt)
            {
                return null;
            }

            felder[eigenschaft.Name] = eigenschaft.Value;
        }

        var nenntKeinFeld = felder.Count == 0;
        if (nenntKeinFeld)
        {
            return null;
        }

        return felder;
    }

    private static bool HatDoppelteSchluessel(JsonElement wert)
    {
        if (wert.ValueKind == JsonValueKind.Array)
        {
            return wert.EnumerateArray().Any(HatDoppelteSchluessel);
        }

        if (wert.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var namen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var eigenschaft in wert.EnumerateObject())
        {
            var istDoppelt = !namen.Add(eigenschaft.Name) || HatDoppelteSchluessel(eigenschaft.Value);
            if (istDoppelt)
            {
                return true;
            }
        }

        return false;
    }

    private static Gelesen<T> Lies<T>(Dictionary<string, JsonElement> felder, string name, string fehlercode, Func<JsonElement, T?> pruefe) where T : struct
    {
        var istGenannt = felder.TryGetValue(name, out var wert);
        if (!istGenannt)
        {
            return new Gelesen<T>(default, null);
        }

        if (wert.ValueKind == JsonValueKind.Null)
        {
            return new Gelesen<T>(Spaltenangabe<T>.Zuruecksetzen, null);
        }

        var gepruefter = pruefe(wert);
        if (gepruefter is null)
        {
            return new Gelesen<T>(default, fehlercode);
        }

        return new Gelesen<T>(Spaltenangabe<T>.Setze(gepruefter.Value), null);
    }

    private static Gelesen<string> Lies(Dictionary<string, JsonElement> felder, string name, string fehlercode, Func<JsonElement, string?> pruefe)
    {
        var istGenannt = felder.TryGetValue(name, out var wert);
        if (!istGenannt)
        {
            return new Gelesen<string>(default, null);
        }

        if (wert.ValueKind == JsonValueKind.Null)
        {
            return new Gelesen<string>(Spaltenangabe<string>.Zuruecksetzen, null);
        }

        var gepruefter = pruefe(wert);
        if (gepruefter is null)
        {
            return new Gelesen<string>(default, fehlercode);
        }

        return new Gelesen<string>(Spaltenangabe<string>.Setze(gepruefter), null);
    }

    private static Gelesen<string> LiesNotiz(Dictionary<string, JsonElement> felder)
    {
        var istGenannt = felder.TryGetValue(Spalteneinstellungsfelder.Notiz, out var wert);
        if (!istGenannt)
        {
            return new Gelesen<string>(default, null);
        }

        if (wert.ValueKind == JsonValueKind.Null)
        {
            return new Gelesen<string>(Spaltenangabe<string>.Zuruecksetzen, null);
        }

        return Spalteneinstellungswerte.PruefeNotiz(wert) switch
        {
            Notizergebnis.Gueltig gueltig => new Gelesen<string>(Spaltenangabe<string>.Setze(gueltig.Text), null),
            Notizergebnis.Abgewiesen abgewiesen => new Gelesen<string>(default, abgewiesen.Fehlercode),
            _ => throw new InvalidOperationException("Das Ergebnis der Notizprüfung ist unbekannt.")
        };
    }

    // Der Datums-Trenner kennt kein „zurücksetzen“: null ist ungültig.
    private static Gelesen<bool> LiesTrenner(Dictionary<string, JsonElement> felder)
    {
        var istGenannt = felder.TryGetValue(Spalteneinstellungsfelder.Datumstrenner, out var wert);
        if (!istGenannt)
        {
            return new Gelesen<bool>(default, null);
        }

        var gepruefter = Spalteneinstellungswerte.PruefeDatumstrenner(wert);
        if (gepruefter is null)
        {
            return new Gelesen<bool>(default, Spalteneinstellungswerte.DatumstrennerUngueltig);
        }

        return new Gelesen<bool>(Spaltenangabe<bool>.Setze(gepruefter.Value), null);
    }

    private readonly record struct Gelesen<T>(Spaltenangabe<T> Angabe, string? Fehler) where T : notnull;
}
