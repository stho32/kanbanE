using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Zwei Ausgänge statt eines mit leerem Feld: wer die Anmeldungen nicht sehen darf, bekommt einen Ausgang, der sie gar nicht kennt (Angriffsmatrix I0233 R3).
public abstract record Personenlistenergebnis
{
    public sealed record Oeffentlich(Personenseite Seite, Personenlistenform Form, Lesezaehlung Lesezaehlung) : Personenlistenergebnis;

    // Je Zeile der Seite in derselben Reihenfolge die Anmeldedaten oder null (Person ohne Benutzer).
    public sealed record MitAnmeldungen(Personenseite Seite, Personenlistenform Form, IReadOnlyList<Anmeldedaten?> Anmeldungen, Lesezaehlung Lesezaehlung)
        : Personenlistenergebnis;

    public sealed record Abgewiesen(Personenlistenformgrund Grund) : Personenlistenergebnis;
}
