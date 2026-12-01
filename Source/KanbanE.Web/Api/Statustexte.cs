using Microsoft.AspNetCore.WebUtilities;
using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Statustexte
{
    private static readonly Dictionary<int, string> Deutsch = new()
    {
        [200] = "Erfolgreich",
        [201] = "Angelegt",
        [202] = "Angenommen",
        [204] = "Erfolgreich, ohne Inhalt",
        [400] = "Ungültige Anfrage",
        [401] = "Nicht angemeldet",
        [403] = "Verboten",
        [404] = "Nicht gefunden",
        [409] = "Konflikt",
        [413] = "Anfrage zu groß",
        [415] = "Medientyp nicht unterstützt",
        [429] = "Zu viele Anfragen"
    };

    // Der Generator setzt als Beschreibung den englischen Standardtext des Status.
    public static bool IstStandardtext(int status, string? text) => text == ReasonPhrases.GetReasonPhrase(status);

    public static void ErsetzeStandardtexte(OpenApiResponses antworten)
    {
        foreach (var (schluessel, antwort) in antworten)
        {
            var status = int.Parse(schluessel, System.Globalization.CultureInfo.InvariantCulture);
            if (IstStandardtext(status, antwort.Description) && Deutsch.TryGetValue(status, out var text))
            {
                antwort.Description = text;
            }
        }
    }
}
