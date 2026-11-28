namespace KanbanE.BL.Zertifikate;

public interface IZertifikatsablage
{
    string Ordner { get; }

    Zertifikatsbestand Lies();

    void SchreibeNeu(Zertifizierungsstelle zertifizierungsstelle, Serverzertifikat serverzertifikat);

    void ErsetzeServer(Serverzertifikat serverzertifikat);
}
