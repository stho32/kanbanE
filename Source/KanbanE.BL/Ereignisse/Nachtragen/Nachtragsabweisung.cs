namespace KanbanE.BL.Ereignisse.Nachtragen;

// Die eine Abbildung Nachtragsergebnis → Abweisungsgrund für alle Aufrufer (ADR-0080 Festlegung 1): Anlegen, Bewegen und Kommentieren
// tragen dieselben Wörter und unterscheiden nur, ob das Recht fehlt (403) oder der Wert abgewiesen wird (400).
public sealed record Nachtragsabweisung(string Grund, bool FehltDasRecht)
{
    public static Nachtragsabweisung Aus(Nachtragsergebnis ergebnis) => ergebnis switch
    {
        Nachtragsergebnis.OhneRecht => new Nachtragsabweisung(Nachtragscodes.RechtFehlt, true),
        Nachtragsergebnis.Zukunft => new Nachtragsabweisung(Nachtragscodes.Zukunft, false),
        Nachtragsergebnis.ZuFrueh => new Nachtragsabweisung(Nachtragscodes.ZuFrueh, false),
        _ => throw new InvalidOperationException("Der Ausgang der Nachtragsentscheidung ist unbekannt.")
    };
}
