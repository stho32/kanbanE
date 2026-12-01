namespace KanbanE.BL.Personen.Verzeichnis;

public sealed record Personenlistenpruefergebnis(Personenlistenform? Form, Personenlistenformgrund? Grund)
{
    public static Personenlistenpruefergebnis Zulaessig(Personenlistenform form) => new(form, null);

    public static Personenlistenpruefergebnis Ungueltig(Personenlistenformgrund grund) => new(null, grund);
}
