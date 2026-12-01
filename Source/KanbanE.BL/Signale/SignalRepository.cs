using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Signale;

public sealed class SignalRepository
{
    private const int MaximaleAnzahl = 50;
    private const string LiesSignale = """
        SELECT Schluessel, Bezeichnung, Farbe
          FROM dbo.Signal
         ORDER BY Position;
        """;
    private const string ZaehleSignaleFuerAnlage = """
        SELECT COUNT(*)
          FROM dbo.Signal WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Signal));
        """;
    private const string FuegeEin = """
        INSERT INTO dbo.Signal (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Schluessel, @Bezeichnung, @Farbe, @GeaendertAm, @BenutzerId);
        """;
    private const string Aendere = """
        UPDATE dbo.Signal
           SET Bezeichnung = @Bezeichnung, Farbe = @Farbe, GeaendertAm = @GeaendertAm,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Schluessel = @Schluessel;
        """;
    private const string Entferne = """
        DELETE
          FROM dbo.Signal
         WHERE Schluessel = @Schluessel;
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
        (fehler.Number == 547 && fehler.Message.Contains("CK_Signal_BezeichnungNichtFaellig", StringComparison.Ordinal));

    private static Abfrageparameter[] ParameterFuer(Signal signal, int benutzerId, DateTimeOffset jetzt) =>
        [new("@Schluessel", signal.Schluessel), new("@Bezeichnung", signal.Bezeichnung), new("@Farbe", signal.Farbe),
            new("@GeaendertAm", jetzt), new("@BenutzerId", benutzerId)];
}
