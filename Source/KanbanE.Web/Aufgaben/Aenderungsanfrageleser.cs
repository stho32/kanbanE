using System.Text.Json;
using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.Web.Aufgaben;

// Liest den Körper eines PATCH ohne Jsonanfrage.Textfeld: dort wären „fehlt“, „kein Text“ und „einzelnes Ersatzzeichen“ gleich,
// hier ist nur „fehlt“ ein „bleibt“ (Angriffsmatrix I0102 C9, D2). Doppelte und unbekannte Felder sind keine Lesart (E2).
internal static class Aenderungsanfrageleser
{
    private const string Beschreibungsfeld = "beschreibung";
    private const string Versionsfeld = "version";

    public static Gelesene Lies(byte[] koerper)
    {
        using var dokument = Jsonanfrage.LiesObjekt(koerper);
        if (dokument is null)
        {
            return Gelesene.Abgewiesen("anfrage.ungueltig");
        }

        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var feld in dokument.RootElement.EnumerateObject())
        {
            var name = LiesName(feld);
            var istBekanntUndEinmalig = name is Beschreibungsfeld or Versionsfeld && felder.TryAdd(name, feld.Value);
            if (!istBekanntUndEinmalig)
            {
                return Gelesene.Abgewiesen("anfrage.ungueltig");
            }
        }

        string? beschreibung = null;
        var hatBeschreibung = felder.TryGetValue(Beschreibungsfeld, out var rohbeschreibung);
        if (hatBeschreibung)
        {
            beschreibung = LiesBeschreibung(rohbeschreibung);
            if (beschreibung is null)
            {
                return Gelesene.Abgewiesen("beschreibung.ungueltig");
            }
        }

        int? version = null;
        var hatVersion = felder.TryGetValue(Versionsfeld, out var rohversion);
        if (hatVersion)
        {
            version = LiesVersion(rohversion);
            if (version is null)
            {
                return Gelesene.Abgewiesen("version.ungueltig");
            }
        }

        return new Gelesene(new Aenderungsanfrage(beschreibung, version), null);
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

    private static int? LiesVersion(JsonElement feld)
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

        return version;
    }

    internal sealed record Gelesene(Aenderungsanfrage? Anfrage, string? Grund)
    {
        public static Gelesene Abgewiesen(string grund) => new(null, grund);
    }
}
