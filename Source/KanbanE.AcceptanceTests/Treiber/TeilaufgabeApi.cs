using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Teilaufgabenwege (R00051): POST /api/aufgaben/{guid}/teilaufgaben und PATCH …/teilaufgaben/{id}; roh über die TLS-Verbindung für
// Pfade, Methoden und Körper, die HttpClient zusammenfasst (Angriffsmatrix I0104 „L2 roh“).
internal sealed class TeilaufgabeApi(Testinstanz instanz)
{
    public static string Weg(string kennung) => $"/api/aufgaben/{kennung}/teilaufgaben";

    public static string Weg(string kennung, string teilaufgabe) => $"/api/aufgaben/{kennung}/teilaufgaben/{teilaufgabe}";

    public Task<Apiantwort> LegeAnAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg(kennung), koerper, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> AendereAsync(string? cookie, string kennung, string teilaufgabe, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Weg(kennung, teilaufgabe), koerper, inhaltstyp, cookie, herkunft, Autorisierung: autorisierung,
            KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public static string EntfernenWeg(string kennung) => $"/api/aufgaben/{kennung}/teilaufgaben/entfernen";

    public static string WiederherstellenWeg(string kennung) => $"/api/aufgaben/{kennung}/teilaufgaben/wiederherstellen";

    // DELETE …/teilaufgaben/{id}[?version=n]: kein Körper; die Abfrage steht roh in `abfrage` (mit führendem „?“), damit auch Fehlformen gesendet werden können.
    public Task<Apiantwort> EntferneAsync(string? cookie, string kennung, string teilaufgabe, string abfrage = "", string? autorisierung = null, string? herkunft = null,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Weg(kennung, teilaufgabe) + abfrage, Cookie: cookie, Herkunft: herkunft, Autorisierung: autorisierung,
            KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> EntferneMengeAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, EntfernenWeg(kennung), koerper, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> StelleWiederHerAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, WiederherstellenWeg(kennung), koerper, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public static string AusgliedernWeg(string kennung, string teilaufgabe) => $"/api/aufgaben/{kennung}/teilaufgaben/{teilaufgabe}/ausgliedern";

    // POST …/teilaufgaben/{id}/ausgliedern (I0229): der Körper steht roh in `koerper`, damit auch Fehlformen und Grenzen gesendet werden können.
    public Task<Apiantwort> GliedereAusAsync(string? cookie, string kennung, string teilaufgabe, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, AusgliedernWeg(kennung, teilaufgabe), koerper, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Rohantwort> RufeRohAsync(string methode, string? cookie, string ziel, IReadOnlyList<string>? kopfzeilen = null, string? rumpf = null)
    {
        var zeilen = new List<string>(kopfzeilen ?? []);
        if (cookie is not null)
        {
            zeilen.Add("Cookie: " + cookie);
        }

        return instanz.SendeRohMitMethodeAsync(methode, ziel, zeilen, rumpf);
    }

    public Task<string?> KuendigeKoerperAnAsync(string cookie, string ziel, int inhaltslaenge, string methode) =>
        instanz.SendeNurKopfAsync(ziel, cookie, inhaltslaenge, methode);

    public Task<string?> SendeUnendlichenChunkAsync(string cookie, string ziel, int laenge, string methode) =>
        instanz.SendeOffenenChunkAsync(ziel, cookie, new string(' ', laenge), methode);
}
