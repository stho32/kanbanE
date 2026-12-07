using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben;

// Einziger Schreiber von dbo.Aufgabe, dbo.AufgabeZustaendige, dbo.AufgabeBeschreibung, dbo.AufgabeLabel und dbo.AufgabeHerkunft.
internal sealed class AufgabenRepository
{
    private const string FuegeAufgabeEin = """
        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Id, @Titel, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    // Je Zuständigem eine Anweisung: ein INSERT ... SELECT aus OPENJSON prüft den Fremdschlüssel per Durchsuchen von PK_Aufgabe
    // und stößt dabei auf die unbestätigten Aufgaben gleichzeitiger Anlegen (Verklemmung, Probe mit 20 gleichzeitigen).
    private const string FuegeZustaendigeEin = """
        INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
             VALUES (@Id, @PersonId);
        """;

    // Unter der Sperre der Aufgabe: alle Schreiber ihrer Zuständigen warten aufeinander, Zählen und Einfügen sind eins (Angriffsmatrix I0106 S2–S4).
    private const string ZaehleZustaendige = """
        SELECT COUNT(*),
               ISNULL(SUM(CASE WHEN PersonId = @PersonId THEN 1 ELSE 0 END), 0)
          FROM dbo.AufgabeZustaendige
         WHERE AufgabeId = @AufgabeId;
        """;

    // „unverändert“ entscheidet die Zahl der gelöschten Zeilen, keine Vorab-Suche (S1).
    private const string EntferneZustaendige = """
        DELETE
          FROM dbo.AufgabeZustaendige
         WHERE AufgabeId = @AufgabeId
           AND PersonId = @PersonId;
        """;

    // Die Zeile der Aufgabe bleibt bis zum Ende der Transaktion gesperrt (Prüfen-dann-Handeln unter Sperre, A00099).
    private const string SperreStand = """
        SELECT a.Version, ISNULL(b.Text, N''), a.Titel, a.KlasseId, k.Schluessel, a.Faellig
          FROM dbo.Aufgabe                  a WITH (UPDLOCK, HOLDLOCK)
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
          LEFT JOIN dbo.Klasse              k ON k.Id = a.KlasseId
         WHERE a.Id = @AufgabeId;
        """;

    private const string LiesLabels = """
        SELECT Label, Faltschluessel
          FROM dbo.AufgabeLabel
         WHERE AufgabeId = @AufgabeId
         ORDER BY Position;
        """;

    // Nur die geänderten Spalten stehen im SET (Angriffsmatrix I0101 P1); die Teile sind Konstanten, die Werte Parameter.
    private const string SchreibeStandAnfang = """
        UPDATE dbo.Aufgabe
           SET Version = Version + 1,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
        """;
    private const string SetzeTitel = """
        ,
               Titel = @Titel
        """;
    private const string SetzeKlasse = """
        ,
               KlasseId = @KlasseId
        """;
    private const string SetzeFaelligkeit = """
        ,
               Faellig = @Faellig
        """;
    private const string SchreibeStandEnde = """

         WHERE Id = @AufgabeId
           AND Version = @Version;
        """;

    // Erst alle Labels der Aufgabe löschen, dann die neue Liste einfügen: ein Wechsel nur der Schreibung trifft so nie auf den
    // noch stehenden alten Faltschlüssel (Angriffsmatrix I0101 LA5).
    private const string EntferneLabels = """
        DELETE
          FROM dbo.AufgabeLabel
         WHERE AufgabeId = @AufgabeId;
        """;
    private const string FuegeLabelEin = """
        INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
             VALUES (@AufgabeId, @Position, @Label, @Faltschluessel);
        """;

    // Die Labels einer neuen Aufgabe in einer Anweisung (höchstens 20, die Form hängt nur von ihrer Zahl ab, alle Werte sind Parameter): VALUES statt OPENJSON, damit
    // der Fremdschlüssel je Zeile per Suchen auf PK_Aufgabe geprüft wird und nicht durch Durchsuchen an unbestätigten Aufgaben gleichzeitiger Anlegen hängt.
    private const string FuegeLabelsEin = """
        INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
        VALUES
        """;

    private const string EntferneBeschreibung = """
        DELETE
          FROM dbo.AufgabeBeschreibung
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string ErsetzeBeschreibung = """
        UPDATE dbo.AufgabeBeschreibung
           SET Text = @Text
         WHERE AufgabeId = @AufgabeId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
                 VALUES (@AufgabeId, @Text);
        """;

