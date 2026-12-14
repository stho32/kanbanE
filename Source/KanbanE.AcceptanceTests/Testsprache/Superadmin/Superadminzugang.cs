using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Superadmin;

// Die Antwort eines Wegs, soweit die Abtastung sie vergleicht (R00137, Angriffsmatrix I0093 „Gleich wie mi“): Status und benannter Fehler.
internal sealed record Antwortbild(int Status, string Fehler)
{
    public static Antwortbild Von(Apiantwort antwort) => new(antwort.Status, EingeladenerSchreibtNie.Fehlercode(antwort));

    public bool IstGelungen => Status is >= 200 and < 300 || (Status == 409 && Fehler.Length > 0);

    public override string ToString() => $"{Status} {Fehler}".Trim();
}

// `sa` ist der Superadmin ohne eine einzige BoardRecht-Zeile, mit Sitzung und mit eigenem Key (R00137, Angriffsmatrix I0093, Kontrolle K2). Die Welt ist die des
// Eingeladenen aus I0089: mi verwaltet die Boards, jb ist nur eingeladen.
internal sealed class Superadminzugang(Eingeladenenwelt welt)
{
    private const string Anmeldename = "superadmin";
    private string _bearer = "";

    public string Sitzung => welt.Welt.Superadmin;

    public string Bearer => _bearer;

    public Eingeladenenwelt Welt => welt;

    // Legt den Key an und prüft die Vorbedingung K2: keine Rechtezeile für `sa`.
    public async Task<Superadminzugang> BereiteAsync()
    {
        var key = await new ApiKeyApi(welt.Instanz).LegeAnAsync("sa-key", Sitzung);
        Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
        _bearer = $"Bearer {BenutzerAnlegen.TextfeldAus(key, "schluessel")}";
        await PruefeOhneRechtezeileAsync();
        return this;
    }

    public async Task PruefeOhneRechtezeileAsync()
    {
        var id = await Datenbankleser.BenutzerIdAsync(welt.Verbindung, Anmeldename);
        var zeilen = await Datenbankleser.LiesIntAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {id};");
        Assert.That(zeilen, Is.Zero, "Vorbedingung K2: der Superadmin hat keine BoardRecht-Zeile — sonst misst die Abtastung das Recht einer Zeile statt des Durchgriffs");
    }

    public Task<Apiantwort> MitSitzungAsync(string methode, string pfad, string? koerper) => welt.RufeAsync(methode, pfad, koerper, Sitzung, null);

    public Task<Apiantwort> MitKeyAsync(string methode, string pfad, string? koerper) => welt.RufeAsync(methode, pfad, koerper, null, Bearer);

    public Task<int> BenutzerIdAsync() => Datenbankleser.BenutzerIdAsync(welt.Verbindung, Anmeldename);

    // Die laufende Nummer des jüngsten Ereignisses; alles danach hat der Aufruf geschrieben.
    public Task<int> EreignismarkeAsync() => Datenbankleser.LiesIntAsync(welt.Verbindung, """
        SELECT CAST(ISNULL(MAX(n.Nr), 0) AS INT)
          FROM (SELECT Nr FROM dbo.BoardEreignis UNION ALL SELECT Nr FROM dbo.AufgabeEreignis) n;
        """);

    // Die Handelnden (BenutzerId) aller Ereignisse nach der Marke, Board- und Aufgabenereignisse.
    public async Task<IReadOnlyList<int>> HandelndeSeitAsync(int marke)
    {
        var texte = await Datenbankleser.LiesTexteAsync(welt.Verbindung, $"""
            SELECT CAST(e.BenutzerId AS NVARCHAR(20))
              FROM (SELECT Nr, BenutzerId FROM dbo.BoardEreignis UNION ALL SELECT Nr, BenutzerId FROM dbo.AufgabeEreignis) e
             WHERE e.Nr > {marke}
             ORDER BY e.Nr;
            """);
        return texte.Select(int.Parse).ToList();
    }

    public static async Task FuehreAusAsync(string verbindung, string sql)
    {
        await using var sqlverbindung = new SqlConnection(verbindung);
        await sqlverbindung.OpenAsync();
        await using var befehl = sqlverbindung.CreateCommand();
        befehl.CommandText = sql;
        await befehl.ExecuteNonQueryAsync();
    }
}
