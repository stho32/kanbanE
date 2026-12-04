using System.Text.Json.Serialization;

namespace KanbanE.Web.Personen;

internal sealed record Zustandseingabe([property: JsonRequired] string Zustand)
{
    private const string FeldZustand = "zustand";

    // Genau ein Feld „zustand“ als Text: ein zweites Feld (art, kuerzel, name), ein doppelter Schlüssel oder ein anderer Typ ergibt null (400).
    public static Zustandseingabe? Lies(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var felder = dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
        var hatGenauDasFeldZustand = felder.Count == 1 && felder[0] == FeldZustand;
        if (!hatGenauDasFeldZustand)
        {
            return null;
        }

        var zustand = Jsonanfrage.Textfeld(dokument, FeldZustand);
        if (zustand is null)
        {
            return null;
        }

        return new Zustandseingabe(zustand);
    }
}
