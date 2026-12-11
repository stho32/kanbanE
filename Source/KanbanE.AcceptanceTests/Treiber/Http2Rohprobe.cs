using System.Net.Security;
using System.Text;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed record Http2Antwort(int Status, string Koerper);

// Ein Rohrahmen-Client für genau eine Anfrage über h2 (RFC 9113): HttpClient löst Punktsegmente im Pfad vor dem Senden selbst auf und verdeckte die
// Probe, hier geht `:path` Byte für Byte so hinaus, wie der Aufrufer ihn schreibt. Kopfwerte unter 127 Bytes, ohne Huffman (RFC 7541 Abschnitt 5.2, 6.2.2).
internal static class Http2Rohprobe
{
    private const byte HeadersRahmen = 0x1;
    private const byte DatenRahmen = 0x0;
    private const byte EinstellungenRahmen = 0x4;
    private const byte EndeDesStroms = 0x1;
    private const byte EndeDerKoepfe = 0x4;
    private const int Rahmenkopf = 9;
    private const int HoechstlaengeEinesWerts = 126;
    private static readonly byte[] Praeambel = "PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n"u8.ToArray();

    public static async Task<Http2Antwort> SendeAsync(SslStream tls, string methode, string authority, string pfad, CancellationToken ende)
    {
        var anfrage = new List<byte>();
        anfrage.AddRange(Praeambel);
        anfrage.AddRange(Rahmen(EinstellungenRahmen, 0, 0, []));
        anfrage.AddRange(Rahmen(HeadersRahmen, (byte)(EndeDesStroms | EndeDerKoepfe), 1, Kopfblock(methode, authority, pfad)));
        await tls.WriteAsync(anfrage.ToArray(), ende);
        await tls.FlushAsync(ende);
        return await LiesAntwortAsync(tls, ende);
    }

    private static byte[] Kopfblock(string methode, string authority, string pfad)
    {
        var block = new List<byte> { 0x87 };
        block.AddRange(LiteralMitIndiziertemNamen(0x02, methode));
        block.AddRange(LiteralMitIndiziertemNamen(0x01, authority));
        block.AddRange(LiteralMitIndiziertemNamen(0x04, pfad));
        return [.. block];
    }

    private static IEnumerable<byte> LiteralMitIndiziertemNamen(byte namensindex, string wert)
    {
        var bytes = Encoding.ASCII.GetBytes(wert);
        if (bytes.Length > HoechstlaengeEinesWerts)
        {
            throw new InvalidOperationException($"Der Wert {wert} ist für den Rohrahmen-Client zu lang.");
        }

        yield return namensindex;
        yield return (byte)bytes.Length;
        foreach (var zeichen in bytes)
        {
            yield return zeichen;
        }
    }

    private static byte[] Rahmen(byte art, byte flags, int strom, byte[] nutzlast)
    {
        var rahmen = new byte[Rahmenkopf + nutzlast.Length];
        rahmen[0] = (byte)(nutzlast.Length >> 16);
        rahmen[1] = (byte)(nutzlast.Length >> 8);
        rahmen[2] = (byte)nutzlast.Length;
        rahmen[3] = art;
        rahmen[4] = flags;
        rahmen[5] = (byte)(strom >> 24);
        rahmen[6] = (byte)(strom >> 16);
        rahmen[7] = (byte)(strom >> 8);
        rahmen[8] = (byte)strom;
        nutzlast.CopyTo(rahmen, Rahmenkopf);
        return rahmen;
    }

    private static async Task<Http2Antwort> LiesAntwortAsync(SslStream tls, CancellationToken ende)
    {
        var status = -1;
        var koerper = new List<byte>();
        while (true)
        {
            var kopf = new byte[Rahmenkopf];
            await tls.ReadExactlyAsync(kopf, ende);
            var laenge = (kopf[0] << 16) | (kopf[1] << 8) | kopf[2];
            var art = kopf[3];
            var flags = kopf[4];
            var nutzlast = new byte[laenge];
            await tls.ReadExactlyAsync(nutzlast, ende);
            var istAntwortStrom = (((kopf[5] & 0x7f) << 24) | (kopf[6] << 16) | (kopf[7] << 8) | kopf[8]) == 1;
            if (art == HeadersRahmen && istAntwortStrom)
            {
                status = StatusAus(nutzlast);
            }

            if (art == DatenRahmen && istAntwortStrom)
            {
                koerper.AddRange(nutzlast);
            }

            var istEnde = istAntwortStrom && (art == HeadersRahmen || art == DatenRahmen) && (flags & EndeDesStroms) != 0;
            if (istEnde)
            {
                return new Http2Antwort(status, Encoding.UTF8.GetString(koerper.ToArray()));
            }
        }
    }

    // Kestrel schreibt :status 200, 400, 404 als indizierten Eintrag der statischen Tabelle (RFC 7541 Anhang A: 8 bis 14); jeden anderen Status als -2 melden.
    private static int StatusAus(byte[] kopfblock)
    {
        var erster = kopfblock[0];
        var istIndiziert = (erster & 0x80) != 0;
        var index = erster & 0x7f;
        var statusNachIndex = new Dictionary<int, int> { [8] = 200, [9] = 204, [10] = 206, [11] = 304, [12] = 400, [13] = 404, [14] = 500 };
        var hatBekanntenStatus = istIndiziert && statusNachIndex.ContainsKey(index);
        if (hatBekanntenStatus)
        {
            return statusNachIndex[index];
        }

        return -2;
    }
}
