using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// Angriffsmatrix I0233, „Abtastung“: der Rumpf einer Antwort wird rekursiv gelesen — Schlüssel und Werte —, nicht nur an den erwarteten Stellen.
// Wer die Anmeldung nicht sehen darf, bekommt weder einen dieser Schlüssel noch einen dieser Werte; die Positivkontrolle beim Superadmin steht im Testfall.
internal static class Anmeldeangaben
{
    public const string Jbauer = "jbauer";
    public const string Alind = "alind";

    private static readonly ImmutableArray<string> VerbotenerSchluessel =
        ["anmeldung", "anmeldename", "angelegtAm", "istSuperadmin", "hash", "salt", "passwort", "idHash", "verwaisteBoards", "verwaisteBoardIds", "slug", "titel", "boardId",
            "benutzerId", "neuerWert"];

    // Dazu die Titel und Kurznamen der Boards aus R00095 („Zweitboard“ nur, wo ein Test es anlegt): wer die Anmeldung nicht sieht, erfährt auch nichts von ihnen.
    private static readonly ImmutableArray<string> VerbotenerWert = ["muss-passwort-aendern", "geloescht", Jbauer, Alind, "Altsystem", "Archiv", "2019", "Zweitboard"];

    // Der Personen-`zustand` heißt „aktiv“ oder „stillgelegt“; jeder andere Wert unter `zustand` ist der Zustand der Anmeldung.
    public static IReadOnlyList<string> Lecks(Apiantwort antwort) => Lecks(antwort.Inhalt);

    // Ein leerer Rumpf (HEAD, 204) und ein Rumpf, der kein JSON ist (404 ohne Inhalt), tragen nichts; die Rohbytes werden trotzdem abgetastet.
    public static IReadOnlyList<string> Lecks(string inhalt)
    {
        var lecks = new List<string>();
        var siehtAusWieJson = inhalt.TrimStart().StartsWith('{') || inhalt.TrimStart().StartsWith('[');
        if (siehtAusWieJson)
        {
            try
            {
                using var dokument = JsonDocument.Parse(inhalt);
                Taste(dokument.RootElement, "$", lecks);
            }
            catch (JsonException)
            {
                lecks.Add("kein JSON: " + inhalt);
            }
        }

        foreach (var wert in VerbotenerWert)
        {
            if (inhalt.Contains(wert, StringComparison.OrdinalIgnoreCase))
            {
                lecks.Add("Rohbytes enthalten " + wert);
            }
        }

        return lecks;
    }

    private static void Taste(JsonElement element, string pfad, List<string> lecks)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var eigenschaft in element.EnumerateObject())
                {
                    var ort = pfad + "." + eigenschaft.Name;
                    if (VerbotenerSchluessel.Contains(eigenschaft.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        lecks.Add("Schlüssel " + ort);
                    }

                    if (eigenschaft.Name == "zustand" && eigenschaft.Value.GetString() is not ("aktiv" or "stillgelegt"))
                    {
                        lecks.Add("Zustand der Anmeldung unter " + ort);
                    }

                    Taste(eigenschaft.Value, ort, lecks);
                }

                break;
            case JsonValueKind.Array:
                foreach (var kind in element.EnumerateArray())
                {
                    Taste(kind, pfad + "[]", lecks);
                }

                break;
            case JsonValueKind.String:
                if (VerbotenerWert.Contains(element.GetString() ?? "", StringComparer.OrdinalIgnoreCase))
                {
                    lecks.Add("Wert " + pfad);
                }

                break;
        }
    }

    // Die Antwort des Superadmin ohne das Feld `anmeldung` in den Zeilen: sie muss der Antwort aller anderen Zugänge gleichen (dieselben Zeilen, dieselbe Reihenfolge).
    public static string OhneAnmeldung(Apiantwort antwort)
    {
        var wurzel = JsonNode.Parse(antwort.Inhalt)!;
        foreach (var eintrag in wurzel["eintraege"]!.AsArray())
        {
            eintrag!.AsObject().Remove("anmeldung");
        }

        return wurzel.ToJsonString();
    }

    public static IReadOnlyDictionary<string, JsonElement> Eintrag(Apiantwort antwort, string kuerzel) =>
        PersonenApi.Eintraege(antwort).Single(eintrag => eintrag["kuerzel"].GetString() == kuerzel);

    public static IReadOnlyList<string> Kuerzel(Apiantwort antwort) =>
        PersonenApi.Eintraege(antwort).Select(eintrag => eintrag["kuerzel"].GetString() ?? "").ToList();
}
