namespace KanbanE.BL.Benutzer.Verzeichnis;

public sealed record Verzeichniszeile(string Kuerzel, string Name, string Anmeldename, bool MussPasswortAendern, DateTimeOffset AngelegtAm,
    int BenutzerId, DateTimeOffset? GeloeschtAm, bool IstSuperadmin);
