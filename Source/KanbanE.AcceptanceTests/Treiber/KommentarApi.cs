using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Kommentarwege (R00049): POST und GET /api/aufgaben/{guid}/kommentare; roh über die TLS-Verbindung für Methoden, Pfade und Körper,
// die HttpClient zusammenfasst (Angriffsmatrix I0105 „L2 roh“).
internal sealed class KommentarApi(Testinstanz instanz)
{
    private const string Pfadanfang = "/api/aufgaben/";

    public static string Weg(Guid aufgabe) => $"{Pfadanfang}{aufgabe}/kommentare";

    public static string Weg(string kennung) => $"{Pfadanfang}{kennung}/kommentare";

    public Task<Apiantwort> HaengeAnAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null,
        bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg(kennung), koerper, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> LiesAsync(string? cookie, string kennung, string abfrage = "", string? autorisierung = null,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Weg(kennung) + abfrage, Cookie: cookie, Autorisierung: autorisierung,
            KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Rohantwort> RufeRohAsync(string methode, string? cookie, string ziel, IReadOnlyList<string>? kopfzeilen = null, string? rumpf = null)
    {
        var zeilen = new List<string>(kopfzeilen ?? []);
        if (cookie is not null)
        {
            zeilen.Add("Cookie: " + cookie);
        }

        return instanz.SendeRohMitMethodeAsync(methode, ziel, zeilen, rumpf);
    }

    public Task<string?> KuendigeKoerperAnAsync(string cookie, Guid aufgabe, int inhaltslaenge) =>
        instanz.SendeNurKopfAsync(Weg(aufgabe), cookie, inhaltslaenge, "POST");

    public Task<string?> SendeUnendlichenChunkAsync(string cookie, Guid aufgabe, int laenge) =>
        instanz.SendeOffenenChunkAsync(Weg(aufgabe), cookie, new string(' ', laenge), "POST");
}
