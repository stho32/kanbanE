namespace KanbanE.BL.Aufgaben.Aendern;

// Was das Protokoll über eine Änderung sagen darf (Leitplanke 11): Feldnamen, Längen in Codepunkten und die Klasse per Id, nie Inhalt.
public sealed record Aenderungsmass(string Felder, int? Beschreibungslaenge, int? Titellaenge, int? Labelanzahl, int? Labelcodepunkte,
    int? KlasseId);
