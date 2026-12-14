namespace KanbanE.BL.Aufgaben.Commits;

// Ein Verweis per Primärschlüssel der Anwendung (ADR-0049); „deckt“ heißt: gleiche Anwendung und einer der Hashes ist Präfix des anderen (F30).
public sealed record Commitzeile(int AnwendungId, string Hash)
{
    public bool Deckt(Commitzeile andere)
    {
        var istGleicheAnwendung = AnwendungId == andere.AnwendungId;
        if (!istGleicheAnwendung)
        {
            return false;
        }

        var istPraefixDesAnderen = andere.Hash.StartsWith(Hash, StringComparison.Ordinal);
        var istAndererPraefix = Hash.StartsWith(andere.Hash, StringComparison.Ordinal);
        return istPraefixDesAnderen || istAndererPraefix;
    }
}
