using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Wege;

// Die Startprüfung der Wirkungen (ADR-0088, ADR-0089, A00143, A00144): jeder Weg, auch jeder lesende, nennt genau eine Wirkung; die Angabe wird gegen die unabhängigen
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

        if (weg.Angaben.Count != 1)
        {
            yield return $"{name}: nennt {weg.Angaben.Count} Wirkungen, verlangt ist genau eine (.Wirkung(…)).";
            yield break;
        }

        var istSchreibweg = IstSchreibweg(weg);
        foreach (var verstoss in KreuzpruefungenVon(weg, weg.Angaben[0], name, istSchreibweg))
        {
            yield return verstoss;
        }
    }

    private static IEnumerable<string> KreuzpruefungenVon(Wirkungsweg weg, Wegwirkung wirkung, string name, bool istSchreibweg)
    {
        // Außerhalb von /api gibt es keine Anmeldepflicht: dort ist jeder Weg anonym (die Startseite und ihre Dateien).
        var istAnonymAngegeben = wirkung.Art == Wirkungsart.Anonym;
        var istAnonym = weg.IstAnonym || !weg.Muster.StartsWith("/api", StringComparison.Ordinal);
        if (istAnonymAngegeben != istAnonym)
        {
            yield return $"{name}: Wirkung {wirkung.ArtText} passt nicht zur Anonymität des Wegs.";
        }

        var istInstanzMitKey = wirkung.Art == Wirkungsart.Instanz && weg.NimmtKey;
        if (istInstanzMitKey)
        {
            yield return $"{name}: ein Instanzweg nimmt nie einen Key an.";
        }

        foreach (var verstoss in StufenVon(wirkung, name, istSchreibweg))
        {
            yield return verstoss;
        }

        var traegtBoardOderAufgabeImPfad = weg.Muster.Contains("{slug}", StringComparison.Ordinal) || weg.Muster.Contains("/aufgaben/{guid}", StringComparison.Ordinal);
        var istAusSchreibwirkung = wirkung.Art is Wirkungsart.Board or Wirkungsart.Aufgabe or Wirkungsart.Instanz;
        var istNutzungsmarke = name == Nutzungsmarkenweg;
        var versteckteBoardAdresse = traegtBoardOderAufgabeImPfad && !istAusSchreibwirkung && !istNutzungsmarke;
        if (versteckteBoardAdresse)
        {
            yield return $"{name}: der Pfad trägt ein Board oder eine Aufgabe, die Wirkung {wirkung.ArtText} ist nur für die Nutzungsmarke erlaubt.";
        }

        // Die Liste der sichtbaren Aufgaben (I0035, ADR-0097) filtert nach einem Board innerhalb der Menge der lesbaren Boards: ihre Wirkung ist sichtbare und liest Board und
        // Aufgabe nie für sich — der Filter ist ein Wert, den der Interactor gegen dieselbe Sichtbarkeit prüft (404 wie für ein Board, das es nicht gibt).
        var versteckteBoardabfrage = weg.TraegtBoardabfrage && wirkung.Art is not (Wirkungsart.Board or Wirkungsart.Aufgabe or Wirkungsart.Sichtbare);
        if (versteckteBoardabfrage)
        {
            yield return $"{name}: der Weg trägt eine Boardabfrage, die Wirkung {wirkung.ArtText} verbirgt sie.";
        }
    }

    // Lesen verlangt eingeladen (oder für Rechte und Löschfolgen administrator), Schreiben mindestens bearbeiten; die Menge der sichtbaren Boards liest nur.
    private static IEnumerable<string> StufenVon(Wegwirkung wirkung, string name, bool istSchreibweg)
    {
        var istSichtbareBeimSchreiben = wirkung.Art == Wirkungsart.Sichtbare && istSchreibweg;
        if (istSichtbareBeimSchreiben)
        {
            yield return $"{name}: ein Schreibweg nennt nie die Wirkung sichtbare, sie gilt nur für die Menge der lesbaren Boards.";
        }

        var hatStufe = wirkung.Mindeststufe is not null;
        if (!hatStufe)
        {
            yield break;
        }

        var schreibwegMitLesestufe = istSchreibweg && wirkung.Mindeststufe == Boardstufe.Eingeladen;
        if (schreibwegMitLesestufe)
        {
            yield return $"{name}: ein Schreibweg verlangt mindestens bearbeiten, nicht eingeladen.";
        }

        var lesewegMitSchreibstufe = !istSchreibweg && wirkung.Mindeststufe == Boardstufe.Bearbeiten;
        if (lesewegMitSchreibstufe)
        {
            yield return $"{name}: ein lesender Weg verlangt eingeladen oder administrator, nicht bearbeiten.";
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
