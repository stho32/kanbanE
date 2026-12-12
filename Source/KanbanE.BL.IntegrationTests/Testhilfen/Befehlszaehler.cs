using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

// Zählt alle SQL-Befehle gegen die eigene Test-Datenbank im Augenblick des Absendens (DiagnosticListener „SqlClientDiagnosticListener“, wie Abfragezaehler);
// Befehle fremder Datenbanken parallel laufender Tests zählen nicht. Messen vorher und nachher; der Unterschied zählt.
internal sealed class Befehlszaehler : IDisposable
{
    private const string Listenername = "SqlClientDiagnosticListener";
    private const string Befehlsereignis = "Microsoft.Data.SqlClient.WriteCommandBefore";

    private readonly string _datenbank;
    private readonly IDisposable _abonnementDerListen;
    private readonly List<IDisposable> _abonnements = [];
    private long _stand;
    private readonly Action<SqlCommand>? _beobachte;

    public Befehlszaehler(string verbindungszeichenfolge, Action<SqlCommand>? beobachte = null)
    {
        _beobachte = beobachte;
        _datenbank = new SqlConnectionStringBuilder(verbindungszeichenfolge).InitialCatalog;
        _abonnementDerListen = DiagnosticListener.AllListeners.Subscribe(new Beobachter<DiagnosticListener>(HoereAuf));
    }

    public long Stand => Interlocked.Read(ref _stand);

    private void HoereAuf(DiagnosticListener liste)
    {
        if (liste.Name != Listenername)
        {
            return;
        }

        lock (_abonnements)
        {
            _abonnements.Add(liste.Subscribe(new Beobachter<KeyValuePair<string, object?>>(Zaehle)));
        }
    }

    private void Zaehle(KeyValuePair<string, object?> ereignis)
    {
        if (ereignis.Key != Befehlsereignis)
        {
            return;
        }

        var istEigene = ereignis.Value?.GetType().GetProperty("Command")?.GetValue(ereignis.Value) is SqlCommand { Connection: { } verbindung } && verbindung.Database == _datenbank;
        if (istEigene)
        {
            _beobachte?.Invoke((SqlCommand)ereignis.Value!.GetType().GetProperty("Command")!.GetValue(ereignis.Value)!);
            Interlocked.Increment(ref _stand);
        }
    }

    public void Dispose()
    {
        _abonnementDerListen.Dispose();
        lock (_abonnements)
        {
            foreach (var abonnement in _abonnements)
            {
                abonnement.Dispose();
            }
        }
    }

    private sealed class Beobachter<T>(Action<T> beiEreignis) : IObserver<T>
    {
        public void OnCompleted() { }

        public void OnError(Exception error) { }

        public void OnNext(T wert) => beiEreignis(wert);
    }
}
