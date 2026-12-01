using System.Globalization;

namespace KanbanE.BL.Zertifikate;

public sealed record Zertifikatsprotokoll(string ServerAblauf, int RestlaufzeitTage, string CaAblauf,
    Zertifikatsprotokoll.Erneuerungsmeldung? Erneuerung, int? CaRestlaufzeitWarnung)
{
    private static readonly TimeSpan CaWarnfrist = TimeSpan.FromDays(90);

    public static Zertifikatsprotokoll Aus(SichergestellteZertifikate zertifikate, DateTimeOffset jetzt)
    {
        var serverAblauf = AlsUtcDatum(zertifikate.Serverablauf);
        var serverRestlaufzeit = zertifikate.Serverablauf - jetzt;
        var caRestlaufzeit = zertifikate.CaAblauf - jetzt;
        return new Zertifikatsprotokoll(serverAblauf, serverRestlaufzeit.Days, AlsUtcDatum(zertifikate.CaAblauf),
            MeldeErneuerung(zertifikate, serverAblauf), WarneVorCaAblauf(caRestlaufzeit));
    }

    private static Erneuerungsmeldung? MeldeErneuerung(SichergestellteZertifikate zertifikate, string neuerAblauf)
    {
        var wurdeErneuert = zertifikate.Ausgestellt == Ausstellart.NurServer;
        if (!wurdeErneuert)
        {
            return null;
        }

        string? alterAblauf = null;
        if (zertifikate.AlterServerablauf is { } alterServerablauf)
        {
            alterAblauf = AlsUtcDatum(alterServerablauf);
        }

        return new Erneuerungsmeldung(zertifikate.Grund, alterAblauf, neuerAblauf, zertifikate.SanAnzahl);
    }

    private static int? WarneVorCaAblauf(TimeSpan caRestlaufzeit)
    {
        var caLaeuftBaldAb = caRestlaufzeit < CaWarnfrist;
        if (caLaeuftBaldAb)
        {
            return caRestlaufzeit.Days;
        }

        return null;
    }

    private static string AlsUtcDatum(DateTimeOffset ablauf)
    {
        return ablauf.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }

    public sealed record Erneuerungsmeldung(string Grund, string? AlterAblauf, string NeuerAblauf, int SanAnzahl);
}
