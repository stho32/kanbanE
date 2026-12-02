using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Lesen;

public sealed record Aufgabenbild(Aufgabenkopf Kopf, Zustaendigenliste Zustaendige, Herkunftsliste Herkunft, SichtbarePlaetze Boards,
    Ansichtenliste Ansichten, bool DarfBearbeiten, Aufgabenfelder Felder);
