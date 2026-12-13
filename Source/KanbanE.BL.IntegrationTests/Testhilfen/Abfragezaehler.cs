using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

// Zählt, wie oft SQL-Befehle eines Musters gegen die eigene Test-Datenbank ausgeführt wurden: der „Abfragezähler“ der Angriffsmatrix
// I0201 auf Linie L1. Gezählt wird jede einzelne Ausführung, in dem Augenblick, in dem SqlClient sie abschickt (DiagnosticListener
// „SqlClientDiagnosticListener“, Ereignis WriteCommandBefore); der Plan-Cache des Servers spielt keine Rolle, und Befehle fremder
// Datenbanken (parallel laufende Tests) zählen nicht. Messen vorher und nachher; der Unterschied zählt.
internal sealed class Abfragezaehler : IDisposable
{
    public const string Kuerzelabfrage = "DATALENGTH(@Kuerzel)";
    public const string Register = "Anwendungskuerzelregister";
    public const string Herkunft = "COUNT(DISTINCT AufgabeId)";
    public const string Aufgabentexte = "LOWER(a.Titel)";
    public const string Infobereiche = "LOWER(i.Text)";
    public const string Zuordnungslesen = "LEFT JOIN dbo.AnwendungRemote";
    public const string VerwaisteBoards = "dbo.BenutzerEreignis";
    public const string Berichtsbasis = "LEFT JOIN dbo.BoardBerichtsbasis";
    public const string Boardtermine = "FROM dbo.BoardTermin";
    public const string Fever = "LEFT JOIN dbo.BoardFever";
    public const string Boardanwendungen = "FROM dbo.BoardAnwendung ba";

    private const string Listenername = "SqlClientDiagnosticListener";
    private const string Befehlsereignis = "Microsoft.Data.SqlClient.WriteCommandBefore";
    private static readonly ImmutableArray<string> Muster = [Kuerzelabfrage, Register, Herkunft, Aufgabentexte, Infobereiche, Zuordnungslesen, VerwaisteBoards, Berichtsbasis, Boardtermine, Fever, Boardanwendungen];

    private readonly string _datenbank;
    private readonly Dictionary<string, long> _gezaehlt = Muster.ToDictionary(muster => muster, _ => 0L);
    private readonly IDisposable _abonnementDerListen;
    private readonly List<IDisposable> _abonnements = [];

    public Abfragezaehler(string verbindungszeichenfolge)
    {
        _datenbank = new SqlConnectionStringBuilder(verbindungszeichenfolge).InitialCatalog;
        _abonnementDerListen = DiagnosticListener.AllListeners.Subscribe(new Beobachter<DiagnosticListener>(HoereAuf));
    }

    public IReadOnlyDictionary<string, long> Messe()
    {
        lock (_gezaehlt)
        {
            return new Dictionary<string, long>(_gezaehlt);
        }
    }

    public static IReadOnlyDictionary<string, long> Unterschied(IReadOnlyDictionary<string, long> vorher, IReadOnlyDictionary<string, long> nachher) =>
        Muster.ToDictionary(muster => muster, muster => nachher[muster] - vorher[muster]);

    public void Dispose()
    {
        _abonnementDerListen.Dispose();
        foreach (var abonnement in _abonnements)
        {
            abonnement.Dispose();
        }
    }

    private void HoereAuf(DiagnosticListener quelle)
    {
        if (quelle.Name != Listenername)
        {
            return;
        }

        lock (_abonnements)
        {
            _abonnements.Add(quelle.Subscribe(new Beobachter<KeyValuePair<string, object?>>(Zaehle)));
        }
    }

    private void Zaehle(KeyValuePair<string, object?> ereignis)
    {
        if (ereignis.Key != Befehlsereignis)
        {
            return;
        }

        var befehl = ereignis.Value?.GetType().GetProperty("Command")?.GetValue(ereignis.Value) as SqlCommand;
        var istEigeneDatenbank = string.Equals(befehl?.Connection?.Database, _datenbank, StringComparison.OrdinalIgnoreCase);
        if (!istEigeneDatenbank)
        {
            return;
        }

        lock (_gezaehlt)
        {
            foreach (var muster in Muster.Where(muster => befehl!.CommandText.Contains(muster, StringComparison.Ordinal)))
            {
                _gezaehlt[muster]++;
            }
        }
    }

    private sealed class Beobachter<T>(Action<T> beiWert) : IObserver<T>
    {
        public void OnNext(T wert) => beiWert(wert);

        public void OnCompleted()
        {
        }

        public void OnError(Exception fehler)
        {
        }
    }
}
