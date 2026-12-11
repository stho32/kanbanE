namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Positivkontrolle des Beweises (R00112 K12): ein Lauf, der einen dieser Status nie sieht, hat die Form dafür nie geprüft.
internal static class Pflichtstatus
{
    public static readonly IReadOnlyList<int> Alle = [400, 401, 403, 404, 405, 409, 413, 415, 503];

    public static IReadOnlyList<int> Fehlende(IEnumerable<int> gesehen)
    {
        var gesehenMenge = gesehen.ToHashSet();
        return Alle.Where(status => !gesehenMenge.Contains(status)).ToList();
    }
}
