using System.Collections;
using System.Reflection;

namespace KanbanE.BL.Tests.Architektur;

// Liest, welche Fälle NUnit für eine Testmethode tatsächlich erzeugt (erstes Argument je [TestCase] und je Element einer [TestCaseSource]),
// damit ein Test die Zahl der laufenden Fälle gegen eine unabhängige Zählung halten kann (R00074 P6).
internal static class Testfaelle
{
    public static IReadOnlyList<string> ErsteArgumente(MethodInfo methode)
    {
        var ausAttributen = methode.GetCustomAttributes<TestCaseAttribute>()
            .Select(attribut => (string)attribut.Arguments[0]!);
        var ausQuellen = methode.GetCustomAttributes<TestCaseSourceAttribute>()
            .SelectMany(attribut => LiesQuelle(methode, attribut));
        return ausAttributen.Concat(ausQuellen).ToList();
    }

    private static IEnumerable<string> LiesQuelle(MethodInfo methode, TestCaseSourceAttribute attribut)
    {
        var typ = attribut.SourceType ?? methode.DeclaringType!;
        const BindingFlags alleStatischen = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var quelle = typ.GetMethod(attribut.SourceName!, alleStatischen)?.Invoke(null, null)
            ?? typ.GetProperty(attribut.SourceName!, alleStatischen)?.GetValue(null)
            ?? typ.GetField(attribut.SourceName!, alleStatischen)?.GetValue(null)
            ?? throw new InvalidOperationException($"Quelle {attribut.SourceName} nicht gefunden in {typ.Name}.");
        return ((IEnumerable)quelle).Cast<object>().Select(element => element is TestCaseData daten ? (string)daten.Arguments[0]! : (string)element);
    }
}
