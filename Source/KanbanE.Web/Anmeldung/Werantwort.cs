namespace KanbanE.Web.Anmeldung;

internal sealed record Werantwort(string Anmeldename, string Kuerzel, bool DarfSignalePflegen, string Zugang, bool MussPasswortAendern);
