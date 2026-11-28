namespace KanbanE.BL.Benutzer.Anlegen;

public sealed record Benutzerrohangaben(string Anmeldename, string Kuerzel, string Name, string Passwort)
{
    public override string ToString()
    {
        return $"Benutzerrohangaben {{ Anmeldename = {Anmeldename}, Kuerzel = {Kuerzel} }}";
    }
}
