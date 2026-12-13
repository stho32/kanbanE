using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KanbanE.Web.Api;

internal sealed class Wegliste
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private Wegliste(List<Eintrag> wege)
    {
        Endpunkte = wege.AsReadOnly();
    }

    public Ausweisangabe Ausweis { get; } = Ausweisangabe.Standard;

    public ReadOnlyCollection<Eintrag> Endpunkte { get; }

    public static Wegliste Aus(JsonElement dokument)
    {
        var wege = new List<Eintrag>();
        foreach (var pfad in dokument.GetProperty("paths").EnumerateObject().OrderBy(pfad => pfad.Name, StringComparer.Ordinal))
        {
            foreach (var operation in pfad.Value.EnumerateObject().OrderBy(verb => verb.Name, StringComparer.Ordinal))
            {
                var anonym = operation.Value.GetProperty(Wegtransformer.Anonymitaetsfeld).GetString() ?? "";
                var zugangsgrenze = operation.Value.GetProperty(Wegtransformer.Zugangsfeld).GetString() ?? "";
                operation.Value.TryGetProperty("summary", out var zusammenfassung);
                var titel = "";
                if (zusammenfassung.ValueKind == JsonValueKind.String)
                {
                    titel = zusammenfassung.GetString() ?? "";
                }

                var wirkung = Wirkungsfelder.Aus(operation.Value);
                wege.Add(new Eintrag(operation.Name.ToUpperInvariant(), pfad.Name, anonym, zugangsgrenze, titel, wirkung.Wirkung, wirkung.Mindeststufe, wirkung.Nachtragsstufe));
            }
        }

        return new Wegliste(wege);
    }

    public byte[] AlsVollform() => JsonSerializer.SerializeToUtf8Bytes(this, Json);

    public byte[] AlsKurzform()
    {
        var kurzeintraege = Endpunkte.Select(eintrag => new Kurzeintrag(eintrag.Methode, eintrag.Pfad, eintrag.Anonym, eintrag.Zugangsgrenze, eintrag.Wirkung, eintrag.Mindeststufe, eintrag.Nachtragsstufe)).ToList();
        return JsonSerializer.SerializeToUtf8Bytes(new Kurzwegliste(Ausweis, Wegehinweis.Standard, kurzeintraege), Json);
    }

    internal sealed record Eintrag(string Methode, string Pfad, string Anonym, string Zugangsgrenze, string Zusammenfassung, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Wirkung = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Mindeststufe = null, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Nachtragsstufe = null);
}
