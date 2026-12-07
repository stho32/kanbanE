using System.Text.Json;
using KanbanE.BL.Aufgaben.Ausgliedern;

namespace KanbanE.Web.Aufgaben;

// Liest den Körper des Ausgliederns `{"board": "<slug>", "version": <n ≥ 1>, "spalte": <n ≥ 1>?}` mit drei Zuständen je Feld (fehlt, gesendet ohne Lesart, gültig),
// nie mit Jsonanfrage.Textfeld (das aus 5, null und „fehlt“ dasselbe null macht; Angriffsmatrix I0229 P3–P6). Ein doppeltes Feld ist je Feld ein Fehler seines
// Codes, ein unbekanntes Feld ein 400 anfrage.ungueltig (wie an den übrigen Teilaufgabenwegen). Der Slug wird hier nicht auf seine Form geprüft: jede Zeichenkette
// außer leer geht an den Interactor, der sie ordinal gegen die Boards der Quelle hält — dasselbe 404 wie für ein unbekanntes Board.
internal static class Ausgliederungsanfrageleser
{
    private const string Boardfeld = "board";
    private const string Versionsfeld = "version";
    private const string Spaltenfeld = "spalte";

    public static Teilaufgabenanfrageleser.GelesenerKoerper<Ausgliederungsanfrage> Lies(byte[] koerper)
    {
        using var dokument = Jsonanfrage.LiesObjekt(koerper);
        if (dokument is null)
        {
            return Abgewiesen("anfrage.ungueltig");
        }

        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        var doppelte = new HashSet<string>(StringComparer.Ordinal);
        foreach (var feld in dokument.RootElement.EnumerateObject())
        {
            var istBekannt = feld.Name is Boardfeld or Versionsfeld or Spaltenfeld;
            if (!istBekannt)
            {
                return Abgewiesen("anfrage.ungueltig");
            }

            if (!felder.TryAdd(feld.Name, feld.Value.Clone()))
            {
                doppelte.Add(feld.Name);
            }
        }

        var board = LiesBoard(felder, doppelte);
        if (board.Grund is string boardgrund)
        {
            return Abgewiesen(boardgrund);
        }

        var version = LiesZahl(felder, doppelte, Versionsfeld, "version.ungueltig", istPflicht: true);
        if (version.Grund is string versiongrund)
        {
            return Abgewiesen(versiongrund);
        }

        var spalte = LiesZahl(felder, doppelte, Spaltenfeld, "spalte.ungueltig", istPflicht: false);
        if (spalte.Grund is string spaltengrund)
        {
            return Abgewiesen(spaltengrund);
        }

        return new Teilaufgabenanfrageleser.GelesenerKoerper<Ausgliederungsanfrage>(new Ausgliederungsanfrage(board.Wert!, version.Wert!.Value, spalte.Wert), null);
    }

    // Fehlt, null, Zahl, Wahrheitswert, Liste, Objekt, leer und nur Leerraum: ein Board wurde nicht genannt (400 board.fehlt), vor jeder Abfrage.
    private static (string? Wert, string? Grund) LiesBoard(Dictionary<string, JsonElement> felder, HashSet<string> doppelte)
    {
        var istDoppelt = doppelte.Contains(Boardfeld);
        var hatEinenText = felder.TryGetValue(Boardfeld, out var roh) && roh.ValueKind == JsonValueKind.String;
        if (istDoppelt || !hatEinenText)
        {
            return (null, "board.fehlt");
        }

        var text = roh.GetString()!;
        var istLeer = string.IsNullOrWhiteSpace(text);
        if (istLeer)
        {
            return (null, "board.fehlt");
        }

        return (text, null);
    }

    // Eine ganze Zahl ab 1; `version` ist Pflicht (der Weg ist nicht umkehrbar), `spalte` darf fehlen (die erste Spalte), aber nicht null sein.
    private static (int? Wert, string? Grund) LiesZahl(Dictionary<string, JsonElement> felder, HashSet<string> doppelte, string name, string grund, bool istPflicht)
    {
        var istGesendet = felder.TryGetValue(name, out var roh);
        if (!istGesendet)
        {
            if (istPflicht)
            {
                return (null, grund);
            }

            return (null, null);
        }

        var istGanzzahl = !doppelte.Contains(name) && roh.ValueKind == JsonValueKind.Number && roh.TryGetInt32(out var zahl) && zahl >= 1;
        if (!istGanzzahl)
        {
            return (null, grund);
        }

        return (roh.GetInt32(), null);
    }

    private static Teilaufgabenanfrageleser.GelesenerKoerper<Ausgliederungsanfrage> Abgewiesen(string grund) =>
        Teilaufgabenanfrageleser.GelesenerKoerper<Ausgliederungsanfrage>.Abgewiesen(grund);
}
