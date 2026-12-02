namespace KanbanE.BL.Aufgaben.Aendern;

// Text ist die gespeicherte und gezeigte Form, Faltschluessel entscheidet über Dubletten (Angriffsmatrix I0101 F2-A).
public sealed record Aufgabenlabel(string Text, string Faltschluessel);
