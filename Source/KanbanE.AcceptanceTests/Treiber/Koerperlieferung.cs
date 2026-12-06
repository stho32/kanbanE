using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace KanbanE.AcceptanceTests.Treiber;

// Wie ein Client den Rumpf liefert, nachdem der Kopf draußen ist.
internal enum Lieferende
{
    // Der Client wartet auf die Antwort des Servers.
    AufAntwortWarten,
    // Die Verbindung geht ohne TLS-Abschluss zu (TCP-FIN).
    OhneAbschlussSchliessen,
    // Die Verbindung wird zurückgesetzt (TCP-RST).
    Zuruecksetzen,
    // Das Senden endet mit einem TLS-Abschluss (close_notify), der Client schließt.
    MitTlsAbschlussSchliessen,
    // Nur die Senderichtung endet (Halbschluss); der Client liest weiter.
    SendenBeenden
}

// Eine Anfrage mit Rumpf, Byte für Byte so gesendet, wie sie dasteht: Kopfzeilen und Rumpf (samt Chunk-Rahmen) wörtlich,
// optional mit eigener Schreibrate. HttpClient würde Rahmen und Abbruch selbst normalisieren (Linie „L2 roh“).
internal sealed record Koerperlieferung(string Methode, string Pfad, IReadOnlyList<string> Kopfzeilen, byte[] Rumpf)
{
    public int BytesJeTakt { get; init; }

    public int TaktInMillisekunden { get; init; } = 200;

    public Lieferende Ende { get; init; } = Lieferende.AufAntwortWarten;

    // Der Rumpf geht erst nach der Zwischenantwort „100 Continue“ hinaus.
    public bool ErwartetFortsetzung { get; init; }

    public static byte[] Text(string text) => Encoding.UTF8.GetBytes(text);
}

internal sealed record Lieferergebnis(string RohAntwort)
{
    // Der Server hat „100 Continue“ geschickt, bevor der Rumpf hinausging.
    public bool HatteFortsetzung { get; init; }

    private const string Statuspraefix = "HTTP/1.1 ";

