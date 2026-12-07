namespace KanbanE.BL.Benutzer.Anmeldungseinrichten;

public abstract record Anmeldungsanlage
{
    private Anmeldungsanlage() { }

    public sealed record Angelegt(int BenutzerId) : Anmeldungsanlage;
    public sealed record AnmeldenameVergeben : Anmeldungsanlage;
    public sealed record HatBenutzer : Anmeldungsanlage;
}
