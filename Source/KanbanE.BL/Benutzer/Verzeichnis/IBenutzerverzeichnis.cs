namespace KanbanE.BL.Benutzer.Verzeichnis;

public interface IBenutzerverzeichnis
{
    Task<Benutzerverzeichnisseite> LiesSeiteAsync(string suchtext, long ueberspringen, int proSeite, CancellationToken ct);

    Task<Benutzersuchzeilen> SucheAsync(string suchtext, int hoechstensZeilen, CancellationToken ct);
}
