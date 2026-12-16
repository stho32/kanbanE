namespace KanbanE.BL.Ereignisse.Wechsel;

// Die geprüfte Form aller Parameter der Spaltenwechsel (ADR-0111): Aufgabe ist die Kennung, Ab (einschließlich) und Bis (ausschließlich) sind Augenblicke, NachSpalte ist die Id der Zielspalte.
// Nichts davon ist schon gegen Datenbank oder Sichtbarkeit geprüft: ein Wert, den es nirgends oder nur auf einem unsichtbaren Board gibt, ergibt eine leere Seite.
public sealed record Wechselabfrage(Guid? Aufgabe, DateTimeOffset? Ab, DateTimeOffset? Bis, int? NachSpalte, Wechselcursor? Nach, int Limit)
{
    public const int VorgabeLimit = 50;
    public const int HoechstesLimit = 200;

    // Die Namen der Filter, die gesetzt sind — für das Protokoll, nie die Werte.
    public IReadOnlyList<string> Filternamen
    {
        get
        {
            var namen = new List<string>();
            AddWennGesetzt(namen, "aufgabe", Aufgabe is not null);
            AddWennGesetzt(namen, "ab", Ab is not null);
            AddWennGesetzt(namen, "bis", Bis is not null);
            AddWennGesetzt(namen, "nachSpalte", NachSpalte is not null);
            return namen;
        }
    }

    private static void AddWennGesetzt(List<string> namen, string name, bool istGesetzt)
    {
        if (istGesetzt)
        {
            namen.Add(name);
        }
    }
}
