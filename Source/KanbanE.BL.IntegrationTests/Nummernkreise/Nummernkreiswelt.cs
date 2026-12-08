using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Nummernkreise;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// Die Welt der Nummernkreis-Tests: Superadmin mit Sitzung, mi, Boards über die echte Anlage, Kreise und Zuordnungen über die echten Interactor.
internal sealed class Nummernkreiswelt : IAsyncDisposable
{
    private readonly Boardwelt _boards;

    private Nummernkreiswelt(Boardwelt boards)
    {
        _boards = boards;
        Protokoll = new Protokollprobe();
        Logger = new LoggerConfiguration().WriteTo.Sink(Protokoll).CreateLogger();
    }

    public string Verbindung => _boards.Verbindung;

    public AngemeldeterBenutzer Sa => _boards.Superadmin;

    public AngemeldeterBenutzer SaMitKey => _boards.Superadmin with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };

    public AngemeldeterBenutzer Mi => _boards.Mi;

    public GestellteUhr Uhr => _boards.Uhr;

    public Protokollprobe Protokoll { get; }

    public Serilog.ILogger Logger { get; }

    public static async Task<Nummernkreiswelt> AnlegenAsync() => new(await Boardwelt.MitMiJbUndSuperadminAsync());

    public async Task<Board> LegeBoardAnAsync(string titel)
    {
        var ergebnis = await new BoardAnlegen(Verbindung, Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(Sa, titel);
        return ((Boardanlageergebnis.Angelegt)ergebnis).Board;
    }

    public async Task<GlobalerNummernkreis> LegeKreisAnAsync(string praefix)
    {
        var anlage = await new NummernkreisAnlegen(Verbindung, Logger).AusfuehrenAsync(Sa, praefix);
        return anlage.Kreis!;
    }

    public Task<Nummernkreiszuordnung> StelleUmAsync(string slug, string kreis) =>
        new BoardNummernkreisSetzen(Verbindung, Uhr).AusfuehrenAsync(Sa, slug, kreis);

    public async Task<AngelegteAufgabe> LegeAufgabeAnAsync(string slug, string titel = "Aufgabe")
    {
        var anlegen = new AufgabeAnlegen(Verbindung, Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var ergebnis = await anlegen.AusfuehrenAsync(Sa, new Aufgabenanfrage(titel, slug, [], null));
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe;
    }

    public async Task<string?> AnzeigenAsync() => (string?)await Datenbank.LiesWertAsync(Verbindung, """
        SELECT STRING_AGG(CONCAT(CASE WHEN k.Art = 'global' THEN CONCAT(k.Kennung, '-') ELSE CONCAT(k.Kennung, '#') END, a.Nummer), ',')
               WITHIN GROUP (ORDER BY a.AngelegtAm, a.Nummer, a.Titel)
          FROM dbo.Aufgabe a
          JOIN dbo.Nummernkreis k ON k.Id = a.NummernkreisId;
        """);

    public ValueTask DisposeAsync() => _boards.DisposeAsync();

    internal sealed class Protokollprobe : ILogEventSink
    {
        private readonly List<string> _zeilen = [];
        private readonly Lock _sperre = new();

        public IReadOnlyList<string> Zeilen
        {
            get
            {
                lock (_sperre)
                {
                    return [.. _zeilen];
                }
            }
        }

        public void Emit(LogEvent logEvent)
        {
            lock (_sperre)
            {
                _zeilen.Add(logEvent.RenderMessage());
            }
        }
    }
}
