using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Der gesehene Beginn am Freigeben (R00165, ADR-0119 Festlegung 4, Angriffsmatrix I0074 D5, E2, E7): eine strenge Form, nie wie „fehlt“ gelesen, nie Kultur oder Ortszeit des Servers.
// Gelesen wird über den einen Zeitpunkt-Parser der Abfragen (Zeitpunkttext); „-00:00“ ist kein Wert, den der Server schreibt, und gilt als ungültig.
public static class Freigabebeginn
{
    public static Beginnlesung Lies(Abfragewert wert)
    {
        if (wert.KommtMehrfach)
        {
            return new Beginnlesung.Ungueltig();
        }

        var fehlt = wert.Text is null;
        if (fehlt)
        {
            return new Beginnlesung.KeinBeginn();
        }

        var istUnbestimmterVersatz = wert.Text!.EndsWith("-00:00", StringComparison.Ordinal);
        var zeitpunkt = Zeitpunkttext.Pruefe(wert.Text);
        if (istUnbestimmterVersatz || zeitpunkt is null)
        {
            return new Beginnlesung.Ungueltig();
        }

        return new Beginnlesung.Gueltig(zeitpunkt.Value);
    }
}

public abstract record Beginnlesung
{
    private Beginnlesung() { }

    public sealed record KeinBeginn : Beginnlesung;
    public sealed record Gueltig(DateTimeOffset Beginn) : Beginnlesung;
    public sealed record Ungueltig : Beginnlesung;
}
