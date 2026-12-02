using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.IntegrationTests.Benutzer;

// Eine Passwortänderung mit eigener Bremse und eigenem Prüfplatz: für Tests, die nur die Änderung selbst prüfen.
internal static class EinePasswortaenderung
{
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    public static Passwortaenderung Neu(IPasswortaenderungsRepository repository, IPasswortverfahren passwort)
    {
        var uhr = new GestellteUhr(Beginn);
        return new Passwortaenderung(repository, passwort, new Fehlversuchsbremse(uhr), new BL.Benutzer.Pruefplatz.Pruefplatz(Environment.ProcessorCount, uhr), uhr);
    }
}
