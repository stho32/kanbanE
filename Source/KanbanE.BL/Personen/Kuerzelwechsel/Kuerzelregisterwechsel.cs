namespace KanbanE.BL.Personen.Kuerzelwechsel;

// Die beiden Zeilen des Registers, die ein Wechsel berührt: das abgelöste und das neu vergebene Kürzel.
internal sealed record Kuerzelregisterwechsel(int AbgeloestesKuerzelId, int NeuesKuerzelId);
