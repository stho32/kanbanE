namespace KanbanE.BL.Boards.Termine;

// Die fünf Werte eines Termins in Speicherform (ADR-0084 Entscheidung 1): Name als Einzeiler nach NFC, Datum als `yyyy-MM-dd`, Farbe, Linie und Stärke als feste Wörter.
public sealed record Termineingabe(string Name, string Datum, string Farbe, string Linie, string Staerke);

// Der Ausgang der Wertprüfung: gültig, ein Wert fehlt (Form des Körpers) oder der erste unzulässige Wert in der festen Folge Name → Datum → Farbe → Linie → Stärke.
public abstract record Termineingabeergebnis
{
    private Termineingabeergebnis() { }

    public sealed record Gueltig(Termineingabe Eingabe) : Termineingabeergebnis;
    public sealed record Fehlt : Termineingabeergebnis;
    public sealed record Abgewiesen(string Fehlercode) : Termineingabeergebnis;
}
