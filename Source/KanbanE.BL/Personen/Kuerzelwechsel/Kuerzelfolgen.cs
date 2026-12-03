namespace KanbanE.BL.Personen.Kuerzelwechsel;

// Nur Zahlen und Art: Titel, Namen von Boards oder Texte verlassen die Zählung nie (Angriffsmatrix I0199 Z1).
public sealed record Kuerzelfolgen(int Zustaendigkeiten, int AufgabenMitErwaehnung, int InfobereicheMitErwaehnung, Personenart Art, bool MitBenutzer);
