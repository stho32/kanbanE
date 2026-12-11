namespace KanbanE.BL.Wege;

public static class Handlersignaturen
{
    public static IReadOnlyList<string> Verstoesse(IReadOnlyList<Wegsignatur> wege, IReadOnlyList<Type> erlaubteTypen)
    {
        var verstoesse = new List<string>();
        foreach (var weg in wege)
        {
            verstoesse.AddRange(VerstoesseDes(weg, erlaubteTypen));
        }

        return verstoesse;
    }

    private static IEnumerable<string> VerstoesseDes(Wegsignatur weg, IReadOnlyList<Type> erlaubteTypen)
    {
        var wegname = $"{weg.Methode} {weg.Muster}";
        if (!weg.IstLesbar)
        {
            yield return $"{wegname}: Die Signatur des Handlers ist nicht lesbar.";
            yield break;
        }

        foreach (var parameter in weg.Parameter)
        {
            var istTypErlaubt = erlaubteTypen.Contains(parameter.Typ);
            if (!istTypErlaubt)
            {
                yield return $"{wegname}: Parameter {parameter.Name} vom Typ {parameter.Typ.Name} ist nicht erlaubt, erlaubt sind {string.Join(" und ", erlaubteTypen.Select(typ => typ.Name))}.";
                continue;
            }

            if (parameter.HatBindungsangabe)
            {
                yield return $"{wegname}: Parameter {parameter.Name} trägt eine Bindungsangabe, die das Framework antworten ließe.";
            }
        }
    }
}
