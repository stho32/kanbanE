using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Klassenvorgabe;

public sealed class KlassenRepository
{
    private const int MaximaleAnzahl = 50;

    // Die Grenzen des einen Schreibortes von dbo.Klasse (ADR-0082 N2, PO #77 (5)): Grenzwerte als Konstanten, keine Konfiguration.
    internal const int MaximaleSchluessel = 1000;
    internal const int MaximaleSchluesselJeBenutzer = 100;
    internal const int MaximaleSchluesselUeberBoards = 900;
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
    // Eine Anweisung misst alles, was die Grenzen brauchen, tabellenweit unter einer Sperre (UPDLOCK, HOLDLOCK über die ganze Tabelle, vor jedem Einfügen): alle Schlüssel,
    // die über Boards eingeführten (ErstmalsVonBenutzerId gesetzt), die des Aufrufers und die Identität des gefragten Schlüssels, falls er schon bekannt ist (aus der Vorgabe,
    // von einem Board, auch einmal entfernt, ADR-0048 Festlegung 5). Die Pflege der Vorgabe lässt die Spalte NULL.
    private const string MissSchluessel = """
        SELECT COUNT(*), COUNT(ErstmalsVonBenutzerId), ISNULL(SUM(CASE WHEN ErstmalsVonBenutzerId = @BenutzerId THEN 1 ELSE 0 END), 0),
               MAX(CASE WHEN Schluessel = @Schluessel THEN Id END)
          FROM dbo.Klasse WITH (UPDLOCK, HOLDLOCK);
        """;
    private const string FuehreSchluesselEin = """
        INSERT INTO dbo.Klasse (Schluessel, ErstmalsVonBenutzerId)
             OUTPUT INSERTED.Id
             VALUES (@Schluessel, @EinfuehrerId);
        """;
    private const string FuegeInDieVorgabeEin = """
        INSERT INTO dbo.Klassenvorgabe (KlasseId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@KlasseId, @Bezeichnung, @Farbe, @GeaendertAm, @BenutzerId);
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
    private readonly Func<CancellationToken, Task>? _nachDerSchluesselzaehlung;
    private readonly SqlZugriff _zugriff = new();

    public KlassenRepository(string verbindungszeichenfolge) : this(verbindungszeichenfolge, null, null) { }

    // Haken der Wettlaufproben: nach dem Zählen der Klassen der Vorgabe und nach dem Messen der Schlüssel, je vor dem Einfügen.
    internal KlassenRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? nachDemZaehlen,
        Func<CancellationToken, Task>? nachDerSchluesselzaehlung = null)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
        _nachDemZaehlen = nachDemZaehlen;
        _nachDerSchluesselzaehlung = nachDerSchluesselzaehlung;
    }

    // Der einzige Schreibort von dbo.Klasse (ADR-0082 N2): die Identität eines Schlüssels, bekannt oder neu. Ein bekannter Schlüssel kostet nichts und ändert nichts. Ein neuer wird
    // gezählt, bevor er eingefügt wird, tabellenweit unter der Sperre der Messung: höchstens 1000 Schlüssel; als Einführung über ein Board (einfuehrerBenutzerId gesetzt) zusätzlich
    // höchstens 100 je Benutzer und 900 über alle Boards, die letzten 100 der 1000 bleiben der Pflege der Vorgabe. null heißt erschöpft.
    internal async Task<int?> FuehreSchluesselEinAsync(SqlTransaktion tx, string schluessel, int? einfuehrerBenutzerId, CancellationToken ct = default)
    {
        Abfrageparameter[] messung = [new("@Schluessel", schluessel), new("@BenutzerId", einfuehrerBenutzerId ?? 0)];
        var masse = await tx.LiesAsync(MissSchluessel, messung,
            leser => (Alle: leser.GetInt32(0), UeberBoards: leser.GetInt32(1), Eigene: leser.GetInt32(2), Bekannte: leser.IsDBNull(3) ? (int?)null : leser.GetInt32(3)), ct);
        var mass = masse.Single();
        if (mass.Bekannte is int bekannte)
        {
            return bekannte;
        }

        var istInstanzGrenzeErreicht = mass.Alle >= MaximaleSchluessel;
        var istBoardGrenzeErreicht = einfuehrerBenutzerId is not null
            && (mass.UeberBoards >= MaximaleSchluesselUeberBoards || mass.Eigene >= MaximaleSchluesselJeBenutzer);
        if (istInstanzGrenzeErreicht || istBoardGrenzeErreicht)
        {
            return null;
        }

        if (_nachDerSchluesselzaehlung is not null)
        {
            await _nachDerSchluesselzaehlung(ct);
        }

        var ids = await tx.LiesAsync(FuehreSchluesselEin,
            [new("@Schluessel", schluessel), new("@EinfuehrerId", einfuehrerBenutzerId is int id ? id : DBNull.Value)], leser => leser.GetInt32(0), ct);
        return ids.Single();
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

        var schluessel = (string)parameter.Single(eintrag => eintrag.Name == "@Schluessel").Wert;
        var klasseId = await FuehreSchluesselEinAsync(transaktion, schluessel, null, ct);
        if (klasseId is not int id)
        {
            return Klassenausgang.Erschoepft;
        }

        await transaktion.FuehreAusAsync(FuegeInDieVorgabeEin, [.. parameter, new("@KlasseId", id)], ct);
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

internal enum Klassenausgang { Erfolg, Unbekannt, SchluesselVergeben, BezeichnungVergeben, ZuViele, Erschoepft }
