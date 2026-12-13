namespace KanbanE.BL.Boards.Fever;

// Die Zeile von dbo.BoardFever, wie sie gespeichert ist: jeder Wert, den das Board nicht gewählt hat, ist NULL und folgt der Vorgabe (Puffer und Zieltermin: nicht gesetzt). „Zeile fehlt“
// und „Zeile mit lauter NULL“ lesen sich gleich (Zeile.Leer).
internal sealed record Feverzeile(int? Puffer, int? Perzentil, int? Wochentage, Feverzone? Gelb, Feverzone? Rot, int? Aufloesung, DateOnly? Zieltermin)
{
    public static Feverzeile Leer { get; } = new(null, null, null, null, null, null, null);

    // Zone Gelb und Rot wie sie gelten: die gewählte oder die Vorgabe.
    public Feverzone WirksamesGelb => Gelb ?? Feverstandard.Gelb;

    public Feverzone WirksamesRot => Rot ?? Feverstandard.Rot;
}
