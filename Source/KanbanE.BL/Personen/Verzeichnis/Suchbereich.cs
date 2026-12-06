namespace KanbanE.BL.Personen.Verzeichnis;

// Worin der Suchtext der Liste trifft. Der Anmeldename gehört nur dem, der die Anmeldungen sehen darf (Angriffsmatrix I0233 S1): die Liste kennt ihn nur,
// wenn der Aufrufer ihn ausdrücklich verlangt; der Vorgabewert der Form ist der enge Bereich.
public enum Suchbereich
{
    NameUndKuerzel,
    NameKuerzelUndAnmeldename
}
