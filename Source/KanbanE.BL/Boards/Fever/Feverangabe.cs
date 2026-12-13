namespace KanbanE.BL.Boards.Fever;

// Was eine Änderung zu einem Feld sagt: nichts (das Feld bleibt), einen Wert (setzen) oder „zurücksetzen“ (JSON-null: die Vorgabe bzw. „nicht gesetzt“). „Fehlt“ und „zurücksetzen“ sind
// zwei verschiedene Angaben — wer sie verwechselt, setzt still zurück (Angriffsmatrix I0081 B1).
public readonly record struct Feverangabe<T> where T : struct
{
    private Feverangabe(bool genannt, T? wert)
    {
        Genannt = genannt;
        Wert = wert;
    }

    public bool Genannt { get; }

    // Bei einer genannten Angabe ohne Wert: zurücksetzen.
    public T? Wert { get; }

    public static Feverangabe<T> Fehlt => default;

    public static Feverangabe<T> Zuruecksetzen => new(true, null);

    public static Feverangabe<T> Setze(T wert) => new(true, wert);
}
