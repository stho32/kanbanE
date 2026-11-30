using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Auslieferung;

[TestFixture]
[NonParallelizable] // KANBANE_PROGRAMM gilt für alle Programmstarts im Testprozess.
[Platform("Linux")]
[Category("Akzeptanz")]
public class ProgrammquelleTests
{
    [Test]
    public async Task Wenn_eine_Programmdatei_gesetzt_ist_dann_startet_sie_direkt_ohne_Dotnet_Umgebung()
    {
        const string schluessel = "KANBANE_PROGRAMM";
        var vorgabe = Environment.GetEnvironmentVariable(schluessel);
        await using var konfiguration = Testkonfiguration.Schreibe("Server=127.0.0.1,1", "127.0.0.1", 51234);
        var programm = Path.Combine(konfiguration.Ordner, "direkt starten");
        await File.WriteAllTextAsync(programm, """
            #!/bin/sh
            [ -z "${DOTNET_ROOT+x}${DOTNET_ROOT_X64+x}${DOTNET_HOST_PATH+x}" ] || exit 71
            ! command -v dotnet >/dev/null || exit 72
            [ "$1" = --konfiguration ] && [ -f "$2" ] || exit 73
            printf '%s\n' 'Direkt gestartet'
            """);
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException();
        }

        await File.WriteAllTextAsync(Path.Combine(konfiguration.Ordner, "dotnet"), "#!/bin/sh\nexit 74\n");
        File.SetUnixFileMode(programm, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        File.SetUnixFileMode(Path.Combine(konfiguration.Ordner, "dotnet"), UnixFileMode.UserRead | UnixFileMode.UserExecute);
        var umgebung = new Dictionary<string, string>
        {
            ["PATH"] = konfiguration.Ordner,
            ["DOTNET_ROOT"] = konfiguration.Ordner,
            ["DOTNET_ROOT_X64"] = konfiguration.Ordner,
            ["DOTNET_HOST_PATH"] = Path.Combine(konfiguration.Ordner, "dotnet")
        };

        Environment.SetEnvironmentVariable(schluessel, programm);
        try
        {
            await using var prozess = Programmprozess.Starte(konfiguration, umgebung, null);

            Assert.That(await prozess.WarteAufEndeAsync(), Is.Zero);
            Assert.That(prozess.Ausgabe(), Is.EqualTo(new[] { "Direkt gestartet" }));
        }
        finally
        {
            Environment.SetEnvironmentVariable(schluessel, vorgabe);
        }
    }
}
