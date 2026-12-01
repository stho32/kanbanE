using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Notweg;
using KanbanE.BL.Start;

namespace KanbanE.Web.Start;

internal static class SuperadminNotwegStart
{
    public static async Task<int> FahreAsync(string datenbank)
    {
        var repository = new BenutzerRepository(datenbank);
        var passwort = new Passwort(new Zufall());
        var notweg = new SuperadminNotweg(repository, passwort, TimeProvider.System);
        var osBenutzer = Environment.UserName;
        var ausgang = await LiesUndSetzeNeuAsync(notweg, osBenutzer);
        if (ausgang.Status != Notwegstatus.Gesetzt)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, Notwegmeldung.Fuer(ausgang.Status));
        }

        await Console.Out.WriteLineAsync(FormattableString.Invariant(
            $"Superadmin-Passwort neu gesetzt · beendete Sitzungen: {ausgang.BeendeteSitzungen}"));
        await Console.Out.WriteLineAsync(
            "Hinweis: Eine laufende Instanz hebt eine Anmeldesperre erst nach Ablauf (höchstens 15 Minuten) oder nach Neustart auf.");
        return (int)Startcode.Erfolg;
    }

    private static async Task<Notwegausgang> LiesUndSetzeNeuAsync(SuperadminNotweg notweg, string osBenutzer)
    {
        if (Console.IsInputRedirected)
        {
            using var stdin = Console.OpenStandardInput();
            return await notweg.SetzeNeuAsync(new UmgeleitetePassworteingabe(stdin), osBenutzer);
        }

        return await notweg.SetzeNeuAsync(new TerminalPassworteingabe(), osBenutzer);
    }
}
