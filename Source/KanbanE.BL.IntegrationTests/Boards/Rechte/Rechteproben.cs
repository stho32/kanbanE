using System.Text;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

internal static class Rechteproben
{
    public static Func<CancellationToken, Task<Rohkoerper>> Koerper(string stufe) =>
        _ => Task.FromResult<Rohkoerper>(new Rohkoerper.KoerperGelesen(Encoding.UTF8.GetBytes($$"""{"stufe":"{{stufe}}"}""")));

    public static Func<CancellationToken, Task<Rohkoerper>> RoherKoerper(string inhalt) =>
        _ => Task.FromResult<Rohkoerper>(new Rohkoerper.KoerperGelesen(Encoding.UTF8.GetBytes(inhalt)));

    // Ereigniswert eines Rechts: das Ziel als Benutzer-Id (nie als Kürzel), die Stufe als Wort.
    public static string Wert(AngemeldeterBenutzer ziel, string stufe) => $$"""{"benutzerId":{{ziel.Id}},"stufe":"{{stufe}}"}""";

    // Zählt, ob der Körper gelesen wurde: wer das Board nicht verwaltet, darf ihn nie auslösen.
    public sealed class GezaehlterKoerper(string stufe)
    {
        public int Lesungen { get; private set; }

        public Task<Rohkoerper> LiesAsync(CancellationToken ct)
        {
            Lesungen++;
            return Koerper(stufe)(ct);
        }
    }

    // Alle Teilnehmer warten, bis jeder angekommen ist: beide Aufrufe haben die Vorprüfung hinter sich, bevor einer sperrt.
    public sealed class Treffpunkt(int teilnehmer)
    {
        private readonly TaskCompletionSource _alleDa = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _angekommen;

        public Task AnkommenAsync()
        {
            var alleSindDa = Interlocked.Increment(ref _angekommen) == teilnehmer;
            if (alleSindDa)
            {
                _alleDa.SetResult();
            }

            return _alleDa.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    public static Verwaltungshaken NachDerVorpruefung(Func<Task> haken) => new(haken, () => Task.CompletedTask);

    public static Verwaltungshaken NachDemSchreiben(Func<Task> haken) => new(() => Task.CompletedTask, haken);
}
