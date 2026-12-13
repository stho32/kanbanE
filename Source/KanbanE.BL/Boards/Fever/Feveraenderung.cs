namespace KanbanE.BL.Boards.Fever;

// Eine Änderung der Fever-Einstellungen: je Feld eine Angabe (fehlt, setzen, zurücksetzen). Unveränderlich; wie sie aus dem Körper entsteht, regelt Fevereingabe.
public sealed record Feveraenderung(
    Feverangabe<int> Puffer, Feverangabe<int> Perzentil, Feverangabe<int> Wochentage, Feverangabe<Feverzone> Gelb, Feverangabe<Feverzone> Rot,
    Feverangabe<int> Aufloesung, Feverangabe<DateOnly> Zieltermin)
{
    public static Feveraenderung Leer { get; } = new(default, default, default, default, default, default, default);

    public bool NenntEinFeld => Puffer.Genannt || Perzentil.Genannt || Wochentage.Genannt || Gelb.Genannt || Rot.Genannt || Aufloesung.Genannt || Zieltermin.Genannt;
}
