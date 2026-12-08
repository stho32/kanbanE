namespace KanbanE.Web.Anmeldung;

// Die einzige Berechnung der Zugangsgrenze eines Wegs: Protokollzeile, OpenAPI-Dokument, Endpunktliste und Seite lesen sie von hier.
internal static class Zugangsgrenze
{
    public const string Anonym = "anonym";
    public const string AuchKey = "auch-key";
    public const string Sitzung = "sitzung";

    public static string Von(Endpoint endpunkt) => Von(endpunkt.Metadata);

    public static string Von(IEnumerable<object> metadaten)
    {
        var liste = metadaten.ToList();
        var anonymitaet = liste.OfType<Anonymitaet>().LastOrDefault() ?? Anonymitaet.Keine;
        var istAnonym = anonymitaet != Anonymitaet.Keine;
        var erlaubtKey = Keyfreigabe.GiltFuer(liste);
        if (istAnonym && erlaubtKey)
        {
            throw new InvalidOperationException("Widersprüchliche Zugangsgrenze: ein anonymer Weg trägt .AuchMitKey().");
        }

        if (istAnonym)
        {
            return Anonym;
        }

        if (erlaubtKey)
        {
            return AuchKey;
        }

        return Sitzung;
    }
}
