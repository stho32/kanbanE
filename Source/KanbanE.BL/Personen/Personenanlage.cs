namespace KanbanE.BL.Personen;

public abstract record Personenanlage
{
    private Personenanlage() { }

    public sealed record Angelegt(Personenangaben Angaben) : Personenanlage;
    public sealed record Ungueltig(string Fehlercode) : Personenanlage;
    public sealed record KuerzelVergeben : Personenanlage;
    public sealed record ZuViele : Personenanlage;
}
