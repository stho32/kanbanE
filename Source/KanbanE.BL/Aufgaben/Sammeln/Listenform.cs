using System.Text.Json;
using KanbanE.BL.Aufgaben.Schnelleingabe;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Die strenge Eingabeform der Liste (ADR-0122 Entscheidung 1, Angriffsmatrix I0096 D1–D3, E1, E6): eine eigene Leseform, nicht die des Einzelwegs. Unbekannte Felder, doppelte Felder
// und andere Schreibweisen sind `anfrage.ungueltig`, nie still ignoriert; `zeitpunkt`, `beschreibung`, `key` und `schnelleingabe` gibt es auf diesem Weg (noch) nicht.
// Die Wurzel hängt nur vom eigenen Körper ab und geht dem Recht voraus; jeder Wert hinter `board` (Kopf und Zeilen) wird erst nach dem Recht gelesen.
internal static class Listenform
{
    public const string Zeilenfeld = "aufgaben";
    private const string Boardfeld = "board";
    private const string Spaltenfeld = "spalte";
    private const string Zustaendigenfeld = "zustaendige";
    private const string Titelfeld = "titel";
    private const string Klassenfeld = "klasse";
    private const string Labelsfeld = "labels";
    private const string Faelligkeitsfeld = "faellig";
    private const string Herkunftsfeld = "herkunft";

    // Wurzel: genau die vier Felder, je höchstens einmal; `aufgaben` ist ein Array (die Zählung hat es schon bestätigt). `board` ist Text oder fehlt (null zählt als fehlend).
    public static Listenwurzel? LiesWurzel(JsonElement wurzel)
    {
        string? board = null;
        JsonElement? spalte = null;
        JsonElement? zustaendige = null;
        JsonElement? aufgaben = null;
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var feld in wurzel.EnumerateObject())
        {
            var istBekanntUndEinmalig = feld.Name is Boardfeld or Spaltenfeld or Zustaendigenfeld or Zeilenfeld && gesehen.Add(feld.Name);
            if (!istBekanntUndEinmalig)
            {
                return null;
            }

            switch (feld.Name)
            {
                case Boardfeld:
                    var istText = feld.Value.ValueKind == JsonValueKind.String;
                    var istNull = feld.Value.ValueKind == JsonValueKind.Null;
                    if (!istText && !istNull)
                    {
                        return null;
                    }

                    board = feld.Value.GetString();
                    break;
                case Spaltenfeld:
                    spalte = feld.Value;
                    break;
                case Zustaendigenfeld:
                    zustaendige = feld.Value;
                    break;
                default:
                    aufgaben = feld.Value;
                    break;
            }
        }

        var hatAufgaben = aufgaben is { ValueKind: JsonValueKind.Array };
        if (!hatAufgaben)
        {
            return null;
        }

