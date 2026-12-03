using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Signale;

public sealed class SignalRepository
{
    private const int MaximaleAnzahl = 50;
    private const string LiesSignale = """
        SELECT s.Schluessel, e.Bezeichnung, e.Farbe
          FROM dbo.Signaleinrichtung e
          JOIN dbo.Signal            s ON s.Id = e.SignalId
         ORDER BY e.Position;
        """;

    private const string LiesEingerichteteId = """
        SELECT s.Id
          FROM dbo.Signal            s
          JOIN dbo.Signaleinrichtung e ON e.SignalId = s.Id
         WHERE s.Schluessel = @Schluessel;
        """;

    private const string LiesId = """
        SELECT Id
          FROM dbo.Signal
         WHERE Schluessel = @Schluessel;
        """;

    // Die Obergrenze zählt Einrichtungen, nicht Identitäten (Angriffsmatrix I0110 M6); die Bereichssperre hält jeden weiteren Anleger
    // bis zum Ende der Transaktion auf, darum gibt es zwischen „Identität suchen“ und „anlegen“ keinen zweiten Schreiber (M7).
    private const string ZaehleSignaleFuerAnlage = """
        SELECT COUNT(*)
          FROM dbo.Signaleinrichtung WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Signaleinrichtung));
        """;

    // Identität einmal je Schlüssel, nie gelöscht: ein entfernter Schlüssel bekommt beim Wiederanlegen dieselbe (PO #110).
    private const string FuegeEin = """
        DECLARE @SignalId INT = (SELECT Id FROM dbo.Signal WHERE Schluessel = @Schluessel);

             IF @SignalId IS NULL
          BEGIN
                INSERT INTO dbo.Signal (Schluessel)
                     VALUES (@Schluessel);

                SET @SignalId = SCOPE_IDENTITY();
            END;

        INSERT INTO dbo.Signaleinrichtung (SignalId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@SignalId, @Bezeichnung, @Farbe, @GeaendertAm, @BenutzerId);
        """;

    // Ändern belebt keine entfernte Einrichtung wieder (M5): kein Upsert.
    private const string Aendere = """
        UPDATE e
           SET Bezeichnung = @Bezeichnung, Farbe = @Farbe, GeaendertAm = @GeaendertAm,
               GeaendertVonBenutzerId = @BenutzerId
          FROM dbo.Signaleinrichtung e
          JOIN dbo.Signal            s ON s.Id = e.SignalId
         WHERE s.Schluessel = @Schluessel;
        """;

    // Entfernen löscht nur die Einrichtung; Aufgaben, die das Signal tragen, bleiben unverändert (PO #22).
    private const string Entferne = """
        DELETE e
          FROM dbo.Signaleinrichtung e
          JOIN dbo.Signal            s ON s.Id = e.SignalId
         WHERE s.Schluessel = @Schluessel;
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly Func<CancellationToken, Task>? _nachDemZaehlen;
    private readonly SqlZugriff _zugriff = new();

    public SignalRepository(string verbindungszeichenfolge) : this(verbindungszeichenfolge, null) { }

    internal SignalRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? nachDemZaehlen)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
        _nachDemZaehlen = nachDemZaehlen;
    }

    internal async Task<IReadOnlyList<Signal>> LiesAsync(CancellationToken ct = default) =>
        await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesSignale, [], leser => new Signal(leser.GetString(0), leser.GetString(1), leser.GetString(2)), ct), ct);

    internal Task<int?> EingerichteteIdAsync(string schluessel, CancellationToken ct) => LiesIdAsync(LiesEingerichteteId, schluessel, ct);

    internal Task<int?> IdAsync(string schluessel, CancellationToken ct) => LiesIdAsync(LiesId, schluessel, ct);

    private async Task<int?> LiesIdAsync(string sql, string schluessel, CancellationToken ct)
    {
        var ids = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(sql, [new("@Schluessel", schluessel)], leser => (int?)leser.GetInt32(0), ct), ct);
        return ids.SingleOrDefault();
    }

    internal async Task<SignalAusgang> AnlegenAsync(Signal signal, int benutzerId, DateTimeOffset jetzt, CancellationToken ct = default)
    {
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegeUnterSperreAnAsync(transaktion, ParameterFuer(signal, benutzerId, jetzt), ct), ct), ct);
        }
        catch (SqlException fehler) when (fehler.Number == 2627)
        {
            return SignalAusgang.SchluesselVergeben;
        }
        catch (SqlException fehler) when (IstBezeichnungVergeben(fehler))
        {
            return SignalAusgang.BezeichnungVergeben;
        }
    }

    private async Task<SignalAusgang> LegeUnterSperreAnAsync(SqlTransaktion transaktion,
        IReadOnlyCollection<Abfrageparameter> parameter, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(ZaehleSignaleFuerAnlage, [], leser => leser.GetInt32(0), ct);
        var istObergrenzeErreicht = anzahl.Single() >= MaximaleAnzahl;
        if (istObergrenzeErreicht)
        {
            return SignalAusgang.ZuViele;
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        await transaktion.FuehreAusAsync(FuegeEin, parameter, ct);
        return SignalAusgang.Erfolg;
    }

    internal async Task<SignalAusgang> AendernAsync(Signal signal, int benutzerId, DateTimeOffset jetzt, CancellationToken ct = default)
    {
        try
        {
            var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.FuehreAusAsync(Aendere, ParameterFuer(signal, benutzerId, jetzt), ct), ct);
            return AusgangDerAenderung(zeilen);
        }
        catch (SqlException fehler) when (IstBezeichnungVergeben(fehler))
        {
            return SignalAusgang.BezeichnungVergeben;
        }
    }

    internal async Task<SignalAusgang> EntfernenAsync(string schluessel, CancellationToken ct = default)
    {
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.FuehreAusAsync(Entferne, [new("@Schluessel", schluessel)], ct), ct);
        return AusgangDerAenderung(zeilen);
    }

    private static SignalAusgang AusgangDerAenderung(int zeilen)
    {
        if (zeilen == 0)
        {
            return SignalAusgang.Unbekannt;
        }

        return SignalAusgang.Erfolg;
    }

    private static bool IstBezeichnungVergeben(SqlException fehler) =>
        fehler.Number == 2601 ||
        (fehler.Number == 547 && fehler.Message.Contains("CK_Signaleinrichtung_BezeichnungNichtFaellig", StringComparison.Ordinal));

    private static Abfrageparameter[] ParameterFuer(Signal signal, int benutzerId, DateTimeOffset jetzt) =>
        [new("@Schluessel", signal.Schluessel), new("@Bezeichnung", signal.Bezeichnung), new("@Farbe", signal.Farbe),
            new("@GeaendertAm", jetzt), new("@BenutzerId", benutzerId)];
}
