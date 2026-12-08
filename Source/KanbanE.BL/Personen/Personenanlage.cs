namespace KanbanE.BL.Personen;

public abstract record Personenanlage
{
    private Personenanlage() { }

    public sealed record PersonAngelegt(Personenangaben Angaben) : Personenanlage;
    public sealed record Ungueltig(string Fehlercode) : Personenanlage;
    public sealed record KuerzelVergeben : Personenanlage;
    public sealed record ZuViele : Personenanlage;
    public sealed record NurMitSitzung : Personenanlage;
}
