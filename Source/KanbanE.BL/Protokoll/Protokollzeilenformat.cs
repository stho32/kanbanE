using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Serilog.Events;
using Serilog.Formatting;

namespace KanbanE.BL.Protokoll;

public sealed class Protokollzeilenformat : ITextFormatter
{
    private static readonly string[] Hausfelder = ["zeit", "stufe", "ereignis", "nachricht"];
    private static readonly JsonWriterOptions Optionen = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public void Format(LogEvent logEvent, TextWriter output)
    {
        var vorlage = logEvent.MessageTemplate.Text;
        var (ereignis, nachricht) = Teile(vorlage, logEvent.RenderMessage(CultureInfo.InvariantCulture));
        using var puffer = new MemoryStream();
        using (var schreiber = new Utf8JsonWriter(puffer, Optionen))
        {
            schreiber.WriteStartObject();
            schreiber.WriteString("zeit", logEvent.Timestamp.ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture));
            schreiber.WriteString("stufe", Stufentext(logEvent.Level));
            schreiber.WriteString("ereignis", ereignis);
            schreiber.WriteString("nachricht", nachricht);
            SchreibeFelder(schreiber, logEvent);
            schreiber.WriteEndObject();
        }

        output.Write(Encoding.UTF8.GetString(puffer.GetBuffer(), 0, (int)puffer.Length));
        output.Write('\n');
    }

    private static (string Ereignis, string Nachricht) Teile(string vorlage, string gerendert)
    {
        var ersterAbstand = vorlage.IndexOf(' ', StringComparison.Ordinal);
        var hatNurDenNamen = ersterAbstand < 0;
        if (hatNurDenNamen)
        {
            return (vorlage, "");
        }

        var ereignis = vorlage[..ersterAbstand];
        return (ereignis, gerendert[Math.Min(ereignis.Length + 1, gerendert.Length)..]);
    }

    private static string Stufentext(LogEventLevel stufe)
    {
        return stufe switch
        {
            LogEventLevel.Verbose or LogEventLevel.Debug => "Debug",
            LogEventLevel.Information => "Information",
            LogEventLevel.Warning => "Warning",
            _ => "Error"
        };
    }

    private static void SchreibeFelder(Utf8JsonWriter schreiber, LogEvent logEvent)
    {
        var geschrieben = new HashSet<string>(Hausfelder, StringComparer.Ordinal);
        foreach (var eigenschaft in logEvent.Properties)
        {
            var name = eigenschaft.Key.ToLowerInvariant();
            if (Hausfelder.Contains(name))
            {
                name += "_wert";
            }

            var istNeu = geschrieben.Add(name);
            if (istNeu)
            {
                SchreibeWert(schreiber, name, eigenschaft.Value);
            }
        }

        var traegtAusnahme = logEvent.Exception is not null;
        if (traegtAusnahme && geschrieben.Add("ausnahme"))
        {
            // Nur der Typ: Meldung und Aufrufspur können Eingaben und Geheimnisse tragen.
            schreiber.WriteString("ausnahme", logEvent.Exception!.GetType().Name);
        }
    }

    private static void SchreibeWert(Utf8JsonWriter schreiber, string name, LogEventPropertyValue wert)
    {
        if (wert is not ScalarValue skalar)
        {
            schreiber.WriteString(name, wert.ToString());
            return;
        }

        switch (skalar.Value)
        {
            case null:
                schreiber.WriteNull(name);
                break;
            case bool ja:
                schreiber.WriteBoolean(name, ja);
                break;
            case byte or sbyte or short or ushort or int or uint or long:
                schreiber.WriteNumber(name, Convert.ToInt64(skalar.Value, CultureInfo.InvariantCulture));
                break;
            case ulong grosseZahl:
                schreiber.WriteNumber(name, grosseZahl);
                break;
            case decimal dezimal:
                schreiber.WriteNumber(name, dezimal);
                break;
            case float or double:
                SchreibeKommazahl(schreiber, name, Convert.ToDouble(skalar.Value, CultureInfo.InvariantCulture));
                break;
            case string text:
                schreiber.WriteString(name, text);
                break;
            default:
                schreiber.WriteString(name, Convert.ToString(skalar.Value, CultureInfo.InvariantCulture));
                break;
        }
    }

    private static void SchreibeKommazahl(Utf8JsonWriter schreiber, string name, double zahl)
    {
        var istEndlich = double.IsFinite(zahl);
        if (istEndlich)
        {
            schreiber.WriteNumber(name, zahl);
            return;
        }

        schreiber.WriteString(name, zahl.ToString(CultureInfo.InvariantCulture));
    }
}
