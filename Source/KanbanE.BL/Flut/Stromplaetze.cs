using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Flut;

// Offene Ereignisströme je Benutzer, nach Zugang gezählt (ADR-0115 Festlegung 9): höchstens `gesamt`, davon über Keys höchstens `davonKeys`; die Differenz bleibt der Sitzung.
// Entscheiden und Eintragen geschehen unter einer Sperre. Der Zugang kommt von der Anmeldung, nie aus dem Wer-Kopf.
public sealed class Stromplaetze(int gesamt, int davonKeys)
{
    private readonly Dictionary<int, Belegung> _belegt = [];
    private readonly Lock _sperre = new();

    // Haken für den Test: läuft nach dem Entscheiden und vor dem Eintragen, innerhalb der Sperre.
    internal Action? NachEntscheidung { get; set; }

    internal int Benutzer
    {
        get
        {
            lock (_sperre)
            {
                return _belegt.Count;
            }
        }
    }

    public bool Belege(int benutzerId, Zugangsart zugang, out int offen)
    {
        lock (_sperre)
        {
            var bisher = _belegt.GetValueOrDefault(benutzerId);
            offen = bisher.Gesamt;
            var istGesamtGrenzeErreicht = bisher.Gesamt >= gesamt;
            var istKeyGrenzeErreicht = zugang == Zugangsart.Key && bisher.Keys >= davonKeys;
            var istFrei = !istGesamtGrenzeErreicht && !istKeyGrenzeErreicht;
            NachEntscheidung?.Invoke();
            if (!istFrei)
            {
                return false;
            }

            var neu = bisher.Belege(zugang);
            _belegt[benutzerId] = neu;
            offen = neu.Gesamt;
            return true;
        }
    }

    public void Gib(int benutzerId, Zugangsart zugang)
    {
        lock (_sperre)
        {
            var hatBelegung = _belegt.TryGetValue(benutzerId, out var bisher) && bisher.Haelt(zugang);
            if (!hatBelegung)
            {
                throw new InvalidOperationException("Gib ohne Belegung: der Platz dieses Zugangs ist nicht belegt.");
            }

            var neu = bisher.Gib(zugang);
            if (neu.Gesamt == 0)
            {
                _belegt.Remove(benutzerId);
                return;
            }

            _belegt[benutzerId] = neu;
        }
    }

    private readonly record struct Belegung(int Sitzungen, int Keys)
    {
        public int Gesamt => Sitzungen + Keys;

        public bool Haelt(Zugangsart zugang) => (zugang == Zugangsart.Key ? Keys : Sitzungen) > 0;

        public Belegung Belege(Zugangsart zugang) => zugang == Zugangsart.Key ? this with { Keys = Keys + 1 } : this with { Sitzungen = Sitzungen + 1 };

        public Belegung Gib(Zugangsart zugang) => zugang == Zugangsart.Key ? this with { Keys = Keys - 1 } : this with { Sitzungen = Sitzungen - 1 };
    }
}