        return new Listenwurzel(board, spalte, zustaendige, aufgaben!.Value);
    }

    // Der Kopf nach dem Recht: Spalte als ganze Zahl (sonst `spalte.ungueltig`), die Vorbelegung der Zuständigen wie am Einzelweg (Text, höchstens 20, ohne Doppel).
    public static (Listenvorspann? Kopf, string? Fehler) LiesKopf(Listenwurzel wurzel)
    {
        int? spalte = null;
        var hatSpalte = wurzel.Spalte is { ValueKind: not JsonValueKind.Null };
        if (hatSpalte)
        {
            var istGanzzahl = wurzel.Spalte!.Value.ValueKind == JsonValueKind.Number && wurzel.Spalte.Value.TryGetInt32(out _);
            if (!istGanzzahl)
            {
                return (null, "spalte.ungueltig");
            }

            spalte = wurzel.Spalte.Value.GetInt32();
        }

        Kuerzelliste? zustaendige = null;
        var hatZustaendige = wurzel.Zustaendige is { ValueKind: not JsonValueKind.Null };
        if (hatZustaendige)
        {
            var kuerzel = LiesTextliste(wurzel.Zustaendige!.Value);
            zustaendige = kuerzel is null ? null : Aufgabeneingabepruefung.PruefeZustaendige(kuerzel);
            if (zustaendige is null)
            {
                return (null, "zustaendige.ungueltig");
            }
        }

        return (new Listenvorspann(spalte, zustaendige), null);
    }

    // Die Form aller Zeilen in Anfragereihenfolge; der kleinste fehlerhafte Index gewinnt. Je Zeile zuerst die Form des Eintrags, dann Titel, Zuständige, Felder.
    public static Zeilenergebnis LiesZeilen(JsonElement aufgaben)
    {
        var zeilen = new List<Listenzeile>(aufgaben.GetArrayLength());
        var index = 0;
        foreach (var element in aufgaben.EnumerateArray())
        {
            var (zeile, fehler) = LiesZeile(index, element);
            if (fehler is not null)
            {
                return new Zeilenergebnis.Falsch(index, fehler);
            }

            zeilen.Add(zeile!);
            index++;
        }

        return new Zeilenergebnis.Geprueft(zeilen);
    }

    private static (Listenzeile? Zeile, string? Fehler) LiesZeile(int index, JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            return Pruefe(index, element, null, null, null, null, null);
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return (null, "anfrage.ungueltig");
        }

        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var feld in element.EnumerateObject())
        {
            var istBekannt = feld.Name is Titelfeld or Zustaendigenfeld or Klassenfeld or Labelsfeld or Faelligkeitsfeld or Herkunftsfeld;
            var istBekanntUndEinmalig = istBekannt && felder.TryAdd(feld.Name, feld.Value);
            if (!istBekanntUndEinmalig)
            {
                return (null, "anfrage.ungueltig");
            }
        }

        var hatTitel = felder.TryGetValue(Titelfeld, out var titel);
        if (!hatTitel)
        {
            return (null, "titel.ungueltig");
        }

        return Pruefe(index, titel, Hole(felder, Zustaendigenfeld), Hole(felder, Klassenfeld), Hole(felder, Labelsfeld), Hole(felder, Faelligkeitsfeld), Hole(felder, Herkunftsfeld));
    }

    // `null` zählt wie fehlend, wie am Einzelweg.
    private static JsonElement? Hole(Dictionary<string, JsonElement> felder, string name)
    {
        var hatWert = felder.TryGetValue(name, out var wert) && wert.ValueKind != JsonValueKind.Null;
        return hatWert ? wert : null;
    }

    private static (Listenzeile? Zeile, string? Fehler) Pruefe(int index, JsonElement titelWert, JsonElement? zustaendigeWert, JsonElement? klasseWert, JsonElement? labelsWert,
        JsonElement? faelligWert, JsonElement? herkunftWert)
    {
        var titelText = titelWert.ValueKind == JsonValueKind.String ? titelWert.GetString() : null;
        var titel = Titelregel.Pruefe(titelText);
        if (titel is null)
        {
            return (null, "titel.ungueltig");
        }

        Kuerzelliste? zustaendige = null;
        if (zustaendigeWert is { } vorhandene)
        {
            var kuerzel = LiesTextliste(vorhandene);
            zustaendige = kuerzel is null ? null : Aufgabeneingabepruefung.PruefeZustaendige(kuerzel);
            if (zustaendige is null)
            {
                return (null, "zustaendige.ungueltig");
            }
        }

        string? lesefehler = null;
        var klasse = LiesText(klasseWert, "klasse.unbekannt", ref lesefehler);
        var labels = LiesListe(labelsWert, "labels.ungueltig", ref lesefehler);
        var faellig = LiesText(faelligWert, "faellig.ungueltig", ref lesefehler);
        var herkunft = LiesListe(herkunftWert, "herkunft.ungueltig", ref lesefehler);
        var (fehlercode, gesendet) = Gesendetefelder.Pruefe(new Anlagefelder(klasse, labels, faellig, herkunft, false, lesefehler));
        if (fehlercode is not null)
        {
            return (null, fehlercode);
        }

        return (new Listenzeile(index, titel, zustaendige, gesendet), null);
    }

    private static string? LiesText(JsonElement? wert, string fehlercode, ref string? lesefehler)
    {
        if (wert is null)
        {
            return null;
        }

        if (wert.Value.ValueKind != JsonValueKind.String)
        {
            lesefehler ??= fehlercode;
            return null;
        }

        return wert.Value.GetString();
    }

    private static List<string>? LiesListe(JsonElement? wert, string fehlercode, ref string? lesefehler)
    {
        if (wert is null)
        {
            return null;
        }

        var liste = LiesTextliste(wert.Value);
        if (liste is null)
        {
            lesefehler ??= fehlercode;
        }

        return liste;
    }

    // Ein Array aus Text; alles andere ist keine Liste von Kürzeln (null).
    private static List<string>? LiesTextliste(JsonElement wert)
    {
        if (wert.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var liste = new List<string>(wert.GetArrayLength());
        foreach (var eintrag in wert.EnumerateArray())
        {
            if (eintrag.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            liste.Add(eintrag.GetString()!);
        }

        return liste;
    }
}

// Die Wurzel der Liste, ohne dass ein Wert hinter `board` gedeutet wäre.
internal sealed record Listenwurzel(string? Board, JsonElement? Spalte, JsonElement? Zustaendige, JsonElement Aufgaben);

// Der gedeutete Kopf: die gewählte Spalte (null = erste) und die Vorbelegung der Zuständigen (null = keine).
internal sealed record Listenvorspann(int? Spalte, Kuerzelliste? Zustaendige);

// Eine geprüfte Zeile: Titel in Speicherform, eigene Zuständige (null = die des Kopfes) und die gesendeten Felder.
internal sealed record Listenzeile(int Index, string Titel, Kuerzelliste? Zustaendige, Gesendetefelder Felder);

internal abstract record Zeilenergebnis
{
    private Zeilenergebnis() { }

    public sealed record Geprueft(IReadOnlyList<Listenzeile> Zeilen) : Zeilenergebnis;
    public sealed record Falsch(int Index, string Code) : Zeilenergebnis;
}
