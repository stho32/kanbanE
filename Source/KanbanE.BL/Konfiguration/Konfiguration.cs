namespace KanbanE.BL.Konfiguration;

public sealed record Konfiguration(string Datenbank, string Adresse, int Port, Protokolleinstellungen Protokoll,
    int HerzschlagInSekunden = Konfiguration.StandardHerzschlagInSekunden, int KeyAnfragenJeSekunde = Konfiguration.StandardKeyAnfragenJeSekunde,
    int BenutzerStroeme = Konfiguration.StandardBenutzerStroeme, int BenutzerKeyStroeme = Konfiguration.StandardBenutzerKeyStroeme)
{
    public const int StandardHerzschlagInSekunden = 20;
    public const int KleinsterHerzschlagInSekunden = 1;
    public const int GroessterHerzschlagInSekunden = 60;
    public const int StandardKeyAnfragenJeSekunde = 20;
    public const int StandardBenutzerStroeme = 10;
    public const int StandardBenutzerKeyStroeme = 7;
}
