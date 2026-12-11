using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Boards.Spalten;

// Die eine Regel für den Namen einer Spalte (ADR-0078 Entscheidung 2): Einzeiler nach ADR-0052, 1–100 Codepunkte.
// Eindeutigkeit unter den aktiven Spalten eines Boards: NFC, getrimmt, ohne Beachtung der Groß-/Kleinschreibung, immer in C#
// (nie über die Kollation der Datenbank) — „ß“ und „SS“ bleiben verschieden.
public static class Spaltennamenpruefung
{
    private const int HoechsteCodepunkte = 100;

    public static Spaltennamenergebnis Pruefe(string? roh)
    {
        if (roh is null || Einzeiler.IstLeerOderNurLeerzeichen(roh))
        {
            return new Spaltennamenergebnis.Abgewiesen(Spaltennamengrund.Leer);
        }

        var speicherform = Einzeiler.Pruefe(roh);
        if (speicherform is null)
        {
            return new Spaltennamenergebnis.Abgewiesen(Spaltennamengrund.Ungueltig);
        }

        var istZuLang = Einzeiler.IstLaenger(speicherform, HoechsteCodepunkte);
        if (istZuLang)
        {
            return new Spaltennamenergebnis.Abgewiesen(Spaltennamengrund.ZuLang);
        }

        return new Spaltennamenergebnis.Gueltig(new Spaltenname(speicherform));
    }

    public static bool SindGleich(string links, string rechts) =>
        string.Equals(Vergleichsform(links), Vergleichsform(rechts), StringComparison.OrdinalIgnoreCase);

    private static string Vergleichsform(string name) => name.Normalize(System.Text.NormalizationForm.FormC).Trim();
}

public abstract record Spaltennamenergebnis
{
    private Spaltennamenergebnis() { }

    public sealed record Gueltig(Spaltenname Name) : Spaltennamenergebnis;
    public sealed record Abgewiesen(Spaltennamengrund Grund) : Spaltennamenergebnis;
}
