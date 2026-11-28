namespace KanbanE.BL.Benutzer.Bremse;

public static class Wartezeit
{
    public const int SchwelleDerFehlversuche = 5;

    private const int ErsteWartezeitInSekunden = 30;
    private const int HoechsteWartezeitInSekunden = 900;
    private const int ZeitSeitDemEndeBisZumVergessenInMinuten = 15;

    public static TimeSpan? Nach(int fehlversuche)
    {
        if (fehlversuche < SchwelleDerFehlversuche)
        {
            return null;
        }

        var verdopplungen = fehlversuche - SchwelleDerFehlversuche;
        var erreichtDieObergrenze = verdopplungen >= 5;
        if (erreichtDieObergrenze)
        {
            return TimeSpan.FromSeconds(HoechsteWartezeitInSekunden);
        }

        var sekunden = ErsteWartezeitInSekunden * (1 << verdopplungen);
        return TimeSpan.FromSeconds(Math.Min(HoechsteWartezeitInSekunden, sekunden));
    }

    public static TimeSpan Vergessensfrist(int fehlversuche)
    {
        var ruhe = TimeSpan.FromMinutes(ZeitSeitDemEndeBisZumVergessenInMinuten);
        return (Nach(fehlversuche) ?? TimeSpan.Zero) + ruhe;
    }

    public static int GanzeSekunden(TimeSpan rest)
    {
        var aufgerundet = (int)Math.Ceiling(rest.TotalSeconds);
        return Math.Max(1, aufgerundet);
    }
}
