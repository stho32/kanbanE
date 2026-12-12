using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Klassenvorgabe;

public sealed class KlassenRepository
{
    private const int MaximaleAnzahl = 50;
    private const string LiesKlassen = """
        SELECT k.Schluessel, v.Bezeichnung, v.Farbe
          FROM dbo.Klassenvorgabe v
          JOIN dbo.Klasse         k ON k.Id = v.KlasseId
         ORDER BY v.Position;
        """;
    private const string ZaehleKlassenFuerAnlage = """
        SELECT COUNT(*)
          FROM dbo.Klassenvorgabe WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Klassenvorgabe));
        """;
    // Ein Schlüssel, der schon einmal in der Vorgabe stand, bekommt seine Identität zurück (ADR-0048 Festlegung 5); steht er noch
    // in der Vorgabe, scheitert das zweite Einfügen am Primärschlüssel der Vorgabe (2627).
    private const string FuegeEin = """
        IF NOT EXISTS
           (
               SELECT 1
                 FROM dbo.Klasse WITH (UPDLOCK, HOLDLOCK)
                WHERE Schluessel = @Schluessel
           )
            INSERT INTO dbo.Klasse (Schluessel)
                 VALUES (@Schluessel);

        INSERT INTO dbo.Klassenvorgabe (KlasseId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT k.Id, @Bezeichnung, @Farbe, @GeaendertAm, @BenutzerId
               FROM dbo.Klasse k
              WHERE k.Schluessel = @Schluessel;
        """;
    private const string Aendere = """
        UPDATE v
           SET Bezeichnung = @Bezeichnung, Farbe = @Farbe, GeaendertAm = @GeaendertAm,
               GeaendertVonBenutzerId = @BenutzerId
          FROM dbo.Klassenvorgabe v
          JOIN dbo.Klasse         k ON k.Id = v.KlasseId
         WHERE k.Schluessel = @Schluessel;
        """;
    // Nur die Vorgabe verliert den Eintrag; die Identität bleibt, damit Aufgaben und Verlauf auf sie zeigen können.
    private const string Entferne = """
        DELETE v
          FROM dbo.Klassenvorgabe v
          JOIN dbo.Klasse         k ON k.Id = v.KlasseId
         WHERE k.Schluessel = @Schluessel;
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

    // Die wirksamen Listen der Boards in der Reihenfolge der Liste (der eine Baustein, ADR-0082 Entscheidung 3); ein unbekanntes Board folgt der Vorgabe.
    internal async Task<IReadOnlyList<WirksameListe>> LiesWirksameAsync(IReadOnlyList<int> boards, CancellationToken ct = default) =>
        await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung => WirksameKlassen.LiesAsync(verbindung, boards, ct), ct);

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
