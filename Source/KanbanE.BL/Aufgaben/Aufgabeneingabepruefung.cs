namespace KanbanE.BL.Aufgaben;

public static class Aufgabeneingabepruefung
{
    private const int HoechsteZustaendige = 20;

    public static Aufgabeneingabeergebnis Pruefe(string? titel, IReadOnlyList<string>? zustaendige)
    {
        var gepruefterTitel = Titelregel.Pruefe(titel);
        if (gepruefterTitel is null)
        {
            return new Aufgabeneingabeergebnis.UngueltigerTitel();
        }

        var liste = PruefeZustaendige(zustaendige);
        if (liste is null)
        {
            return new Aufgabeneingabeergebnis.UngueltigeZustaendige();
        }

        return new Aufgabeneingabeergebnis.Gueltig(new Aufgabeneingabe(gepruefterTitel, liste));
    }

    // Ohne Doppel, höchstens 20; null bei mehr. Auch die Schnelleingabe prüft die gesendeten Zuständigen hier, ihr Titel ist erst nach der Zerlegung bekannt.
    internal static Kuerzelliste? PruefeZustaendige(IReadOnlyList<string>? zustaendige)
    {
        var ohneDoppel = OhneDoppel(zustaendige);
        var sindEsZuViele = ohneDoppel.Count > HoechsteZustaendige;
        if (sindEsZuViele)
        {
            return null;
        }

        return new Kuerzelliste(ohneDoppel);
    }

    private static List<string> OhneDoppel(IReadOnlyList<string>? zustaendige)
    {
        var ohneDoppel = new List<string>();
        if (zustaendige is null)
        {
            return ohneDoppel;
        }

        foreach (var kuerzel in zustaendige)
        {
            var istNeu = !ohneDoppel.Contains(kuerzel, StringComparer.Ordinal);
            if (istNeu)
            {
                ohneDoppel.Add(kuerzel);
            }
        }

        return ohneDoppel;
    }
}
