namespace KanbanE.Web.Anmeldung;

internal sealed record Werantwort(string Anmeldename, string Kuerzel, bool DarfSignalePflegen, bool DarfKuerzelAendern, bool DarfMenschenStilllegen, string Zugang, bool MussPasswortAendern);
