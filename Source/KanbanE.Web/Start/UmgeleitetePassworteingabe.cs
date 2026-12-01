using KanbanE.BL.Benutzer.Notweg;

namespace KanbanE.Web.Start;

internal sealed class UmgeleitetePassworteingabe(Stream strom) : IPassworteingabe
{
    public int MaximaleVersuche => 1;

    public Passwortpaar Lies() => Passwortzeilen.Lies(strom);

    public void MeldeFehlversuch(Notwegstatus status) =>
        throw new InvalidOperationException("Umgeleitete Passworteingabe wird nicht wiederholt.");
}
