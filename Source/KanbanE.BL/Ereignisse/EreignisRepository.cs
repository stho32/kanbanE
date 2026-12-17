using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Ereignisse;

internal sealed class EreignisRepository
{
    private const string FuegeBoardereignisAn = """
        INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, NeuerWert)
             OUTPUT INSERTED.Nr
             VALUES (@BoardId, @Jetzt, @Jetzt, 0, @BenutzerId, @PersonId, @Art, @NeuerWert);
        """;

    // OUTPUT nur mit INTO: eine Ereignistabelle darf Trigger tragen (Fehler 334 sonst).
    private const string FuegeAufgabenereignisAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId,
                                        Art, AufgabeId, BoardId, AlterWert, NeuerWert)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@Jetzt, @Jetzt, 0, @BenutzerId, @PersonId, @Art, @AufgabeId, @BoardId, @AlterWert, @NeuerWert);

        SELECT Nr
          FROM @Geschrieben;
        """;

    // Das Anlegen trägt den fachlichen Zeitpunkt, die wahre Schreibzeit und das Kennzeichen „nachgetragen“ (ADR-0074).
    private const string FuegeAufgabeAngelegtAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId,
                                        Art, AufgabeId, BoardId, AlterWert, NeuerWert)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@Zeitpunkt, @GeschriebenAm, @Nachgetragen, @BenutzerId, @PersonId, @Art, @AufgabeId, @BoardId, @AlterWert, @NeuerWert);

        SELECT Nr
          FROM @Geschrieben;
        """;

    private const string FuegeAufgabenwechselAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId,
                                        Art, AufgabeId, BoardId, AlterWert, NeuerWert)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@Jetzt, @Jetzt, 0, @BenutzerId, @PersonId, @Art, @AufgabeId, NULL, @AlterWert, @NeuerWert);

        SELECT Nr
          FROM @Geschrieben;
        """;

    private const string FuegeRechtsaenderungAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AlterWert, NeuerWert)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@BoardId, @Jetzt, @Jetzt, 0, @BenutzerId, @PersonId, @Art, @AlterWert, @NeuerWert);

        SELECT Nr
          FROM @Geschrieben;
        """;

    private const string FuegeRechtsaenderungenAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL, BoardId INT NOT NULL);

        INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AlterWert, NeuerWert)
             OUTPUT INSERTED.Nr, INSERTED.BoardId INTO @Geschrieben
             SELECT a.BoardId, @Jetzt, @Jetzt, 0, @BenutzerId, @PersonId, @Art, a.AlterWert, a.NeuerWert
               FROM OPENJSON(@Aenderungen) WITH (BoardId   INT           '$.boardId',
                                                 AlterWert NVARCHAR(400) '$.alterWert',
                                                 NeuerWert NVARCHAR(400) '$.neuerWert') a;

        SELECT Nr, BoardId
          FROM @Geschrieben
         ORDER BY Nr;
        """;

    private const string FuegeWechselAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId,
                                       AufgabeId, BoardId, VonSpalteId, NachSpalteId)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@Zeitpunkt, @GeschriebenAm, @Nachgetragen, @BenutzerId, @PersonId, @AufgabeId, @BoardId, @VonSpalteId, @NachSpalteId);

        SELECT Nr
          FROM @Geschrieben;
        """;

    // Die Mengenform von FuegeAufgabenwechselAn: eine Zeile je Eintrag in der Reihenfolge `o`; die Nummern entstehen in dieser Reihenfolge, so bleibt die Folge der Felder je Aufgabe
    // (Titel, Klasse, Labels, Fälligkeit, Beschreibung) wie am Einzelweg.
    private const string FuegeAufgabenwechselMengeAn = """
        INSERT INTO dbo.AufgabeEreignis (Nr, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId,
                                        Art, AufgabeId, BoardId, AlterWert, NeuerWert)
             SELECT NEXT VALUE FOR dbo.EreignisNr OVER (ORDER BY j.Ord), @Jetzt, @Jetzt, 0, @BenutzerId, @PersonId,
                    j.Art, j.AufgabeId, NULL, j.AlterWert, j.NeuerWert
               FROM OPENJSON(@Zeilen) WITH (Ord       INT              '$.o',
                                            AufgabeId UNIQUEIDENTIFIER '$.a',
                                            Art       VARCHAR(64)      '$.t',
                                            AlterWert NVARCHAR(MAX)    '$.v',
                                            NeuerWert NVARCHAR(MAX)    '$.n') j;
        """;

    private const string LiesMeldungsnummern = """
        SELECT NEXT VALUE FOR dbo.EreignisNr OVER (ORDER BY CAST(j.[key] AS INT))
          FROM OPENJSON(@Zahl) j;
        """;

    private static readonly string FuegeBoardEntferntAn = $$"""
        INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId,
                                        Art, AufgabeId, BoardId, NeuerWert)
             SELECT @Jetzt, @Jetzt, 0, @BenutzerId, @PersonId, @Art, p.AufgabeId, p.BoardId,
                    JSON_MODIFY(N'{}', '$.verbleibend', rest.Anzahl)
               FROM dbo.Platz p
              CROSS APPLY
                    (
                        SELECT COUNT(*) AS Anzahl
                          FROM dbo.Platz r
                          JOIN dbo.Board b ON b.Id = r.BoardId
                         WHERE r.AufgabeId = p.AufgabeId
                           AND r.BoardId <> p.BoardId
                           AND {{Boardzustand.NichtGeloescht("b")}}
                    ) rest
              WHERE p.BoardId = @BoardId;
        """;

    private static readonly string LiesRestboardWeckrufe = $$"""
        SELECT rest.BoardId, NEXT VALUE FOR dbo.EreignisNr
          FROM
               (
                   SELECT DISTINCT r.BoardId
                     FROM dbo.Platz r
                     JOIN dbo.Board b ON b.Id = r.BoardId
                    WHERE r.BoardId <> @BoardId
                      AND {{Boardzustand.NichtGeloescht("b")}}
                      AND EXISTS
                          (
                              SELECT 1
                                FROM dbo.Platz p
                               WHERE p.BoardId = @BoardId
                                 AND p.AufgabeId = r.AufgabeId
                          )
               ) rest;
        """;

    // Der Wert hält Titel, Zuständige (Person-Ids), Board und Spalte fest, mit Schlüssel (Speicherform) nur, wenn die Karte mit `key` angelegt wurde (ADR-0100 Nr. 3);
    // die Nummer steht in der Zeile der Aufgabe (ADR-0049).
    public async Task<GeschriebenesEreignis> AufgabeAngelegtAnhaengenAsync(SqlTransaktion transaktion, Aufgabenanlage anlage,
        CancellationToken ct)
    {
        const string art = "aufgabe.angelegt";
        var wert = JsonSerializer.Serialize(new AngelegtWert(anlage.Titel, anlage.ZustaendigePersonIds, anlage.BoardId, anlage.SpalteId, anlage.Schluessel));
        Abfrageparameter[] parameter =
        [
            new("@Zeitpunkt", anlage.Zeit.Zeitpunkt), new("@GeschriebenAm", anlage.Zeit.GeschriebenAm), new("@Nachgetragen", anlage.Zeit.Nachgetragen),
            new("@BenutzerId", anlage.BenutzerId), new("@Art", art),
            new("@AufgabeId", anlage.AufgabeId), new("@BoardId", anlage.BoardId), new("@AlterWert", DBNull.Value), new("@NeuerWert", wert),
            new("@PersonId", OptionaleId(anlage.PersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabeAngelegtAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), anlage.BoardId, art, anlage.Zeit.Zeitpunkt, anlage.AufgabeId, anlage.SpalteId,
            GeschriebenAm: anlage.Zeit.GeschriebenAm);
    }

    // Die Aufgabe ohne Board (ADR-0108 Festlegung 3): dieselbe Art, aber ohne Board in der Zeile und ohne `boardId`/`spalteId` im Wert; es gibt weder Platz noch Strommeldung.
    public async Task AufgabeOhneBoardAngelegtAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer, string titel,
        IReadOnlyList<int> zustaendigePersonIds, Zeitangabe zeit, CancellationToken ct)
    {
        const string art = "aufgabe.angelegt";
        var wert = JsonSerializer.Serialize(new AngelegtOhneBoardWert(titel, zustaendigePersonIds));
        Abfrageparameter[] parameter =
        [
            new("@Zeitpunkt", zeit.Zeitpunkt), new("@GeschriebenAm", zeit.GeschriebenAm), new("@Nachgetragen", zeit.Nachgetragen),
            new("@BenutzerId", benutzer.Id), new("@Art", art),
            new("@AufgabeId", aufgabeId), new("@BoardId", DBNull.Value), new("@AlterWert", DBNull.Value), new("@NeuerWert", wert),
            new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        await transaktion.LiesAsync(FuegeAufgabeAngelegtAn, parameter, leser => leser.GetInt64(0), ct);
    }

    // Der neue Text steht vollständig in der Zeile, ohne alten Wert; Benutzer und Person per Primärschlüssel (ADR-0048 Entscheidung 7).
    public async Task<long> AufgabeBeschreibungAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        string text, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@Art", "aufgabe.beschreibung"), new("@AufgabeId", aufgabeId),
            new("@BoardId", DBNull.Value), new("@AlterWert", DBNull.Value), new("@NeuerWert", text), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    // Gesetzt steht die Herkunft im neuen Wert, entfernt im alten — je per Id der Anwendung, nie per Kürzel (ADR-0049 Festlegung 5);
    // der Verweis wird serialisiert, nie verkettet (Angriffsmatrix I0108 H1, H2).
    public async Task<long> AufgabeHerkunftAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        int anwendungId, string verweis, bool gesetzt, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        var wert = JsonSerializer.Serialize(new { anwendungId, verweis });
        object alterWert = wert;
        object neuerWert = DBNull.Value;
        if (gesetzt)
        {
            alterWert = DBNull.Value;
            neuerWert = wert;
        }

        Abfrageparameter[] parameter =
        [
            new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@Art", "aufgabe.herkunft"), new("@AufgabeId", aufgabeId),
            new("@BoardId", DBNull.Value), new("@AlterWert", alterWert), new("@NeuerWert", neuerWert), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    // Eine Zeile je Aufruf mit allen neu hinterlegten Verweisen in Aufnahmereihenfolge, per Id der Anwendung, nie per Kürzel (ADR-0049 Festlegung 5, ADR-0092
    // Festlegung 7); NeuerWert ist NVARCHAR(MAX): 500 Verweise stehen vollständig darin.
    public async Task<long> AufgabeCommitsAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        IReadOnlyList<Aufgaben.Commits.Commitzeile> neue, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        var wert = JsonSerializer.Serialize(new { commits = neue.Select(zeile => new { anwendungId = zeile.AnwendungId, hash = zeile.Hash }) });
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@Art", "aufgabe.commits"), new("@AufgabeId", aufgabeId),
            new("@BoardId", DBNull.Value), new("@AlterWert", DBNull.Value), new("@NeuerWert", wert), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    // Teilaufgaben stehen immer per Kennung der Teilaufgabe, nie per Position (ADR-0049, Angriffsmatrix I0104 H1, O6); serialisiert, nie verkettet.
    public async Task<long> AufgabeTeilaufgabeAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, object? alterWert, object? neuerWert, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@Art", art), new("@AufgabeId", aufgabeId), new("@BoardId", DBNull.Value),
            new("@AlterWert", Wert(alterWert)), new("@NeuerWert", Wert(neuerWert)), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    private static object Wert(object? wert)
    {
        if (wert is null)
        {
            return DBNull.Value;
        }

        return JsonSerializer.Serialize(wert);
    }

    // Gesetzt steht das Signal im neuen Wert, zurückgenommen im alten — per Id der Identität, nie per Schlüssel (ADR-0049 Festlegung 5,
    // Angriffsmatrix I0110 H1); serialisiert, nie verkettet.
    public Task<long> AufgabeSignalAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        int signalId, bool gesetzt, DateTimeOffset zeitpunkt, CancellationToken ct) =>
        AufgabeVerweisAnhaengenAsync(transaktion, aufgabeId, benutzer, "aufgabe.signal", JsonSerializer.Serialize(new { signalId }), gesetzt, zeitpunkt, ct);

    // Gesetzt steht die Person im neuen Wert, entfernt im alten — per Primärschlüssel der Person, nie per Kürzel oder Name
    // (ADR-0049 Festlegung 5, Angriffsmatrix I0106 H1); serialisiert, nie verkettet.
    public Task<long> AufgabeZustaendigeAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        int personId, bool gesetzt, DateTimeOffset zeitpunkt, CancellationToken ct) =>
        AufgabeVerweisAnhaengenAsync(transaktion, aufgabeId, benutzer, "aufgabe.zustaendige", JsonSerializer.Serialize(new { personId }), gesetzt, zeitpunkt, ct);

    private async Task<long> AufgabeVerweisAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, string wert, bool gesetzt, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        object alterWert = wert;
        object neuerWert = DBNull.Value;
        if (gesetzt)
        {
            alterWert = DBNull.Value;
            neuerWert = wert;
        }

        Abfrageparameter[] parameter =
        [
            new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@Art", art), new("@AufgabeId", aufgabeId),
            new("@BoardId", DBNull.Value), new("@AlterWert", alterWert), new("@NeuerWert", neuerWert), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    // Eine Zeile je geänderter Kante an der Aufgabe im Pfad (ADR-0120 Entscheidung 7): `aufgabe.braucht` bzw. `aufgabe.braucht-entfernt` mit `vorgaengerId`, `aufgabe.verwandt` bzw.
    // `aufgabe.verwandt-entfernt` mit `andereId` — Id des Gegenstücks, nie Nummer oder Titel; gesetzt im neuen Wert, entfernt im alten; serialisiert, nie verkettet.
    public Task<long> AufgabeKanteAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer, Aufgaben.Abhaengigkeiten.Abhaengigkeitsart art,
        bool gesetzt, Guid gegenstueck, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        var istBraucht = art == Aufgaben.Abhaengigkeiten.Abhaengigkeitsart.Braucht;
        var grundart = istBraucht ? "aufgabe.braucht" : "aufgabe.verwandt";
        var wert = istBraucht
            ? JsonSerializer.Serialize(new { vorgaengerId = gegenstueck })
            : JsonSerializer.Serialize(new { andereId = gegenstueck });
        return AufgabeVerweisAnhaengenAsync(transaktion, aufgabeId, benutzer, gesetzt ? grundart : grundart + "-entfernt", wert, gesetzt, zeitpunkt, ct);
    }

    // Reserviert steht die Instanz im neuen Wert, bei einer Übernahme zusätzlich der abgelaufene Halter im alten — Person per Primärschlüssel, Kennung
    // serialisiert, nie verkettet (ADR-0099 Festlegung 8, ADR-0049).
    public Task<long> AufgabeReserviertAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        string instanz, int personId, (string Instanz, int PersonId)? abgelaufenerHalter, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        object? alterWert = null;
        if (abgelaufenerHalter is { } alt)
        {
            alterWert = new { instanz = alt.Instanz, personId = alt.PersonId };
        }

        return AufgabeTeilaufgabeAnhaengenAsync(transaktion, aufgabeId, benutzer, "aufgabe.reserviert", alterWert, new { instanz, personId }, zeitpunkt, ct);
    }

    // Freigegeben steht der gelöste Halter im alten Wert, der neue bleibt leer (ADR-0099 Festlegung 8).
    public Task<long> AufgabeFreigegebenAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        string instanz, int personId, DateTimeOffset zeitpunkt, CancellationToken ct) =>
        AufgabeTeilaufgabeAnhaengenAsync(transaktion, aufgabeId, benutzer, "aufgabe.freigegeben", new { instanz, personId }, null, zeitpunkt, ct);

    // Ein Feld der Aufgabe mit altem und neuem Wert (null = leer); Benutzer und Person per Primärschlüssel (R00045, ADR-0049 Festlegung 5).
    public async Task<long> AufgabeFeldAnhaengenAsync(SqlTransaktion transaktion, Guid aufgabeId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, string? alterWert, string? neuerWert, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@Art", art), new("@AufgabeId", aufgabeId),
            new("@AlterWert", OptionalerText(alterWert)), new("@NeuerWert", OptionalerText(neuerWert)), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenwechselAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    // Die Zeilen der Aufgabenfelder für viele Aufgaben (Sammelwege, A00153): je Aufruf eine Anweisung je Scheibe, nie eine je Eintrag.
    public async Task AufgabeFelderMengeAnhaengenAsync(SqlTransaktion transaktion, Benutzer.AngemeldeterBenutzer benutzer, IReadOnlyList<Feldzeile> zeilen,
        DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        var ordnung = 0;
        foreach (var scheibe in zeilen.Chunk(Aufgaben.Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = JsonSerializer.Serialize(scheibe.Select(zeile => new { o = ordnung++, a = zeile.Aufgabe, t = zeile.Art, v = zeile.AlterWert, n = zeile.NeuerWert }));
            Abfrageparameter[] parameter =
            [
                new("@Jetzt", zeitpunkt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)), new("@Zeilen", json)
            ];
            await transaktion.FuehreAusAsync(FuegeAufgabenwechselMengeAn, parameter, ct);
        }
    }

    // Eine Nummer je Weckruf, in der Reihenfolge der Anfrage; die Meldung ohne eigene Ereigniszeile braucht nur die Nummer (wie das Umordnen).
    public async Task<IReadOnlyList<long>> NaechsteMeldungsnummernAsync(SqlTransaktion transaktion, int anzahl, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(Enumerable.Range(0, anzahl));
        return await transaktion.LiesAsync(LiesMeldungsnummern, [new("@Zahl", json)], leser => leser.GetInt64(0), ct);
    }

    private const string FuegeAufgabenAngelegtMengeAn = """
        INSERT INTO dbo.AufgabeEreignis (Nr, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AufgabeId, BoardId, AlterWert, NeuerWert)
             SELECT NEXT VALUE FOR dbo.EreignisNr OVER (ORDER BY j.Ord), @Zeitpunkt, @GeschriebenAm, @Nachgetragen, @BenutzerId, @PersonId, 'aufgabe.angelegt', j.AufgabeId, @BoardId, NULL, j.Wert
               FROM OPENJSON(@Zeilen) WITH (Ord       INT              '$.o',
                                            AufgabeId UNIQUEIDENTIFIER '$.a',
                                            Wert      NVARCHAR(MAX)    '$.w') j;
        """;

    private const string FuegeZugaengeMengeAn = """
        INSERT INTO dbo.Spaltenwechsel (Nr, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
             SELECT NEXT VALUE FOR dbo.EreignisNr OVER (ORDER BY j.Ord), @Zeitpunkt, @GeschriebenAm, @Nachgetragen, @BenutzerId, @PersonId, j.AufgabeId, @BoardId, NULL, @NachSpalteId
               FROM OPENJSON(@Zeilen) WITH (Ord       INT              '$.o',
                                            AufgabeId UNIQUEIDENTIFIER '$.a') j;
        """;

    // Die Mengenform von AufgabeAngelegtAnhaengenAsync (Listen, ADR-0122): dieselbe Zeile je Aufgabe, eine Anweisung je Scheibe; die Nummern entstehen in Zeilenfolge.
    // Alle Aufgaben tragen dasselbe Board, dieselbe Spalte, denselben Benutzer und dieselbe Zeit (eine Liste hat einen Ort und einen Zeitpunkt).
    internal async Task AufgabenAngelegtMengeAnhaengenAsync(SqlTransaktion transaktion, IReadOnlyList<Aufgabenanlage> anlagen, CancellationToken ct)
    {
        if (anlagen.Count == 0)
        {
            return;
        }

        var erste = anlagen[0];
        foreach (var scheibe in anlagen.Chunk(Aufgaben.Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = JsonSerializer.Serialize(scheibe.Select((anlage, ord) => new
            {
                o = ord, a = anlage.AufgabeId,
                w = JsonSerializer.Serialize(new AngelegtWert(anlage.Titel, anlage.ZustaendigePersonIds, anlage.BoardId, anlage.SpalteId, anlage.Schluessel))
            }));
            await transaktion.FuehreAusAsync(FuegeAufgabenAngelegtMengeAn, MengenParameter(erste, json), ct);
        }
    }

    internal async Task ZugaengeMengeAnhaengenAsync(SqlTransaktion transaktion, IReadOnlyList<Aufgabenanlage> anlagen, CancellationToken ct)
    {
        if (anlagen.Count == 0)
        {
            return;
        }

        var erste = anlagen[0];
        foreach (var scheibe in anlagen.Chunk(Aufgaben.Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = JsonSerializer.Serialize(scheibe.Select((anlage, ord) => new { o = ord, a = anlage.AufgabeId }));
            await transaktion.FuehreAusAsync(FuegeZugaengeMengeAn, [.. MengenParameter(erste, json), new("@NachSpalteId", erste.SpalteId)], ct);
        }
    }

    private static Abfrageparameter[] MengenParameter(Aufgabenanlage erste, string json) =>
    [
        new("@Zeitpunkt", erste.Zeit.Zeitpunkt), new("@GeschriebenAm", erste.Zeit.GeschriebenAm), new("@Nachgetragen", erste.Zeit.Nachgetragen),
        new("@BenutzerId", erste.BenutzerId), new("@PersonId", OptionaleId(erste.PersonId)), new("@BoardId", erste.BoardId), new("@Zeilen", json)
    ];

    // Ein Zugang ist ein Spaltenwechsel ohne Herkunftsspalte: die Aufgabe kommt auf das Board.
    public Task<long> ZugangAnhaengenAsync(SqlTransaktion transaktion, Aufgabenanlage anlage, CancellationToken ct) =>
        FuegeWechselAnAsync(transaktion, new Wechselanlage(anlage.AufgabeId, anlage.BoardId, null, anlage.SpalteId,
            anlage.BenutzerId, anlage.PersonId, anlage.Zeit), ct);

    internal async Task<GeschriebenesEreignis> WechselAnhaengenAsync(SqlTransaktion transaktion, Wechselanlage wechsel, CancellationToken ct)
    {
        var nummer = await FuegeWechselAnAsync(transaktion, wechsel, ct);
        return new(nummer, wechsel.BoardId, "aufgabe.bewegt", wechsel.Zeit.Zeitpunkt, wechsel.AufgabeId, wechsel.Nach, wechsel.Von,
            wechsel.Zeit.GeschriebenAm);
    }

    internal async Task<GeschriebenesEreignis> UmgeordnetMeldenAsync(SqlTransaktion transaktion, Wechselanlage wechsel, CancellationToken ct)
    {
        var nummer = await NaechsteMeldungsnummerAsync(transaktion, ct);
        return new(nummer, wechsel.BoardId, "aufgabe.umgeordnet", wechsel.Zeit.Zeitpunkt, wechsel.AufgabeId, wechsel.Nach, wechsel.Von,
            wechsel.Zeit.GeschriebenAm);
    }

    internal static async Task<long> NaechsteMeldungsnummerAsync(SqlTransaktion transaktion, CancellationToken ct)
    {
        var nummern = await transaktion.LiesAsync("SELECT NEXT VALUE FOR dbo.EreignisNr;", [], leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    private static async Task<long> FuegeWechselAnAsync(SqlTransaktion transaktion, Wechselanlage wechsel, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Zeitpunkt", wechsel.Zeit.Zeitpunkt), new("@GeschriebenAm", wechsel.Zeit.GeschriebenAm), new("@Nachgetragen", wechsel.Zeit.Nachgetragen),
            new("@BenutzerId", wechsel.BenutzerId), new("@AufgabeId", wechsel.AufgabeId),
            new("@BoardId", wechsel.BoardId), new("@NachSpalteId", wechsel.Nach), new("@VonSpalteId", OptionaleId(wechsel.Von)),
            new("@PersonId", OptionaleId(wechsel.PersonId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeWechselAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    private static object OptionaleId(int? id)
    {
        if (id is int wert)
        {
            return wert;
        }

        return DBNull.Value;
    }

    private static object OptionalerText(string? text)
    {
        if (text is string wert)
        {
            return wert;
        }

        return DBNull.Value;
    }

    public async Task<GeschriebenesEreignis> RechtsaenderungAnhaengenAsync(SqlTransaktion transaktion, Rechtsaenderung aenderung,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", aenderung.BoardId), new("@Jetzt", aenderung.Zeitpunkt), new("@BenutzerId", aenderung.BenutzerId),
            new("@PersonId", OptionaleId(aenderung.PersonId)), new("@Art", aenderung.Art),
            new("@AlterWert", Rechtswert(aenderung.ZielBenutzerId, aenderung.AlteStufe)),
            new("@NeuerWert", Rechtswert(aenderung.ZielBenutzerId, aenderung.NeueStufe))
        ];
        var nummern = await transaktion.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), aenderung.BoardId, aenderung.Art, aenderung.Zeitpunkt);
    }

    // Viele Änderungen derselben Art, desselben Handelnden und Zeitpunkts in einer Anweisung: die Arbeit hängt nicht von der Zahl der Boards ab.
    public async Task<IReadOnlyList<GeschriebenesEreignis>> RechtsaenderungenAnhaengenAsync(SqlTransaktion transaktion,
        IReadOnlyList<Rechtsaenderung> aenderungen, CancellationToken ct)
    {
        var erste = aenderungen[0];
        var zeilen = aenderungen.Select(aenderung => new
        {
            boardId = aenderung.BoardId,
            alterWert = Rechtswert(aenderung.ZielBenutzerId, aenderung.AlteStufe) as string,
            neuerWert = Rechtswert(aenderung.ZielBenutzerId, aenderung.NeueStufe) as string
        });
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", erste.Zeitpunkt), new("@BenutzerId", erste.BenutzerId), new("@PersonId", OptionaleId(erste.PersonId)),
            new("@Art", erste.Art), new("@Aenderungen", JsonSerializer.Serialize(zeilen))
        ];
        var geschrieben = await transaktion.LiesAsync(FuegeRechtsaenderungenAn, parameter, leser => (Nr: leser.GetInt64(0), BoardId: leser.GetInt32(1)), ct);
        return geschrieben.Select(zeile => new GeschriebenesEreignis(zeile.Nr, zeile.BoardId, erste.Art, erste.Zeitpunkt)).ToList();
    }

    private static object Rechtswert(int zielBenutzerId, string? stufe)
    {
        if (stufe is null)
        {
            return DBNull.Value;
        }

        return JsonSerializer.Serialize(new { benutzerId = zielBenutzerId, stufe });
    }

    // Alter und neuer Kreis stehen per Primärschlüssel in der Historie, nie als Präfix oder Titel (ADR-0049, ADR-0061 Entscheidung 7).
    public async Task<GeschriebenesEreignis> BoardNummernkreisGesetztAnhaengenAsync(SqlTransaktion transaktion, int boardId,
        Benutzer.AngemeldeterBenutzer benutzer, int alterKreisId, int neuerKreisId, DateTimeOffset jetzt, CancellationToken ct)
    {
        const string art = "board.nummernkreis-gesetzt";
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", art), new("@AlterWert", JsonSerializer.Serialize(new { nummernkreisId = alterKreisId })),
            new("@NeuerWert", JsonSerializer.Serialize(new { nummernkreisId = neuerKreisId }))
        ];
        var nummern = await transaktion.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }

    public async Task<GeschriebenesEreignis> BoardAngelegtAnhaengenAsync(SqlTransaktion transaktion,
        int boardId, int benutzerId, int? personId, string titel, DateTimeOffset jetzt, CancellationToken ct)
    {
        const string art = "board.angelegt";
        var wert = JsonSerializer.Serialize(new { titel });
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId),
            new("@Art", art), new("@NeuerWert", wert), new("@PersonId", OptionaleId(personId))
        ];
        var nummern = await transaktion.LiesAsync(FuegeBoardereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }

    public async Task<GeschriebenesEreignis> BoardUmbenanntAnhaengenAsync(SqlTransaktion transaktion, int boardId,
        Benutzer.AngemeldeterBenutzer benutzer, string alterTitel, string neuerTitel, DateTimeOffset jetzt, CancellationToken ct)
    {
        const string art = "board.umbenannt";
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", art), new("@AlterWert", JsonSerializer.Serialize(new { titel = alterTitel })),
            new("@NeuerWert", JsonSerializer.Serialize(new { titel = neuerTitel }))
        ];
        var nummern = await transaktion.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }

    internal const string SpalteAngelegt = "spalte.angelegt";
    internal const string SpalteUmbenannt = "spalte.umbenannt";
    internal const string SpalteGeordnet = "spalte.geordnet";
    internal const string SpalteEntfernt = "spalte.entfernt";

    // Je Handlung an den Spalten genau eine Zeile; die Werte nennen die Spalte über ihre Id (ADR-0049), Namen stehen nur als Wert.
    // Der Weckruf trägt nur die Id der Spalte (Strommeldung), nie den Namen.
    internal async Task<GeschriebenesEreignis> SpalteAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, int spalteId, object? alterWert, object neuerWert, DateTimeOffset jetzt, CancellationToken ct)
    {
        object alt = DBNull.Value;
        if (alterWert is not null)
        {
            alt = JsonSerializer.Serialize(alterWert);
        }

        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", art), new("@AlterWert", alt), new("@NeuerWert", JsonSerializer.Serialize(neuerWert))
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt, SpalteId: spalteId);
    }

    internal const string SpalteEingestellt = "spalte.eingestellt";

    // Je wirksame Handlung an den Einstellungen einer Spalte genau eine Zeile (ADR-0103 Entscheidung 8): {spalteId, geaendert} mit [alt, neu] nur der geänderten Felder; die Notiz nur als Marke `true`,
    // nie im Wortlaut — sie ist frei und lang, und die Historie ist nur anhängend (ein Text ließe sich dort nie berichtigen).
    internal Task<GeschriebenesEreignis> SpalteEingestelltAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer, int spalteId,
        IReadOnlyList<Boards.Spalten.Spalteneinstellungswechsel> wechsel, DateTimeOffset jetzt, CancellationToken ct)
    {
        var geaendert = new Dictionary<string, object?>();
        foreach (var eintrag in wechsel)
        {
            geaendert[eintrag.Feld] = eintrag.Feld == Boards.Spalten.Spalteneinstellungsfelder.Notiz ? true : new[] { eintrag.Alt, eintrag.Neu };
        }

        return SpalteAnhaengenAsync(tx, boardId, benutzer, SpalteEingestellt, spalteId, null, new { spalteId, geaendert }, jetzt, ct);
    }

    internal const string KlassenQuelleGesetzt = "klassen.quelle-gesetzt";
    internal const string KlasseAngelegt = "klasse.angelegt";
    internal const string KlasseGeaendert = "klasse.geaendert";
    internal const string KlasseEntfernt = "klasse.entfernt";
    internal const string RechnenAbGesetzt = "board.rechnen-ab-gesetzt";
    internal const string ErledigtHeisstGesetzt = "board.erledigt-heisst-gesetzt";
    internal const string BerichtsbasisGeaendert = "board.berichtsbasis-geaendert";
    internal const string FeverGesetzt = "board.fever-gesetzt";
    internal const string FeverGeaendert = "board.fever-geaendert";
    internal const string TranskripteGesetzt = "board.transkripte-gesetzt";
    internal const string TranskripteGeaendert = "board.transkripte-geaendert";

    // Je Handlung an den Klassen eines Boards genau eine Zeile (ADR-0082 Entscheidung 8); die Werte nennen die Klasse über ihre Identität (klasseId), Bezeichnung und Farbe
    // stehen nur als Wert im Verlauf. Der Weckruf trägt weder Schlüssel noch Bezeichnung (Strommeldung).
    internal Task<GeschriebenesEreignis> KlassenAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, object? alterWert, object? neuerWert, DateTimeOffset jetzt, CancellationToken ct) =>
        EinstellungAnhaengenAsync(tx, boardId, benutzer, art, alterWert, neuerWert, jetzt, ct);

    internal const string TerminGesetzt = "board.termin-gesetzt";
    internal const string TerminGeaendert = "board.termin-geaendert";
    internal const string TerminEntfernt = "board.termin-entfernt";

    // Je Handlung an den Terminen eines Boards genau eine Zeile (ADR-0084 Entscheidung 7); der Wert nennt den Termin nur über seine Id (terminId), nie Name, Datum oder Gestalt.
    internal Task<GeschriebenesEreignis> TerminAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, int terminId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var wert = new { terminId };
        var istEntfernt = art == TerminEntfernt;
        return EinstellungAnhaengenAsync(tx, boardId, benutzer, art, istEntfernt ? wert : null, istEntfernt ? null : wert, jetzt, ct);
    }

    internal const string AnwendungGebunden = "board.anwendung-gebunden";
    internal const string AnwendungGeloest = "board.anwendung-geloest";

    // Je wirksame Bindung oder Lösung genau eine Zeile (ADR-0083 Entscheidung 7); der Wert nennt die Anwendung nur über ihre Id (anwendungId), nie Kürzel oder Name.
    internal Task<GeschriebenesEreignis> AnwendungAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, int anwendungId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var wert = new { anwendungId };
        var istGeloest = art == AnwendungGeloest;
        return EinstellungAnhaengenAsync(tx, boardId, benutzer, art, istGeloest ? wert : null, istGeloest ? null : wert, jetzt, ct);
    }

    private async Task<GeschriebenesEreignis> EinstellungAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string art, object? alterWert, object? neuerWert, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", art), new("@AlterWert", JsonOderLeer(alterWert)), new("@NeuerWert", JsonOderLeer(neuerWert))
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }

    // Je wirksame Änderung der Berichtsbasis genau eine Zeile im Verlauf (ADR-0085 Entscheidung 7): `board.rechnen-ab-gesetzt` mit dem Datum, `board.erledigt-heisst-gesetzt` mit der Spalten-Id
    // als Wert (nie der Name). Der Weckruf trägt eine eigene, inhaltslose Art: beide Handlungen laden dasselbe nach.
    internal async Task<GeschriebenesEreignis> BerichtsbasisAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string verlaufsart, object? alterWert, object? neuerWert, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", verlaufsart), new("@AlterWert", JsonOderLeer(alterWert)), new("@NeuerWert", JsonOderLeer(neuerWert))
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, BerichtsbasisGeaendert, jetzt);
    }

    // Je wirksame Änderung der Fever-Einstellungen genau eine Zeile im Verlauf (ADR-0086 Entscheidung 7): `board.fever-gesetzt` mit {alt, neu} nur der geänderten Felder (Zahlen, Wörter, Datum als
    // Text, Zone als {von, bis}, leer als null; nie ein Name, nie eine Id). Der Weckruf trägt eine eigene, inhaltslose Art.
    internal async Task<GeschriebenesEreignis> FeverAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        IReadOnlyList<Boards.Fever.Fevergeaendertes> wechsel, DateTimeOffset jetzt, CancellationToken ct)
    {
        var alt = wechsel.ToDictionary(eintrag => eintrag.Feld, eintrag => eintrag.Alt);
        var neu = wechsel.ToDictionary(eintrag => eintrag.Feld, eintrag => eintrag.Neu);
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", FeverGesetzt), new("@AlterWert", JsonOderLeer(alt)), new("@NeuerWert", JsonOderLeer(neu))
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, FeverGeaendert, jetzt);
    }

    // Je wirksame Wahl „Transkripte erfassen“ eines Boards genau eine Zeile im Verlauf (ADR-0087 Entscheidung 6): `board.transkripte-gesetzt` mit altem und neuem Wert, jeder nur eines der
    // drei Wörter an, aus oder vorgabe (nie ein Text aus der Anfrage). Der Weckruf trägt eine eigene, inhaltslose Art.
    internal async Task<GeschriebenesEreignis> TranskripteAnhaengenAsync(SqlTransaktion tx, int boardId, Benutzer.AngemeldeterBenutzer benutzer,
        string alt, string neu, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id), new("@PersonId", OptionaleId(benutzer.HandelndePersonId)),
            new("@Art", TranskripteGesetzt), new("@AlterWert", JsonOderLeer(alt)), new("@NeuerWert", JsonOderLeer(neu))
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, TranskripteGeaendert, jetzt);
    }

    private static object JsonOderLeer(object? wert)
    {
        if (wert is null)
        {
            return DBNull.Value;
        }

        return JsonSerializer.Serialize(wert);
    }

    internal const string BoardArchiviert = "board.archiviert";
    internal const string BoardZurueckgeholt = "board.zurueckgeholt";
    internal const string BoardGeloescht = "board.geloescht";
    internal const string BoardPlatzEntfernt = "board.platz-entfernt";

    internal async Task<GeschriebenesEreignis> BoardGeloeschtAnhaengenAsync(SqlTransaktion tx, int boardId,
        int benutzerId, int? personId, object alterWert, object neuerWert, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId),
            new("@PersonId", OptionaleId(personId)), new("@Art", BoardGeloescht),
            new("@AlterWert", JsonSerializer.Serialize(alterWert)), new("@NeuerWert", JsonSerializer.Serialize(neuerWert))
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, BoardGeloescht, jetzt);
    }

    internal Task AufgabeBoardEntferntAnhaengenAsync(SqlTransaktion tx, int boardId, int benutzerId, int? personId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        const string art = "aufgabe.board-entfernt";
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId),
            new("@PersonId", OptionaleId(personId)), new("@Art", art)
        ];
        return tx.FuehreAusAsync(FuegeBoardEntferntAn, parameter, ct);
    }

    internal async Task<GeschriebenesEreignis[]> RestboardWeckrufeVormerkenAsync(SqlTransaktion tx, int boardId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        var weckrufe = await tx.LiesAsync(LiesRestboardWeckrufe, [new("@BoardId", boardId)],
            leser => new GeschriebenesEreignis(leser.GetInt64(1), leser.GetInt32(0), BoardPlatzEntfernt, jetzt), ct);
        return [.. weckrufe];
    }

    internal Task<GeschriebenesEreignis> BoardArchiviertAnhaengenAsync(SqlTransaktion tx, int boardId,
        Benutzer.AngemeldeterBenutzer benutzer, DateTimeOffset jetzt, CancellationToken ct) =>
        FuegeBoardarchivereignisAnAsync(tx, boardId, benutzer, jetzt, BoardArchiviert, ct);

    internal Task<GeschriebenesEreignis> BoardZurueckgeholtAnhaengenAsync(SqlTransaktion tx, int boardId,
        Benutzer.AngemeldeterBenutzer benutzer, DateTimeOffset jetzt, CancellationToken ct) =>
        FuegeBoardarchivereignisAnAsync(tx, boardId, benutzer, jetzt, BoardZurueckgeholt, ct);

    private static async Task<GeschriebenesEreignis> FuegeBoardarchivereignisAnAsync(SqlTransaktion tx, int boardId,
        Benutzer.AngemeldeterBenutzer benutzer, DateTimeOffset jetzt, string art, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id),
            new("@PersonId", OptionaleId(benutzer.HandelndePersonId)), new("@Art", art),
            new("@AlterWert", DBNull.Value), new("@NeuerWert", DBNull.Value)
        ];
        var nummern = await tx.LiesAsync(FuegeRechtsaenderungAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }

    public async Task<GeschriebenesEreignis> BoardDupliziertAnhaengenAsync(SqlTransaktion tx, int boardId, int vorlageBoardId,
        Benutzer.AngemeldeterBenutzer benutzer, string titel, DateTimeOffset jetzt, CancellationToken ct)
    {
        const string art = "board.dupliziert";
        var wert = JsonSerializer.Serialize(new { titel, vorlageBoardId });
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id),
            new("@Art", art), new("@NeuerWert", wert), new("@PersonId", OptionaleId(benutzer.HandelndePersonId))
        ];
        var nummern = await tx.LiesAsync(FuegeBoardereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }

    private sealed record AngelegtOhneBoardWert(string titel, IReadOnlyList<int> zustaendigeIds);

    private sealed record AngelegtWert(string titel, IReadOnlyList<int> zustaendigeIds, int boardId, int spalteId,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? key);
}

internal sealed record Wechselanlage(Guid AufgabeId, int BoardId, int? Von, int Nach, int BenutzerId, int? PersonId, Zeitangabe Zeit);

// Eine Zeile des Verlaufs einer Aufgabe: Art, alter und neuer Wert wie sie die Einzelwege schreiben.
internal sealed record Feldzeile(Guid Aufgabe, string Art, string? AlterWert, string? NeuerWert);
