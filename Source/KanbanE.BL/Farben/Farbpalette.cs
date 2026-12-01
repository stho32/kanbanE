using System.Collections.Frozen;

namespace KanbanE.BL.Farben;

internal static class Farbpalette
{
    internal static readonly FrozenSet<string> Namen = new[]
    {
        "yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet",
        "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey"
    }.ToFrozenSet(StringComparer.Ordinal);

    public static bool Enthaelt(string farbe) => Namen.Contains(farbe);
}
