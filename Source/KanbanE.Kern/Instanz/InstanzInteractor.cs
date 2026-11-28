namespace KanbanE.Kern.Instanz;

public sealed class InstanzInteractor
{
    private readonly string _adresse;
    private readonly int _port;
    private readonly string _version;

    public InstanzInteractor(string adresse, int port, string version)
    {
        _adresse = adresse;
        _port = port;
        _version = version;
    }

    public Instanzauskunft Auskunft()
    {
        var adresse = $"http://{_adresse}:{_port}";
        return new Instanzauskunft(adresse, _version);
    }
}
