using System.Text.Json;
using KanbanE.BL.Aufgaben;

namespace KanbanE.Web.Aufgaben;

// Liest die Felder der Schnelleingabe aus dem Rumpf der Anlage (I0095, ADR-0104 Entscheidung 5): `klasse`, `labels`, `faellig`, `herkunft`, `schnelleingabe`.
// `null` zählt wie fehlend; ein Feld falschen Typs wird nicht hier abgewiesen, sondern als Lesefehler weitergereicht und erst nach dem Recht gemeldet (Recht vor Wert).
// Nur ein echtes `true` schaltet die Deutung ein: kein Text, keine Zahl.
internal static class Anlagefeldleser
{
    public static Anlagefelder? Lies(JsonElement wurzel)
    {
        string? lesefehler = null;
        var schnelleingabe = LiesFlag(wurzel, ref lesefehler);
        var klasse = LiesText(wurzel, "klasse", "klasse.unbekannt", ref lesefehler);
        var labels = LiesTextliste(wurzel, "labels", "labels.ungueltig", ref lesefehler);
        var faellig = LiesText(wurzel, "faellig", "faellig.ungueltig", ref lesefehler);
        var herkunft = LiesTextliste(wurzel, "herkunft", "herkunft.ungueltig", ref lesefehler);
        var istNichtsGesendet = !schnelleingabe && klasse is null && labels is null && faellig is null && herkunft is null && lesefehler is null;
        if (istNichtsGesendet)
        {
            return null;
        }

        return new Anlagefelder(klasse, labels, faellig, herkunft, schnelleingabe, lesefehler);
    }

    private static bool LiesFlag(JsonElement wurzel, ref string? lesefehler)
    {
        var hatFeld = Hole(wurzel, "schnelleingabe", out var feld);
        if (!hatFeld)
        {
            return false;
        }

        var istFlag = feld.ValueKind is JsonValueKind.True or JsonValueKind.False;
        if (!istFlag)
        {
            lesefehler ??= "anfrage.ungueltig";
            return false;
        }

        return feld.GetBoolean();
    }

    private static string? LiesText(JsonElement wurzel, string name, string fehlercode, ref string? lesefehler)
    {
        var hatFeld = Hole(wurzel, name, out var feld);
        if (!hatFeld)
        {
            return null;
        }

        if (feld.ValueKind != JsonValueKind.String)
        {
            lesefehler ??= fehlercode;
            return null;
        }

        return feld.GetString();
    }

    private static List<string>? LiesTextliste(JsonElement wurzel, string name, string fehlercode, ref string? lesefehler)
    {
        var hatFeld = Hole(wurzel, name, out var feld);
        if (!hatFeld)
        {
            return null;
        }

        if (feld.ValueKind != JsonValueKind.Array)
        {
            lesefehler ??= fehlercode;
            return null;
        }

        var liste = new List<string>();
        foreach (var eintrag in feld.EnumerateArray())
        {
            var istText = eintrag.ValueKind == JsonValueKind.String;
            if (!istText)
            {
                lesefehler ??= fehlercode;
                return null;
            }

            liste.Add(eintrag.GetString()!);
        }

        return liste;
    }

    // Fehlt das Feld oder ist es `null`, gilt es als nicht gesendet.
    private static bool Hole(JsonElement wurzel, string name, out JsonElement feld)
    {
        var hatFeld = wurzel.TryGetProperty(name, out feld);
        return hatFeld && feld.ValueKind != JsonValueKind.Null;
    }
}
