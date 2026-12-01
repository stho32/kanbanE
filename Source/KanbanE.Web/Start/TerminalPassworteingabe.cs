using KanbanE.BL.Benutzer.Notweg;

namespace KanbanE.Web.Start;

internal sealed class TerminalPassworteingabe : IPassworteingabe
{
    public int MaximaleVersuche => 3;

    public Passwortpaar Lies()
    {
        var urspruenglichesVerhalten = Console.TreatControlCAsInput;
        try
        {
            Console.TreatControlCAsInput = true;
            return Passworttasten.Lies(Console.ReadKey, Console.Error);
        }
        finally
        {
            Console.TreatControlCAsInput = urspruenglichesVerhalten;
        }
    }

    public void MeldeFehlversuch(Notwegstatus status) => Console.Error.WriteLine(Notwegmeldung.Fuer(status));
}
