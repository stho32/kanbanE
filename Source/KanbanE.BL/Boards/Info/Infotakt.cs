namespace KanbanE.BL.Boards.Info;

public sealed class Infotakt(TimeProvider uhr)
{
    private readonly Dictionary<int, long> _reservierungen = [];
    private readonly Lock _sperre = new();

    public bool Reserviere(int boardId)
    {
        lock (_sperre)
        {
            var jetzt = uhr.GetTimestamp();
            var istImTakt = _reservierungen.TryGetValue(boardId, out var vorher) &&
                uhr.GetElapsedTime(vorher, jetzt) < TimeSpan.FromSeconds(1);
            if (istImTakt)
            {
                return false;
            }

            _reservierungen[boardId] = jetzt;
            return true;
        }
    }
}
