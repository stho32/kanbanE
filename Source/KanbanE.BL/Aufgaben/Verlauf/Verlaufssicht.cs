namespace KanbanE.BL.Aufgaben.Verlauf;

// Die eine Stelle der Sichtregel des Verlaufs (ADR-0121 Festlegung 4 samt Nachtrag, PO #113 Zeilen 579 und 586–593), rein, ohne Datenbank und Uhr:
// eine Zeile ohne Board gehört der Aufgabe (Feldänderung: wer die Aufgabe sieht, sieht sie); eine Zeile eines Boards, das der Betrachter heute sieht, ist voll;
// sonst ist das Anlegen ohne Ort zu sehen, jede Bewegung (Bewegen und Zugang) anonym, alles andere (das Entfernen vom Board, jede neue Art mit Ort ohne Regel) fehlt.
public static class Verlaufssicht
{
    public const string ArtAngelegt = "aufgabe.angelegt";

    public static Verlaufssichtart Beurteile(Verlaufszeile zeile)
    {
        var gehoertDerAufgabe = zeile.BoardId is null;
        if (gehoertDerAufgabe || zeile.BoardIstSichtbar)
        {
            return Verlaufssichtart.Voll;
        }

        if (zeile.Herkunft == Verlaufsherkunft.Spaltenwechsel)
        {
            return Verlaufssichtart.Anonym;
        }

        if (zeile.Art == ArtAngelegt)
        {
            return Verlaufssichtart.OhneOrt;
        }

        return Verlaufssichtart.Verborgen;
    }
}
