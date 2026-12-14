namespace KanbanE.BL.Aufgaben.Reservierung;

// Die Kennung einer Instanz ist Eingabe von außen und kein Ausweis (ADR-0099 Festlegung 3): 1 bis 64 Zeichen aus A–Z a–z 0–9 . _ -, genau einmal gesendet,
// ordinal, nie gefaltet, getrimmt oder dekodiert. Geprüft wird Zeichen für Zeichen gegen ASCII, nie mit \w, \d oder IgnoreCase (Angriffsmatrix I0037 A10, M11).
public sealed record Instanzkennung(string Text)
{
    public const int HoechstlaengeInZeichen = 64;

    public static Instanzlesung Lies(IReadOnlyList<string?> kopfwerte)
    {
        var wurdeKeinKopfGesendet = kopfwerte.Count == 0;
        if (wurdeKeinKopfGesendet)
        {
            return new Instanzlesung.KeinKopf();
        }

        var wurdeKopfMehrfachGesendet = kopfwerte.Count > 1;
        var text = kopfwerte[0];
        if (wurdeKopfMehrfachGesendet || text is null || !BestehtAusErlaubtenZeichen(text))
        {
            return new Instanzlesung.Ungueltig();
        }

        return new Instanzlesung.Gueltig(new Instanzkennung(text));
    }

    private static bool BestehtAusErlaubtenZeichen(string text)
    {
        var hatErlaubteLaenge = text.Length is >= 1 and <= HoechstlaengeInZeichen;
        if (!hatErlaubteLaenge)
        {
            return false;
        }

        foreach (var zeichen in text)
        {
            if (!IstErlaubt(zeichen))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IstErlaubt(char zeichen)
    {
        var istBuchstabe = zeichen is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
        var istZiffer = zeichen is >= '0' and <= '9';
        var istSonderzeichen = zeichen is '.' or '_' or '-';
        return istBuchstabe || istZiffer || istSonderzeichen;
    }
}

public abstract record Instanzlesung
{
    private Instanzlesung() { }

    public sealed record KeinKopf : Instanzlesung;
    public sealed record Gueltig(Instanzkennung Kennung) : Instanzlesung;
    public sealed record Ungueltig : Instanzlesung;
}
