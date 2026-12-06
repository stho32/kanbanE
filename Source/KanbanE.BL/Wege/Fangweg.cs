namespace KanbanE.BL.Wege;

// Entscheidet, was der Fangweg unter /api antwortet: 405 mit den Methoden des Pfads oder 404, wenn der Pfad keinen Weg hat.
public static class Fangweg
{
    private const string UnbekannterWeg = "weg.unbekannt";
    private const string MethodeNichtErlaubt = "methode.nicht-erlaubt";
    private static readonly string[] FesteReihenfolge = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static Fangantwort Entscheide(string methode, IEnumerable<string> wegmethoden)
    {
        var erlaubt = SortiereOhneDoppelte(wegmethoden);
        var pfadHatKeinenWeg = erlaubt.Count == 0;
        var methodeHatEinenWeg = erlaubt.Contains(methode.ToUpperInvariant());
        if (pfadHatKeinenWeg || methodeHatEinenWeg)
        {
            return new Fangantwort(404, UnbekannterWeg, []);
        }

        return new Fangantwort(405, MethodeNichtErlaubt, erlaubt);
    }

    private static List<string> SortiereOhneDoppelte(IEnumerable<string> wegmethoden)
    {
        var grossgeschrieben = wegmethoden.Select(methode => methode.ToUpperInvariant()).Distinct().ToList();
        return grossgeschrieben.OrderBy(Rang).ThenBy(methode => methode, StringComparer.Ordinal).ToList();
    }

    private static int Rang(string methode)
    {
        var index = Array.IndexOf(FesteReihenfolge, methode);
        if (index < 0)
        {
            return FesteReihenfolge.Length;
        }

        return index;
    }
}
