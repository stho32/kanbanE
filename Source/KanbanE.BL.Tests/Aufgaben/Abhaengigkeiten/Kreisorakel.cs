namespace KanbanE.BL.Tests.Aufgaben.Abhaengigkeiten;

public enum Kreisbefund
{
    Frei,
    Kreis,
    Deckel
}

public sealed record Kreisergebnis(Kreisbefund Befund, int Besucht, int Ebenen);

// Testorakel der Kreisprüfung (B1785, ADR-0120 Entscheidung 2 und Nachzug N2): kein Produktcode. Produktiv prüft allein der Stapel der Abhängigkeitsablage (B1786); diese reine Suche rechnet
// dieselbe Regel ein zweites Mal, damit der Abgleichtest beide auf denselben Graphen vergleichen kann (Regel in zwei Sprachen). Der Quelltext liegt im Unit-Projekt und wird im
// Integrationsprojekt verlinkt.
//
// Gesucht wird von `start` (B) die Vorgänger-Richtung Ebene für Ebene, jede Aufgabe einmal. `Kreis` heißt: `ziel` (A) ist von B aus erreichbar, A braucht B zu setzen ergäbe einen Kreis. Je Ebene gilt die
// Reihenfolge: neue Aufgaben zählen sich zu den Besuchten; mehr als `hoechsteBesuchte` ⇒ Deckel (auch wenn A auf dieser Ebene steht, die Reihenfolge innerhalb einer Ebene ist offen);
// eine Ebene hinter `hoechsteEbenen` mit neuen Aufgaben ⇒ Deckel; A unter den neuen ⇒ Kreis; keine neuen ⇒ Frei. Der Deckel ergibt nie „frei“.
internal static class Kreisorakel
{
    public static Kreisergebnis Suche<T>(Func<IReadOnlyList<T>, IReadOnlyList<T>> vorgaengerDerEbene, T start, T ziel, int hoechsteBesuchte, int hoechsteEbenen)
        where T : notnull
    {
        var besuchte = new HashSet<T> { start };
        IReadOnlyList<T> ebene = [start];
        var anzahl = 0;
        var tiefe = 0;
        while (true)
        {
            tiefe++;
            var neu = vorgaengerDerEbene(ebene).Where(besuchte.Add).ToList();
            if (neu.Count == 0)
            {
                return new Kreisergebnis(Kreisbefund.Frei, anzahl, tiefe - 1);
            }

            anzahl += neu.Count;
            var istZuGross = anzahl > hoechsteBesuchte || tiefe > hoechsteEbenen;
            if (istZuGross)
            {
                return new Kreisergebnis(Kreisbefund.Deckel, anzahl, tiefe);
            }

            if (neu.Contains(ziel))
            {
                return new Kreisergebnis(Kreisbefund.Kreis, anzahl, tiefe);
            }

            ebene = neu;
        }
    }
}
