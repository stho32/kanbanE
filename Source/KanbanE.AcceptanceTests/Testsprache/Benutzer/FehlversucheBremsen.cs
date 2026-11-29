using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed partial class FehlversucheBremsen : IAsyncDisposable
{
    public const string Superadmin = "superadmin";
    public const string FalschesPasswort = "mi-passwort-0816";

    private readonly AnmeldenUndAbmelden _anmelden;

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
            if (antwort.Status != 401)
            {
                throw new InvalidOperationException($"Fehlversuch {versuch} von {anmeldename} antwortete {antwort.Status}: {antwort.Inhalt}");
            }
        }
    }

    public async Task<Apiantwort> WennSichEinClientAnmeldetAsync(string anmeldename, string passwort)
    {
        return await _anmelden.WennSichEinClientAnmeldetAsync(anmeldename, passwort);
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

    public static string OhneDatumUndZahl(Apiantwort antwort)
    {
        var koepfe = antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date: ", StringComparison.Ordinal));
        var text = $"{antwort.Status}|{antwort.Inhalt}|{string.Join(";", koepfe)}";
        return Zahlen().Replace(text, "N");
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
