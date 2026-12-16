namespace KanbanE.BL.Flut;

// Höchstens N angenommene Anfragen je Schlüssel in jedem Zeitraum von 1 s (gleitendes Fenster, ADR-0115 Festlegung 1). Zeit nur monoton über GetTimestamp/GetElapsedTime wie Infotakt:
// ein Sprung der Wanduhr ändert keine Belegung. Eine abgewiesene Anfrage trägt nichts ein (kein Strafkasten); Entscheiden und Eintragen geschehen unter einer Sperre.
public sealed class Taktgrenze<TSchluessel>(int anzahlJeSekunde, TimeProvider uhr) where TSchluessel : notnull
{
    private static readonly TimeSpan Fenster = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Aufraeumabstand = TimeSpan.FromMinutes(1);
    private readonly Dictionary<TSchluessel, Queue<long>> _angenommen = [];
    private readonly Lock _sperre = new();
    private long _letzteAufraeumung = uhr.GetTimestamp();

    // Haken für den Test: läuft nach dem Entscheiden und vor dem Eintragen, innerhalb der Sperre.
    internal Action? NachEntscheidung { get; set; }

    internal int Schluessel
    {
        get
        {
            lock (_sperre)
            {
                return _angenommen.Count;
            }
        }
    }

    internal int ZeitstempelVon(TSchluessel schluessel)
    {
        lock (_sperre)
        {
            return _angenommen.TryGetValue(schluessel, out var zeitstempel) ? zeitstempel.Count : 0;
        }
    }

    public bool Pruefe(TSchluessel schluessel)
    {
        lock (_sperre)
        {
            var jetzt = uhr.GetTimestamp();
            RaeumAufWennEineMinuteVergangenIst(jetzt);
            if (!_angenommen.TryGetValue(schluessel, out var zeitstempel))
            {
                zeitstempel = new Queue<long>();
                _angenommen[schluessel] = zeitstempel;
            }

            VerwirfAlte(zeitstempel, jetzt);
            var istFrei = zeitstempel.Count < anzahlJeSekunde;
            NachEntscheidung?.Invoke();
            if (istFrei)
            {
                zeitstempel.Enqueue(jetzt);
                return true;
            }

            return false;
        }
    }

    private void VerwirfAlte(Queue<long> zeitstempel, long jetzt)
    {
        while (zeitstempel.Count > 0 && uhr.GetElapsedTime(zeitstempel.Peek(), jetzt) >= Fenster)
        {
            zeitstempel.Dequeue();
        }
    }

    private void RaeumAufWennEineMinuteVergangenIst(long jetzt)
    {
        if (uhr.GetElapsedTime(_letzteAufraeumung, jetzt) < Aufraeumabstand)
        {
            return;
        }

        _letzteAufraeumung = jetzt;
        foreach (var schluessel in _angenommen.Keys.ToList())
        {
            var zeitstempel = _angenommen[schluessel];
            VerwirfAlte(zeitstempel, jetzt);
            if (zeitstempel.Count == 0)
            {
                _angenommen.Remove(schluessel);
            }
        }
    }
}
