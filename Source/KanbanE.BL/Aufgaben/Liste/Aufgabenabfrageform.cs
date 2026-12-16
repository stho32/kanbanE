using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards;
using KanbanE.BL.Fremdtext;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Personen;
using KanbanE.BL.Signale;

namespace KanbanE.BL.Aufgaben.Liste;

// Form aller Parameter der Liste, vor jeder Datenbank und vor jeder Frage nach Existenz oder Sichtbarkeit (ADR-0097 Entscheidung 6, Angriffsmatrix I0035 A6, E1–E6):
// 1. die Namen — nur die Positivliste, je Name einmal (auch bei gleichem Wert), Namen genau (ordinal, ein „BOARD“ oder „board[]“ ist unbekannt),
// 2. die Form der Filterwerte in der Reihenfolge board, spalte, klasse, signal, zustaendige, label (ein leerer Wert ist falsch, nie „kein Filter“),
// 3. nach, 4. limit. Ein Tippfehler liefert so nie still die ungefilterte Liste.
// `ohneboard` und `gesamt` gelten nur mit dem Wert `ja` (ADR-0123 Entscheidung 1 und 4); `ohneboard` mit `board` oder `spalte` und `gesamt` mit `nach` sind ein Widerspruch (400 Filter,
// für jeden Wert gleich, auch für einen ungültigen Cursor — kein Orakel), geprüft vor der Auflösung der Filterwerte.
public static class Aufgabenabfrageform
{
    private const string Ja = "ja";
    private const int HoechsteLabelLaenge = 100;
    private const int HoechsteRohlaenge = 8 * HoechsteLabelLaenge;
    private static readonly HashSet<string> Namen = new(StringComparer.Ordinal) { "board", "spalte", "klasse", "signal", "zustaendige", "label", "nach", "limit", "ohneboard", "gesamt" };

    public static Aufgabenabfrageergebnis Lies(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var sindNamenGueltig = werte.All(wert => Namen.Contains(wert.Key) && !wert.Value.KommtMehrfach);
        if (!sindNamenGueltig)
        {
            return Falsch(Aufgabenformgrund.Filter);
        }

        var neueFilter = LiesNeueFilter(werte);
        if (neueFilter is null)
        {
            return Falsch(Aufgabenformgrund.Filter);
        }

        var board = Text(werte, "board");
        var hatBoardOhneForm = board is not null && !Boardslug.KannEinSlugSein(board);
        if (hatBoardOhneForm)
        {
            return Falsch(Aufgabenformgrund.Filter);
        }

        var spalte = LiesSpalte(werte, board);
        if (spalte.IstFalsch)
        {
            return Falsch(Aufgabenformgrund.Filter);
        }

        var filter = LiesFilterwerte(werte);
        if (filter is null)
        {
            return Falsch(Aufgabenformgrund.Filter);
        }

        var nach = LiesNach(werte);
        if (nach.IstFalsch)
        {
            return Falsch(Aufgabenformgrund.Cursor);
        }

        var limit = Ziffernspanne.Lies(Wert(werte, "limit"), Aufgabenabfrage.VorgabeLimit, 1, Aufgabenabfrage.HoechstesLimit);
        if (limit is null)
        {
            return Falsch(Aufgabenformgrund.Limit);
        }

        return new Aufgabenabfrageergebnis.Gelesen(new Aufgabenabfrage(board, spalte.Wert, filter.Klasse, filter.Signal, filter.Zustaendige, filter.Label, nach.Wert, (int)limit.Value, neueFilter.OhneBoard, neueFilter.Gesamt));
    }

    // `ohneboard` und `gesamt`: genau `ja` oder gar nicht da; die Widersprüche gelten für das Vorhandensein des Namens, nicht für seinen Wert.
    private static Neuefilter? LiesNeueFilter(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var hatOhneBoard = werte.ContainsKey("ohneboard");
        var hatGesamt = werte.ContainsKey("gesamt");
        var istOhneBoardGueltig = !hatOhneBoard || Text(werte, "ohneboard") == Ja;
        var istGesamtGueltig = !hatGesamt || Text(werte, "gesamt") == Ja;
        var widerspruchMitBoard = hatOhneBoard && (werte.ContainsKey("board") || werte.ContainsKey("spalte"));
        var widerspruchMitCursor = hatGesamt && werte.ContainsKey("nach");
        var istFalsch = !istOhneBoardGueltig || !istGesamtGueltig || widerspruchMitBoard || widerspruchMitCursor;
        if (istFalsch)
        {
            return null;
        }

        return new Neuefilter(hatOhneBoard, hatGesamt);
    }

    private static (bool IstFalsch, int? Wert) LiesSpalte(IReadOnlyDictionary<string, Abfragewert> werte, string? board)
    {
        var text = Text(werte, "spalte");
        if (text is null)
        {
            return (false, null);
        }

        var hatBoard = board is not null;
        var zahl = Ziffernspanne.Lies(new Abfragewert(text, false), 1, 1, int.MaxValue);
        var istFalsch = !hatBoard || zahl is null;
        if (istFalsch)
        {
            return (true, null);
        }

        return (false, (int)zahl!.Value);
    }

    private static Filterwerte? LiesFilterwerte(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var klasse = Text(werte, "klasse");
        var signal = Text(werte, "signal");
        var zustaendige = Text(werte, "zustaendige");
        var label = Text(werte, "label");
        var hatKlasseOhneForm = klasse is not null && klasse != Aufgabenabfrage.OhneKlasse && Klassenschluessel.Pruefe(klasse) is not null;
        var hatSignalOhneForm = signal is not null && Signalschluessel.PruefeForm(signal) is not null;
        var hatKuerzelOhneForm = zustaendige is not null && !Kuerzelregel.IstGueltig(zustaendige);
        if (hatKlasseOhneForm || hatSignalOhneForm || hatKuerzelOhneForm)
        {
            return null;
        }

        var faltschluessel = LabelFaltschluessel(label);
        var hatLabelOhneForm = label is not null && faltschluessel is null;
        if (hatLabelOhneForm)
        {
            return null;
        }

        return new Filterwerte(klasse, signal, zustaendige, faltschluessel);
    }

    // Wie beim Schreiben: nach der Einzeilerregel geprüft, getrimmt und in NFC; der Faltschlüssel ist die invariante Großform. Höchstens 100 Codepunkte.
    private static string? LabelFaltschluessel(string? label)
    {
        if (label is null || label.Length > HoechsteRohlaenge)
        {
            return null;
        }

        var text = Einzeiler.Pruefe(label);
        if (text is null || Einzeiler.IstLaenger(text, HoechsteLabelLaenge))
        {
            return null;
        }

        return text.ToUpperInvariant();
    }

    private static (bool IstFalsch, Aufgabencursor? Wert) LiesNach(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var text = Text(werte, "nach");
        if (text is null)
        {
            return (false, null);
        }

        var cursor = Aufgabencursor.AusText(text);
        return (cursor is null, cursor);
    }

    private static string? Text(IReadOnlyDictionary<string, Abfragewert> werte, string name) => Wert(werte, name).Text;

    private static Abfragewert Wert(IReadOnlyDictionary<string, Abfragewert> werte, string name) => werte.GetValueOrDefault(name, new Abfragewert(null, false));

    private static Aufgabenabfrageergebnis Falsch(Aufgabenformgrund grund) => new Aufgabenabfrageergebnis.FormFalsch(grund);

    private sealed record Neuefilter(bool OhneBoard, bool Gesamt);

    private sealed record Filterwerte(string? Klasse, string? Signal, string? Zustaendige, string? Label);
}
