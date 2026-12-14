namespace KanbanE.BL.Aufgaben.Reservierung;

internal static class Reservierungsfrist
{
    public static readonly TimeSpan Dauer = TimeSpan.FromHours(24);

    public static bool Gilt(DateTimeOffset beginn, DateTimeOffset jetzt) => throw new NotImplementedException();

    public static DateTimeOffset LaeuftAb(DateTimeOffset beginn) => throw new NotImplementedException();
}
