using System.Text.Json;
using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.Web.Aufgaben;

// Liest den Körper eines PATCH ohne Jsonanfrage.Textfeld: dort wären „fehlt“, „kein Text“ und „einzelnes Ersatzzeichen“ gleich,
// hier ist nur „fehlt“ ein „bleibt“ (Angriffsmatrix I0102 C9, D2; I0101 C2). Doppelte und unbekannte Felder sind keine Lesart (E2, C1).
// Ein Wert falschen Typs bekommt den Code seines Felds, nie „bleibt“; die Klasse kennt nur klasse.unbekannt (Entscheidung F5).
internal static class Aenderungsanfrageleser
{
    private const string Beschreibungsfeld = "beschreibung";
    private const string Versionsfeld = "version";
    private const string Titelfeld = "titel";
    private const string Klassenfeld = "klasse";
    private const string Labelsfeld = "labels";
    private const string Faelligkeitsfeld = "faellig";

    public static Gelesene Lies(byte[] koerper)
    {
        using var dokument = Jsonanfrage.LiesObjekt(koerper);
        if (dokument is null)
        {
            return Gelesene.Abgewiesen("anfrage.ungueltig");
        }

        var felder = BekannteFelderEinmal(dokument.RootElement);
        if (felder is null)
        {
            return Gelesene.Abgewiesen("anfrage.ungueltig");
        }

        return LiesWerte(felder);
    }

    private static Dictionary<string, JsonElement>? BekannteFelderEinmal(JsonElement objekt)
    {
        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var feld in objekt.EnumerateObject())
        {
            var name = LiesName(feld);
            var istBekanntUndEinmalig = name is Beschreibungsfeld or Versionsfeld or Titelfeld or Klassenfeld or Labelsfeld or Faelligkeitsfeld
                && felder.TryAdd(name, feld.Value);
            if (!istBekanntUndEinmalig)
            {
                return null;
            }
        }

        return felder;
    }

    // Je Feld: fehlt = bleibt; gesendet, aber ohne Lesart = der Code des Felds. Der erste Code in dieser Reihenfolge gewinnt.
    private static Gelesene LiesWerte(Dictionary<string, JsonElement> felder)
    {
        var beschreibung = Feld(felder, Beschreibungsfeld, LiesBeschreibung);
        var version = Feld(felder, Versionsfeld, LiesVersion);
        var titel = Feld(felder, Titelfeld, LiesText);
        var klasse = Feld(felder, Klassenfeld, LiesEntfernbar);
        var labels = Feld(felder, Labelsfeld, LiesLabels);
        var faellig = Feld(felder, Faelligkeitsfeld, LiesEntfernbar);
        (bool IstUngueltig, string Grund)[] pruefungen =
        [
            (beschreibung.IstUngueltig, "beschreibung.ungueltig"), (version.IstUngueltig, "version.ungueltig"), (titel.IstUngueltig, "titel.ungueltig"),
            (klasse.IstUngueltig, "klasse.unbekannt"), (labels.IstUngueltig, "labels.ungueltig"), (faellig.IstUngueltig, "faellig.ungueltig")
        ];
        foreach (var (istUngueltig, grund) in pruefungen)
        {
            if (istUngueltig)
            {
                return Gelesene.Abgewiesen(grund);
            }
        }

        var anfrage = new Aenderungsanfrage(beschreibung.Wert, version.Wert?.Zahl, titel.Wert, klasse.Wert, labels.Wert, faellig.Wert);
        return new Gelesene(anfrage, null);
    }

    private static Feldlesung<T> Feld<T>(Dictionary<string, JsonElement> felder, string name, Func<JsonElement, T?> lies) where T : class
    {
        var istGesendet = felder.TryGetValue(name, out var roh);
        if (!istGesendet)
        {
            return new Feldlesung<T>(false, null);
        }

        return new Feldlesung<T>(true, lies(roh));
    }

    // Nur Text ist ein Titel; null und jeder andere Typ sind ungültig.
    private static string? LiesText(JsonElement feld)
    {
        if (feld.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        try
        {
            return feld.GetString();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    // null entfernt (Klasse, Fälligkeit); Text ist der Wert; alles andere ist kein Wert dieses Felds.
    private static Feldwert? LiesEntfernbar(JsonElement feld)
    {
        if (feld.ValueKind == JsonValueKind.Null)
        {
            return new Feldwert(null);
        }

        var text = LiesText(feld);
        if (text is null)
        {
            return null;
        }

        return new Feldwert(text);
    }

    // null entfernt alle Labels wie []; eine Liste muss ganz aus Text bestehen.
    private static IReadOnlyList<string>? LiesLabels(JsonElement feld)
    {
        if (feld.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        if (feld.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var labels = new List<string>(feld.GetArrayLength());
        foreach (var element in feld.EnumerateArray())
        {
            var label = LiesText(element);
            if (label is null)
            {
                return null;
            }

            labels.Add(label);
        }

        return labels;
    }

    // Ein einzelnes Ersatzzeichen im Feldnamen lässt Name werfen; ein solcher Name ist nie ein bekanntes Feld.
    private static string? LiesName(JsonProperty feld)
    {
        try
        {
            return feld.Name;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    // null entfernt die Beschreibung wie "" (E4); ein einzelnes Ersatzzeichen lässt GetString werfen.
    private static string? LiesBeschreibung(JsonElement feld)
    {
        if (feld.ValueKind == JsonValueKind.Null)
        {
            return "";
        }

        if (feld.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        try
        {
            return feld.GetString();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static Versionswert? LiesVersion(JsonElement feld)
    {
        var istGanzzahl = feld.ValueKind == JsonValueKind.Number && feld.TryGetInt32(out _);
        if (!istGanzzahl)
        {
            return null;
        }

        var version = feld.GetInt32();
        var istPositiv = version >= 1;
        if (!istPositiv)
        {
            return null;
        }

        return new Versionswert(version);
    }

    private sealed record Feldlesung<T>(bool IstGesendet, T? Wert) where T : class
    {
        public bool IstUngueltig => IstGesendet && Wert is null;
    }

    private sealed record Versionswert(int Zahl);

    internal sealed record Gelesene(Aenderungsanfrage? Anfrage, string? Grund)
    {
        public static Gelesene Abgewiesen(string grund) => new(null, grund);
    }
}
