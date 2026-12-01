namespace KanbanE.BL.Ereignisse;

public sealed class Stromplaetze
{
    private const int AnzahlJeBenutzer = 10;
    private readonly Dictionary<int, int> _belegt = [];
    private readonly Lock _sperre = new();

    public int Belege(int benutzerId)
    {
        lock (_sperre)
        {
            var offen = _belegt.GetValueOrDefault(benutzerId);
            if (offen >= AnzahlJeBenutzer)
            {
                return 0;
            }

            _belegt[benutzerId] = offen + 1;
            return offen + 1;
        }
    }

    public void Gib(int benutzerId)
    {
        lock (_sperre)
        {
            var offen = _belegt[benutzerId] - 1;
            if (offen == 0)
            {
                _belegt.Remove(benutzerId);
                return;
            }

            _belegt[benutzerId] = offen;
        }
    }
}