    // Unter der Sperre der Aufgabe: alle Schreiber ihrer Herkunft warten aufeinander, Zählen und Einfügen sind eins (S2, S4).
    private const string ZaehleHerkunft = """
        SELECT COUNT(*),
               ISNULL(SUM(CASE WHEN AnwendungId = @AnwendungId AND Verweis = @Verweis THEN 1 ELSE 0 END), 0)
          FROM dbo.AufgabeHerkunft
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string FuegeHerkunftEin = """
        INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
             VALUES (@AufgabeId, @AnwendungId, @Verweis);
        """;

    // Verweis ist BIN2: entfernt wird genau das Element; „unverändert“ entscheidet die Zahl der gelöschten Zeilen (E7).
    private const string EntferneHerkunft = """
        DELETE
          FROM dbo.AufgabeHerkunft
         WHERE AufgabeId = @AufgabeId
           AND AnwendungId = @AnwendungId
           AND Verweis = @Verweis;
        """;

    // Beim Ausgliedern: die neue Aufgabe bleibt in Stand 1, darum setzt dies die Klasse ohne den Stand zu erhöhen.
    private const string SetzeKlasseOhneStand = """
        UPDATE dbo.Aufgabe
           SET KlasseId = @KlasseId
         WHERE Id = @AufgabeId;
        """;

    private const string TrageNummerEin = """
        UPDATE dbo.Aufgabe
           SET NummernkreisId = @KreisId,
               Nummer = @Nummer
         WHERE Id = @Id;
        """;

    public async Task EinfuegenAsync(SqlTransaktion transaktion, Guid id, string titel, IReadOnlyList<int> zustaendigePersonIds, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] aufgabe = [new("@Id", id), new("@Titel", titel), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)];
        await transaktion.FuehreAusAsync(FuegeAufgabeEin, aufgabe, ct);
        foreach (var personId in zustaendigePersonIds)
        {
            Abfrageparameter[] zustaendige = [new("@Id", id), new("@PersonId", personId)];
            await transaktion.FuehreAusAsync(FuegeZustaendigeEin, zustaendige, ct);
        }
    }

    // Die übernommenen Felder einer neuen Aufgabe (ADR-0056 Festlegung 6): Klasse, Labels und bei Überlänge die Beschreibung; der Stand bleibt 1.
    public async Task SchreibeUebernahmeAsync(SqlTransaktion transaktion, Guid id, int? klasseId, Labelliste labels, string? beschreibung, CancellationToken ct)
    {
        if (klasseId is int klasse)
        {
            await transaktion.FuehreAusAsync(SetzeKlasseOhneStand, [new("@AufgabeId", id), new("@KlasseId", klasse)], ct);
        }

        var hatLabels = labels.Labelanzahl > 0;
        if (hatLabels)
        {
            await FuegeLabelsEinAsync(transaktion, id, labels, ct);
        }

        if (beschreibung is not null)
        {
            await SchreibeBeschreibungAsync(transaktion, id, beschreibung, ct);
        }
    }

    private static async Task FuegeLabelsEinAsync(SqlTransaktion transaktion, Guid id, Labelliste labels, CancellationToken ct)
    {
        var zeilen = new List<string>(labels.Labelanzahl);
        var parameter = new List<Abfrageparameter> { new("@AufgabeId", id) };
        for (var position = 0; position < labels.Labelanzahl; position++)
        {
            var label = labels[position];
            zeilen.Add($"(@AufgabeId, @Position{position}, @Label{position}, @Faltschluessel{position})");
            parameter.Add(new($"@Position{position}", (byte)(position + 1)));
            parameter.Add(new($"@Label{position}", label.Text));
            parameter.Add(new($"@Faltschluessel{position}", label.Faltschluessel));
        }

        await transaktion.FuehreAusAsync(FuegeLabelsEin + string.Join(",\n", zeilen) + ";", parameter, ct);
    }

    public async Task NummerEintragenAsync(SqlTransaktion transaktion, Guid id, int kreisId, long nummer, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", id), new("@KreisId", kreisId), new("@Nummer", nummer)];
        await transaktion.FuehreAusAsync(TrageNummerEin, parameter, ct);
    }

    public async Task<GesperrterAufgabenstand?> SperreStandAsync(SqlTransaktion transaktion, Guid id, CancellationToken ct)
    {
        var staende = await transaktion.LiesAsync(SperreStand, [new("@AufgabeId", id)], LiesStand, ct);
        return staende.SingleOrDefault();
    }

    public async Task<Labelliste> LiesLabelsAsync(SqlTransaktion transaktion, Guid id, CancellationToken ct)
    {
        var labels = await transaktion.LiesAsync(LiesLabels, [new("@AufgabeId", id)], leser => new Aufgabenlabel(leser.GetString(0), leser.GetString(1)), ct);
        return new Labelliste(labels);
    }

    // Ein Stand mehr für alle Felder zusammen; eine leere Beschreibung entfernt ihre Zeile.
    public async Task SchreibeFelderAsync(SqlTransaktion transaktion, Guid id, Feldaenderungen aenderungen, int gelesenerStand, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        await SchreibeStandUndSpaltenAsync(transaktion, id, aenderungen, gelesenerStand, benutzerId, jetzt, ct);
        if (aenderungen.Labels is { } labels)
        {
            await ErsetzeLabelsAsync(transaktion, id, labels.Neu, ct);
        }

        if (aenderungen.Beschreibung is { } beschreibung)
        {
            await SchreibeBeschreibungAsync(transaktion, id, beschreibung.Text, ct);
        }
    }

    private static async Task SchreibeStandUndSpaltenAsync(SqlTransaktion transaktion, Guid id, Feldaenderungen aenderungen, int gelesenerStand,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var sql = SchreibeStandAnfang;
        var parameter = new List<Abfrageparameter>
        {
            new("@AufgabeId", id), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId), new("@Version", gelesenerStand)
        };
        if (aenderungen.Titel is { } titel)
        {
            sql += SetzeTitel;
            parameter.Add(new("@Titel", titel.Neu));
        }

        if (aenderungen.Klasse is { } klasse)
        {
            sql += SetzeKlasse;
            parameter.Add(new("@KlasseId", OderDbNull(klasse.Neu)));
        }

        if (aenderungen.Faellig is { } faellig)
        {
            sql += SetzeFaelligkeit;
            parameter.Add(new("@Faellig", OderDbNull(faellig.Neu)));
        }

        var geschrieben = await transaktion.FuehreAusAsync(sql + SchreibeStandEnde, parameter, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException("Der gesperrte Stand der Aufgabe hat sich unter der Sperre verändert.");
        }
    }

    private static async Task ErsetzeLabelsAsync(SqlTransaktion transaktion, Guid id, Labelliste labels, CancellationToken ct)
    {
        await transaktion.FuehreAusAsync(EntferneLabels, [new("@AufgabeId", id)], ct);
        for (var position = 0; position < labels.Labelanzahl; position++)
        {
            var label = labels[position];
            Abfrageparameter[] zeile =
            [
                new("@AufgabeId", id), new("@Position", (byte)(position + 1)), new("@Label", label.Text), new("@Faltschluessel", label.Faltschluessel)
            ];
            await transaktion.FuehreAusAsync(FuegeLabelEin, zeile, ct);
        }
    }

    private static async Task SchreibeBeschreibungAsync(SqlTransaktion transaktion, Guid id, string text, CancellationToken ct)
    {
        var istLeer = text.Length == 0;
        if (istLeer)
        {
            await transaktion.FuehreAusAsync(EntferneBeschreibung, [new("@AufgabeId", id)], ct);
            return;
        }

        await transaktion.FuehreAusAsync(ErsetzeBeschreibung, [new("@AufgabeId", id), new("@Text", text)], ct);
    }

    private static GesperrterAufgabenstand LiesStand(SqlDataReader leser)
    {
        int? klasseId = null;
        string? klassenschluessel = null;
        var hatKlasse = !leser.IsDBNull(3);
        if (hatKlasse)
        {
            klasseId = leser.GetInt32(3);
            klassenschluessel = leser.GetString(4);
        }

        DateOnly? faellig = null;
        var hatFaelligkeit = !leser.IsDBNull(5);
        if (hatFaelligkeit)
        {
            faellig = leser.GetFieldValue<DateOnly>(5);
        }

        return new GesperrterAufgabenstand(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), klasseId, klassenschluessel, faellig);
    }

    private static object OderDbNull<T>(T? wert) where T : struct
    {
        if (wert is T vorhanden)
        {
            return vorhanden;
        }

        return DBNull.Value;
    }

    public async Task ErhoeheStandAsync(SqlTransaktion transaktion, Guid id, int gelesenerStand, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] stand = [new("@AufgabeId", id), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId), new("@Version", gelesenerStand)];
        var geschrieben = await transaktion.FuehreAusAsync(SchreibeStandAnfang + SchreibeStandEnde, stand, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException("Der gesperrte Stand der Aufgabe hat sich unter der Sperre verändert.");
        }
    }

    public async Task<Herkunftsbestand> ZaehleHerkunftAsync(SqlTransaktion transaktion, Guid id, int anwendungId, string verweis, CancellationToken ct)
    {
        var bestaende = await transaktion.LiesAsync(ZaehleHerkunft, HerkunftParameter(id, anwendungId, verweis),
            leser => new Herkunftsbestand(leser.GetInt32(0), leser.GetInt32(1) > 0), ct);
        return bestaende.Single();
    }

    public async Task FuegeHerkunftEinAsync(SqlTransaktion transaktion, Guid id, int anwendungId, string verweis, CancellationToken ct)
    {
        await transaktion.FuehreAusAsync(FuegeHerkunftEin, HerkunftParameter(id, anwendungId, verweis), ct);
    }

    public async Task<bool> EntferneHerkunftAsync(SqlTransaktion transaktion, Guid id, int anwendungId, string verweis, CancellationToken ct)
    {
        var entfernt = await transaktion.FuehreAusAsync(EntferneHerkunft, HerkunftParameter(id, anwendungId, verweis), ct);
        return entfernt > 0;
    }

    public async Task<Zustaendigenbestand> ZaehleZustaendigeAsync(SqlTransaktion transaktion, Guid id, int personId, CancellationToken ct)
    {
        var bestaende = await transaktion.LiesAsync(ZaehleZustaendige, ZustaendigeParameter(id, personId),
            leser => new Zustaendigenbestand(leser.GetInt32(0), leser.GetInt32(1) > 0), ct);
        return bestaende.Single();
    }

    public async Task FuegeZustaendigeEinAsync(SqlTransaktion transaktion, Guid id, int personId, CancellationToken ct)
    {
        await transaktion.FuehreAusAsync(FuegeZustaendigeEin, [new("@Id", id), new("@PersonId", personId)], ct);
    }

    public async Task<bool> EntferneZustaendigeAsync(SqlTransaktion transaktion, Guid id, int personId, CancellationToken ct)
    {
        var entfernt = await transaktion.FuehreAusAsync(EntferneZustaendige, ZustaendigeParameter(id, personId), ct);
        return entfernt > 0;
    }

    private static Abfrageparameter[] ZustaendigeParameter(Guid id, int personId) => [new("@AufgabeId", id), new("@PersonId", personId)];

    private static Abfrageparameter[] HerkunftParameter(Guid id, int anwendungId, string verweis) =>
        [new("@AufgabeId", id), new("@AnwendungId", anwendungId), new("@Verweis", verweis)];
}

internal sealed record GesperrterAufgabenstand(int Version, string Text, string Titel, int? KlasseId, string? Klassenschluessel, DateOnly? Faellig);

internal sealed record Herkunftsbestand(int Anzahl, bool IstVorhanden);

internal sealed record Zustaendigenbestand(int Anzahl, bool IstGetragen);
