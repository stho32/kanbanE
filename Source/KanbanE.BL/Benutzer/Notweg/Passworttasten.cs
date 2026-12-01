using System.Text;

namespace KanbanE.BL.Benutzer.Notweg;

public static class Passworttasten
{
    public static Passwortpaar Lies(Func<bool, ConsoleKeyInfo> liesTaste, TextWriter ausgabe)
    {
        var passwort = Frage("Neues Superadmin-Passwort: ", liesTaste, ausgabe);
        if (passwort.Wert is null)
        {
            return new Passwortpaar(null, null, passwort.IstZuLang);
        }

        var wiederholung = Frage("Passwort wiederholen: ", liesTaste, ausgabe);
        return new Passwortpaar(passwort.Wert, wiederholung.Wert, wiederholung.IstZuLang);
    }

    private static Zeile Frage(string aufforderung, Func<bool, ConsoleKeyInfo> liesTaste, TextWriter ausgabe)
    {
        ausgabe.Write(aufforderung);
        var zeile = LiesZeile(liesTaste);
        ausgabe.WriteLine();
        return zeile;
    }

    private static Zeile LiesZeile(Func<bool, ConsoleKeyInfo> liesTaste)
    {
        var inhalt = new StringBuilder();
        var zeichenanzahl = 0;
        while (true)
        {
            var taste = liesTaste(true);
            if (IstAbbruch(taste))
            {
                return new Zeile(null, false);
            }

            if (taste.Key == ConsoleKey.Enter)
            {
                return new Zeile(inhalt.ToString(), false);
            }

            if (taste.Key == ConsoleKey.Backspace)
            {
                EntferneLetztesZeichen(inhalt);
                continue;
            }

            if (taste.KeyChar == '\0')
            {
                continue;
            }

            zeichenanzahl++;
            if (zeichenanzahl == Passwortzeilen.Zeilenanschlag)
            {
                return new Zeile(null, true);
            }

            inhalt.Append(taste.KeyChar);
        }
    }

    private static bool IstAbbruch(ConsoleKeyInfo taste) =>
        taste.KeyChar == '\u0003' || (taste.Key == ConsoleKey.C && taste.Modifiers.HasFlag(ConsoleModifiers.Control));

    private static void EntferneLetztesZeichen(StringBuilder inhalt)
    {
        if (inhalt.Length == 0)
        {
            return;
        }

        var istSurrogatpaar = inhalt.Length >= 2 && char.IsSurrogatePair(inhalt[^2], inhalt[^1]);
        inhalt.Length--;
        if (istSurrogatpaar)
        {
            inhalt.Length--;
        }
    }

    private readonly record struct Zeile(string? Wert, bool IstZuLang);
}
