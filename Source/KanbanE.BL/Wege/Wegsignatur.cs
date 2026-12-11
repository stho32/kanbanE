namespace KanbanE.BL.Wege;

public sealed record Wegsignatur(string Methode, string Muster, IReadOnlyList<Handlerparameter> Parameter, bool IstLesbar)
{
    public static Wegsignatur Unlesbar(string methode, string muster) => new(methode, muster, [], false);
}
