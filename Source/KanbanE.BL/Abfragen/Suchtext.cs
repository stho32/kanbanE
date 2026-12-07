namespace KanbanE.BL.Abfragen;

public static class Suchtext
{
    public static Suchtextergebnis Lies(Abfragewert q, int hoechsteLaenge)
    {
        if (q.KommtMehrfach)
        {
            return new Suchtextergebnis.Ungueltig();
        }

        if (q.Text is null)
        {
            return new Suchtextergebnis.Fehlt();
        }

        var text = q.Text.Trim();
        var hatSteuerzeichen = text.Any(char.IsControl);
        if (hatSteuerzeichen)
        {
            return new Suchtextergebnis.Ungueltig();
        }

        if (text.Length == 0)
        {
            return new Suchtextergebnis.Leer();
        }

        var istZuLang = text.Length > hoechsteLaenge;
        if (istZuLang)
        {
            return new Suchtextergebnis.Ungueltig();
        }

        return new Suchtextergebnis.Text(text, text.Length);
    }
}
