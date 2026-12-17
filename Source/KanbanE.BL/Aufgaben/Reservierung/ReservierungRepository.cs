using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Einziger Schreiber von dbo.AufgabeReservierung (A00154, ADR-0099): der Wettlauf zweier Instanzen steht in der Anweisung, nie im Lesen-dann-Schreiben.
// „Jetzt“ ist immer der Parameter @Jetzt aus dem TimeProvider. Der Beginn läuft nur vorwärts: eine Verlängerung mit älterem „Jetzt“ (zwei Anfragen derselben Instanz, Zeitpunkt vor der Transaktion genommen) lässt den später bestätigten Ablauf stehen.
// Vertrag für „Ziehen“ (VersucheAsync je Kandidat) und die Archivierung (LoeseAsync).
internal sealed class ReservierungRepository
{
    private const string Schluesselname = "PK_AufgabeReservierung";

    private static readonly string Uebernimm = $"""
        DECLARE @Alt TABLE (BenutzerId INT NOT NULL, PersonId INT NOT NULL, Instanz NVARCHAR(64) NOT NULL, WarLebend BIT NOT NULL);

        UPDATE r
           SET BenutzerId = @BenutzerId,
               PersonId = @PersonId,
               Instanz = @Instanz,
               Beginn = CASE
                            WHEN r.Beginn > @Jetzt
                            THEN r.Beginn
                            ELSE @Jetzt
                        END
        OUTPUT deleted.BenutzerId, deleted.PersonId, deleted.Instanz,
               CASE
                   WHEN {Reservierungssicht.GeloeschteLebend}
                   THEN 1
                   ELSE 0
               END
          INTO @Alt
          FROM dbo.AufgabeReservierung r
         WHERE r.AufgabeId = @AufgabeId
           AND (
                   (r.BenutzerId = @BenutzerId AND r.Instanz = @Instanz)
                   OR NOT ({Reservierungssicht.Lebend})
               );

        SELECT BenutzerId, PersonId, Instanz, WarLebend
          FROM @Alt;
        """;

    private const string FuegeEinWennFrei = """
        INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
             SELECT @AufgabeId, @BenutzerId, @PersonId, @Instanz, @Jetzt
              WHERE NOT EXISTS
                    (
                        SELECT 1
                          FROM dbo.AufgabeReservierung WITH (UPDLOCK, HOLDLOCK)
                         WHERE AufgabeId = @AufgabeId
                    );
        """;

    private const string LiesGesperrt = """
        SELECT p.Art, r.BenutzerId, r.PersonId, r.Instanz, r.Beginn
          FROM dbo.Person p
          LEFT JOIN dbo.AufgabeReservierung r WITH (UPDLOCK, HOLDLOCK) ON r.AufgabeId = @AufgabeId
         WHERE p.Id = @PersonId;
        """;