    public int? Status
    {
        get
        {
            var hatStatus = RohAntwort.StartsWith(Statuspraefix, StringComparison.Ordinal) && RohAntwort.Length >= Statuspraefix.Length + 3;
            if (!hatStatus)
            {
                return null;
            }

            return int.Parse(RohAntwort.AsSpan(Statuspraefix.Length, 3), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    // Alle Statuszeilen auf der Verbindung: mehr als eine heißt, dass der Server hinter dem Rahmenfehler weitergelesen hat.
    public int AnzahlAntworten => RohAntwort.Split("HTTP/1.1 ", StringSplitOptions.None).Length - 1;

    public string Koerper
    {
        get
        {
            var kopfende = RohAntwort.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (kopfende < 0)
            {
                return "";
            }

            var roh = RohAntwort[(kopfende + 4)..];
            var istGestueckelt = RohAntwort[..kopfende].Contains("Transfer-Encoding: chunked", StringComparison.OrdinalIgnoreCase);
            if (!istGestueckelt)
            {
                return roh;
            }

            return Entstueckele(roh);
        }
    }

    private static string Entstueckele(string roh)
    {
        var ergebnis = new StringBuilder();
        var position = 0;
        while (position < roh.Length)
        {
            var zeilenende = roh.IndexOf("\r\n", position, StringComparison.Ordinal);
            var laenge = Convert.ToInt32(roh[position..zeilenende], 16);
            if (laenge == 0)
            {
                break;
            }

            ergebnis.Append(roh, zeilenende + 2, laenge);
            position = zeilenende + 2 + laenge + 2;
        }

        return ergebnis.ToString();
    }

    public bool HatKopfzeile(string zeile) =>
        RohAntwort.Split("\r\n").Any(gelesen => string.Equals(gelesen, zeile, StringComparison.OrdinalIgnoreCase));
}

internal static class Koerperliefertreiber
{
    public static async Task<Lieferergebnis> LiefereAsync(ApiTreiber treiber, Uri adresse, Koerperlieferung lieferung, TimeSpan budget)
    {
        using var ende = new CancellationTokenSource(budget);
        using var tcp = new TcpClient();
        await using var tls = await treiber.VerbindeRohAsync(tcp, adresse, ende.Token);
        var kopf = $"{lieferung.Methode} {lieferung.Pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\n" +
            $"{string.Concat(lieferung.Kopfzeilen.Select(zeile => zeile + "\r\n"))}\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(kopf), ende.Token);
        await tls.FlushAsync(ende.Token);

        var antwortLeser = new Antwortleser(tls);
        var istErwartet = lieferung.ErwartetFortsetzung;
        var hatteFortsetzung = false;
        if (istErwartet)
        {
            // Die Zwischenantwort „100 Continue“ ist keine Endantwort: der Rumpf folgt erst danach.
            var zwischen = await antwortLeser.LiesBisKopfendeAsync(ende.Token);
            if (!zwischen.StartsWith("HTTP/1.1 100 ", StringComparison.Ordinal))
            {
                return new Lieferergebnis(await antwortLeser.LiesBisVerbindungsendeAsync(ende.Token));
            }

            hatteFortsetzung = true;
        }

        var sendeAufgabe = SendeRumpfAsync(tls, tcp, lieferung, ende.Token);
        if (lieferung.Ende != Lieferende.AufAntwortWarten && lieferung.Ende != Lieferende.SendenBeenden)
        {
            await sendeAufgabe;
            return new Lieferergebnis("");
        }

        var antwort = await antwortLeser.LiesBisVerbindungsendeAsync(ende.Token);
        await AbwartenOderIgnorierenAsync(sendeAufgabe);
        return new Lieferergebnis(antwort) { HatteFortsetzung = hatteFortsetzung };
    }

    private static async Task SendeRumpfAsync(SslStream tls, TcpClient tcp, Koerperlieferung lieferung, CancellationToken ct)
    {
        try
        {
            var rumpf = lieferung.Rumpf;
            var stueck = lieferung.BytesJeTakt;
            if (stueck <= 0)
            {
                stueck = Math.Max(rumpf.Length, 1);
            }

            for (var position = 0; position < rumpf.Length; position += stueck)
            {
                var laenge = Math.Min(stueck, rumpf.Length - position);
                await tls.WriteAsync(rumpf.AsMemory(position, laenge), ct);
                await tls.FlushAsync(ct);
                var istLetztes = position + laenge >= rumpf.Length;
                if (lieferung.BytesJeTakt > 0 && !istLetztes)
                {
                    await Task.Delay(lieferung.TaktInMillisekunden, ct);
                }
            }

            await BeendeAsync(tls, tcp, lieferung.Ende);
        }
        catch (Exception fehler) when (fehler is IOException or OperationCanceledException or ObjectDisposedException or SocketException)
        {
            // Der Server beendet die Verbindung, während der Client noch sendet: die Antwort steht schon da.
        }
    }

    private static async Task BeendeAsync(SslStream tls, TcpClient tcp, Lieferende ende)
    {
        switch (ende)
        {
            case Lieferende.OhneAbschlussSchliessen:
                tcp.Client.Close();
                break;
            case Lieferende.Zuruecksetzen:
                tcp.LingerState = new LingerOption(true, 0);
                tcp.Client.Close();
                break;
            case Lieferende.MitTlsAbschlussSchliessen:
                await tls.ShutdownAsync();
                tcp.Client.Close();
                break;
            case Lieferende.SendenBeenden:
                tcp.Client.Shutdown(SocketShutdown.Send);
                break;
        }
    }

    private static async Task AbwartenOderIgnorierenAsync(Task sendeAufgabe)
    {
        try
        {
            await sendeAufgabe.WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch (TimeoutException)
        {
            // Der Server hat längst geantwortet; ein hängender Sender ändert die Antwort nicht.
        }
    }

    private sealed class Antwortleser(SslStream tls)
    {
        private readonly List<byte> _gelesen = [];

        public async Task<string> LiesBisKopfendeAsync(CancellationToken ct)
        {
            var puffer = new byte[4096];
            while (true)
            {
                var text = Encoding.Latin1.GetString([.. _gelesen]);
                var kopfende = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (kopfende >= 0)
                {
                    return text[..(kopfende + 4)];
                }

                var anzahl = await tls.ReadAsync(puffer, ct);
                if (anzahl == 0)
                {
                    return text;
                }

                _gelesen.AddRange(puffer.AsSpan(0, anzahl).ToArray());
            }
        }

        // Liest eine Antwort bis zu ihrem Ende: bei „Connection: close“ bis die Verbindung zu ist, sonst nach Content-Length bzw. Chunk-Rahmen.
        public async Task<string> LiesBisVerbindungsendeAsync(CancellationToken ct)
        {
            var puffer = new byte[4096];
            try
            {
                while (!IstAntwortVollstaendig())
                {
                    var anzahl = await tls.ReadAsync(puffer, ct);
                    if (anzahl == 0)
                    {
                        break;
                    }

                    _gelesen.AddRange(puffer.AsSpan(0, anzahl).ToArray());
                }
            }
            catch (IOException)
            {
                // Setzt der Server die Verbindung nach der Antwort zurück, bleibt das Gelesene gültig.
            }

            return EndantwortAus(Encoding.Latin1.GetString([.. _gelesen]));
        }

        private bool IstAntwortVollstaendig()
        {
            var text = EndantwortAus(Encoding.Latin1.GetString([.. _gelesen]));
            var kopfende = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (kopfende < 0)
            {
                return false;
            }

            var kopf = text[..kopfende];
            var koerper = text[(kopfende + 4)..];
            var schliesst = kopf.Contains("\r\nConnection: close", StringComparison.OrdinalIgnoreCase);
            if (schliesst)
            {
                return false;
            }

            var laenge = kopf.Split("\r\n").FirstOrDefault(zeile => zeile.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase));
            if (laenge is not null)
            {
                return koerper.Length >= int.Parse(laenge["Content-Length:".Length..].Trim(), System.Globalization.CultureInfo.InvariantCulture);
            }

            var istGestueckelt = kopf.Contains("Transfer-Encoding: chunked", StringComparison.OrdinalIgnoreCase);
            return istGestueckelt && koerper.EndsWith("0\r\n\r\n", StringComparison.Ordinal);
        }

        private static string EndantwortAus(string text)
        {
            var istZwischenantwort = text.StartsWith("HTTP/1.1 100 ", StringComparison.Ordinal);
            if (!istZwischenantwort)
            {
                return text;
            }

            var ende = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            return text[(ende + 4)..];
        }
    }
}
