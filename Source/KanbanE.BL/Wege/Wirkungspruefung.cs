namespace KanbanE.BL.Wege;

// Die Startprüfung der Wirkungen (ADR-0088, A00143): jeder Schreibweg nennt genau eine Wirkung; die Angabe wird gegen die unabhängigen
// Angaben des Wegs (anonym, Key, Pfad) gegengeprüft und ist nie ihre Quelle. Ein Weg ohne Methodenangabe gilt als Schreibweg.
public static class Wirkungspruefung
{
    public const string Nutzungsmarkenweg = "POST /api/boards/{slug}/benutzt";
    private static readonly string[] LesendeMethoden = ["GET", "HEAD", "OPTIONS"];

    public static IReadOnlyList<string> Verstoesse(IReadOnlyList<Wirkungsweg> wege)
    {
        var verstoesse = new List<string>();
        foreach (var weg in wege)
        {
            verstoesse.AddRange(VerstoesseDes(weg));
        }

        return verstoesse;
    }

    public static bool IstSchreibweg(Wirkungsweg weg)
    {
        var giltFuerJedeMethode = weg.Methoden.Count == 0;
        if (giltFuerJedeMethode)
        {
            return true;
        }

        return weg.Methoden.Any(methode => !LesendeMethoden.Contains(methode, StringComparer.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> VerstoesseDes(Wirkungsweg weg)
    {
        var name = $"{MethodenText(weg)} {weg.Muster}";
        var istAusgenommen = weg.Ausnahme != Wirkungsausnahme.Keine;
        if (istAusgenommen)
        {
            if (weg.Angaben.Count > 0)
            {
                yield return $"{name}: ein ausgenommener Weg trägt keine Wirkung.";
            }

            yield break;
        }

        var istSchreibweg = IstSchreibweg(weg);
        if (!istSchreibweg)
        {
            if (weg.Angaben.Count > 0)
            {
                yield return $"{name}: ein lesender Weg trägt keine Wirkung.";
            }

            yield break;
        }

        if (weg.Angaben.Count != 1)
        {
            yield return $"{name}: nennt {weg.Angaben.Count} Wirkungen, verlangt ist genau eine (.Wirkung(…)).";
            yield break;
        }

        foreach (var verstoss in KreuzpruefungenVon(weg, weg.Angaben[0], name))
        {
            yield return verstoss;
        }
    }

    private static IEnumerable<string> KreuzpruefungenVon(Wirkungsweg weg, Wegwirkung wirkung, string name)
    {
        var istAnonymAngegeben = wirkung.Art == Wirkungsart.Anonym;
        if (istAnonymAngegeben != weg.IstAnonym)
        {
            yield return $"{name}: Wirkung {wirkung.ArtText} passt nicht zur Anonymität des Wegs.";
        }

        var istInstanzMitKey = wirkung.Art == Wirkungsart.Instanz && weg.NimmtKey;
        if (istInstanzMitKey)
        {
            yield return $"{name}: ein Instanzweg nimmt nie einen Key an.";
        }

        var traegtBoardOderAufgabeImPfad = weg.Muster.Contains("{slug}", StringComparison.Ordinal) || weg.Muster.Contains("/aufgaben/{guid}", StringComparison.Ordinal);
        var istAusSchreibwirkung = wirkung.Art is Wirkungsart.Board or Wirkungsart.Aufgabe or Wirkungsart.Instanz;
        var istNutzungsmarke = name == Nutzungsmarkenweg;
        var versteckteBoardAdresse = traegtBoardOderAufgabeImPfad && !istAusSchreibwirkung && !istNutzungsmarke;
        if (versteckteBoardAdresse)
        {
            yield return $"{name}: der Pfad trägt ein Board oder eine Aufgabe, die Wirkung {wirkung.ArtText} ist nur für die Nutzungsmarke erlaubt.";
        }
    }

    private static string MethodenText(Wirkungsweg weg)
    {
        var giltFuerJedeMethode = weg.Methoden.Count == 0;
        if (giltFuerJedeMethode)
        {
            return "*";
        }

        return string.Join("|", weg.Methoden);
    }
}
