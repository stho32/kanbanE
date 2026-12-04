using System.Text.Json;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.Web.Aufgaben;

// Liest die Körper der Teilaufgabenwege mit drei Zuständen je Feld und ohne Jsonanfrage.Textfeld (Angriffsmatrix I0104 T1, T4, T5): fehlt = bleibt;
// gesendet, aber ohne Lesart = der Code des Felds. Doppelte und unbekannte Felder sind keine Lesart; ungültiges Unicode lehnt die eine
// JSON-Tür ab (ADR-0052), bevor ein Feld gelesen wird. Die Kennung ist eine Form, kein Text (P1, I5).
internal static class Teilaufgabenanfrageleser
{
    private const string Kennungsfeld = "id";
    private const string Textfeld = "text";
    private const string Erledigtfeld = "erledigt";
    private const string Nachfeld = "nach";
    private const string Versionsfeld = "version";

    public static GelesenerKoerper<Teilaufgabenanlage> LiesAnlage(byte[] koerper)
    {
        var felder = LiesFelder(koerper, [Kennungsfeld, Textfeld]);
        if (felder is null)
        {
            return GelesenerKoerper<Teilaufgabenanlage>.Abgewiesen("anfrage.ungueltig");
        }

        var kennung = LiesKennung(felder);
        if (kennung.IstUngueltig)
        {
            return GelesenerKoerper<Teilaufgabenanlage>.Abgewiesen("teilaufgabe.kennung-ungueltig");
        }

        var text = LiesText(felder);
        if (text.IstUngueltig)
        {
            return GelesenerKoerper<Teilaufgabenanlage>.Abgewiesen("teilaufgabe.ungueltig");
        }

        return new GelesenerKoerper<Teilaufgabenanlage>(new Teilaufgabenanlage(kennung.Wert, text.Wert), null);
    }

    public static GelesenerKoerper<Teilaufgabenaenderung> LiesAenderung(byte[] koerper)
    {
        var felder = LiesFelder(koerper, [Textfeld, Erledigtfeld, Nachfeld, Versionsfeld]);
        var hatEineAenderung = felder is not null && (felder.ContainsKey(Textfeld) || felder.ContainsKey(Erledigtfeld) || felder.ContainsKey(Nachfeld));
        if (!hatEineAenderung)
        {
            return GelesenerKoerper<Teilaufgabenaenderung>.Abgewiesen("anfrage.ungueltig");
        }

        var text = LiesText(felder!);
        var erledigt = LiesErledigt(felder!);
        var nach = LiesNach(felder!);
        var version = LiesVersion(felder!);
        (bool IstUngueltig, string Grund)[] pruefungen =
        [
            (text.IstUngueltig, "teilaufgabe.ungueltig"), (erledigt.IstUngueltig, "erledigt.ungueltig"), (nach.IstUngueltig, "nach.ungueltig"),
            (version.IstUngueltig, "version.ungueltig")
        ];
        foreach (var (istUngueltig, grund) in pruefungen)
        {
            if (istUngueltig)
            {
                return GelesenerKoerper<Teilaufgabenaenderung>.Abgewiesen(grund);
            }
        }

        return new GelesenerKoerper<Teilaufgabenaenderung>(new Teilaufgabenaenderung(text.Wert, erledigt.Wert, nach.Wert, version.Wert), null);
    }

    private static Dictionary<string, JsonElement>? LiesFelder(byte[] koerper, string[] erlaubt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(koerper);
        if (dokument is null)
        {
            return null;
        }

        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var feld in dokument.RootElement.EnumerateObject())
        {
            var istBekanntUndEinmalig = erlaubt.Contains(feld.Name, StringComparer.Ordinal) && felder.TryAdd(feld.Name, feld.Value.Clone());
            if (!istBekanntUndEinmalig)
            {
                return null;
            }
        }

        return felder;
    }

    // Fehlt: der Server vergibt; null, Zahl, Wahrheitswert, Liste, Objekt und jede andere Form: ungültig (E4, E5).
    private static Feld<Teilaufgabenkennung> LiesKennung(Dictionary<string, JsonElement> felder)
    {
        var istGesendet = felder.TryGetValue(Kennungsfeld, out var roh);
        if (!istGesendet)
        {
            return Feld<Teilaufgabenkennung>.Fehlt;
        }

        var kennung = Teilaufgabenkennung.Aus(TextOderNull(roh));
        if (kennung is null)
        {
            return Feld<Teilaufgabenkennung>.Ungueltig;
        }

        return Feld<Teilaufgabenkennung>.Mit(kennung);
    }

    private static Feld<string> LiesText(Dictionary<string, JsonElement> felder)
    {
        var istGesendet = felder.TryGetValue(Textfeld, out var roh);
        if (!istGesendet)
        {
            return Feld<string>.Fehlt;
        }

        var text = TextOderNull(roh);
        if (text is null)
        {
            return Feld<string>.Ungueltig;
        }

        return Feld<string>.Mit(text);
    }

    private static Feld<bool?> LiesErledigt(Dictionary<string, JsonElement> felder)
    {
        var istGesendet = felder.TryGetValue(Erledigtfeld, out var roh);
        if (!istGesendet)
        {
            return Feld<bool?>.Fehlt;
        }

        var istWahrheitswert = roh.ValueKind is JsonValueKind.True or JsonValueKind.False;
        if (!istWahrheitswert)
        {
            return Feld<bool?>.Ungueltig;
        }

        return Feld<bool?>.Mit(roh.GetBoolean());
    }

    // null heißt an den Anfang; Text in der Form einer Kennung ist das Ziel; alles andere ist kein Wert dieses Felds.
    private static Feld<Teilaufgabennach> LiesNach(Dictionary<string, JsonElement> felder)
    {
        var istGesendet = felder.TryGetValue(Nachfeld, out var roh);
        if (!istGesendet)
        {
            return Feld<Teilaufgabennach>.Fehlt;
        }

        if (roh.ValueKind == JsonValueKind.Null)
        {
            return Feld<Teilaufgabennach>.Mit(new Teilaufgabennach(null));
        }

        var ziel = Teilaufgabenkennung.Aus(TextOderNull(roh));
        if (ziel is null)
        {
            return Feld<Teilaufgabennach>.Ungueltig;
        }

        return Feld<Teilaufgabennach>.Mit(new Teilaufgabennach(ziel));
    }

    private static Feld<int?> LiesVersion(Dictionary<string, JsonElement> felder)
    {
        var istGesendet = felder.TryGetValue(Versionsfeld, out var roh);
        if (!istGesendet)
        {
            return Feld<int?>.Fehlt;
        }

        var istGanzzahl = roh.ValueKind == JsonValueKind.Number && roh.TryGetInt32(out var zahl) && zahl >= 1;
        if (!istGanzzahl)
        {
            return Feld<int?>.Ungueltig;
        }

        return Feld<int?>.Mit(roh.GetInt32());
    }

    private static string? TextOderNull(JsonElement feld)
    {
        if (feld.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return feld.GetString();
    }

    private sealed record Feld<T>(bool IstGesendet, T? Wert, bool IstUngueltig)
    {
        public static readonly Feld<T> Fehlt = new(false, default, false);
        public static readonly Feld<T> Ungueltig = new(true, default, true);

        public static Feld<T> Mit(T wert) => new(true, wert, false);
    }

    internal sealed record GelesenerKoerper<T>(T? Anfrage, string? Grund) where T : class
    {
        public static GelesenerKoerper<T> Abgewiesen(string grund) => new(null, grund);
    }
}
