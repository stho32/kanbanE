namespace KanbanE.BL.Tests.Aufgaben.Abhaengigkeiten;

// Graphen für Orakel und Stapel: Knoten sind Zahlen, eine Kante `(a, b)` heißt „a braucht b“ (b ist Vorgänger von a). Dieselben Muster laufen im Unit- und im Integrationsprojekt.
internal sealed class Graphmuster
{
    private Graphmuster(int knoten, IReadOnlyList<(int Aufgabe, int Vorgaenger)> kanten)
    {
        Knoten = knoten;
        Kanten = kanten;
    }

    public int Knoten { get; }

    public IReadOnlyList<(int Aufgabe, int Vorgaenger)> Kanten { get; }

    // 0 braucht 1, 1 braucht 2, … — `laenge` Kanten, Knoten 0 bis `laenge`.
    public static Graphmuster Kette(int laenge) =>
        new(laenge + 1, [.. Enumerable.Range(0, laenge).Select(i => (i, i + 1))]);

    // Raute-Kette: Knoten 0 oben, dann je Stufe zwei Knoten; jeder Knoten einer Stufe braucht beide der nächsten (2^Stufen Pfade bei 1 + 2 × Stufen Aufgaben).
    public static Graphmuster Raute(int stufen)
    {
        var kanten = new List<(int, int)> { (0, 1), (0, 2) };
        for (var stufe = 1; stufe < stufen; stufe++)
        {
            var hier = 1 + 2 * (stufe - 1);
            var naechste = hier + 2;
            foreach (var oben in new[] { hier, hier + 1 })
            {
                kanten.Add((oben, naechste));
                kanten.Add((oben, naechste + 1));
            }
        }

        return new Graphmuster(1 + 2 * stufen, kanten);
    }

    // Ein Baum nach Haufenordnung: Knoten 0 braucht 1 bis `breite`, Knoten 1 braucht die nächsten `breite` … — von Knoten 0 aus sind genau `erreichbare` andere Aufgaben erreichbar.
    public static Graphmuster Baum(int erreichbare, int breite)
    {
        var kanten = new List<(int, int)>();
        for (var kind = 1; kind <= erreichbare; kind++)
        {
            kanten.Add(((kind - 1) / breite, kind));
        }

        return new Graphmuster(erreichbare + 1, kanten);
    }

    public Graphmuster MitKante(int aufgabe, int vorgaenger) => new(Math.Max(Knoten, Math.Max(aufgabe, vorgaenger) + 1), [.. Kanten, (aufgabe, vorgaenger)]);

    public ILookup<int, int> Vorgaenger => Kanten.ToLookup(kante => kante.Aufgabe, kante => kante.Vorgaenger);
}
