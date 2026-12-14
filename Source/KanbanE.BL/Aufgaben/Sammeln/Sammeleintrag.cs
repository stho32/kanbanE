using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Ein Eintrag der Anfrage mit seinem Index (0-basiert, der gesendete) und der geprüften Form: dieselbe Änderung wie am Einzelweg, nur mit der Aufgabe im Eintrag.
internal sealed record Sammeleintrag(int Index, Guid Aufgabe, Aenderungsanfrage Anfrage, GepruefteAenderung Geprueft);
