namespace KanbanE.BL.Vorlieben;

public abstract record Vorliebenergebnis
{
    private Vorliebenergebnis()
    {
    }

    public sealed record Gesetzt(Anzeigevorlieben Satz) : Vorliebenergebnis;

    // Leere Änderung, unbekanntes oder doppeltes Feld, falscher Werttyp (auch null): `anfrage.ungueltig`.
    public sealed record FormUngueltig : Vorliebenergebnis;

    // Text, der kein Thema ist: `vorlieben.ungueltig`.
    public sealed record WertUngueltig : Vorliebenergebnis;

    // Datenbank nicht erreichbar oder abgebrochen: `vorlieben.ueberlastet`.
    public sealed record Ueberlastet : Vorliebenergebnis;
}
