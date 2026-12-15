using System.Text.Json;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Personen;

internal sealed record Personennachschlagtreffer(string Kuerzel, int PersonId, string Name, bool IstStillgelegt);

public sealed partial class PersonenRepository
{
    private const int Obergrenze = 1000;
    private const string SchluesselDesKuerzels = "UQ_Person_Kuerzel";
    private const string ZaehleUnterAnlagesperre = """
        SELECT COUNT(*)
          FROM dbo.Person WITH (UPDLOCK, HOLDLOCK);
        """;

    // Der Auslöser des Kürzelregisters verbietet OUTPUT ohne INTO auf dbo.Person.
    private const string LegePersonAn = """
        DECLARE @Angelegt TABLE (Id INT NOT NULL);

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
        OUTPUT inserted.Id INTO @Angelegt
             VALUES (@Kuerzel, @Name, @Art, @AngelegtAm, @AngelegtVonBenutzerId);

        SELECT Id
          FROM @Angelegt;
        """;

    // Die Sperre auf den Schlüsselbereich hält ein gleichzeitiges Vergeben desselben Kürzels bis zum Ende der Transaktion an.
    private const string SperreUndZaehleVergebeneKuerzel = """
        SELECT COUNT(*)
          FROM dbo.Kuerzelregister WITH (UPDLOCK, HOLDLOCK)
         WHERE Kuerzel             = @Kuerzel
           AND DATALENGTH(Kuerzel) = DATALENGTH(@Kuerzel);
        """;

    private const string ZaehleVergebeneKuerzel = """
        SELECT COUNT(*)
          FROM dbo.Kuerzelregister
         WHERE Kuerzel             = @Kuerzel
           AND DATALENGTH(Kuerzel) = DATALENGTH(@Kuerzel);
        """;

    private const string LegeNochAktiveStill = """
        UPDATE dbo.Person
           SET StillgelegtAm = @StillgelegtAm
         WHERE Id            = @Id
           AND StillgelegtAm IS NULL;
        """;

    // Kürzel bestehen nur aus Kleinbuchstaben und Ziffern; der Binärvergleich unterscheidet Groß- und Kleinschreibung.
    // SQL Server füllt beim Vergleich mit Leerzeichen auf, auch unter BIN2: erst die gleiche Länge macht „mi “ zu einem fremden Kürzel.
    // HOLDLOCK hält die gelesenen Personen bis zum Ende der Transaktion: unter RCSI sieht ein Lesen ohne Sperre ein Stilllegen nicht,
    // das zwischen Auflösung und Schreiben der Zuständigkeit committet (Angriffsmatrix I0134 W1). Das Stilllegen wartet stattdessen.
    private const string LiesPersonenZuKuerzeln = """
        SELECT CAST(j.[key] AS INT), p.Id,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END AS Stillgelegt
          FROM OPENJSON(@Kuerzel) j
          JOIN dbo.Person         p WITH (HOLDLOCK) ON p.Kuerzel COLLATE Latin1_General_100_BIN2 = j.value COLLATE Latin1_General_100_BIN2
                                                   AND DATALENGTH(p.Kuerzel) = DATALENGTH(j.value);
        """;

    // Das Nachschlagen der Schnelleingabe (I0095): alle genannten Kürzel in einer Abfrage, mit Namen; wer die Anlage vorbereitet, hält die gelesenen Personen mit HOLDLOCK
    // bis zum Commit (ein Stilllegen wartet), die Vorschau liest ohne Sperre. Kürzel nicht gefunden, kommen nicht zurück.
    private const string NachschlagMitSperre = """
        SELECT p.Kuerzel, p.Id, p.Name,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END AS Stillgelegt
          FROM OPENJSON(@Kuerzel) j
          JOIN dbo.Person         p WITH (HOLDLOCK) ON p.Kuerzel COLLATE Latin1_General_100_BIN2 = j.value COLLATE Latin1_General_100_BIN2
                                                   AND DATALENGTH(p.Kuerzel) = DATALENGTH(j.value);
        """;

    private const string NachschlagOhneSperre = """
        SELECT p.Kuerzel, p.Id, p.Name,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END AS Stillgelegt
          FROM OPENJSON(@Kuerzel) j
          JOIN dbo.Person         p ON p.Kuerzel COLLATE Latin1_General_100_BIN2 = j.value COLLATE Latin1_General_100_BIN2
                                   AND DATALENGTH(p.Kuerzel) = DATALENGTH(j.value);
        """;

    internal async Task<IReadOnlyList<Personennachschlagtreffer>> SchlageNachAsync(SqlTransaktion transaktion, IReadOnlyList<string> kuerzel, bool sperren, CancellationToken ct)
    {
        var hatKandidaten = kuerzel.Count > 0;
        if (!hatKandidaten)
        {
            return [];
        }

        var sql = NachschlagOhneSperre;
        if (sperren)
        {
            sql = NachschlagMitSperre;
        }

        Abfrageparameter[] parameter = [new("@Kuerzel", JsonSerializer.Serialize(kuerzel))];
        return await transaktion.LiesAsync(sql, parameter,
            leser => new Personennachschlagtreffer(leser.GetString(0), leser.GetInt32(1), leser.GetString(2), leser.GetInt32(3) == 1), ct);
    }

