namespace KanbanE.BL.Benutzer.Notweg;

public interface IPassworteingabe
{
    int MaximaleVersuche { get; }
    Passwortpaar Lies();
    void MeldeFehlversuch(Notwegstatus status);
}
