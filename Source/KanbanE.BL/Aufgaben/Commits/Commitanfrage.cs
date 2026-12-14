using System.Text.Json;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Commits;

// Der Körper von POST …/commits: genau ein Feld `commits`, eine Liste von 1 bis 500 Zeichenketten. Unbekannte und doppelte Felder, auch
// `zeitpunkt`, sind keine Lesart; ungültiges Unicode weist die eine JSON-Tür ab, bevor ein Feld gelesen wird (ADR-0052).
// Reihenfolge: Tür und Felder, Zahl (billigste Prüfung), Elementart, Elementform.
public static class Commitanfrage
{
    public const int HoechstensJeAufruf = 500;
    private const string Listenfeld = "commits";

    public static Commitlesung Lies(byte[] koerper)
    {
        using var dokument = Jsonkoerper.LiesObjekt(koerper);
        if (dokument is null)
        {
            return new Commitlesung.AnfrageUngueltig();
        }

        var liste = LiesListenfeld(dokument.RootElement);
        if (liste is not JsonElement elemente)
        {
            return new Commitlesung.AnfrageUngueltig();
        }

        var anzahl = elemente.GetArrayLength();
        if (anzahl == 0)
        {
            return new Commitlesung.CommitsUngueltig();
        }

        if (anzahl > HoechstensJeAufruf)
        {
            return new Commitlesung.ZuViele();
        }

        return PruefeElemente(elemente);
    }

    private static JsonElement? LiesListenfeld(JsonElement objekt)
    {
        JsonElement? liste = null;
        foreach (var feld in objekt.EnumerateObject())
        {
            var istDasListenfeldUndNeu = string.Equals(feld.Name, Listenfeld, StringComparison.Ordinal) && liste is null;
            if (!istDasListenfeldUndNeu)
            {
                return null;
            }

            liste = feld.Value;
        }

        var istListe = liste is JsonElement wert && wert.ValueKind == JsonValueKind.Array;
        if (!istListe)
        {
            return null;
        }

        return liste;
    }

    private static Commitlesung PruefeElemente(JsonElement elemente)
    {
        var texte = new List<string>(elemente.GetArrayLength());
        foreach (var element in elemente.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                return new Commitlesung.AnfrageUngueltig();
            }

            texte.Add(element.GetString()!);
        }

        var verweise = new List<Commitverweis>(texte.Count);
        foreach (var text in texte)
        {
            var verweis = Commitverweis.Pruefe(text);
            if (verweis is null)
            {
                return new Commitlesung.CommitsUngueltig();
            }

            verweise.Add(verweis);
        }

        return new Commitlesung.Gelesen(verweise);
    }
}
