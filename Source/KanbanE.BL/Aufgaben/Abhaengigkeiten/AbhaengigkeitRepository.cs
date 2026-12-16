using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Einziger Schreiber von dbo.AufgabeBraucht, dbo.AufgabeVerwandt und der Wächterzeile dbo.AbhaengigkeitSperre (ADR-0120 Entscheidung 3 und N2, A00179, Architekturtest). Die Prüfung und das Schreiben
// laufen als EIN T-SQL-Stapel in der Transaktion des Aufrufers: das Schloss (UPDLOCK auf der Wächterzeile, Frist `LOCK_TIMEOUT`), beide Aufgaben bestehen noch, Wiederholung („schon so“), Obergrenzen,
// nur beim Setzen von braucht der Kreis als Schleife je Ebene mit der Besucht-Menge in einer Tabellenvariablen (Deckel als Parameter), Einfügen oder Löschen. Zwischen Prüfung und Einfügen gibt es keine
// Lücke und keine Rundreise; der Stapel nimmt nie eine Sperre auf dbo.Aufgabe (N6). Die Reihenfolge der Abweisungen ist Obergrenzen, dann Kreis, dann Deckel (Matrix Z42).
// Die Reihenfolge der ungerichteten Kante bestimmt die Anweisung (CASE WHEN @A < @B), nie .NET (uniqueidentifier ordnet SQL Server nach der letzten Gruppe zuerst).
// Historie und Meldungen schreiben die Aufrufer danach in derselben Transaktion bzw. nach dem Commit.
internal sealed class AbhaengigkeitRepository(int sperrfristInMillisekunden = AbhaengigkeitRepository.Sperrfrist, int befehlsfristInSekunden = AbhaengigkeitRepository.Befehlsfrist)
{
    public const int Sperrfrist = 5000;
    public const int Befehlsfrist = 10;
    private const int SperrfristueberschrittenFehler = 1222;
    private const int BefehlsfristueberschrittenFehler = -2;

