namespace KanbanE.BL.Zertifikate;

public interface IZertifikatsablage
{
    string Ordner { get; }

    Zertifikatsbestand Lies();

    string LiesStammzertifikat();

    void SchreibeNeu(Zertifizierungsstelle zertifizierungsstelle, Serverzertifikat serverzertifikat);

    void ErsetzeServer(Serverzertifikat serverzertifikat);
}
