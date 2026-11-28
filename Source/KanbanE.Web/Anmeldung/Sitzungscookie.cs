using KanbanE.BL.Benutzer;

namespace KanbanE.Web.Anmeldung;

internal static class Sitzungscookie
{
    public const string Name = "__Host-kanbanE-sitzung";

    public static void Setze(HttpResponse antwort, NeueSitzung sitzung)
    {
        antwort.Cookies.Append(Name, sitzung.Wert, new CookieOptions
        {
            Secure = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = sitzung.Ablauf,
            IsEssential = true
        });
    }

    public static void LasseAblaufen(HttpResponse antwort)
    {
        antwort.Cookies.Append(Name, "", new CookieOptions
        {
            Secure = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = TimeSpan.Zero,
            IsEssential = true
        });
    }

    public static string? Lies(HttpRequest anfrage)
    {
        var istGesetzt = anfrage.Cookies.TryGetValue(Name, out var wert) && !string.IsNullOrEmpty(wert);
        if (!istGesetzt)
        {
            return null;
        }

        return wert;
    }
}
