namespace KanbanE.BL.Aufgaben.Lesen;

// Die Teilaufgaben einer Aufgabe in ihrer Reihenfolge, höchstens 100 (R00051); beantwortet „erledigt/gesamt“.
public sealed class Teilaufgabenliste
{
    private readonly Teilaufgabeneintrag[] _eintraege;

    internal Teilaufgabenliste(IEnumerable<Teilaufgabeneintrag> eintraege)
    {
        _eintraege = eintraege.ToArray();
    }

    public int Teilaufgabenanzahl => _eintraege.Length;

    public IEnumerator<Teilaufgabeneintrag> GetEnumerator() => ((IEnumerable<Teilaufgabeneintrag>)_eintraege).GetEnumerator();
}
