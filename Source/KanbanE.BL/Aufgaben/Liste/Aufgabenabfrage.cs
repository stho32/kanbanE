namespace KanbanE.BL.Aufgaben.Liste;

// Die geprüfte Form aller Parameter der Liste (ADR-0097 Entscheidung 6). Klasse trägt den Schlüssel oder „none“, Signal den Schlüssel oder „any“, Label den Faltschlüssel
// (dieselbe Gleichheit wie beim Schreiben); Board ist die Kennung des Boards, Spalte die Id. OhneBoard (nur Aufgaben ohne Board) und Gesamt (die Zahl auf Wunsch) sind nur mit `ja` da (ADR-0123). Nichts davon ist schon gegen Datenbank oder Sichtbarkeit geprüft.
public sealed record Aufgabenabfrage(string? Board, int? Spalte, string? Klasse, string? Signal, string? Zustaendige, string? Label, Aufgabencursor? Nach, int Limit, bool OhneBoard = false, bool Gesamt = false)
{
    public const string OhneKlasse = "none";
    public const string IrgendeinSignal = "any";
    public const int VorgabeLimit = 50;
    public const int HoechstesLimit = 200;

    // Die Namen der Filter, die gesetzt sind — für das Protokoll, nie die Werte.
    public IReadOnlyList<string> Filternamen
    {
        get
        {
            var namen = new List<string>();
            AddWennGesetzt(namen, "board", Board is not null);
            AddWennGesetzt(namen, "spalte", Spalte is not null);
            AddWennGesetzt(namen, "klasse", Klasse is not null);
            AddWennGesetzt(namen, "signal", Signal is not null);
            AddWennGesetzt(namen, "zustaendige", Zustaendige is not null);
            AddWennGesetzt(namen, "label", Label is not null);
            AddWennGesetzt(namen, "ohneboard", OhneBoard);
            AddWennGesetzt(namen, "gesamt", Gesamt);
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
