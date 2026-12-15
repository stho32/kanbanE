namespace KanbanE.BL.Aufgaben.Schluessel;

// Ein gleichzeitiger Aufruf hat den Schlüssel zuerst gespeichert (UQ_AufgabeSchluessel_Schluessel, 2627): die Transaktion des Verlierers muss zurückgerollt werden.
// Die Ausnahme trägt die SqlException bewusst nicht: deren Text nennt den doppelten Schlüsselwert, und der darf in kein Protokoll (Angriffsmatrix I0039 H2).
internal sealed class SchluesselWettlaufException() : Exception("Ein gleichzeitiger Aufruf hat den Schlüssel der Karte zuerst gespeichert.");