    // Spalten des Ergebnisses: Ausgang, Besucht, Ebenen, Kanten. Parameter: @Art (0 braucht, 1 verwandt), @Richtung (0 setzen, 1 entfernen), @A (Aufgabe im Pfad), @B (Gegenstück), die Obergrenzen
    // und die Deckel. XACT_ABORT: ein fehlgeschlagenes Schloss beendet den Stapel und nimmt die Transaktion zurück, es gibt kein Weiterlaufen ohne Schloss.
    private static readonly string Stapel = $$"""
        SET XACT_ABORT ON;
        SET LOCK_TIMEOUT __SPERRFRIST__;
        DECLARE @Schloss INT;
        SELECT @Schloss = s.Id
          FROM dbo.AbhaengigkeitSperre s WITH (UPDLOCK, HOLDLOCK)
         WHERE s.Id = 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Aufgabe WHERE Id = @A) OR NOT EXISTS (SELECT 1 FROM dbo.Aufgabe WHERE Id = @B)
        BEGIN
            SELECT {{(int)Stapelausgang.NichtGefunden}}, 0, 0, 0;
            RETURN;
        END;

        IF @Art = 0 AND @Richtung = 1
        BEGIN
            DELETE FROM dbo.AufgabeBraucht WHERE AufgabeId = @A AND VorgaengerId = @B;
            SELECT CASE WHEN @@ROWCOUNT = 0 THEN {{(int)Stapelausgang.Unveraendert}} ELSE {{(int)Stapelausgang.Entfernt}} END, 0, 0, 0;
            RETURN;
        END;

        DECLARE @Niedrig UNIQUEIDENTIFIER = CASE WHEN @A < @B THEN @A ELSE @B END;
        DECLARE @Hoch UNIQUEIDENTIFIER = CASE WHEN @A < @B THEN @B ELSE @A END;

        IF @Art = 1 AND @Richtung = 1
        BEGIN
            DELETE FROM dbo.AufgabeVerwandt WHERE NiedrigId = @Niedrig AND HochId = @Hoch;
            SELECT CASE WHEN @@ROWCOUNT = 0 THEN {{(int)Stapelausgang.Unveraendert}} ELSE {{(int)Stapelausgang.Entfernt}} END, 0, 0, 0;
            RETURN;
        END;

        IF @Art = 0
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.AufgabeBraucht WHERE AufgabeId = @A AND VorgaengerId = @B)
            BEGIN
                SELECT {{(int)Stapelausgang.Unveraendert}}, 0, 0, 0;
                RETURN;
            END;

            IF (SELECT COUNT(*) FROM dbo.AufgabeBraucht WHERE AufgabeId = @A) >= @HoechstensVorgaenger
            BEGIN
                SELECT {{(int)Stapelausgang.ZuViele}}, 0, 0, 0;
                RETURN;
            END;

            IF (SELECT COUNT(*) FROM dbo.AufgabeBraucht WHERE VorgaengerId = @B) >= @HoechstensNachfolger
            BEGIN
                SELECT {{(int)Stapelausgang.ZielVoll}}, 0, 0, 0;
                RETURN;
            END;

            DECLARE @Besuchte TABLE (Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
            DECLARE @Ebene TABLE (Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
            DECLARE @Roh TABLE (Id UNIQUEIDENTIFIER NOT NULL);
            DECLARE @Neu TABLE (Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
            DECLARE @Besucht INT = 0, @Tiefe INT = 0, @Kanten INT = 0, @Befund INT = 0, @Anzahl INT = 0;
            INSERT INTO @Besuchte (Id) VALUES (@B);
            INSERT INTO @Ebene (Id) VALUES (@B);

            WHILE @Befund = 0
            BEGIN
                SET @Tiefe += 1;
                DELETE FROM @Roh;
                INSERT INTO @Roh (Id)
                     SELECT ab.VorgaengerId
                       FROM @Ebene e
                       JOIN dbo.AufgabeBraucht ab ON ab.AufgabeId = e.Id;
                SET @Kanten += @@ROWCOUNT;
                DELETE FROM @Neu;
                INSERT INTO @Neu (Id)
                     SELECT DISTINCT r.Id
                       FROM @Roh r
                      WHERE NOT EXISTS (SELECT 1 FROM @Besuchte v WHERE v.Id = r.Id);
                SET @Anzahl = (SELECT COUNT(*) FROM @Neu);

                IF @Anzahl = 0
                BEGIN
                    SET @Tiefe -= 1;
                    SET @Befund = 1;
                END
                ELSE
                BEGIN
                    SET @Besucht += @Anzahl;
                    IF @Besucht > @HoechsteBesuchte OR @Tiefe > @HoechsteEbenen
                        SET @Befund = 3;
                    ELSE IF EXISTS (SELECT 1 FROM @Neu WHERE Id = @A)
                        SET @Befund = 2;
                    ELSE
                    BEGIN
                        INSERT INTO @Besuchte (Id) SELECT Id FROM @Neu;
                        DELETE FROM @Ebene;
                        INSERT INTO @Ebene (Id) SELECT Id FROM @Neu;
                    END;
                END;
            END;

            IF @Befund = 2
            BEGIN
                SELECT {{(int)Stapelausgang.Kreis}}, @Besucht, @Tiefe, @Kanten;
                RETURN;
            END;

            IF @Befund = 3
            BEGIN
                SELECT {{(int)Stapelausgang.ZuVerzweigt}}, @Besucht, @Tiefe, @Kanten;
                RETURN;
            END;

            INSERT INTO dbo.AufgabeBraucht (AufgabeId, VorgaengerId) VALUES (@A, @B);
            SELECT {{(int)Stapelausgang.Gesetzt}}, @Besucht, @Tiefe, @Kanten;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM dbo.AufgabeVerwandt WHERE NiedrigId = @Niedrig AND HochId = @Hoch)
        BEGIN
            SELECT {{(int)Stapelausgang.Unveraendert}}, 0, 0, 0;
            RETURN;
        END;

        IF (SELECT COUNT(*) FROM dbo.AufgabeVerwandt WHERE NiedrigId = @A) + (SELECT COUNT(*) FROM dbo.AufgabeVerwandt WHERE HochId = @A) >= @HoechstensVerwandte
        BEGIN
            SELECT {{(int)Stapelausgang.ZuViele}}, 0, 0, 0;
            RETURN;
        END;

        IF (SELECT COUNT(*) FROM dbo.AufgabeVerwandt WHERE NiedrigId = @B) + (SELECT COUNT(*) FROM dbo.AufgabeVerwandt WHERE HochId = @B) >= @HoechstensVerwandte
        BEGIN
            SELECT {{(int)Stapelausgang.ZielVoll}}, 0, 0, 0;
            RETURN;
        END;

        INSERT INTO dbo.AufgabeVerwandt (NiedrigId, HochId) VALUES (@Niedrig, @Hoch);
        SELECT {{(int)Stapelausgang.Gesetzt}}, 0, 0, 0;
        """;

