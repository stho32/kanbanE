namespace KanbanE.BL.Zertifikate;

public sealed class Zertifizierungsstelle
{
    public Zertifizierungsstelle(string zertifikatPem, string schluesselPem)
    {
        ZertifikatPem = zertifikatPem;
        SchluesselPem = schluesselPem;
    }

    public string ZertifikatPem { get; }

    public string SchluesselPem { get; }
}
