using System.Text.Json;
using System.Text.Json.Serialization;

namespace KanbanE.Web;

internal sealed record Kuerzelwechseleingabe([property: JsonRequired] string Neu, [property: JsonRequired] bool Bestaetigt)
{
    public const string FeldNeu = "neu";
    private const string FeldBestaetigt = "bestaetigt";

    public static Kuerzelwechseleingabe? Lies(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var felder = dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
        var hatNurBekannteFelderEinmal = felder.All(name => name is FeldNeu or FeldBestaetigt) && felder.Distinct().Count() == felder.Count;
        if (!hatNurBekannteFelderEinmal)
        {
            return null;
        }

        var neu = Jsonanfrage.Textfeld(dokument, FeldNeu);
        if (neu is null)
        {
            return null;
        }

        var istBestaetigt = dokument.RootElement.TryGetProperty(FeldBestaetigt, out var bestaetigt) && bestaetigt.ValueKind == JsonValueKind.True;
        return new Kuerzelwechseleingabe(neu, istBestaetigt);
    }
}
