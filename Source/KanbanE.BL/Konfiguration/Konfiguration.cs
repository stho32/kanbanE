namespace KanbanE.BL.Konfiguration;

public sealed record Konfiguration(string Datenbank, string Adresse, int Port, Protokolleinstellungen Protokoll,
    int HerzschlagInSekunden = Konfiguration.StandardHerzschlagInSekunden)
{
    public const int StandardHerzschlagInSekunden = 20;
    public const int KleinsterHerzschlagInSekunden = 1;
    public const int GroessterHerzschlagInSekunden = 60;
}
