using KanbanE.BL.Abfragen;
using Microsoft.AspNetCore.WebUtilities;

namespace KanbanE.Web.Api;

// Die Namen und Werte der Abfragezeile, genau und ordinal gelesen — Request.Query führte BOARD und board schon vor der Prüfung zusammen, die Form entscheidet der Interactor (ADR-0097, ADR-0111).
// Ein zweiter Name wird zum Mehrfachwert, ob der Wert gleich ist oder nicht.
internal static class Abfragewerte
{
    public static Dictionary<string, Abfragewert> Aus(QueryString query)
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal);
        foreach (var paar in new QueryStringEnumerable(query.Value))
        {
            var name = paar.DecodeName().ToString();
            if (!werte.TryAdd(name, new(paar.DecodeValue().ToString(), false)))
            {
                werte[name] = new(null, true);
            }
        }

        return werte;
    }
}
