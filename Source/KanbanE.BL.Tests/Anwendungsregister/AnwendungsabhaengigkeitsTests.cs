using System.Reflection;
using System.Reflection.Emit;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Remotes;

namespace KanbanE.BL.Tests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungsabhaengigkeitsTests
{
    private static readonly Dictionary<short, OpCode> Befehle = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(feld => (OpCode)feld.GetValue(null)!)
        .ToDictionary(befehl => befehl.Value);

    [Test]
    public void Wenn_das_Register_baut_dann_kennt_sein_Code_keine_Netz_Prozess_oder_Dateischnittstelle()
    {
        var topicnamespace = typeof(Repositorytext).Namespace;
        var remotenamespace = typeof(GitRemoteRepository).Namespace;
        Assert.That(remotenamespace, Is.EqualTo(topicnamespace + ".Remotes"), "die Remotes gehören zum Topic (ADR-0050)");
        var typen = typeof(Repositorytext).Assembly.GetTypes().Where(typ => typ.Namespace == topicnamespace || typ.Namespace == remotenamespace).ToArray();
        Assert.That(typen, Has.Some.EqualTo(typeof(Repositorytext)));
        Assert.That(typen, Has.Some.EqualTo(typeof(GitRemoteRepository)));
        Assert.That(typen.Select(typ => typ.Name), Has.Some.EqualTo("Remotebasis"), "auch die reinen Regeln der Remotes");
        var mitglieder = typen.SelectMany(Abhaengigkeiten).ToArray();
        Assert.That(mitglieder, Has.Some.EqualTo(typeof(string)), "Die Probe muss auch echte Referenzen finden.");
        Assert.That(mitglieder.Where(IstVerboten).Distinct(), Is.Empty);
    }

    private static IEnumerable<Type> Abhaengigkeiten(Type typ)
    {
        const BindingFlags sichtbarkeit = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (var feld in typ.GetFields(sichtbarkeit))
        {
            yield return feld.FieldType;
        }

        IEnumerable<MethodBase> methoden = typ.GetMethods(sichtbarkeit);
        foreach (var methode in methoden.Concat(typ.GetConstructors(sichtbarkeit)))
        {
            foreach (var abhaengigkeit in LiesMethodenabhaengigkeiten(methode))
            {
                yield return abhaengigkeit;
            }
        }
    }

    private static IEnumerable<Type> LiesMethodenabhaengigkeiten(MethodBase methode)
    {
        if (methode is MethodInfo funktion)
        {
            yield return funktion.ReturnType;
        }

        foreach (var parameter in methode.GetParameters())
        {
            yield return parameter.ParameterType;
        }

        var rumpf = methode.GetMethodBody();
        if (rumpf?.GetILAsByteArray() is not { } code)
        {
            yield break;
        }

        foreach (var lokal in rumpf.LocalVariables)
        {
            yield return lokal.LocalType;
        }

        var typkontext = methode.DeclaringType?.GetGenericArguments();
        var methodenkontext = Array.Empty<Type>();
        if (methode is MethodInfo info)
        {
            methodenkontext = info.GetGenericArguments();
        }

        foreach (var token in ReferenzierteMitglieder(code))
        {
            var mitglied = methode.Module.ResolveMember(token, typkontext, methodenkontext);
            if (mitglied is Type typ)
            {
                yield return typ;
            }
            else if (mitglied?.DeclaringType is { } deklarierenderTyp)
            {
                yield return deklarierenderTyp;
            }
        }
    }

    private static IEnumerable<int> ReferenzierteMitglieder(byte[] code)
    {
        var position = 0;
        while (position < code.Length)
        {
            short opcode = code[position++];
            if (opcode == 0xfe)
            {
                opcode = unchecked((short)(0xfe00 | code[position++]));
            }

            var operand = Befehle[opcode].OperandType;
            if (operand is OperandType.InlineMethod or OperandType.InlineField or OperandType.InlineTok or OperandType.InlineType)
            {
                yield return BitConverter.ToInt32(code, position);
            }

            position += Operandlaenge(operand, code, position);
        }
    }

    private static int Operandlaenge(OperandType operand, byte[] code, int position) => operand switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => sizeof(int) * (1 + BitConverter.ToInt32(code, position)),
        _ => sizeof(int)
    };

    private static bool IstVerboten(Type typ)
    {
        if (typ.GetElementType() is { } elementtyp)
        {
            return IstVerboten(elementtyp);
        }

        var raum = typ.Namespace ?? "";
        return raum == "System.Net" || raum.StartsWith("System.Net.", StringComparison.Ordinal) ||
            raum == "System.IO" || raum.StartsWith("System.IO.", StringComparison.Ordinal) ||
            typ.FullName == "System.Diagnostics.Process" || typ.GetGenericArguments().Any(IstVerboten);
    }
}
