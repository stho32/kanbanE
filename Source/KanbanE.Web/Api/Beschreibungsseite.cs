using System.Net;
using System.Text;
using System.Text.Json;
using KanbanE.Web.Anmeldung;

namespace KanbanE.Web.Api;

internal static class Beschreibungsseite
{
    public static byte[] Rendere(JsonElement dokument)
    {
        var titel = Text(dokument.GetProperty("info"), "title");
        var seite = new StringBuilder();
        seite.Append($"""
            <!doctype html>
            <html lang="de"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{Kodiere(titel)}</title><link rel="stylesheet" href="/kd-tokens.css"><link rel="stylesheet" href="/kd-base.css">
            </head><body class="api-beschreibung"><main>
            <h1>{Kodiere(titel)}</h1>
            <p><a href="{ApiBeschreibung.Dokument}">OpenAPI-Dokument (JSON)</a> · <a href="{ApiBeschreibung.Liste}">Wegliste (JSON)</a></p>
            <h2 id="anmelden">Anmelden</h2>
            <p>{Kodiere(Ausweisangabe.Standard.Satz())}</p>
            <h3 id="wer">Als Rolle auftreten</h3>
            <p>{Kodiere(Ausweisangabe.Standard.Wer.Satz())}</p>
            <p>Ohne Key oder mit ungültigem Key: {Kodiere(Ausweisangabe.Standard.Ohne)}. Nur Sitzung: {Kodiere(Ausweisangabe.Standard.NurSitzung)}.</p>
            """);

        foreach (var pfad in dokument.GetProperty("paths").EnumerateObject().OrderBy(pfad => pfad.Name, StringComparer.Ordinal))
        {
            SchreibePfad(seite, pfad);
        }

        SchreibeSchemas(seite, dokument);
        seite.Append("</main></body></html>");
        return Encoding.UTF8.GetBytes(seite.ToString());
    }

    private static void SchreibePfad(StringBuilder seite, JsonProperty pfad)
    {
        seite.Append($"""
            <h2>{Kodiere(pfad.Name)}</h2>
            <table><thead><tr><th scope="col">Methode</th><th scope="col">Zugang</th><th scope="col">Wirkung</th><th scope="col">Zusammenfassung</th>
            <th scope="col">Parameter</th><th scope="col">Körper</th><th scope="col">Antworten</th></tr></thead><tbody>
            """);
        foreach (var operation in pfad.Value.EnumerateObject().OrderBy(verb => verb.Name, StringComparer.Ordinal))
        {
            SchreibeOperation(seite, operation);
        }

        seite.Append("</tbody></table>\n");
    }

    private static void SchreibeOperation(StringBuilder seite, JsonProperty operation)
    {
        var inhalt = operation.Value;
        var methode = Kodiere(operation.Name.ToUpperInvariant());
        var zugang = Kodiere(Zugangstext(Text(inhalt, Wegtransformer.Zugangsfeld)));
        var wirkung = Kodiere(Wirkungstext(Wirkungsfelder.Aus(inhalt)));
        var zusammenfassung = Kodiere(Text(inhalt, "summary"));
        seite.Append($"""<tr><th scope="row">{methode}</th><td>{zugang}</td><td>{wirkung}</td><td>{zusammenfassung}</td><td>""");
        SchreibeParameter(seite, inhalt);
        seite.Append("</td><td>");
        if (inhalt.TryGetProperty("requestBody", out var koerper))
        {
            SchreibeInhalt(seite, koerper);
        }
        else
        {
            seite.Append("—");
        }

        seite.Append("</td><td><dl>");
        foreach (var antwort in inhalt.GetProperty("responses").EnumerateObject())
        {
            seite.Append($"<dt>{Kodiere(antwort.Name)}</dt><dd>{Kodiere(Text(antwort.Value, "description"))}");
            SchreibeInhalt(seite, antwort.Value);
            seite.Append("</dd>");
        }

        seite.Append("</dl></td></tr>");
    }

    private static void SchreibeParameter(StringBuilder seite, JsonElement operation)
    {
        if (!operation.TryGetProperty("parameters", out var parameter))
        {
            seite.Append("—");
            return;
        }

        seite.Append("<dl>");
        foreach (var eintrag in parameter.EnumerateArray())
        {
            var name = Kodiere(Text(eintrag, "name"));
            var ort = Kodiere(Ortsangabe(Text(eintrag, "in")));
            var beschreibung = Kodiere(Text(eintrag, "description"));
            seite.Append($"<dt><code>{name}</code> ({ort})</dt><dd>{beschreibung}");
            if (eintrag.TryGetProperty("schema", out var schema))
            {
                SchreibeSchema(seite, schema);
            }

            seite.Append("</dd>");
        }

        seite.Append("</dl>");
    }

    private static void SchreibeInhalt(StringBuilder seite, JsonElement nachricht)
    {
        if (!nachricht.TryGetProperty("content", out var inhalt))
        {
            return;
        }

        foreach (var medientyp in inhalt.EnumerateObject())
        {
            seite.Append($"<div><code>{Kodiere(medientyp.Name)}</code></div>");
            if (medientyp.Value.TryGetProperty("schema", out var schema))
            {
                SchreibeSchema(seite, schema);
            }
        }
    }

    private static void SchreibeSchema(StringBuilder seite, JsonElement schema)
    {
        if (schema.TryGetProperty("$ref", out var verweis) && verweis.GetString() is { } pfad
            && pfad.StartsWith("#/components/schemas/", StringComparison.Ordinal))
        {
            var name = Kodiere(pfad.Split('/').Last());
            seite.Append($"""<a href="#schema-{name}">{name}</a>""");
            return;
        }

        seite.Append($"<pre>{Kodiere(schema.GetRawText())}</pre>");
    }

    private static void SchreibeSchemas(StringBuilder seite, JsonElement dokument)
    {
        var schemas = dokument.GetProperty("components").GetProperty("schemas");
        seite.Append("<h2>Datenschemas</h2>");
        foreach (var schema in schemas.EnumerateObject().OrderBy(schema => schema.Name, StringComparer.Ordinal))
        {
            var name = Kodiere(schema.Name);
            seite.Append($"""<h3 id="schema-{name}">{name}</h3><pre>{Kodiere(schema.Value.GetRawText())}</pre>""");
        }
    }

    private static string Zugangstext(string zugangsgrenze) => zugangsgrenze switch
    {
        Zugangsgrenze.Anonym => "anonym",
        Zugangsgrenze.AuchKey => "Key oder Sitzung",
        Zugangsgrenze.Sitzung => "nur Sitzung",
        _ => throw new ArgumentOutOfRangeException(nameof(zugangsgrenze), zugangsgrenze, "Unbekannte Zugangsgrenze.")
    };

    private static string Wirkungstext(Wirkungsfelder felder)
    {
        if (felder.Wirkung is null)
        {
            return "—";
        }

        var text = felder.Wirkung;
        if (felder.Mindeststufe is not null)
        {
            text += " ab " + felder.Mindeststufe;
        }

        if (felder.Nachtragsstufe is not null)
        {
            text += ", Nachtrag " + felder.Nachtragsstufe;
        }

        return text;
    }

    private static string Ortsangabe(string ort) => ort switch
    {
        "path" => "Pfad",
        "query" => "Abfrage",
        "header" => "Kopfzeile",
        "cookie" => "Cookie",
        _ => ort
    };

    private static string Text(JsonElement json, string feld)
    {
        if (json.TryGetProperty(feld, out var wert))
        {
            return wert.GetString() ?? "";
        }

        return "";
    }

    private static string Kodiere(string text) => WebUtility.HtmlEncode(text);
}
