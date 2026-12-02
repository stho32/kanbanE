namespace KanbanE.BL.Benutzerverwaltung.Passwortsetzen;

public enum Passwortsetzausgang
{
    Gesetzt,
    KeinRecht,
    PasswortZuKurz,
    PasswortZuLang,
    Unbekannt,
    SuperadminNurNotweg,
    Geloescht
}
