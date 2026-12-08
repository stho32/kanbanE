namespace KanbanE.BL.Nummernkreise;

public static class Nummernkreisarten
{
    public const string EigenWert = "eigen";
    public const string GlobalWert = "global";

    public static Nummernkreisart Aus(string wert) => wert switch
    {
        EigenWert => Nummernkreisart.Eigen,
        GlobalWert => Nummernkreisart.Global,
        _ => throw new ArgumentOutOfRangeException(nameof(wert), wert, "Unbekannte Art eines Nummernkreises.")
    };

    public static string Wortlaut(Nummernkreisart art) => art switch
    {
        Nummernkreisart.Eigen => EigenWert,
        Nummernkreisart.Global => GlobalWert,
        _ => throw new ArgumentOutOfRangeException(nameof(art), art, "Unbekannte Art eines Nummernkreises.")
    };
}
