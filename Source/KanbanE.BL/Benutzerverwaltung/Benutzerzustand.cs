namespace KanbanE.BL.Benutzerverwaltung;

public static class Benutzerzustand
{
    public const string Aktiv = "aktiv";
    public const string MussPasswortAendern = "muss-passwort-aendern";
    public const string Geloescht = "geloescht";

    public static string Aus(bool mussPasswortAendern, bool istGeloescht = false)
    {
        if (istGeloescht)
        {
            return Geloescht;
        }

        if (mussPasswortAendern)
        {
            return MussPasswortAendern;
        }

        return Aktiv;
    }
}
