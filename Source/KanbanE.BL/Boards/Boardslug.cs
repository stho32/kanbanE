using System.Text.RegularExpressions;

namespace KanbanE.BL.Boards;

internal static partial class Boardslug
{
    public static bool KannEinSlugSein(string slug) => SlugForm().IsMatch(slug);

    [GeneratedRegex(@"\A[a-z0-9-]{1,40}\z", RegexOptions.CultureInvariant)]
    private static partial Regex SlugForm();
}
