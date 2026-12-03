namespace KanbanE.BL.Tests.Architektur;

// R6: Ein Ring ist eine stark zusammenhängende Gruppe aus mindestens zwei Ordnern (Tarjan); seine Mitglieder stehen ordinal sortiert (ADR-0054).
internal sealed class Ringsuche
{
    private readonly IReadOnlyDictionary<string, IReadOnlySet<string>> _verweise;
    private readonly Dictionary<string, int> _besuchsnummer = [];
    private readonly Dictionary<string, int> _kleinsteErreichbareNummer = [];
    private readonly Stack<string> _offene = new();
    private readonly HashSet<string> _istOffen = [];
    private readonly List<string> _ringe = [];

    private Ringsuche(IReadOnlyDictionary<string, IReadOnlySet<string>> verweise)
    {
        _verweise = verweise;
    }

    public static IReadOnlyList<string> Ringe(IReadOnlyDictionary<string, IReadOnlySet<string>> verweise)
    {
        var suche = new Ringsuche(verweise);
        foreach (var ordner in Sortiert(verweise.Keys))
        {
            var istUnbesucht = !suche._besuchsnummer.ContainsKey(ordner);
            if (istUnbesucht)
            {
                suche.Besuche(ordner);
            }
        }

        return Sortiert(suche._ringe);
    }

    private void Besuche(string ordner)
    {
        var nummer = _besuchsnummer.Count;
        _besuchsnummer[ordner] = nummer;
        _kleinsteErreichbareNummer[ordner] = nummer;
        _offene.Push(ordner);
        _istOffen.Add(ordner);

        foreach (var ziel in Sortiert(_verweise[ordner]))
        {
            BesucheZiel(ordner, ziel);
        }

        var istWurzelEinerGruppe = _kleinsteErreichbareNummer[ordner] == nummer;
        if (istWurzelEinerGruppe)
        {
            SchliesseGruppe(ordner);
        }
    }

    private void BesucheZiel(string ordner, string ziel)
    {
        var istUnbesucht = !_besuchsnummer.ContainsKey(ziel);
        if (istUnbesucht)
        {
            Besuche(ziel);
            _kleinsteErreichbareNummer[ordner] = Math.Min(_kleinsteErreichbareNummer[ordner], _kleinsteErreichbareNummer[ziel]);
            return;
        }

        var liegtImOffenenPfad = _istOffen.Contains(ziel);
        if (liegtImOffenenPfad)
        {
            _kleinsteErreichbareNummer[ordner] = Math.Min(_kleinsteErreichbareNummer[ordner], _besuchsnummer[ziel]);
        }
    }

    private void SchliesseGruppe(string wurzel)
    {
        var mitglieder = new List<string>();
        string mitglied;
        do
        {
            mitglied = _offene.Pop();
            _istOffen.Remove(mitglied);
            mitglieder.Add(mitglied);
        }
        while (mitglied != wurzel);

        var istRing = mitglieder.Count > 1;
        if (istRing)
        {
            _ringe.Add(string.Join(", ", Sortiert(mitglieder)));
        }
    }

    private static List<string> Sortiert(IEnumerable<string> namen)
    {
        return namen.OrderBy(name => name, StringComparer.Ordinal).ToList();
    }
}
