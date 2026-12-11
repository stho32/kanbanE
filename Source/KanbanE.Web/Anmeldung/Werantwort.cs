using KanbanE.Web.Vorlieben;

namespace KanbanE.Web.Anmeldung;

internal sealed record Werantwort(string Anmeldename, string Kuerzel, bool DarfSignalePflegen, bool DarfKuerzelAendern, bool DarfMenschenStilllegen, bool DarfBenutzerVerwalten, string Zugang, bool MussPasswortAendern,
    Vorliebenantwort Vorlieben, Werperson Person, bool UeberKey);
