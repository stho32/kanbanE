namespace KanbanE.BL.Abfragen;

public static class Suchtext
{
    public static Suchtextergebnis Lies(Abfragewert q, int hoechsteLaenge) =>
        Lies(q, hoechsteLaenge, nachCodepunkten: false);

    public static Suchtextergebnis LiesNachCodepunkten(Abfragewert q, int hoechsteLaenge) =>
        Lies(q, hoechsteLaenge, nachCodepunkten: true);

    private static Suchtextergebnis Lies(Abfragewert q, int hoechsteLaenge, bool nachCodepunkten)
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
        // Die Codepunktform der Übersicht schließt Steuerzeichen auch am Rand aus.
        var prueftext = nachCodepunkten ? q.Text : text;
        var hatSteuerzeichen = prueftext.Any(char.IsControl);
        if (hatSteuerzeichen)
        {
            return new Suchtextergebnis.Ungueltig();
        }

        if (text.Length == 0)
        {
            return new Suchtextergebnis.Leer();
        }

        var laenge = nachCodepunkten ? text.EnumerateRunes().Count() : text.Length;
        var istZuLang = laenge > hoechsteLaenge;
        if (istZuLang)
        {
            return new Suchtextergebnis.Ungueltig();
        }

        return new Suchtextergebnis.Text(text, laenge);
    }
}
