using System.Text.Json;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Zählt die Elemente des Arrays eines Feldes der Wurzel ohne ein einziges Objekt zu bauen (ADR-0098 Entscheidung 4): nur Token, nur Tiefe 1 des Arrays,
// vor jedem JsonDocument und vor jeder Datenbank. Dieselben Leseoptionen wie die JSON-Tür (Jsonkoerper); das Feld steht genau einmal — zählt die Zählung ein anderes
// Feld als die spätere Lesung, wäre die Grenze umgehbar (Angriffsmatrix I0036 D3).
internal static class Sammelzaehlung
{
    public static Sammelzaehlergebnis Zaehle(ReadOnlySpan<byte> koerper, string feld)
    {
        try
        {
            return ZaehleUnsicher(koerper, feld);
        }
        catch (JsonException)
        {
            return new Sammelzaehlergebnis.Ungueltig();
        }
    }

    private static Sammelzaehlergebnis ZaehleUnsicher(ReadOnlySpan<byte> koerper, string feld)
    {
        var leser = Jsonkoerper.NeuerLeser(koerper);
        var beginntMitObjekt = leser.Read() && leser.TokenType == JsonTokenType.StartObject;
        if (!beginntMitObjekt)
        {
            return new Sammelzaehlergebnis.Ungueltig();
        }

        int? anzahl = null;
        while (leser.Read() && leser.TokenType == JsonTokenType.PropertyName)
        {
            var istDasFeld = leser.ValueTextEquals(feld);
            if (!istDasFeld)
            {
                leser.Read();
                leser.Skip();
                continue;
            }

            var istDoppelt = anzahl is not null;
            var beginntMitArray = leser.Read() && leser.TokenType == JsonTokenType.StartArray;
            if (istDoppelt || !beginntMitArray)
            {
                return new Sammelzaehlergebnis.Ungueltig();
            }

            anzahl = ZaehleElemente(ref leser);
        }

        var istAmEnde = leser.TokenType == JsonTokenType.EndObject && !leser.Read();
        if (!istAmEnde || anzahl is null)
        {
            return new Sammelzaehlergebnis.Ungueltig();
        }

        return Urteile(anzahl.Value);
    }

    // Der Leser steht auf dem Anfang des Arrays; danach auf seinem Ende. Ein Element beginnt auf Tiefe 2 mit einem Wert-Token, sein Ende zählt nicht.
    private static int ZaehleElemente(ref Utf8JsonReader leser)
    {
        var anzahl = 0;
        var tiefeDerElemente = leser.CurrentDepth + 1;
        while (leser.Read())
        {
            var istEndeDesArrays = leser.TokenType == JsonTokenType.EndArray && leser.CurrentDepth == tiefeDerElemente - 1;
            if (istEndeDesArrays)
            {
                return anzahl;
            }

            var beginntEinElement = leser.CurrentDepth == tiefeDerElemente && leser.TokenType is not (JsonTokenType.EndObject or JsonTokenType.EndArray);
            if (beginntEinElement)
            {
                anzahl++;
                if (anzahl > Sammelgrenze.HoechstensEintraege)
                {
                    anzahl = Sammelgrenze.HoechstensEintraege + 1;
                }
            }
        }

        throw new JsonException("Das Array endet nicht.");
    }

    private static Sammelzaehlergebnis Urteile(int anzahl)
    {
        if (anzahl > Sammelgrenze.HoechstensEintraege)
        {
            return new Sammelzaehlergebnis.ZuViele();
        }

        if (anzahl == 0)
        {
            return new Sammelzaehlergebnis.Leer();
        }

        return new Sammelzaehlergebnis.Gezaehlt(anzahl);
    }
}
