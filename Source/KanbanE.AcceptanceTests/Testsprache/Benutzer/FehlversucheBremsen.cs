using System.Diagnostics;
using System.Text.RegularExpressions;
using NUnit.Framework.Constraints;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed partial class FehlversucheBremsen : IAsyncDisposable
{
    public const string Superadmin = "superadmin";
    public const string FalschesPasswort = "mi-passwort-0816";

    private const int ErsteWartezeitInSekunden = 30;
    private static readonly TimeSpan Uhrenabgleich = TimeSpan.FromMilliseconds(10);

    private readonly AnmeldenUndAbmelden _anmelden;
    private readonly Stopwatch _uhrDesTestfalls = Stopwatch.StartNew();

    private FehlversucheBremsen(AnmeldenUndAbmelden anmelden)
    {
        _anmelden = anmelden;
    }

    public IReadOnlyList<string> AlleGesendetenInhalte => _anmelden.AlleGesendetenInhalte;

    public static async Task<FehlversucheBremsen> GegebenMiMitPasswortAsync(IReadOnlyDictionary<string, string>? umgebung = null)
    {
        return new FehlversucheBremsen(await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync(umgebung: umgebung));
    }

    public async Task GegebenFehlversucheAsync(string anmeldename, int anzahl)
    {
        for (var versuch = 1; versuch <= anzahl; versuch++)
        {
            var antwort = await WennSichEinClientAnmeldetAsync(anmeldename, FalschesPasswort);
            StelleFehlversuchSicher(antwort, anmeldename, versuch);
        }
    }

    // Der letzte Fehlversuch beginnt die Sperre; sein Fenster begrenzt, wann der Server sie gebucht hat.
    public async Task<Anfragefenster> GegebenFehlversucheMitFensterDesLetztenAsync(string anmeldename, int anzahl)
    {
        await GegebenFehlversucheAsync(anmeldename, anzahl - 1);
        var (antwort, fenster) = await WennSichEinClientMitFensterAnmeldetAsync(anmeldename, FalschesPasswort);
        StelleFehlversuchSicher(antwort, anmeldename, anzahl);
        return fenster;
    }

    // Erst wenn die Sperre spürbar läuft, unterscheidet sich die richtige Restzeit von den vollen 30 s.
    public async Task GegebenSeitDemSperrbeginnVergangenAsync(Anfragefenster sperrbeginn, TimeSpan dauer)
    {
        var rest = sperrbeginn.Beantwortet + dauer - _uhrDesTestfalls.Elapsed;
        var mussNochWarten = rest > TimeSpan.Zero;
        if (mussNochWarten)
        {
            await Task.Delay(rest);
        }
    }

    public async Task<Apiantwort> WennSichEinClientAnmeldetAsync(string anmeldename, string passwort)
    {
        return await _anmelden.WennSichEinClientAnmeldetAsync(anmeldename, passwort);
    }

    public async Task<(Apiantwort Antwort, Anfragefenster Fenster)> WennSichEinClientMitFensterAnmeldetAsync(string anmeldename, string passwort)
    {
        var gesendet = _uhrDesTestfalls.Elapsed;
        var antwort = await WennSichEinClientAnmeldetAsync(anmeldename, passwort);
        var beantwortet = _uhrDesTestfalls.Elapsed;
        return (antwort, new Anfragefenster(gesendet, beantwortet));
    }

    public async Task<IReadOnlyList<(string Anmeldename, Apiantwort Antwort)>> WennGleichzeitigAnmeldungenMitFalschemPasswortKommenAsync(IReadOnlyList<string> anmeldenamen)
    {
        var versuche = anmeldenamen.Select(async name => (name, await WennSichEinClientAnmeldetAsync(name, FalschesPasswort))).ToArray();
        return await Task.WhenAll(versuche);
    }

    public async Task<Anmeldeseite> WennEinMenschDieAnmeldeseiteOeffnetAsync()
    {
        return await _anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");
    }

    public async Task<bool> ProtokollEnthaeltBinnenSekundenAsync(Func<Protokollzeile, bool> gesucht, int sekunden)
    {
        return await _anmelden.ProtokollEnthaeltBinnenSekundenAsync(gesucht, sekunden);
    }

    public IReadOnlyList<Protokollzeile> Konsolenprotokoll()
    {
        return _anmelden.Konsolenprotokoll();
    }

    public IReadOnlyList<string> Konsolenausgabe()
    {
        return _anmelden.Konsolenausgabe();
    }

    public static int WartezeitAus(Apiantwort antwort)
    {
        var treffer = WartezeitImRumpf().Match(antwort.Inhalt);
        if (!treffer.Success)
        {
            throw new InvalidOperationException($"Keine Wartezeit in der Antwort {antwort.Status}: {antwort.Inhalt}");
        }

        return int.Parse(treffer.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    // Die Regel (R00011): gesperrt bis 30 s nach dem fünften Fehlversuch, gemeldet in ganzen Sekunden, aufgerundet, mindestens 1.
    // Gebucht und abgefragt wird je irgendwann innerhalb der Fenster, die Abfrage nie vor dem Sperrbeginn; die Spanne gilt für jeden Namen,
    // wie lange die Schritte unter Last auch dauern. Der Uhrenabgleich deckt die getrennten Uhren von Test und Server.
    public static IResolveConstraint WartezeitNachDerErstenSperre(Anfragefenster sperrbeginn, Anfragefenster abfrage)
    {
        var erste = TimeSpan.FromSeconds(ErsteWartezeitInSekunden);
        var laengsterAbstand = abfrage.Beantwortet - sperrbeginn.Gesendet + Uhrenabgleich;
        var kuerzesterAbstand = TimeSpan.Zero;
        var abfrageLagSpuerbarNachDemSperrbeginn = abfrage.Gesendet - sperrbeginn.Beantwortet > Uhrenabgleich;
        if (abfrageLagSpuerbarNachDemSperrbeginn)
        {
            kuerzesterAbstand = abfrage.Gesendet - sperrbeginn.Beantwortet - Uhrenabgleich;
        }

        return Is.InRange(GanzeSekunden(erste - laengsterAbstand), GanzeSekunden(erste - kuerzesterAbstand));
    }

    public static string OhneDatumUndZahl(Apiantwort antwort)
    {
        var koepfe = antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date: ", StringComparison.Ordinal));
        var text = $"{antwort.Status}|{antwort.Inhalt}|{string.Join(";", koepfe)}";
        return Zahlen().Replace(text, "N");
    }

    private static void StelleFehlversuchSicher(Apiantwort antwort, string anmeldename, int versuch)
    {
        if (antwort.Status != 401)
        {
            throw new InvalidOperationException($"Fehlversuch {versuch} von {anmeldename} antwortete {antwort.Status}: {antwort.Inhalt}");
        }
    }

    private static int GanzeSekunden(TimeSpan rest)
    {
        var aufgerundet = (int)Math.Ceiling(rest.TotalSeconds);
        return Math.Max(1, aufgerundet);
    }

    public async ValueTask DisposeAsync()
    {
        await _anmelden.DisposeAsync();
    }

    [GeneratedRegex("\"wartezeitSekunden\":(\\d+)")]
    private static partial Regex WartezeitImRumpf();

    [GeneratedRegex("(?<=wartezeitSekunden\":|retry-after: )\\d+")]
    private static partial Regex Zahlen();
}
