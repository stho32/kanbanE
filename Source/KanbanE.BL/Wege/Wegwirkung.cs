using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Wege;

public enum Wirkungsart
{
    Board,
    Aufgabe,
    Instanz,
    Eigen,
    Offen,
    Anonym,
    Sichtbare
}

// Was ein Schreibweg bewirkt (ADR-0088): Board oder Aufgabe mit Mindeststufe (und bei Nachtrag der höheren Nachtragsstufe), Instanz,
// eigene Daten, jeder Angemeldete oder vor der Anmeldung. Die Rechte entscheidet weiter der Interactor unter der Sperre.
public sealed record Wegwirkung
{
    public static readonly Wegwirkung Instanz = new(Wirkungsart.Instanz, null, null);
    public static readonly Wegwirkung Eigen = new(Wirkungsart.Eigen, null, null);
    public static readonly Wegwirkung Offen = new(Wirkungsart.Offen, null, null);
    public static readonly Wegwirkung Anonym = new(Wirkungsart.Anonym, null, null);
    public static readonly Wegwirkung Sichtbare = new(Wirkungsart.Sichtbare, null, null);

    private Wegwirkung(Wirkungsart art, Boardstufe? mindeststufe, Boardstufe? nachtragsstufe, bool istLesend = false)
    {
        Art = art;
        Mindeststufe = mindeststufe;
        Nachtragsstufe = nachtragsstufe;
        IstLesend = istLesend;
    }

    public Wirkungsart Art { get; }

    public Boardstufe? Mindeststufe { get; }

    public Boardstufe? Nachtragsstufe { get; }

    // Ein lesender Weg (BoardLesend, AufgabeLesend); die Startprüfung entscheidet Lesen und Schreiben am Weg, die Wirkung trägt es mit, damit sie allein genügt.
    public bool IstLesend { get; }

    // Eine Einstellung eines Boards (ADR-0101 Festlegung 2): ein Schreibweg der Art Board mit der Mindeststufe administrator. Die Agentensperre folgt dieser Definition.
    public bool IstEinstellung => Art == Wirkungsart.Board && Mindeststufe == Boardstufe.Administrator && !IstLesend;

    public string ArtText => Art switch
    {
        Wirkungsart.Board => "board",
        Wirkungsart.Aufgabe => "aufgabe",
        Wirkungsart.Instanz => "instanz",
        Wirkungsart.Eigen => "eigen",
        Wirkungsart.Offen => "offen",
        Wirkungsart.Anonym => "anonym",
        Wirkungsart.Sichtbare => "sichtbare",
        _ => throw new InvalidOperationException($"Unbekannte Wirkungsart {Art}.")
    };

    public string? MindeststufeText => StufeAlsText(Mindeststufe);

    public string? NachtragsstufeText => StufeAlsText(Nachtragsstufe);

    public static Wegwirkung Board(Boardstufe mindeststufe, Boardstufe? nachtragsstufe = null) =>
        MitStufen(Wirkungsart.Board, mindeststufe, nachtragsstufe);

    public static Wegwirkung Aufgabe(Boardstufe mindeststufe, Boardstufe? nachtragsstufe = null) =>
        MitStufen(Wirkungsart.Aufgabe, mindeststufe, nachtragsstufe);

    // Ein lesender Weg (ADR-0089): eingeladen genügt, für Rechte und Löschfolgen verlangt er administrator.
    public static Wegwirkung BoardLesend(Boardstufe mindeststufe) => MitLesestufe(Wirkungsart.Board, mindeststufe);

    public static Wegwirkung AufgabeLesend(Boardstufe mindeststufe) => MitLesestufe(Wirkungsart.Aufgabe, mindeststufe);

    private static Wegwirkung MitLesestufe(Wirkungsart art, Boardstufe mindeststufe)
    {
        var istLesestufe = mindeststufe is Boardstufe.Eingeladen or Boardstufe.Administrator;
        if (!istLesestufe)
        {
            throw new ArgumentOutOfRangeException(nameof(mindeststufe), mindeststufe, "Ein lesender Weg verlangt eingeladen oder administrator.");
        }

        return new Wegwirkung(art, mindeststufe, null, istLesend: true);
    }

    private static Wegwirkung MitStufen(Wirkungsart art, Boardstufe mindeststufe, Boardstufe? nachtragsstufe)
    {
        var istSchreibstufe = mindeststufe is Boardstufe.Bearbeiten or Boardstufe.Administrator;
        if (!istSchreibstufe)
        {
            throw new ArgumentOutOfRangeException(nameof(mindeststufe), mindeststufe, "Ein Schreibweg verlangt mindestens bearbeiten.");
        }

        var nachtragIstNichtHoeher = nachtragsstufe is { } nachtrag && nachtrag <= mindeststufe;
        if (nachtragIstNichtHoeher)
        {
            throw new ArgumentOutOfRangeException(nameof(nachtragsstufe), nachtragsstufe, "Die Nachtragsstufe liegt über der Mindeststufe.");
        }

        return new Wegwirkung(art, mindeststufe, nachtragsstufe);
    }

    private static string? StufeAlsText(Boardstufe? stufe)
    {
        if (stufe is null)
        {
            return null;
        }

        return stufe.Value switch
        {
            Boardstufe.Eingeladen => "eingeladen",
            Boardstufe.Bearbeiten => "bearbeiten",
            Boardstufe.Administrator => "administrator",
            _ => throw new InvalidOperationException($"Unbekannte Stufe {stufe}.")
        };
    }
}

public enum Wirkungsausnahme
{
    Keine,
    Fangweg,
    Startseite
}

// Ein Weg der Routentabelle, wie ihn die Startprüfung sieht. Methoden ist leer, wenn der Weg für jede Methode gilt.
public sealed record Wirkungsweg(IReadOnlyList<string> Methoden, string Muster, IReadOnlyList<Wegwirkung> Angaben, Wirkungsausnahme Ausnahme,
    bool IstAnonym, bool NimmtKey, bool TraegtBoardabfrage = false);
