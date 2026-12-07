namespace KanbanE.BL.Abfragen;

public abstract record Suchtextergebnis
{
    private Suchtextergebnis() { }

    public sealed record Fehlt : Suchtextergebnis;
    public sealed record Leer : Suchtextergebnis;
    public sealed record Text(string Wert, int Laenge) : Suchtextergebnis;
    public sealed record Ungueltig : Suchtextergebnis;

    public string? AlsOptionalerFilter() => this switch
    {
        Text text => text.Wert,
        Leer or Fehlt => "",
        Ungueltig => null,
        _ => throw new InvalidOperationException("Der Ausgang der Suchtextprüfung ist unbekannt.")
    };
}
