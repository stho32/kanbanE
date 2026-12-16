using KanbanE.BL.Protokoll;

namespace KanbanE.Web.Protokoll;

internal static class Pfadfeld
{
    public const string Bewegungsroute = "/api/boards/{slug}/bewegen";
    public const string Ziehroute = "/api/boards/{slug}/ziehen";
    public const string Wechselroute = "/api/boards/{slug}/spaltenwechsel";
    public const string Benutzerunterweg = "/api/benutzer/{kuerzel}";
    private const int Hoechstlaenge = 200;
    private const string Personenunterweg = "/api/personen/{kuerzel}";
    private const string Anwendungsunterweg = "/api/anwendungen/{kuerzel}";
    private const string Keyunterweg = "/api/wer/keys/{id}";
    private const string Remoteunterweg = "/api/git-remotes/{kuerzel}";
    private const string Nummernkreisunterweg = "/api/nummernkreise/{praefix}";
    public const string Aufgabenweg = "/api/aufgaben/{kreis}/{nummer}";
    private const string Herkunftsweg = "/api/aufgaben/{guid}/herkunft/{element}";
    private const string Signalweg = "/api/aufgaben/{guid}/signale/{schluessel}";
    private const string Zustaendigenweg = "/api/aufgaben/{guid}/zustaendige/{kuerzel}";

    public static string Standard(HttpRequest anfrage)
    {
        var pfad = anfrage.Path.Value;
        if (LiegtUnterDerAufgabe(pfad, "herkunft"))
        {
            return Herkunftsweg;
        }

        if (LiegtUnterDerAufgabe(pfad, "signale"))
        {
            return Signalweg;
        }

        if (LiegtUnterDerAufgabe(pfad, "fortschritt"))
        {
            return Aufgaben.Aufgabenfortschrittsendpunkt.Pfad;
        }

        if (LiegtUnterDerAufgabe(pfad, "reservierung"))
        {
            return Aufgaben.Aufgabenreservierungsendpunkt.Pfad;
        }

        if (LiegtUnterDerAufgabe(pfad, "zustaendige"))
        {
            return Zustaendigenweg;
        }

        var liegtUnterEinerPerson = anfrage.Path.StartsWithSegments("/api/personen", StringComparison.OrdinalIgnoreCase, out var personenrest)
            && personenrest.Value?.Trim('/').Length > 0;
        if (liegtUnterEinerPerson)
        {
            return Personenunterweg;
        }

        var liegtUnterEinerAnwendung = anfrage.Path.StartsWithSegments("/api/anwendungen", StringComparison.OrdinalIgnoreCase, out var anwendungsrest)
            && anwendungsrest.Value?.Trim('/').Length > 0;
        if (liegtUnterEinerAnwendung)
        {
            return Anwendungsunterweg;
        }

        var liegtUnterEinemKey = anfrage.Path.StartsWithSegments("/api/wer/keys", StringComparison.OrdinalIgnoreCase, out var keyrest)
            && keyrest.Value?.Trim('/').Length > 0;
        if (liegtUnterEinemKey)
        {
            return Keyunterweg;
        }

        var liegtUnterEinemRemote = anfrage.Path.StartsWithSegments("/api/git-remotes", StringComparison.OrdinalIgnoreCase, out var remoterest)
            && remoterest.Value?.Trim('/').Length > 0;
        if (liegtUnterEinemRemote)
        {
            return Remoteunterweg;
        }

        var liegtUnterEinemNummernkreis = anfrage.Path.StartsWithSegments("/api/nummernkreise", StringComparison.OrdinalIgnoreCase, out var kreisrest)
            && kreisrest.Value?.Trim('/').Length > 0;
        if (liegtUnterEinemNummernkreis)
        {
            return Nummernkreisunterweg;
        }

        var rechteweg = Rechteweg(anfrage.Path);
        if (rechteweg is not null)
        {
            return rechteweg;
        }

        var istKartenzug = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var rest)
            && rest.Value?.TrimEnd('/').EndsWith("/bewegen", StringComparison.OrdinalIgnoreCase) == true;
        if (istKartenzug)
        {
            return Bewegungsroute;
        }

