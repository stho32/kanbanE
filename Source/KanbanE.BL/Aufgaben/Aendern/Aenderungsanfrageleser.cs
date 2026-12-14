using System.Text.Json;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Aendern;

// Liest den Körper eines PATCH ohne Jsonanfrage.Textfeld: dort wären „fehlt“ und „kein Text“ gleich,
// hier ist nur „fehlt“ ein „bleibt“ (Angriffsmatrix I0102 C9, D2; I0101 C2). Doppelte und unbekannte Felder sind keine Lesart (E2, C1).
// Ein Wert falschen Typs bekommt den Code seines Felds, nie „bleibt“; die Klasse kennt nur klasse.unbekannt (Entscheidung F5).
public static class Aenderungsanfrageleser
{
    private const string Beschreibungsfeld = "beschreibung";
    private const string Versionsfeld = "version";
    private const string Titelfeld = "titel";
    private const string Klassenfeld = "klasse";
    private const string Labelsfeld = "labels";
    private const string Faelligkeitsfeld = "faellig";
    private const string Aufgabenfeld = "aufgabe";

    public static Gelesene Lies(byte[] koerper)
    {
        using var dokument = Jsonkoerper.LiesObjekt(koerper);
        if (dokument is null)
        {
            return Gelesene.Abgewiesen("anfrage.ungueltig");
        }

        var felder = BekannteFelderEinmal(dokument.RootElement, mitAufgabe: false);
        if (!felder.IstSauber)
        {
            return Gelesene.Abgewiesen("anfrage.ungueltig");
        }

        return LiesWerte(felder.Felder);
    }

    // Ein Eintrag der Sammelanfrage: dieselben Felder wie der Körper des Einzelwegs, dazu `aufgabe`. Wie am Einzelweg gewinnt zuerst die Kennung (aufgabe.ungueltig),
    // dann die Form der Felder (anfrage.ungueltig), dann der Code des ersten Felds ohne Lesart. Die Inhaltsregeln (Titel, Labels, Fälligkeit, Beschreibung) prüft Formpruefung.
    internal static Eintraglesung LiesEintrag(JsonElement eintrag)
    {
        if (eintrag.ValueKind != JsonValueKind.Object)
        {
            return Eintraglesung.Abgewiesen("anfrage.ungueltig");
        }

        var felder = BekannteFelderEinmal(eintrag, mitAufgabe: true);
        var kennung = Kennung(felder.Felder);
        if (kennung is null)
        {
            return Eintraglesung.Abgewiesen("aufgabe.ungueltig");
        }

        if (!felder.IstSauber)
        {
            return Eintraglesung.Abgewiesen("anfrage.ungueltig");
        }

        var gelesen = LiesWerte(felder.Felder);
        if (gelesen.Grund is string grund)
        {
            return Eintraglesung.Abgewiesen(grund);
        }

        return new Eintraglesung(kennung, gelesen.Anfrage, null);
    }

    private static Aufgabenkennung? Kennung(Dictionary<string, JsonElement> felder)
    {
        var hatText = felder.TryGetValue(Aufgabenfeld, out var roh) && roh.ValueKind == JsonValueKind.String;
        if (!hatText)
        {
            return null;
        }

        return Aufgabenkennung.Aus(roh.GetString());
    }

    private static (Dictionary<string, JsonElement> Felder, bool IstSauber) BekannteFelderEinmal(JsonElement objekt, bool mitAufgabe)
    {
        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        var istSauber = true;
        foreach (var feld in objekt.EnumerateObject())
        {
            var name = feld.Name;
            var istBekannt = name is Beschreibungsfeld or Versionsfeld or Titelfeld or Klassenfeld or Labelsfeld or Faelligkeitsfeld
                || (mitAufgabe && name == Aufgabenfeld);
            var istBekanntUndEinmalig = istBekannt && felder.TryAdd(name, feld.Value);
            istSauber &= istBekanntUndEinmalig;
        }

        return (felder, istSauber);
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

        return feld.GetString();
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

    // null entfernt die Beschreibung wie "" (E4).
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

        return feld.GetString();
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

    public sealed record Gelesene(Aenderungsanfrage? Anfrage, string? Grund)
    {
        public static Gelesene Abgewiesen(string grund) => new(null, grund);
    }

    internal sealed record Eintraglesung(Aufgabenkennung? Kennung, Aenderungsanfrage? Anfrage, string? Grund)
    {
        public static Eintraglesung Abgewiesen(string grund) => new(null, null, grund);
    }
}
