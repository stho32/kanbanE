using System.Text.Json;

namespace KanbanE.BL.Boards.Berichtsbasis;

// Die Eingabe eines der beiden Wege aus dem Körper (ADR-0085 Entscheidung 2): ein JSON-Objekt mit genau einem Feld — `datum` am Weg „Rechnen ab“, `spalteId` am Weg „Erledigt heißt“.
// Form des Körpers (fehlendes, zweites, doppeltes oder anderes Feld, falscher JSON-Typ beim Datum) ist `anfrage.ungueltig`; richtiger Typ mit unzulässigem Wert ist `berichtsbasis.*-ungueltig`.
// Ausnahme laut R00130: `spalteId` mit jedem Wert, der keine ganze JSON-Zahl 1…2147483647 ist (0, 1.0, "7", true, [7], {…}), ist `berichtsbasis.spalte-ungueltig`. Nur JSON-null setzt zurück —
// weder „“ noch {} noch ein fehlender Wert. Die Prüfung steht vor jeder Abfrage und vor der Sperre: sie hängt nur vom Text des Körpers ab und verrät nichts über Boards.
public abstract record Berichtsbasiseingabe
{
    public const string FormUngueltig = "anfrage.ungueltig";
    public const string DatumUngueltig = "berichtsbasis.datum-ungueltig";
    public const string SpalteUngueltig = "berichtsbasis.spalte-ungueltig";

    private Berichtsbasiseingabe() { }

    public sealed record Datum(DateOnly? Wert) : Berichtsbasiseingabe;
    public sealed record Spalte(int? Id) : Berichtsbasiseingabe;
    public sealed record Abgewiesen(string Fehlercode) : Berichtsbasiseingabe;

    public static Berichtsbasiseingabe LiesDatum(JsonElement koerper)
    {
        if (!TrageNurDasFeld(koerper, "datum", out var feld))
        {
            return new Abgewiesen(FormUngueltig);
        }

        if (feld.ValueKind == JsonValueKind.Null)
        {
            return new Datum(null);
        }

        if (feld.ValueKind != JsonValueKind.String)
        {
            return new Abgewiesen(FormUngueltig);
        }

        var tag = Berichtsbasisdatum.Pruefe(feld.GetString());
        if (tag is not DateOnly gelesen)
        {
            return new Abgewiesen(DatumUngueltig);
        }

        return new Datum(gelesen);
    }

    public static Berichtsbasiseingabe LiesSpalte(JsonElement koerper)
    {
        if (!TrageNurDasFeld(koerper, "spalteId", out var feld))
        {
            return new Abgewiesen(FormUngueltig);
        }

        if (feld.ValueKind == JsonValueKind.Null)
        {
            return new Spalte(null);
        }

        var id = Erledigtspalte.Pruefe(feld);
        if (id is not int gelesen)
        {
            return new Abgewiesen(SpalteUngueltig);
        }

        return new Spalte(gelesen);
    }

    private static bool TrageNurDasFeld(JsonElement koerper, string name, out JsonElement feld)
    {
        feld = default;
        var istObjekt = koerper.ValueKind == JsonValueKind.Object;
        if (!istObjekt)
        {
            return false;
        }

        var eigenschaften = koerper.EnumerateObject().ToList();
        var istGenauEinFeld = eigenschaften.Count == 1 && string.Equals(eigenschaften[0].Name, name, StringComparison.Ordinal);
        if (!istGenauEinFeld)
        {
            return false;
        }

        feld = eigenschaften[0].Value;
        return true;
    }
}
