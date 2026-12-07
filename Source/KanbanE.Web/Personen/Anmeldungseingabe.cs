using System.Text.Json.Serialization;

namespace KanbanE.Web.Personen;

internal sealed record Anmeldungseingabe([property: JsonRequired] string Anmeldename, [property: JsonRequired] string Passwort)
{
    private const string FeldAnmeldename = "anmeldename";
    private const string FeldPasswort = "passwort";

    // Genau die zwei Felder, je einmal und als Text: ein drittes Feld (istSuperadmin, kuerzel, personId), ein doppelter Schlüssel oder ein anderer Typ
    // ergibt null (400). „Benutzer anlegen“ übernimmt unbekannte Felder still; hier würde „geprüft das eine, geschrieben das andere“ eine Tür öffnen.
    public static Anmeldungseingabe? Lies(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var felder = dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
        var hatGenauDieZweiFelder = felder.Count == 2 && felder.Contains(FeldAnmeldename, StringComparer.Ordinal) && felder.Contains(FeldPasswort, StringComparer.Ordinal);
        if (!hatGenauDieZweiFelder)
        {
            return null;
        }

        var anmeldename = Jsonanfrage.Textfeld(dokument, FeldAnmeldename);
        var passwort = Jsonanfrage.Textfeld(dokument, FeldPasswort);
        if (anmeldename is null || passwort is null)
        {
            return null;
        }

        return new Anmeldungseingabe(anmeldename, passwort);
    }
}
