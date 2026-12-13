using KanbanE.BL.Abfragen;

namespace KanbanE.Web.Api;

// Welche Antwort die Abfrage von GET /api/endpunkte verlangt (R00134). Der Wert von weg ist nur ein Schlüssel und wird nie zurückgegeben.
internal abstract record Endpunktwahl
{
    public const int HoechstlaengeDesWegs = 256;
    private const string Kurz = "kurz";
    private const string Voll = "voll";

    public static Endpunktwahl Aus(IQueryCollection abfrage)
    {
        var weg = Abfragewert.Aus(abfrage["weg"]);
        var format = Abfragewert.Aus(abfrage["format"]);
        var kommtMehrfach = weg.KommtMehrfach || format.KommtMehrfach;
        var sindBeideGenannt = weg.Text is not null && format.Text is not null;
        if (kommtMehrfach || sindBeideGenannt)
        {
            return new Ungueltig();
        }

        if (format.Text is not null)
        {
            return WaehleForm(format.Text);
        }

        if (weg.Text is not null)
        {
            return WaehleWeg(weg.Text);
        }

        return new Kurzform();
    }

    private static Endpunktwahl WaehleForm(string format)
    {
        if (format == Kurz)
        {
            return new Kurzform();
        }

        if (format == Voll)
        {
            return new Vollform();
        }

        return new Ungueltig();
    }

    private static Endpunktwahl WaehleWeg(string weg)
    {
        var istLeerOderZuLang = weg.Length == 0 || weg.Length > HoechstlaengeDesWegs;
        if (istLeerOderZuLang)
        {
            return new Ungueltig();
        }

        return new Einzelheiten(weg);
    }

    public sealed record Kurzform : Endpunktwahl;

    public sealed record Vollform : Endpunktwahl;

    public sealed record Einzelheiten(string Pfad) : Endpunktwahl;

    public sealed record Ungueltig : Endpunktwahl;
}

internal static class Endpunktfehler
{
    public const string Ungueltig = "anfrage.ungueltig";
    public const string Unbekannt = "weg.unbekannt";
}
