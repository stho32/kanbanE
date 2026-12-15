using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Die strukturierten Felder der Anfrage, vor jeder Abfrage geprüft (I0095, ADR-0104 Entscheidung 5): dieselben Regeln und Codes wie die Einzelwege —
// Labelregel, Fälligkeitsregel, Herkunftsprüfung. Ob Klasse und Anwendung bestehen, entscheidet erst das Nachschlagen in der Transaktion.
internal sealed record Gesendetefelder(string? Klasse, IReadOnlyList<string> Labels, DateOnly? Faellig, IReadOnlyList<Aufgabenherkunftsangabe> Herkunft)
{
    public static readonly Gesendetefelder Keine = new(null, [], null, []);

    public static (string? Fehlercode, Gesendetefelder Felder) Pruefe(Anlagefelder? felder)
    {
        if (felder is null)
        {
            return (null, Keine);
        }

        var hatLesefehler = felder.Lesefehler is not null;
        if (hatLesefehler)
        {
            return (felder.Lesefehler, Keine);
        }

        var labels = new List<string>();
        var hatLabels = felder.Labels is not null;
        if (hatLabels)
        {
            var geprueft = Labelregel.Pruefe(felder.Labels!);
            if (geprueft is null)
            {
                return ("labels.ungueltig", Keine);
            }

            foreach (var label in geprueft)
            {
                labels.Add(label.Text);
            }
        }

        DateOnly? faellig = null;
        if (felder.Faellig is not null)
        {
            faellig = Faelligkeitsregel.Pruefe(felder.Faellig);
            if (faellig is null)
            {
                return ("faellig.ungueltig", Keine);
            }
        }

        var herkunft = new List<Aufgabenherkunftsangabe>();
        foreach (var element in felder.Herkunft ?? [])
        {
            var angabe = Aufgabenherkunftspruefung.Pruefe(element);
            if (angabe is null)
            {
                return ("herkunft.ungueltig", Keine);
            }

            var istNeu = !herkunft.Contains(angabe);
            if (istNeu)
            {
                herkunft.Add(angabe);
            }
        }

        var sindEsZuViele = herkunft.Count > Schnelleingabezerlegung.HoechstensJeArt;
        if (sindEsZuViele)
        {
            return ("herkunft.zu-viele", Keine);
        }

        return (null, new Gesendetefelder(felder.Klasse, labels, faellig, herkunft));
    }
}