    private const string Loese = """
        DELETE
          FROM dbo.AufgabeReservierung
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string LiesBildZeile = """
        SELECT p.Kuerzel, p.Name, r.Instanz, r.Beginn
          FROM dbo.AufgabeReservierung r
          JOIN dbo.Person              p ON p.Id = r.PersonId
         WHERE r.AufgabeId = @AufgabeId;
        """;

    private readonly Reservierungshaken _haken;
    private readonly string _einfuegung;

    public ReservierungRepository()
        : this(Reservierungshaken.Keine, FuegeEinWennFrei) { }

    internal ReservierungRepository(Reservierungshaken haken)
        : this(haken, FuegeEinWennFrei) { }

    internal ReservierungRepository(Reservierungshaken haken, string einfuegung)
    {
        _haken = haken;
        _einfuegung = einfuegung;
    }

    internal static string EinfuegungOhneBedingung { get; } = """
        INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
             VALUES (@AufgabeId, @BenutzerId, @PersonId, @Instanz, @Jetzt);
        """;

    public async Task<Versuchsergebnis> VersucheAsync(SqlTransaktion tx, Guid aufgabeId, Reservierungshalter halter, int personId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@AufgabeId", aufgabeId), new("@BenutzerId", halter.BenutzerId), new("@PersonId", personId), new("@Instanz", halter.Instanz), new("@Jetzt", jetzt)
        ];
        if (_haken.VorDemVersuch is not null)
        {
            await _haken.VorDemVersuch(ct);
        }

        var uebernommen = await tx.LiesAsync(Uebernimm, parameter, LiesAlteZeile, ct);
        var hatEigeneOderAbgelaufeneZeileGetroffen = uebernommen.Count == 1;
        if (hatEigeneOderAbgelaufeneZeileGetroffen)
        {
            return Ausgang(uebernommen[0]);
        }

        if (_haken.NachDemUpdate is not null)
        {
            await _haken.NachDemUpdate(ct);
        }

        return await FuegeEinAsync(tx, parameter, ct);
    }

    public async Task<Freigabelage> LiesGesperrtAsync(SqlTransaktion tx, Guid aufgabeId, int handelndePersonId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", aufgabeId), new("@PersonId", handelndePersonId)];
        var zeilen = await tx.LiesAsync(LiesGesperrt, parameter, LiesGesperrteZeile, ct);
        return zeilen.Single();
    }

    public async Task<bool> LoeseAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var geloescht = await tx.FuehreAusAsync(Loese, [new("@AufgabeId", aufgabeId)], ct);
        return geloescht == 1;
    }

    public async Task<Reservierungsbild> LiesBildAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var bilder = await tx.LiesAsync(LiesBildZeile, [new("@AufgabeId", aufgabeId)], LiesBild, ct);
        return bilder.Single();
    }

    private async Task<Versuchsergebnis> FuegeEinAsync(SqlTransaktion tx, Abfrageparameter[] parameter, CancellationToken ct)
    {
        try
        {
            var eingefuegt = await tx.FuehreAusAsync(_einfuegung, parameter, ct);
            if (eingefuegt == 1)
            {
                return new Versuchsergebnis.Neu();
            }

            return new Versuchsergebnis.Vergeben();
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, Schluesselname))
        {
            return new Versuchsergebnis.Vergeben();
        }
    }

    private static Versuchsergebnis Ausgang(AlteZeile alt)
    {
        if (alt.WarLebend)
        {
            return new Versuchsergebnis.Verlaengert();
        }

        return new Versuchsergebnis.Uebernommen(alt.Halter, alt.PersonId);
    }

    private static AlteZeile LiesAlteZeile(SqlDataReader leser) =>
        new(new Reservierungshalter(leser.GetInt32(0), leser.GetString(2)), leser.GetInt32(1), leser.GetBoolean(3));

    private static Freigabelage LiesGesperrteZeile(SqlDataReader leser)
    {
        var art = (Personenart)leser.GetByte(0);
        var gibtEsEineZeile = !leser.IsDBNull(1);
        if (!gibtEsEineZeile)
        {
            return new Freigabelage(null, art);
        }

        var zeile = new Reservierungszeile(new Reservierungshalter(leser.GetInt32(1), leser.GetString(3)), leser.GetInt32(2), leser.GetFieldValue<DateTimeOffset>(4));
        return new Freigabelage(zeile, art);
    }

    private static Reservierungsbild LiesBild(SqlDataReader leser)
    {
        var beginn = leser.GetFieldValue<DateTimeOffset>(3);
        return new Reservierungsbild(new Reservierungsperson(leser.GetString(0), leser.GetString(1)), leser.GetString(2), beginn, Reservierungsfrist.LaeuftAb(beginn));
    }

    private sealed record AlteZeile(Reservierungshalter Halter, int PersonId, bool WarLebend);
}

internal sealed record Freigabelage(Reservierungszeile? Zeile, Personenart HandelndeArt);
