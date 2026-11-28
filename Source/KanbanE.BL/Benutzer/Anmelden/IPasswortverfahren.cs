namespace KanbanE.BL.Benutzer.Anmelden;

public interface IPasswortverfahren
{
    bool Stimmt(Passworthash abgelegt, string passwort);

    Passworthash Hashe(string passwort);

    bool BrauchtNeuHash(Passworthash abgelegt);
}
