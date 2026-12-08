namespace KanbanE.BL.Benutzer.Keys;

public sealed record Keyeintrag(Guid Id, string Name, DateTimeOffset AngelegtAm, DateTimeOffset? WiderrufenAm,
    DateTimeOffset? ZuletztBenutztAm = null, Keyperson? ZuletztAls = null);
