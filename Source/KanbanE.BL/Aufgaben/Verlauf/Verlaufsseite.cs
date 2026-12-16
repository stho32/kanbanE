namespace KanbanE.BL.Aufgaben.Verlauf;

// Eine Seite des Verlaufs: die Einträge neueste zuerst, die Gesamtzahl (nie ab dem Cursor) und der Cursor der nächsten Seite oder null auf der letzten.
public sealed record Verlaufsseite(IReadOnlyList<Aufgabenverlaufseintrag> Eintraege, long Anzahl, Verlaufsschranke? Weiter);
