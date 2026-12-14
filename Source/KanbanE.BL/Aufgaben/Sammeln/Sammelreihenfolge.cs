using System.Data.SqlTypes;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Die feste Sperrfolge der Sammelwege (ADR-0098 Entscheidung 3, X00007): alle Kennungen aufsteigend in der Reihenfolge, in der SQL Server ein uniqueidentifier
// ordnet (nicht in der von Guid.CompareTo: dort zählen die ersten Bytes zuerst, im Server die letzten sechs), in Scheiben zu höchstens 1000.
internal static class Sammelreihenfolge
{
    public static IReadOnlyList<Guid[]> Aufsteigend(IEnumerable<Guid> kennungen)
    {
        var sortiert = kennungen.ToArray();
        Array.Sort(sortiert, Serverordnung.Instanz);
        var scheiben = new List<Guid[]>();
        for (var beginn = 0; beginn < sortiert.Length; beginn += Sammelgrenze.HoechstensZeilenJeAnweisung)
        {
            var laenge = Math.Min(Sammelgrenze.HoechstensZeilenJeAnweisung, sortiert.Length - beginn);
            scheiben.Add(sortiert[beginn..(beginn + laenge)]);
        }

        return scheiben;
    }

    internal sealed class Serverordnung : IComparer<Guid>
    {
        public static Serverordnung Instanz { get; } = new();

        public int Compare(Guid links, Guid rechts) => new SqlGuid(links).CompareTo(new SqlGuid(rechts));
    }
}
