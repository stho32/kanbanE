using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Fremdtext;
using System.Text.Json;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Die Form des ganzen Aufrufs vor jeder Datenbank (ADR-0098 Entscheidung 4): Wurzel, Form aller Einträge in Anfragereihenfolge — der kleinste fehlerhafte Index gewinnt —,
// danach dieselbe Aufgabe zweimal (Index des ersten zweiten Vorkommens, gezählt über den Wert der Kennung, nicht über ihren Text). Die Regeln je Eintrag sind die des Einzelwegs.
internal static class Sammelform
{
    private const string Feld = "aenderungen";

    public static Sammelformergebnis Pruefe(byte[] koerper)
    {
        using var dokument = Jsonkoerper.LiesObjekt(koerper);
        if (dokument is null)
        {
            return new Sammelformergebnis.WurzelUngueltig();
        }

        var array = FindeArray(dokument.RootElement);
        if (array is null)
        {
            return new Sammelformergebnis.WurzelUngueltig();
        }

        var eintraege = new List<Sammeleintrag>(array.Value.GetArrayLength());
        var index = 0;
        foreach (var element in array.Value.EnumerateArray())
        {
            var (eintrag, fehler) = LiesEintrag(index, element);
            if (fehler is not null)
            {
                return fehler;
            }

            eintraege.Add(eintrag!);
            index++;
        }

        var doppelt = ErstesDoppelt(eintraege);
        if (doppelt is int zweitesVorkommen)
        {
            return new Sammelformergebnis.Doppelt(zweitesVorkommen);
        }

        return new Sammelformergebnis.Geprueft(eintraege);
    }

    private static JsonElement? FindeArray(JsonElement wurzel)
    {
        JsonElement? array = null;
        foreach (var eigenschaft in wurzel.EnumerateObject())
        {
            var istDasFeld = eigenschaft.Name == Feld && array is null && eigenschaft.Value.ValueKind == JsonValueKind.Array;
            if (!istDasFeld)
            {
                return null;
            }

            array = eigenschaft.Value;
        }

        return array;
    }

    private static (Sammeleintrag? Eintrag, Sammelformergebnis.EintragFalsch? Fehler) LiesEintrag(int index, JsonElement element)
    {
        var gelesen = Aenderungsanfrageleser.LiesEintrag(element);
        if (gelesen.Grund is string grund)
        {
            return (null, new Sammelformergebnis.EintragFalsch(index, grund));
        }

        var anfrage = gelesen.Anfrage!;
        var form = Formpruefung.Pruefe(anfrage);
        if (form is Formergebnis.Formfehler formfehler)
        {
            return (null, new Sammelformergebnis.EintragFalsch(index, Code(formfehler.Ergebnis)));
        }

        var geprueft = ((Formergebnis.FormGeprueft)form).Aenderung;
        return (new Sammeleintrag(index, gelesen.Kennung!.Wert, anfrage, geprueft), null);
    }

    private static string Code(Aenderungsergebnis ergebnis) => ergebnis switch
    {
        Aenderungsergebnis.AenderungUngueltig ungueltig => Aenderungscodes.Text(ungueltig.Grund),
        Aenderungsergebnis.FeldUngueltig ungueltig => Aenderungscodes.Text(ungueltig.Grund),
        _ => throw new InvalidOperationException("Unbekannter Formfehler eines Eintrags.")
    };

    private static int? ErstesDoppelt(List<Sammeleintrag> eintraege)
    {
        var gesehen = new HashSet<Guid>(eintraege.Count);
        foreach (var eintrag in eintraege)
        {
            if (!gesehen.Add(eintrag.Aufgabe))
            {
                return eintrag.Index;
            }
        }

        return null;
    }
}

internal abstract record Sammelformergebnis
{
    private Sammelformergebnis() { }

    public sealed record Geprueft(IReadOnlyList<Sammeleintrag> Eintraege) : Sammelformergebnis;
    public sealed record WurzelUngueltig : Sammelformergebnis;
    public sealed record EintragFalsch(int Index, string Code) : Sammelformergebnis;
    public sealed record Doppelt(int Index) : Sammelformergebnis;
}
