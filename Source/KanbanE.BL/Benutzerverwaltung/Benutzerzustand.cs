namespace KanbanE.BL.Benutzerverwaltung;

public static class Benutzerzustand
{
    public const string Aktiv = "aktiv";
    public const string MussPasswortAendern = "muss-passwort-aendern";

    public static string Aus(bool mussPasswortAendern)
    {
        if (mussPasswortAendern)
        {
            return MussPasswortAendern;
        }

        return Aktiv;
    }
}
