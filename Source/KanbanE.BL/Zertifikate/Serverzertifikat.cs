namespace KanbanE.BL.Zertifikate;

public sealed class Serverzertifikat
{
    public Serverzertifikat(string zertifikatPem, string schluesselPem)
    {
        ZertifikatPem = zertifikatPem;
        SchluesselPem = schluesselPem;
    }

    public string ZertifikatPem { get; }

    public string SchluesselPem { get; }
}
