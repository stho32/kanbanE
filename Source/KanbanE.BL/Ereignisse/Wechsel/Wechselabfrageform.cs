using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Ereignisse.Wechsel;

// Form aller Parameter der Spaltenwechsel, vor jeder Datenbank und vor jeder Frage nach Existenz oder Sichtbarkeit (ADR-0111, X00015, Angriffsmatrix I0043 D9):
// 1. die Namen — nur die Positivliste, je Name einmal (auch bei gleichem Wert), genau (ordinal), 2. die Form der Filterwerte in der Reihenfolge aufgabe, ab, bis, nachSpalte
// (ein leerer Wert ist falsch, nie „kein Filter“; bis muss nach ab liegen), 3. nach, 4. limit. Ein Tippfehler liefert so nie still die ungefilterte Liste, und 400 und 404 verraten das Board nicht.
public static class Wechselabfrageform
{
    private static readonly HashSet<string> Namen = new(StringComparer.Ordinal) { "aufgabe", "ab", "bis", "nachSpalte", "nach", "limit" };

    public static Wechselabfrageergebnis Lies(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var sindNamenGueltig = werte.All(wert => Namen.Contains(wert.Key) && !wert.Value.KommtMehrfach);
        if (!sindNamenGueltig)
        {
            return Falsch(Wechselformgrund.Filter);
        }

        var filter = LiesFilter(werte);
        if (filter is null)
        {
            return Falsch(Wechselformgrund.Filter);
        }

        var nach = LiesNach(werte);
        if (nach.IstFalsch)
        {
            return Falsch(Wechselformgrund.Cursor);
        }

        var limit = Ziffernspanne.Lies(Wert(werte, "limit"), Wechselabfrage.VorgabeLimit, 1, Wechselabfrage.HoechstesLimit);
        if (limit is null)
        {
            return Falsch(Wechselformgrund.Limit);
        }

        return new Wechselabfrageergebnis.Gelesen(new Wechselabfrage(filter.Aufgabe, filter.Ab, filter.Bis, filter.NachSpalte, nach.Wert, (int)limit.Value));
    }

    private static Filterwerte? LiesFilter(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var aufgabeText = Text(werte, "aufgabe");
        var kennung = Aufgabenkennung.Aus(aufgabeText);
        var hatAufgabeOhneForm = aufgabeText is not null && kennung is null;
        var ab = Zeitpunkttext.Pruefe(Text(werte, "ab"));
        var bis = Zeitpunkttext.Pruefe(Text(werte, "bis"));
        var hatZeitOhneForm = Text(werte, "ab") is not null && ab is null || Text(werte, "bis") is not null && bis is null;
        var nachSpalte = LiesNachSpalte(werte);
        var hatSpalteOhneForm = Text(werte, "nachSpalte") is not null && nachSpalte is null;
        var liegtBisNichtNachAb = ab is not null && bis is not null && bis <= ab;
        if (hatAufgabeOhneForm || hatZeitOhneForm || hatSpalteOhneForm || liegtBisNichtNachAb)
        {
            return null;
        }

        return new Filterwerte(kennung?.Wert, ab?.ToUniversalTime(), bis?.ToUniversalTime(), nachSpalte);
    }

    private static int? LiesNachSpalte(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var text = Text(werte, "nachSpalte");
        if (text is null)
        {
            return null;
        }

        var zahl = Ziffernspanne.Lies(new Abfragewert(text, false), 1, 1, int.MaxValue);
        return (int?)zahl;
    }

    private static (bool IstFalsch, Wechselcursor? Wert) LiesNach(IReadOnlyDictionary<string, Abfragewert> werte)
    {
        var text = Text(werte, "nach");
        if (text is null)
        {
            return (false, null);
        }

        var cursor = Wechselcursor.AusText(text);
        return (cursor is null, cursor);
    }

    private static string? Text(IReadOnlyDictionary<string, Abfragewert> werte, string name) => Wert(werte, name).Text;

    private static Abfragewert Wert(IReadOnlyDictionary<string, Abfragewert> werte, string name) => werte.GetValueOrDefault(name, new Abfragewert(null, false));

    private static Wechselabfrageergebnis Falsch(Wechselformgrund grund) => new Wechselabfrageergebnis.FormFalsch(grund);

    private sealed record Filterwerte(Guid? Aufgabe, DateTimeOffset? Ab, DateTimeOffset? Bis, int? NachSpalte);
}
