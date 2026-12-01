using System.Reflection;
using Serilog;

namespace KanbanE.BL.IntegrationTests.Protokoll;

internal sealed class Senkenuhr : IDisposable
{
    private const string Uhrtyp = "Serilog.Sinks.File.Clock";
    private readonly MethodInfo _stelleTestuhr;
    private readonly FieldInfo _zeitquelle;
    private readonly FieldInfo _testzeit;
    private readonly object? _alteZeitquelle;
    private readonly object? _alteTestzeit;

    private Senkenuhr(Type uhr)
    {
        var methode = uhr.GetMethod("SetTestDateTimeNow", [typeof(DateTime)]);
        _stelleTestuhr = MussVorhandenSein(methode, "SetTestDateTimeNow(DateTime)");
        const BindingFlags statischesFeld = BindingFlags.Static | BindingFlags.NonPublic;
        _zeitquelle = MussVorhandenSein(uhr.GetField("_dateTimeNow", statischesFeld), "_dateTimeNow");
        _testzeit = MussVorhandenSein(uhr.GetField("_testDateTimeNow", statischesFeld), "_testDateTimeNow");
        _alteZeitquelle = _zeitquelle.GetValue(null);
        _alteTestzeit = _testzeit.GetValue(null);
    }

    internal static Senkenuhr Stelle(DateTime zeitpunkt)
    {
        var uhr = FindeUhr(typeof(FileLoggerConfigurationExtensions).Assembly);
        var senkenuhr = new Senkenuhr(uhr);
        senkenuhr.SetzeZeitpunkt(zeitpunkt);
        return senkenuhr;
    }

    internal void SetzeZeitpunkt(DateTime zeitpunkt) => _stelleTestuhr.Invoke(null, [zeitpunkt]);

    public void Dispose()
    {
        _zeitquelle.SetValue(null, _alteZeitquelle);
        _testzeit.SetValue(null, _alteTestzeit);
    }

    internal static Type FindeUhr(Assembly senke) => MussVorhandenSein(senke.GetType(Uhrtyp), "Typ");

    private static T MussVorhandenSein<T>(T? reflexion, string bestandteil) where T : class
    {
        if (reflexion is null)
        {
            throw new InvalidOperationException($"Die Testklappe {Uhrtyp} fehlt oder hat sich geändert: {bestandteil}.");
        }

        return reflexion;
    }
}
