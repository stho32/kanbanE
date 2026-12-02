using KanbanE.BL.Benutzer.Anzeige;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Was unter der Sperre der Board-Zeile gelesen wurde; Grundlage jeder Entscheidung über ein Recht.
internal sealed record Rechtelage(bool BoardBesteht, bool AufruferIstSuperadmin, Rechtzeile? ZeileDesAufrufers, Zielbenutzer? Ziel,
    Rechtzeile? ZeileDesZiels, int Administratoren);
