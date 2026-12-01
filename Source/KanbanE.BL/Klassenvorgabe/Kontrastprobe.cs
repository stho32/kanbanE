using System.Globalization;

namespace KanbanE.BL.Klassenvorgabe;

internal sealed record Srgb(double Rot, double Gruen, double Blau)
{
    public static Srgb AusHex(string hex) => new(Kanal(hex, 1), Kanal(hex, 3), Kanal(hex, 5));

    private static double Kanal(string hex, int start) =>
        int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
}

internal sealed record Klassenthema(Srgb Flaeche, Srgb Text, double Anteil);

internal sealed record Klassenthemen(Klassenthema Hell, Klassenthema Dunkel)
{
    public static Klassenthemen Instanz { get; } = new(
        new(Srgb.AusHex("#fcfdff"), Srgb.AusHex("#192029"), 0.14),
        new(Srgb.AusHex("#1d2228"), Srgb.AusHex("#e1e5ea"), 0.30));
}

internal sealed record Kontrastergebnis(double Hell, double Dunkel)
{
    public bool Besteht => Hell >= 4.5 && Dunkel >= 4.5;
}

internal static class Kontrastprobe
{
    public static Kontrastergebnis Pruefe(Srgb farbe, Klassenthemen themen) =>
        new(Verhaeltnis(farbe, themen.Hell), Verhaeltnis(farbe, themen.Dunkel));

    private static double Verhaeltnis(Srgb farbe, Klassenthema thema)
    {
        var flaeche = Mische(farbe, thema.Flaeche, thema.Anteil);
        var flaechenluminanz = Luminanz(flaeche);
        var textluminanz = Luminanz(thema.Text);
        return (Math.Max(flaechenluminanz, textluminanz) + 0.05) /
            (Math.Min(flaechenluminanz, textluminanz) + 0.05);
    }

    private static Srgb Mische(Srgb farbe, Srgb flaeche, double anteil)
    {
        var rest = 1 - anteil;
        return new Srgb(
            farbe.Rot * anteil + flaeche.Rot * rest,
            farbe.Gruen * anteil + flaeche.Gruen * rest,
            farbe.Blau * anteil + flaeche.Blau * rest);
    }

    private static double Luminanz(Srgb farbe) =>
        0.2126 * Linearisiere(farbe.Rot) + 0.7152 * Linearisiere(farbe.Gruen) + 0.0722 * Linearisiere(farbe.Blau);

    private static double Linearisiere(double kanal)
    {
        var istLinear = kanal <= 0.04045;
        if (istLinear)
        {
            return kanal / 12.92;
        }

        return Math.Pow((kanal + 0.055) / 1.055, 2.4);
    }
}
