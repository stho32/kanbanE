using System.Globalization;
using System.Text;
using System.Text.Json;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Fortschritt;

public static class Fortschrittspruefung
{
    private const int Kurzstatusgrenze = 120;
    private const string Prozentfeld = "prozent";
    private const string Kurzstatusfeld = "kurzstatus";

    public static Lesung Lies(byte[] koerper)
    {
        using var dokument = Jsonkoerper.LiesObjekt(koerper);
        if (dokument is null)
        {
            return new Lesung(null, "anfrage.ungueltig");
        }

        JsonElement prozentfeld = default;
        JsonElement kurzstatusfeld = default;
        foreach (var feld in dokument.RootElement.EnumerateObject())
        {
            switch (feld.Name)
            {
                case Prozentfeld when prozentfeld.ValueKind == JsonValueKind.Undefined:
                    prozentfeld = feld.Value;
                    break;
                case Kurzstatusfeld when kurzstatusfeld.ValueKind == JsonValueKind.Undefined:
                    kurzstatusfeld = feld.Value;
                    break;
                default:
                    return new Lesung(null, "anfrage.ungueltig");
            }
        }

        return PruefeFelder(prozentfeld, kurzstatusfeld);
    }

    private static Lesung PruefeFelder(JsonElement prozentfeld, JsonElement kurzstatusfeld)
    {
        if (!LiesProzent(prozentfeld, out var prozent))
        {
            return new Lesung(null, "fortschritt.prozent-ungueltig");
        }

        if (!LiesKurzstatus(kurzstatusfeld, out var kurzstatus))
        {
            return new Lesung(null, "fortschritt.kurzstatus-ungueltig");
        }

        var fehltBeides = prozent is null && kurzstatus is null;
        if (fehltBeides)
        {
            return new Lesung(null, "fortschritt.leer");
        }

        return new Lesung(new Fortschrittsanfrage(prozent, kurzstatus), null);
    }

    private static bool LiesProzent(JsonElement feld, out int? prozent)
    {
        prozent = null;
        if (Fehlt(feld))
        {
            return true;
        }

        var istProzent = feld.ValueKind == JsonValueKind.Number && feld.TryGetInt32(out var wert) && wert is >= 0 and <= 100;
        if (!istProzent)
        {
            return false;
        }

        prozent = feld.GetInt32();
        return true;
    }

    private static bool LiesKurzstatus(JsonElement feld, out string? kurzstatus)
    {
        kurzstatus = null;
        if (Fehlt(feld))
        {
            return true;
        }

        var istText = feld.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return false;
        }

        var roh = feld.GetString()!;
        var istNurLeerraum = roh.EnumerateRunes().All(zeichen => Rune.GetUnicodeCategory(zeichen) == UnicodeCategory.SpaceSeparator);
        if (istNurLeerraum)
        {
            return true;
        }

        kurzstatus = Einzeiler.Pruefe(roh);
        return kurzstatus is not null && !Einzeiler.IstLaenger(kurzstatus, Kurzstatusgrenze);
    }

    private static bool Fehlt(JsonElement feld) => feld.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null;

    public sealed record Lesung(Fortschrittsanfrage? Anfrage, string? Fehler);
}
