using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Wege;

namespace KanbanE.Web.Api;

// Die Wirkungen, die ein Weg nennen kann (ADR-0088 für Schreibwege, ADR-0089 für lesende); gesetzt wird sie am Weg, gleich nach seiner Zuordnung.
internal static class Wirkungen
{
    public static readonly Wegwirkung BoardAdministrator = Wegwirkung.Board(Boardstufe.Administrator);
    public static readonly Wegwirkung BoardBearbeiten = Wegwirkung.Board(Boardstufe.Bearbeiten);
    public static readonly Wegwirkung BoardBearbeitenMitNachtrag = Wegwirkung.Board(Boardstufe.Bearbeiten, Boardstufe.Administrator);
    public static readonly Wegwirkung AufgabeBearbeiten = Wegwirkung.Aufgabe(Boardstufe.Bearbeiten);
    public static readonly Wegwirkung AufgabeBearbeitenMitNachtrag = Wegwirkung.Aufgabe(Boardstufe.Bearbeiten, Boardstufe.Administrator);
    public static readonly Wegwirkung Instanz = Wegwirkung.Instanz;
    public static readonly Wegwirkung Eigen = Wegwirkung.Eigen;
    public static readonly Wegwirkung Offen = Wegwirkung.Offen;
    public static readonly Wegwirkung Anonym = Wegwirkung.Anonym;
    public static readonly Wegwirkung Sichtbare = Wegwirkung.Sichtbare;
    public static readonly Wegwirkung BoardLesen = Wegwirkung.BoardLesend(Boardstufe.Eingeladen);
    public static readonly Wegwirkung BoardLesenAlsAdministrator = Wegwirkung.BoardLesend(Boardstufe.Administrator);
    public static readonly Wegwirkung AufgabeLesen = Wegwirkung.AufgabeLesend(Boardstufe.Eingeladen);

    public static TBuilder Wirkung<TBuilder>(this TBuilder weg, Wegwirkung wirkung) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(wirkung);

    // Nur der Fangweg und die Rückfälle der Startseite dürfen ohne Wirkung schreiben; die Ausnahme hängt am Weg, nie am Muster.
    public static TBuilder OhneWirkung<TBuilder>(this TBuilder weg, Wirkungsausnahme ausnahme) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Wirkungsausnahmeangabe(ausnahme));
}

internal sealed record Wirkungsausnahmeangabe(Wirkungsausnahme Ausnahme);
