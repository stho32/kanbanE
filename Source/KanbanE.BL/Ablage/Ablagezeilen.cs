namespace KanbanE.BL.Ablage;

public sealed class Ablagezeilen
{
    private readonly Ablagezeile[] _zeilen;

    public Ablagezeilen(IEnumerable<Ablagezeile> zeilen)
    {
        _zeilen = zeilen.ToArray();
    }

    public int Anzahl => _zeilen.Length;

    public Ablagezeile? Aktuelle => _zeilen.SingleOrDefault(zeile => zeile.IstAktuell);

    public Ablagezeilen Fruehere
    {
        get
        {
            var abgeloeste = _zeilen.Where(zeile => !zeile.IstAktuell);
            return new Ablagezeilen(abgeloeste.OrderByDescending(zeile => zeile.AbgeloestAm).ThenByDescending(zeile => zeile.Id));
        }
    }

    public IEnumerator<Ablagezeile> GetEnumerator() => ((IEnumerable<Ablagezeile>)_zeilen).GetEnumerator();
}
