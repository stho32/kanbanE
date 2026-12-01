namespace KanbanE.BL.Ereignisse;

public sealed class Stromplaetze
{
    private const int AnzahlJeBenutzer = 10;
    private readonly Dictionary<int, int> _belegt = [];
    private readonly Lock _sperre = new();

    public bool Belege(int benutzerId, out int offen)
    {
        lock (_sperre)
        {
            offen = _belegt.GetValueOrDefault(benutzerId);
            if (offen >= AnzahlJeBenutzer)
            {
                return false;
            }

            offen++;
            _belegt[benutzerId] = offen;
            return true;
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
