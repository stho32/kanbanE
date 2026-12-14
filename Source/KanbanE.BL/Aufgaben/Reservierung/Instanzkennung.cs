namespace KanbanE.BL.Aufgaben.Reservierung;

// Die Kennung einer Instanz ist Eingabe von außen und kein Ausweis (ADR-0099 Festlegung 3): 1 bis 64 Zeichen aus A–Z a–z 0–9 . _ -, genau einmal gesendet,
// ordinal, nie gefaltet, getrimmt oder dekodiert. Geprüft wird Zeichen für Zeichen gegen ASCII, nie mit \w, \d oder IgnoreCase (Angriffsmatrix I0037 A10, M11).
public sealed record Instanzkennung(string Text)
{
    public const int HoechstlaengeInZeichen = 64;

    public static Instanzlesung Lies(IReadOnlyList<string?> kopfwerte)
    {
        throw new NotImplementedException();
    }
}

public abstract record Instanzlesung
{
    private Instanzlesung() { }

    public sealed record KeinKopf : Instanzlesung;
    public sealed record Gueltig(Instanzkennung Kennung) : Instanzlesung;
    public sealed record Ungueltig : Instanzlesung;
}
