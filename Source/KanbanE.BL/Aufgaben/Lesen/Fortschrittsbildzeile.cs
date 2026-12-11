using System.Data.Common;

namespace KanbanE.BL.Aufgaben.Lesen;

internal static class Fortschrittsbildzeile
{
    public static Fortschrittsbild? Lies(DbDataReader leser, int start)
    {
        var hatStand = !leser.IsDBNull(start + 2);
        if (!hatStand)
        {
            return null;
        }

        int? prozent = null;
        if (!leser.IsDBNull(start))
        {
            prozent = leser.GetByte(start);
        }

        string? kurzstatus = null;
        if (!leser.IsDBNull(start + 1))
        {
            kurzstatus = leser.GetString(start + 1);
        }

        var von = new Fortschrittsbild.Person(leser.GetString(start + 3), leser.GetString(start + 4));
        Fortschrittsbild.Person? ueber = null;
        var hatFremdenEigentuemer = !leser.IsDBNull(start + 5);
        if (hatFremdenEigentuemer)
        {
            ueber = new Fortschrittsbild.Person(leser.GetString(start + 5), leser.GetString(start + 6));
        }

        return new Fortschrittsbild(prozent, kurzstatus, leser.GetFieldValue<DateTimeOffset>(start + 2), von, ueber);
    }
}
