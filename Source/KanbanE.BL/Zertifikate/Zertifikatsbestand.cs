namespace KanbanE.BL.Zertifikate;

public sealed class Zertifikatsbestand
{
    public Zertifikatsbestand(string? caZertifikatPem, string? caSchluesselPem, string? serverZertifikatPem, string? serverSchluesselPem)
    {
        CaZertifikatPem = caZertifikatPem;
        CaSchluesselPem = caSchluesselPem;
        ServerZertifikatPem = serverZertifikatPem;
        ServerSchluesselPem = serverSchluesselPem;
    }

    public string? CaZertifikatPem { get; }

    public string? CaSchluesselPem { get; }

    public string? ServerZertifikatPem { get; }

    public string? ServerSchluesselPem { get; }
}
