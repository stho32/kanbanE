namespace KanbanE.BL.Boards.Spalten;

// Eine geprüfte Änderung der Einstellungen einer Spalte: je Feld eine Angabe (fehlt, setzen, zurücksetzen). Unveränderlich; wie sie aus dem Körper entsteht, regelt Spalteneinstellungseingabe.
// Der Datums-Trenner kennt kein „zurücksetzen“ (die Vorgabe ist „aus“, ADR-0103 Entscheidung 3): er ist nur fehlend oder gesetzt.
public sealed record Spalteneinstellungsaenderung(
    Spaltenangabe<int> WipGrenze, Spaltenangabe<string> Notiz, Spaltenangabe<string> Farbe, Spaltenangabe<string> Eigentuemer, Spaltenangabe<bool> Datumstrenner)
{
    public bool NenntEinFeld => WipGrenze.Genannt || Notiz.Genannt || Farbe.Genannt || Eigentuemer.Genannt || Datumstrenner.Genannt;
}
