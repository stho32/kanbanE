using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Lesen;

public sealed record Aufgabenbild(Aufgabenkopf Kopf, Zustaendigenliste Zustaendige, Herkunftsliste Herkunft, Commitliste Commits, Aufgabensignalliste Signale,
    SichtbarePlaetze Boards,
    Ansichtenliste Ansichten, bool DarfBearbeiten, Aufgabenfelder Felder, Teilaufgabenliste Teilaufgaben, Abhaengigkeitenbild? Abhaengigkeiten = null)
{
    public Fortschrittsbild? Fortschritt => Kopf.Fortschritt;
}