    // Die einzige Auflösung Kürzel → Person: Zuständigkeiten und Ereignis verwenden dieselben Ids.
    internal async Task<Kuerzelaufloesung> LoeseKuerzelAufAsync(SqlTransaktion transaktion, IReadOnlyList<string> kuerzel, CancellationToken ct)
    {
        if (kuerzel.Count == 0)
        {
            return new Kuerzelaufloesung([], [], []);
        }

        Abfrageparameter[] parameter = [new("@Kuerzel", JsonSerializer.Serialize(kuerzel))];
        var treffer = await transaktion.LiesAsync(LiesPersonenZuKuerzeln, parameter,
            leser => (Stelle: leser.GetInt32(0), PersonId: leser.GetInt32(1), IstStillgelegt: leser.GetInt32(2) == 1), ct);
        var trefferJeStelle = treffer.ToDictionary(eintrag => eintrag.Stelle);
        var personIds = new List<int>();
        var unbekannte = new List<string>();
        var stillgelegte = new List<string>();
        for (var stelle = 0; stelle < kuerzel.Count; stelle++)
        {
            var istBekannt = trefferJeStelle.TryGetValue(stelle, out var person);
            if (!istBekannt)
            {
                unbekannte.Add(kuerzel[stelle]);
                continue;
            }

            personIds.Add(person.PersonId);
            if (person.IstStillgelegt)
            {
                stillgelegte.Add(kuerzel[stelle]);
            }
        }

        return new Kuerzelaufloesung(personIds, unbekannte, stillgelegte);
    }

    // Vergeben ist jedes Kürzel, das je eine Person trug (Register, B0614): aktuell, abgelöst oder früher das eigene.
    internal async Task<bool> IstKuerzelVergebenUnterSperreAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(SperreUndZaehleVergebeneKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        return anzahl.Single() > 0;
    }

    // Nur lesend, ohne Sperre: für Vorprüfungen, die nichts schreiben (Folgen eines Kürzelwechsels zählen).
    internal async Task<bool> IstKuerzelVergebenAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(ZaehleVergebeneKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        return anzahl.Single() > 0;
    }

    public async Task<int> LegeAnAsync(SqlTransaktion transaktion, NeuePerson person, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter>
        {
            new("@Kuerzel", person.Kuerzel),
            new("@Name", person.Name),
            new("@Art", (byte)person.Art),
            new("@AngelegtAm", person.AngelegtAm),
            new("@AngelegtVonBenutzerId", WertOderDbNull(person.AngelegtVonBenutzerId))
        };
        var ids = await transaktion.LiesAsync(LegePersonAn, parameter, leser => leser.GetInt32(0), ct);
        return ids[0];
    }

    // Die Person bleibt lesbar (Zeiten, Zuständigkeiten, Liste); stillgelegt fehlt sie nur in der Auswahl (ADR-0043, I0134).
    public async Task<bool> StilllegenAsync(SqlTransaktion transaktion, int personId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", personId), new("@StillgelegtAm", zeitpunkt)];
        var stillgelegt = await transaktion.FuehreAusAsync(LegeNochAktiveStill, parameter, ct);
        return stillgelegt == 1;
    }

    internal async Task<(Personenspeicherung Ausgang, int? Id)> LegeUnterObergrenzeAnAsync(
        SqlTransaktion transaktion, NeuePerson person, CancellationToken ct)
    {
        var hatPlatz = await HatPlatzUnterAnlagesperreAsync(transaktion, ct);
        if (!hatPlatz)
        {
            return (Personenspeicherung.ZuViele, null);
        }

        var istVergeben = await IstKuerzelVergebenUnterSperreAsync(transaktion, person.Kuerzel, ct);
        if (istVergeben)
        {
            return (Personenspeicherung.KuerzelVergeben, null);
        }

        try
        {
            var id = await LegeAnAsync(transaktion, person, ct);
            return (Personenspeicherung.Angelegt, id);
        }
        catch (SqlException fehler) when (SqlEindeutigkeitsverletzung.NenntSchluessel(fehler.Number, fehler.Message, SchluesselDesKuerzels))
        {
            return (Personenspeicherung.KuerzelVergeben, null);
        }
        catch (SqlException fehler) when (Kuerzelverletzung.LiegtVor(fehler.Number, fehler.Message))
        {
            // Die Verletzung im Auslöser des Registers hat die Transaktion schon beendet; gemeldet wird außerhalb.
            throw new SchluesselBereitsVergebenException(fehler);
        }
    }

    // Anlegen und Kürzelwechsel nehmen dieselbe Sperre zuerst: ohne gemeinsame Reihenfolge verklemmen sich Personenindex und Register.
    internal Task SperreAnlagenAsync(SqlTransaktion transaktion, CancellationToken ct) =>
        transaktion.LiesAsync(ZaehleUnterAnlagesperre, [], leser => leser.GetInt32(0), ct);

    internal async Task<bool> HatPlatzUnterAnlagesperreAsync(SqlTransaktion transaktion, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(ZaehleUnterAnlagesperre, [], leser => leser.GetInt32(0), ct);
        return anzahl.Single() < Obergrenze;
    }

    private static object WertOderDbNull(int? benutzerId)
    {
        if (benutzerId is int handelnder)
        {
            return handelnder;
        }

        return DBNull.Value;
    }
}
