using KanbanE.BL.Ablage;
using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Instanz;

public sealed class Einrichtungsstand(Einrichtung einrichtung, Ablageordner ablage) : IEinrichtungsstand
{
    private volatile bool _abgeschlossen;

    public bool IstAbschlussGemerkt => _abgeschlossen;

    public async Task<Einrichtungsschritt> LiesAsync(CancellationToken ct = default)
    {
        if (_abgeschlossen)
        {
            return Einrichtungsschritt.Abgeschlossen;
        }

        if (await einrichtung.ZustandAsync(ct) == Einrichtungszustand.Offen)
        {
            return Einrichtungsschritt.Offen;
        }

        if (await ablage.LiesAsync(ct) is null)
        {
            return Einrichtungsschritt.Ablage;
        }

        _abgeschlossen = true;
        return Einrichtungsschritt.Abgeschlossen;
    }
}

public enum Einrichtungsschritt
{
    Offen,
    Ablage,
    Abgeschlossen
}
