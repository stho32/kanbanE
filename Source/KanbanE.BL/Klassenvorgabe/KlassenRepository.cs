using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Klassenvorgabe;

public sealed class KlassenRepository
{
    private const int MaximaleAnzahl = 50;
    private const string LiesKlassen = """
        SELECT Schluessel, Bezeichnung, Farbe
          FROM dbo.Klassenvorgabe
         ORDER BY Position;
        """;
    private const string ZaehleKlassenFuerAnlage = """
        SELECT COUNT(*)
          FROM dbo.Klassenvorgabe WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Klassenvorgabe));
        """;
    private const string FuegeEin = """
        INSERT INTO dbo.Klassenvorgabe (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Schluessel, @Bezeichnung, @Farbe, @GeaendertAm, @BenutzerId);
        """;
    private const string Aendere = """
        UPDATE dbo.Klassenvorgabe
           SET Bezeichnung = @Bezeichnung, Farbe = @Farbe, GeaendertAm = @GeaendertAm,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Schluessel = @Schluessel;
        """;
    private const string Entferne = """
        DELETE
          FROM dbo.Klassenvorgabe
         WHERE Schluessel = @Schluessel;
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly Func<CancellationToken, Task>? _nachDemZaehlen;
    private readonly SqlZugriff _zugriff = new();

    public KlassenRepository(string verbindungszeichenfolge) : this(verbindungszeichenfolge, null) { }

    internal KlassenRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? nachDemZaehlen)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
        _nachDemZaehlen = nachDemZaehlen;
    }

    internal async Task<IReadOnlyList<Klasse>> LiesAsync(CancellationToken ct = default) =>
        await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesKlassen, [], LiesKlasse, ct), ct);

    internal async Task<Klassenausgang> AnlegenAsync(Klasse klasse, int benutzerId, DateTimeOffset jetzt, CancellationToken ct = default)
    {
        var parameter = ParameterFuer(klasse, benutzerId, jetzt);
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegeUnterSperreAnAsync(transaktion, parameter, ct), ct), ct);
        }
        catch (SqlException fehler) when (fehler.Number == 2627)
        {
            return Klassenausgang.SchluesselVergeben;
        }
        catch (SqlException fehler) when (fehler.Number == 2601)
        {
            return Klassenausgang.BezeichnungVergeben;
        }
    }

    internal async Task<Klassenausgang> AendernAsync(Klasse klasse, int benutzerId, DateTimeOffset jetzt, CancellationToken ct = default)
    {
        var parameter = ParameterFuer(klasse, benutzerId, jetzt);
        try
        {
            var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.FuehreAusAsync(Aendere, parameter, ct), ct);
            return AusgangDerAenderung(zeilen);
        }
        catch (SqlException fehler) when (fehler.Number == 2601)
        {
            return Klassenausgang.BezeichnungVergeben;
        }
    }

    internal async Task<Klassenausgang> EntfernenAsync(string schluessel, CancellationToken ct = default)
    {
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.FuehreAusAsync(Entferne, [new("@Schluessel", schluessel)], ct), ct);
        return AusgangDerAenderung(zeilen);
    }

    private async Task<Klassenausgang> LegeUnterSperreAnAsync(SqlTransaktion transaktion,
        IReadOnlyCollection<Abfrageparameter> parameter, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(ZaehleKlassenFuerAnlage, [], leser => leser.GetInt32(0), ct);
        var istObergrenzeErreicht = anzahl.Single() >= MaximaleAnzahl;
        if (istObergrenzeErreicht)
        {
            return Klassenausgang.ZuViele;
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        await transaktion.FuehreAusAsync(FuegeEin, parameter, ct);
        return Klassenausgang.Erfolg;
    }

    private static Klassenausgang AusgangDerAenderung(int zeilen)
    {
        if (zeilen == 0)
        {
            return Klassenausgang.Unbekannt;
        }

        return Klassenausgang.Erfolg;
    }

    private static Klasse LiesKlasse(SqlDataReader leser) => new(leser.GetString(0), leser.GetString(1), leser.GetString(2));

    private static Abfrageparameter[] ParameterFuer(Klasse klasse, int benutzerId, DateTimeOffset jetzt) =>
        [new("@Schluessel", klasse.Schluessel), new("@Bezeichnung", klasse.Bezeichnung), new("@Farbe", klasse.Farbe),
            new("@GeaendertAm", jetzt), new("@BenutzerId", benutzerId)];
}

internal enum Klassenausgang { Erfolg, Unbekannt, SchluesselVergeben, BezeichnungVergeben, ZuViele }
