using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class PasswortaenderungApi
{
    public const string Pfad = "/api/wer/passwort";

    public static Apianfrage Aenderung(string? sitzung, string bisheriges, string neues, string? herkunft, string? abrufStelle) =>
        MitKoerper(sitzung, JsonSerializer.Serialize(new { bisheriges, neues }), "application/json", false, herkunft, abrufStelle);

    public static Apianfrage MitKoerper(string? sitzung, string inhalt, string typ, bool gestueckelt,
        string? herkunft = null, string? abrufStelle = null) =>
        new(HttpMethod.Put, Pfad, inhalt, typ, sitzung, herkunft, abrufStelle, gestueckelt);
}
