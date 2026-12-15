namespace KanbanE.BL.Boards.Spalten;

// Was eine Änderung zu einem Feld der Einstellungen sagt: nichts (das Feld bleibt), einen Wert (setzen) oder „zurücksetzen“ (JSON-null: keine Grenze, keine Notiz, keine Farbe, kein Eigentümer).
// „Fehlt“ und „zurücksetzen“ sind zwei verschiedene Angaben — wer sie verwechselt, löscht still die Notiz, wenn nur die Farbe kam (ADR-0103 Entscheidung 6, Mutant 2).
public readonly record struct Spaltenangabe<T> where T : notnull
{
    private Spaltenangabe(bool genannt, bool hatWert, T? wert)
    {
        Genannt = genannt;
        HatWert = hatWert;
        Wert = wert;
    }

    public bool Genannt { get; }

    // Nur bei einer genannten Angabe: setzen (true) oder zurücksetzen (false).
    public bool HatWert { get; }

    public T? Wert { get; }

    public static Spaltenangabe<T> Fehlt => default;

    public static Spaltenangabe<T> Zuruecksetzen => new(true, false, default);

    public static Spaltenangabe<T> Setze(T wert) => new(true, true, wert);
}
