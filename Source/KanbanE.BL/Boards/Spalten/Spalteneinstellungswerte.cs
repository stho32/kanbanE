using System.Text.Json;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Farben;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Boards.Spalten;

// Die Wertregeln der fünf Felder (ADR-0103 Entscheidung 3), je Feld eine reine Funktion vom JSON-Wert zum Wert oder zum Grund. Alles hängt nur vom Körper ab und läuft vor jeder Abfrage.
// Die Grenzen stehen hier als Konstanten und in der Migration 0050 als CHECK; die Seite hat dieselben Zahlen (board-spalten.js), ein Abtasttest hält die drei zusammen.
public static class Spalteneinstellungswerte
{
    public const int KleinsteWipGrenze = 1;
    public const int GroessteWipGrenze = 9999;
    public const int HoechsteNotizCodepunkte = 200;
    public const string Mensch = "human";

    public const string WipUngueltig = "spalte.wip-ungueltig";
    public const string NotizLeer = "spalte.notiz-leer";
    public const string NotizZuLang = "spalte.notiz-zu-lang";
    public const string NotizUngueltig = "spalte.notiz-ungueltig";
    public const string FarbeUngueltig = "spalte.farbe-ungueltig";
    public const string EigentuemerUngueltig = "spalte.eigentuemer-ungueltig";
    public const string DatumstrennerUngueltig = "spalte.datumstrenner-ungueltig";

    // Nur eine ganze JSON-Zahl in kanonischer Schreibweise von 1 bis 9999 (nicht 3.0, 3e0, +3, 03, "3", true).
    public static int? PruefeWipGrenze(JsonElement wert)
    {
        var istZahl = wert.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        var zahl = Ziffernspanne.Lies(Abfragewert.Aus([wert.GetRawText()]), vorgabe: 0, kleinste: KleinsteWipGrenze, groesste: GroessteWipGrenze);
        if (zahl is null)
        {
            return null;
        }

        return (int)zahl.Value;
    }

    // Der Grund der Abweisung oder die Speicherform (NFC, getrimmt, ein Einzeiler von 1 bis 200 Codepunkten). Nur Leerzeichen ist „leer“ und kein „leeren“: leeren heißt JSON-null.
    public static Notizergebnis PruefeNotiz(JsonElement wert)
    {
        var istText = wert.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return new Notizergebnis.Abgewiesen(NotizUngueltig);
        }

        var roh = wert.GetString()!;
        if (Einzeiler.IstLeerOderNurLeerzeichen(roh))
        {
            return new Notizergebnis.Abgewiesen(NotizLeer);
        }

        var speicherform = Einzeiler.Pruefe(roh);
        if (speicherform is null)
        {
            return new Notizergebnis.Abgewiesen(NotizUngueltig);
        }

        var istZuLang = Einzeiler.IstLaenger(speicherform, HoechsteNotizCodepunkte);
        if (istZuLang)
        {
            return new Notizergebnis.Abgewiesen(NotizZuLang);
        }

        return new Notizergebnis.Gueltig(speicherform);
    }

    // Genau einer der 16 Namen der Palette, binär verglichen: nicht Green, nicht #00aa00, nicht mit Leerzeichen.
    public static string? PruefeFarbe(JsonElement wert)
    {
        var istText = wert.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return null;
        }

        var name = wert.GetString()!;
        var istInDerPalette = Farbpalette.Enthaelt(name);
        if (!istInDerPalette)
        {
            return null;
        }

        return name;
    }

    // Der einzige Wert heute ist „human“, binär (nicht Human).
    public static string? PruefeEigentuemer(JsonElement wert)
    {
        var istText = wert.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return null;
        }

        var istMensch = string.Equals(wert.GetString(), Mensch, StringComparison.Ordinal);
        if (!istMensch)
        {
            return null;
        }

        return Mensch;
    }

    // Nur die JSON-Wahrheitswerte: nicht "true", nicht 1, nicht null.
    public static bool? PruefeDatumstrenner(JsonElement wert) => wert.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null
    };
}

public abstract record Notizergebnis
{
    private Notizergebnis() { }

    public sealed record Gueltig(string Text) : Notizergebnis;
    public sealed record Abgewiesen(string Fehlercode) : Notizergebnis;
}
