namespace KanbanE.BL.Benutzerverwaltung;

public sealed record Benutzerlistenpruefergebnis(Benutzerlistenform? Form, Benutzerlistenformgrund? Grund)
{
    public static Benutzerlistenpruefergebnis Gueltig(Benutzerlistenform form) => new(form, null);

    public static Benutzerlistenpruefergebnis Ungueltig(Benutzerlistenformgrund grund) => new(null, grund);
}
