namespace KanbanE.BL.Boards.Spalten;

// Das Register der Spaltenverweise (ADR-0078 Entscheidung 5): Entfernen prüft jeden Eintrag. Wer eine Tabelle mit einer Spalte „…SpalteId“ anlegt
// (I0076, I0080, I0081), trägt hier seinen Verweis ein — der Schemawächter verlangt es. Die Zählung nimmt READCOMMITTEDLOCK, damit sie
// einen noch nicht abgeschlossenen Schreiber sieht oder auf ihn wartet (unter READ_COMMITTED_SNAPSHOT sähe sie ihn sonst nicht).
internal static class Spaltenverweise
{
    public static readonly IReadOnlyList<Spaltenverweis> Bestand =
    [
        new("dbo.Platz", """
            SELECT COUNT(*)
              FROM dbo.Platz WITH (READCOMMITTEDLOCK)
             WHERE SpalteId = @SpalteId;
            """, Verweisart.Karten),
        new("dbo.BoardBerichtsbasis", """
            SELECT COUNT(*)
              FROM dbo.BoardBerichtsbasis WITH (READCOMMITTEDLOCK)
             WHERE ErledigtSpalteId = @SpalteId;
            """, Verweisart.Einstellung)
    ];

    // Tabellen, die eine Spalte nennen, ohne beim Entfernen zu wirken: anhängende Historie (INSTEAD-OF-Trigger, kein Fremdschlüssel).
    public static readonly IReadOnlyDictionary<string, string> Anhaengend = new Dictionary<string, string>
    {
        ["dbo.Spaltenwechsel"] = "anhängende Historie: nennt die Spalte nur über ihre Id, der Name wird beim Lesen aufgelöst"
    };
}