        var istZiehen = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var ziehrest)
            && ziehrest.Value?.TrimEnd('/').EndsWith("/ziehen", StringComparison.OrdinalIgnoreCase) == true;
        if (istZiehen)
        {
            return Ziehroute;
        }

        var istSpaltenwechsel = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var wechselrest)
            && wechselrest.Value?.TrimEnd('/').EndsWith("/spaltenwechsel", StringComparison.OrdinalIgnoreCase) == true;
        if (istSpaltenwechsel)
        {
            return Wechselroute;
        }

        var istInfo = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var boardrest)
            && boardrest.Value?.TrimEnd('/').EndsWith("/info", StringComparison.OrdinalIgnoreCase) == true;
        if (istInfo)
        {
            return Boards.BoardInfoEndpunkt.Route;
        }

        var istKreiszuordnung = anfrage.Path.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var zuordnungsrest)
            && zuordnungsrest.Value?.TrimEnd('/').EndsWith("/nummernkreis", StringComparison.OrdinalIgnoreCase) == true;
        if (istKreiszuordnung)
        {
            return Nummernkreise.Nummernkreisendpunkt.Zuordnungsroute;
        }

        if (IstAufgabeUeberKreisUndNummer(pfad))
        {
            return Aufgabenweg;
        }

        var liegtUnterEinemBenutzer = anfrage.Path.StartsWithSegments("/api/benutzer", StringComparison.OrdinalIgnoreCase, out var benutzerrest)
            && benutzerrest.Value?.Trim('/').Length > 0;
        if (liegtUnterEinemBenutzer)
        {
            return Benutzerunterweg;
        }

        return Kappe(pfad);
    }

    // Das Element eines Elementwegs steht im Pfad (Leitplanke 11, Angriffsmatrix I0108 H4, I0110 H4): alles unter /api/aufgaben/*/<menge>
    // wird zur Vorlage, ohne Groß/Klein, mit leeren Abschnitten (//api/…) und ohne Rücksicht darauf, ob eine Route passt.
    private static bool LiegtUnterDerAufgabe(string? pfad, string menge)
    {
        if (pfad is null)
        {
            return false;
        }

        var segmente = pfad.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segmente.Length >= 4
            && string.Equals(segmente[0], "api", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segmente[1], "aufgaben", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segmente[3], menge, StringComparison.OrdinalIgnoreCase);
    }

    // Kreis und Nummer des Direktwegs stehen im Pfad (Angriffsmatrix I0035 G4): alles mit genau zwei Segmenten unter /api/aufgaben, dessen zweites keine bekannte Menge
    // einer Aufgabe ist, wird zur Vorlage, ohne Groß/Klein, mit leeren Abschnitten und ohne Rücksicht darauf, ob eine Route passt. Der Kreis ist oft der Slug eines Boards.
    private static readonly string[] MengenEinerAufgabe = ["kommentare", "commits", "teilaufgaben", "fortschritt", "herkunft", "signale", "zustaendige", "verlauf"];

    private static bool IstAufgabeUeberKreisUndNummer(string? pfad)
    {
        if (pfad is null)
        {
            return false;
        }

        var segmente = pfad.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segmente.Length == 4
            && string.Equals(segmente[0], "api", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segmente[1], "aufgaben", StringComparison.OrdinalIgnoreCase)
            && !MengenEinerAufgabe.Contains(segmente[3], StringComparer.OrdinalIgnoreCase);
    }

    // Vor den Endungsprüfungen: ein Kürzel „info“ oder „bewegen“ unter …/rechte/ ist kein Info- oder Bewegungsweg.
    private static string? Rechteweg(PathString pfad)
    {
        var liegtUnterBoards = pfad.StartsWithSegments("/api/boards", StringComparison.OrdinalIgnoreCase, out var rest);
        string[] segmente = [];
        if (rest.Value is string restpfad)
        {
            segmente = restpfad.Split('/', StringSplitOptions.RemoveEmptyEntries);
        }

        var istRechteweg = liegtUnterBoards && segmente.Length >= 2 && string.Equals(segmente[1], "rechte", StringComparison.OrdinalIgnoreCase);
        if (!istRechteweg)
        {
            return null;
        }

        if (segmente.Length == 2)
        {
            return Boards.Rechteendpunkt.Route;
        }

        return Boards.Rechteendpunkt.Einzelroute;
    }

    // Ein Pfad kommt ungeprüft vom Client: gekappt und mit seiner wahren Länge geschrieben bleibt jede Zeile klein.
    public static string Kappe(string? pfad)
    {
        if (pfad is null)
        {
            return "";
        }

        var text = Schluesselmaske.Maskiere(pfad);
        if (text.Length <= Hoechstlaenge)
        {
            return text;
        }

        var schnitt = Hoechstlaenge;
        var trenntPaar = char.IsHighSurrogate(text[schnitt - 1]);
        if (trenntPaar)
        {
            schnitt--;
        }

        return text[..schnitt];
    }

    public static int Laenge(string? pfad)
    {
        return pfad?.Length ?? 0;
    }
}
