namespace KanbanE.BL.Benutzer.Keys;

internal sealed record Keybenutzer(int Id, string Anmeldename, string Kuerzel, bool IstSuperadmin,
    int PersonId, Guid KeyId, bool MussPasswortAendern, bool IstWiderrufen,
    DateTimeOffset? ZuletztBenutztAm = null, int? ZuletztAlsPersonId = null);