    // Beide Richtungen beider Tabellen; liefert die Gegenstücke, deren Meldung das Löschen der Aufgabe braucht (Haken für I0112).
    private const string LoeseAlle = """
        DECLARE @Gegenstuecke TABLE (Id UNIQUEIDENTIFIER NOT NULL);
        DELETE FROM dbo.AufgabeBraucht OUTPUT deleted.VorgaengerId INTO @Gegenstuecke WHERE AufgabeId = @AufgabeId;
        DELETE FROM dbo.AufgabeBraucht OUTPUT deleted.AufgabeId INTO @Gegenstuecke WHERE VorgaengerId = @AufgabeId;
        DELETE FROM dbo.AufgabeVerwandt OUTPUT deleted.HochId INTO @Gegenstuecke WHERE NiedrigId = @AufgabeId;
        DELETE FROM dbo.AufgabeVerwandt OUTPUT deleted.NiedrigId INTO @Gegenstuecke WHERE HochId = @AufgabeId;
        SELECT DISTINCT Id FROM @Gegenstuecke;
        """;

    private readonly string _stapel = Stapel.Replace("__SPERRFRIST__", sperrfristInMillisekunden.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);

    public async Task<Stapelergebnis> SchreibeAsync(SqlTransaktion transaktion, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung, Guid aufgabe, Guid gegenstueck,
        int hoechsteBesuchte, int hoechsteEbenen, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Art", (int)art), new("@Richtung", (int)richtung), new("@A", aufgabe), new("@B", gegenstueck),
            new("@HoechstensVorgaenger", Abhaengigkeitsgrenzen.HoechstensVorgaenger), new("@HoechstensNachfolger", Abhaengigkeitsgrenzen.HoechstensNachfolger),
            new("@HoechstensVerwandte", Abhaengigkeitsgrenzen.HoechstensVerwandte),
            new("@HoechsteBesuchte", hoechsteBesuchte), new("@HoechsteEbenen", hoechsteEbenen)
        ];
        try
        {
            var ergebnisse = await transaktion.LiesAsync(_stapel, parameter, leser => new Stapelergebnis((Stapelausgang)leser.GetInt32(0), leser.GetInt32(1), leser.GetInt32(2), leser.GetInt32(3)),
                ct, befehlsfristInSekunden);
            return ergebnisse.Single();
        }
        catch (SqlException fehler) when (fehler.Number is SperrfristueberschrittenFehler or BefehlsfristueberschrittenFehler)
        {
            throw new AbhaengigkeitenBeschaeftigtException(fehler);
        }
    }

    public async Task<IReadOnlyList<Guid>> LoeseAlleAsync(SqlTransaktion transaktion, Guid aufgabeId, CancellationToken ct) =>
        await transaktion.LiesAsync(LoeseAlle, [new("@AufgabeId", aufgabeId)], leser => leser.GetGuid(0), ct);
}
