namespace KanbanE.BL.Aufgaben.Lesen;

public sealed class Ansichtenliste
{
    private readonly string[] _namen;

    private Ansichtenliste(IEnumerable<string> namen)
    {
        _namen = namen.ToArray();
    }

    public int Ansichtenanzahl => _namen.Length;

    public string this[int index] => _namen[index];

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_namen).GetEnumerator();

    // Die eine Regel (B0473, B1405): Inhalt, Zeiten, Details, dann nur die Ansichten, deren Daten da sind — Kosten, Commits, Läufe —, Verlauf zuletzt.
    internal static Ansichtenliste Rechne(Ansichtenbefund befund)
    {
        var namen = new List<string> { "inhalt", "zeiten", "details" };
        if (befund.HatKosten)
        {
            namen.Add("kosten");
        }

        if (befund.HatCommits)
        {
            namen.Add("commits");
        }

        if (befund.HatLaeufe)
        {
            namen.Add("laeufe");
        }

        namen.Add("verlauf");
        return new Ansichtenliste(namen);
    }
}
