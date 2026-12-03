namespace KanbanE.Web.Anmeldung;

internal sealed record Werantwort(string Anmeldename, string Kuerzel, bool DarfSignalePflegen, bool DarfKuerzelAendern, string Zugang, bool MussPasswortAendern);
