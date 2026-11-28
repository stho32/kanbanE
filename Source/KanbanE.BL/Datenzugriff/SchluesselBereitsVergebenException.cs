namespace KanbanE.BL.Datenzugriff;

internal sealed class SchluesselBereitsVergebenException(Exception ursache)
    : Exception("Der fachliche Schlüssel ist bereits vergeben.", ursache);
