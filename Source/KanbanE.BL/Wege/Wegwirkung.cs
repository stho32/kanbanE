using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Wege;

public enum Wirkungsart
{
    Board,
    Aufgabe,
    Instanz,
    Eigen,
    Offen,
    Anonym
}

// Was ein Schreibweg bewirkt (ADR-0088): Board oder Aufgabe mit Mindeststufe (und bei Nachtrag der höheren Nachtragsstufe), Instanz,
// eigene Daten, jeder Angemeldete oder vor der Anmeldung. Die Rechte entscheidet weiter der Interactor unter der Sperre.
public sealed record Wegwirkung
{
    public static readonly Wegwirkung Instanz = new(Wirkungsart.Instanz, null, null);
    public static readonly Wegwirkung Eigen = new(Wirkungsart.Eigen, null, null);
    public static readonly Wegwirkung Offen = new(Wirkungsart.Offen, null, null);
    public static readonly Wegwirkung Anonym = new(Wirkungsart.Anonym, null, null);

    private Wegwirkung(Wirkungsart art, Boardstufe? mindeststufe, Boardstufe? nachtragsstufe)
    {
        Art = art;
        Mindeststufe = mindeststufe;
        Nachtragsstufe = nachtragsstufe;
    }

    public Wirkungsart Art { get; }

    public Boardstufe? Mindeststufe { get; }

    public Boardstufe? Nachtragsstufe { get; }

    public string ArtText => Art switch
    {
        Wirkungsart.Board => "board",
        Wirkungsart.Aufgabe => "aufgabe",
        Wirkungsart.Instanz => "instanz",
        Wirkungsart.Eigen => "eigen",
        Wirkungsart.Offen => "offen",
        Wirkungsart.Anonym => "anonym",
        _ => throw new InvalidOperationException($"Unbekannte Wirkungsart {Art}.")
    };

    public string? MindeststufeText => StufeAlsText(Mindeststufe);

    public string? NachtragsstufeText => StufeAlsText(Nachtragsstufe);

    public static Wegwirkung Board(Boardstufe mindeststufe, Boardstufe? nachtragsstufe = null) =>
        MitStufen(Wirkungsart.Board, mindeststufe, nachtragsstufe);

    public static Wegwirkung Aufgabe(Boardstufe mindeststufe, Boardstufe? nachtragsstufe = null) =>
        MitStufen(Wirkungsart.Aufgabe, mindeststufe, nachtragsstufe);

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
    bool IstAnonym, bool NimmtKey);
