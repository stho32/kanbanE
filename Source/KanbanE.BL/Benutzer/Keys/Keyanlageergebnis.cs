namespace KanbanE.BL.Benutzer.Keys;

public sealed record Keyanlageergebnis(Keyanlegeausgang Ausgang, Keyeintrag? Eintrag = null, string? Schluessel = null)
{
    public override string ToString() => Ausgang.ToString();
}
