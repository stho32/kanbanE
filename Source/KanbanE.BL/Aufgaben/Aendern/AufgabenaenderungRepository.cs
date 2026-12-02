using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aendern;

// Einziger Schreiber von Beschreibung und Stand einer Aufgabe. Die Zeile der Aufgabe bleibt ab dem ersten Lesen gesperrt;
// Sichtbarkeit und Recht liest die Transaktion danach (Prüfen-dann-Handeln unter Sperre). Beide Lesungen laufen immer,
// damit eine unbekannte und eine unsichtbare Aufgabe gleich viel kosten.
internal sealed class AufgabenaenderungRepository(string verbindung)
{
    private const string Meldungsart = "aufgabe.geaendert";

    private const string SperreAufgabe = """
        SELECT a.Version, ISNULL(b.Text, N'')
          FROM dbo.Aufgabe                  a WITH (UPDLOCK, HOLDLOCK)
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
         WHERE a.Id = @AufgabeId;
        """;

    private const string SchreibeStand = """
        UPDATE dbo.Aufgabe
           SET Version = Version + 1,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @AufgabeId
           AND Version = @Version;
        """;

    private const string EntferneBeschreibung = """
        DELETE
          FROM dbo.AufgabeBeschreibung
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string SchreibeBeschreibung = """
        UPDATE dbo.AufgabeBeschreibung
           SET Text = @Text
         WHERE AufgabeId = @AufgabeId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
                 VALUES (@AufgabeId, @Text);
        """;

    private const string LiesBoardsDerAufgabe = """
        SELECT p.BoardId
          FROM dbo.Platz p
          JOIN dbo.Board b ON b.Id = p.BoardId
         WHERE p.AufgabeId = @AufgabeId
           AND b.GeloeschtAm IS NULL
         ORDER BY p.BoardId;
        """;

    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Aufgabenschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Beschreibung? beschreibung,
        int? version, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, beschreibung, version, jetzt, ct), ct), ct);

    private async Task<Aufgabenschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        Beschreibung? beschreibung, int? version, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] schluessel = [new("@AufgabeId", kennung.Wert)];
        var gespeichert = (await tx.LiesAsync(SperreAufgabe, schluessel, leser => new GespeicherterStand(leser.GetInt32(0), leser.GetString(1)), ct))
            .SingleOrDefault();
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var ausgang = Entscheide(benutzer, gespeichert, plaetze, beschreibung, version);
        if (ausgang != Schreibausgang.Geschrieben)
        {
            return Aufgabenschreibung.Ohne(ausgang);
        }

        await SchreibeStandUndTextAsync(tx, benutzer, kennung, beschreibung!, gespeichert!.Version, jetzt, ct);
        var nummer = await _ereignisse.AufgabeBeschreibungAnhaengenAsync(tx, kennung.Wert, benutzer, beschreibung!.Text, jetzt, ct);
        var boards = await tx.LiesAsync(LiesBoardsDerAufgabe, schluessel, leser => leser.GetInt32(0), ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Aufgabenschreibung(Schreibausgang.Geschrieben, new Meldungsliste(meldungen));
    }

    // Reihenfolge nach E1 der Angriffsmatrix I0102: Sichtbarkeit vor Recht vor Stand vor Gleichheit.
    private static Schreibausgang Entscheide(AngemeldeterBenutzer benutzer, GespeicherterStand? gespeichert, SichtbarePlaetze plaetze,
        Beschreibung? beschreibung, int? version)
    {
        var siehtKeinBoardDerAufgabe = plaetze.Platzanzahl == 0 && !benutzer.IstSuperadmin;
        if (gespeichert is null || siehtKeinBoardDerAufgabe)
        {
            return Schreibausgang.NichtGefunden;
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Schreibausgang.OhneBearbeitungsrecht;
        }

        var istVeraltet = version is int gelesen && gelesen != gespeichert.Version;
        if (istVeraltet)
        {
            return Schreibausgang.Veraltet;
        }

        var bleibtGleich = beschreibung is null || string.Equals(beschreibung.Text, gespeichert.Text, StringComparison.Ordinal);
        if (bleibtGleich)
        {
            return Schreibausgang.Unveraendert;
        }

        return Schreibausgang.Geschrieben;
    }

    private static async Task SchreibeStandUndTextAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        Beschreibung beschreibung, int gelesenerStand, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] stand =
        [
            new("@AufgabeId", kennung.Wert), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@Version", gelesenerStand)
        ];
        var geschrieben = await tx.FuehreAusAsync(SchreibeStand, stand, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException("Der gesperrte Stand der Aufgabe hat sich unter der Sperre verändert.");
        }

        var istLeer = beschreibung.Text.Length == 0;
        if (istLeer)
        {
            await tx.FuehreAusAsync(EntferneBeschreibung, [new("@AufgabeId", kennung.Wert)], ct);
            return;
        }

        await tx.FuehreAusAsync(SchreibeBeschreibung, [new("@AufgabeId", kennung.Wert), new("@Text", beschreibung.Text)], ct);
    }

    private sealed record GespeicherterStand(int Version, string Text);
}
