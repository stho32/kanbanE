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

    // Die Sperre des Ziehens (ADR-0110 Festlegung 11): nur die Zeile der Aufgabe und ihr Stand. Die erste Sperre eines Zuges wartet, jede weitere läuft mit NOWAIT: der Zug wartet nie
    // auf eine Aufgabenzeile, während er schon eine hält (kein Zyklus mit dem Sammelweg oder einem zweiten Zug). Fehler 1222 gilt nur für diese eine Anweisung.
    private const string SperreFuerZug = """
        SELECT a.Version
          FROM dbo.Aufgabe a WITH (UPDLOCK, ROWLOCK)
         WHERE a.Id = @AufgabeId;
        """;

    private const string SperreFuerZugOhneWarten = """
        SELECT a.Version
          FROM dbo.Aufgabe a WITH (UPDLOCK, ROWLOCK, NOWAIT)
         WHERE a.Id = @AufgabeId;
        """;

    private const int FehlernummerSperrfrist = 1222;

    private const string LiesLabels = """
        SELECT Label, Faltschluessel
          FROM dbo.AufgabeLabel
         WHERE AufgabeId = @AufgabeId
         ORDER BY Position;
        """;

    // Die Mengenform von SperreStand für einen Sammelaufruf (ADR-0098 Entscheidung 3): die Zeilen einer Scheibe in der Reihenfolge der Liste, eine Suche je Kennung
    // (FORCE ORDER, LOOP JOIN). Eine Kennung ohne Aufgabe liefert keine Zeile. Nur UPDLOCK, ROWLOCK, kein HOLDLOCK: die Bereichssperren der Serialisierbarkeit hielten
    // Nachbarzeilen fremder Schreiber auf, und es gibt nichts zu schützen — wer eine Kennung nennt, die es nicht gibt, bekommt 404. Die Anweisung nennt nur die Aufgabenzeile:
    // mit einem Join auf die Klasse wählte der Server einen Plan, der die ganze Tabelle mit U-Sperren las (Messung I0036 B1470); ebenso ohne die Beschreibung (eine Spalte
    // NVARCHAR(MAX) macht das asynchrone Lesen von 1000 Zeilen um ein Vielfaches langsamer). Schlüssel und Text kommen aus eigenen Abfragen unter den Sperren.
    private const string SperreStaende = """
        SELECT s.Id, s.Version, s.Titel, s.KlasseId, s.Faellig
          FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j
         CROSS APPLY
               (
                   SELECT a.Id, a.Version, a.Titel, a.KlasseId, a.Faellig
                     FROM dbo.Aufgabe a WITH (UPDLOCK, ROWLOCK, INDEX(PK_Aufgabe))
                    WHERE a.Id = j.Id
               ) s
        OPTION (FORCE ORDER, LOOP JOIN);
        """;

    private const string LiesKlassenschluessel = """
        SELECT k.Id, k.Schluessel
          FROM OPENJSON(@Klassen) WITH (Id INT '$') j
          JOIN dbo.Klasse k ON k.Id = j.Id;
        """;

    private const string LiesBeschreibungen = """
        SELECT b.AufgabeId, b.Text
          FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j
          JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = j.Id;
        """;

    private const string LiesLabelsDerAufgaben = """
        SELECT l.AufgabeId, l.Label, l.Faltschluessel
          FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j
          JOIN dbo.AufgabeLabel l ON l.AufgabeId = j.Id
         ORDER BY l.AufgabeId, l.Position;
        """;

    // Der Stand für alle Aufgaben einer Scheibe in einer Anweisung: nur die Spalten, die sich ändern (die Schalter sagen welche), der Stand um eins, und nur dort, wo er
    // noch der gelesene ist — die Zeilenzahl beweist es dem Aufrufer. Das Komma statt JOIN hält die Regel, dass nur das Lesen des Boards `JOIN dbo.Aufgabe` schreibt (Wächter R4); gemeint ist die Aufgabenzeile als Ziel des UPDATE.
    private const string SchreibeStaende = """
        UPDATE a
           SET Version = a.Version + 1,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId,
               Titel = CASE WHEN j.TitelSetzen = 1 THEN j.Titel ELSE a.Titel END,
               KlasseId = CASE WHEN j.KlasseSetzen = 1 THEN j.KlasseId ELSE a.KlasseId END,
               Faellig = CASE WHEN j.FaelligSetzen = 1 THEN j.Faellig ELSE a.Faellig END
          FROM OPENJSON(@Zeilen) WITH (Id            UNIQUEIDENTIFIER '$.id',
                                       Version       INT              '$.version',
                                       TitelSetzen   BIT              '$.titelSetzen',
                                       Titel         NVARCHAR(400)    '$.titel',
                                       KlasseSetzen  BIT              '$.klasseSetzen',
                                       KlasseId      INT              '$.klasse',
                                       FaelligSetzen BIT              '$.faelligSetzen',
                                       Faellig       DATE             '$.faellig') j
             , dbo.Aufgabe a WITH (ROWLOCK, INDEX(PK_Aufgabe))
         WHERE a.Id = j.Id
           AND a.Version = j.Version
        OPTION (FORCE ORDER, LOOP JOIN);
        """;

    private const string EntferneLabelsDerAufgaben = """
        DELETE
          FROM dbo.AufgabeLabel
         WHERE AufgabeId IN (SELECT j.Id FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j);
        """;

    private const string FuegeLabelsDerAufgabenEin = """
        INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
             SELECT j.AufgabeId, j.Position, j.Label, j.Faltschluessel
               FROM OPENJSON(@Zeilen) WITH (AufgabeId      UNIQUEIDENTIFIER '$.a',
                                            Position       TINYINT          '$.p',
                                            Label          NVARCHAR(100)    '$.l',
                                            Faltschluessel NVARCHAR(100)    '$.f') j;
        """;

    private const string EntferneBeschreibungenDerAufgaben = """
        DELETE
          FROM dbo.AufgabeBeschreibung
         WHERE AufgabeId IN (SELECT j.Id FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j);
        """;

    private const string ErsetzeBeschreibungenDerAufgaben = """
        UPDATE b
           SET Text = j.Text
          FROM dbo.AufgabeBeschreibung b
          JOIN OPENJSON(@Zeilen) WITH (Id UNIQUEIDENTIFIER '$.id', Text NVARCHAR(MAX) '$.text') j
            ON b.AufgabeId = j.Id;

        INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
             SELECT j.Id, j.Text
               FROM OPENJSON(@Zeilen) WITH (Id UNIQUEIDENTIFIER '$.id', Text NVARCHAR(MAX) '$.text') j
              WHERE NOT EXISTS
                    (
                        SELECT 1
                          FROM dbo.AufgabeBeschreibung b
                         WHERE b.AufgabeId = j.Id
                    );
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

    private const string SetzeFaelligkeitOhneStand = """
        UPDATE dbo.Aufgabe
           SET Faellig = @Faellig
         WHERE Id = @AufgabeId;
        """;

    // Eine Nummer wird höchstens einmal geschrieben (ADR-0108 Festlegung 4): wer sie schon trägt, trifft keine Zeile, und der Aufrufer bricht ab.
    private const string TrageNummerEin = """
        UPDATE dbo.Aufgabe
           SET NummernkreisId = @KreisId,
               Nummer = @Nummer
         WHERE Id = @Id
           AND Nummer IS NULL;
        """;

    // Die Zeile der Aufgabe bleibt bis zum Ende der Transaktion gesperrt: zwei erste Plätze derselben Aufgabe laufen nacheinander, der zweite sieht die Nummer des ersten.
    private const string SperreNummer = """
        SELECT a.NummernkreisId, a.Nummer
          FROM dbo.Aufgabe a WITH (UPDLOCK, ROWLOCK)
         WHERE a.Id = @AufgabeId;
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

    // Die Fälligkeit einer neuen Aufgabe (I0095): der Stand bleibt 1, wie bei der Klasse und den Labels der Übernahme.
    public async Task SchreibeFaelligkeitDerNeuenAsync(SqlTransaktion transaktion, Guid id, DateOnly faellig, CancellationToken ct)
    {
        await transaktion.FuehreAusAsync(SetzeFaelligkeitOhneStand, [new("@AufgabeId", id), new("@Faellig", faellig)], ct);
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

    // Der einzige Ort, der `Aufgabe.Nummer` schreibt (ADR-0108 Festlegung 1). Trifft das Eintragen nicht genau eine Zeile, war die Nummer schon vergeben oder die Aufgabe fehlt:
    // der Wurf rollt die Transaktion samt Zähler zurück, eine Nummer wird nie ohne ihre Aufgabe verbraucht.
    // Die Mengenform des Anlegens (ADR-0122 Entscheidung 2, V2): je Scheibe eine Anweisung je Block statt zehn je Zeile. Der Eingang steigt in Zeilenfolge (wie die Nummer).
    // Die Kindtabellen prüfen ihren Fremdschlüssel auf die neue Aufgabe: LOOP JOIN erzwingt Suchen statt Durchsuchen von PK_Aufgabe, damit gleichzeitige Listen
    // nicht an den unbestätigten Zeilen der anderen hängen (Verklemmung, Angriffsmatrix I0096 I1).
    // Den Eingang vergibt die Spaltenvorgabe der Tabelle (nur die Migration nennt ihn); ORDER BY und ein einziger Strang halten sie in Zeilenfolge (geprüft von ListeAnlegenTests).
    private const string FuegeAufgabenMengeEin = """
        INSERT INTO dbo.Aufgabe (Id, Titel, KlasseId, Faellig, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT j.Id, j.Titel, j.KlasseId, j.Faellig, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM OPENJSON(@Zeilen) WITH (Ord      INT              '$.o',
                                            Id       UNIQUEIDENTIFIER '$.i',
                                            Titel    NVARCHAR(400)    '$.t',
                                            KlasseId INT              '$.k',
                                            Faellig  DATE             '$.f') j
           ORDER BY j.Ord
             OPTION (MAXDOP 1);
        """;

    private const string FuegeZustaendigeMengeEin = """
        INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
             SELECT j.AufgabeId, j.PersonId
               FROM OPENJSON(@Zeilen) WITH (AufgabeId UNIQUEIDENTIFIER '$.a',
                                            PersonId  INT              '$.p') j
             OPTION (LOOP JOIN);
        """;

    private const string FuegeLabelsMengeEin = """
        INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
             SELECT j.AufgabeId, j.Position, j.Label, j.Faltschluessel
               FROM OPENJSON(@Zeilen) WITH (AufgabeId      UNIQUEIDENTIFIER '$.a',
                                            Position       TINYINT          '$.p',
                                            Label          NVARCHAR(100)    '$.l',
                                            Faltschluessel NVARCHAR(100)    '$.f') j
             OPTION (LOOP JOIN);
        """;

    private const string FuegeHerkunftMengeEin = """
        INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
             SELECT j.AufgabeId, j.AnwendungId, j.Verweis
               FROM OPENJSON(@Zeilen) WITH (AufgabeId   UNIQUEIDENTIFIER '$.a',
                                            AnwendungId INT              '$.n',
                                            Verweis     NVARCHAR(200)    '$.v') j
             OPTION (LOOP JOIN);
        """;

    // Die Nummer wird gesucht, nie durchsucht: FORCE ORDER mit OPENJSON zuerst. Mit der Aufgabe zuerst durchsuchte der Plan PK_Aufgabe und blieb mit U-Sperren an den unbestätigten
    // Zeilen anderer Listen hängen, während er den Zähler des Kreises hielt (Verklemmung, gemessen mit 20 gleichzeitigen Listen).
    private const string TrageNummernMengeEin = """
        UPDATE a
           SET NummernkreisId = @KreisId,
               Nummer         = j.Nummer
          FROM OPENJSON(@Zeilen) WITH (AufgabeId UNIQUEIDENTIFIER '$.a',
                                       Nummer    BIGINT           '$.n') j,
               dbo.Aufgabe a
         WHERE a.Id = j.AufgabeId
        OPTION (FORCE ORDER, LOOP JOIN);
        """;

    // Aufgaben samt Zuständigen, Labels und Herkunft mengenweise anlegen, je Block eine Anweisung je Scheibe; die Plätze, den Verlauf und die Nummern schreiben ihre Besitzer.
    public async Task LegeAufgabenMengeAnAsync(SqlTransaktion transaktion, IReadOnlyList<Neueaufgabe> zeilen, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        foreach (var scheibe in zeilen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(scheibe.Select((zeile, ord) => new { o = ord, i = zeile.Id, t = zeile.Titel, k = zeile.KlasseId, f = zeile.Faellig }));
            await transaktion.FuehreAusAsync(FuegeAufgabenMengeEin, [new("@Zeilen", json), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)], ct);
        }
    }

    public async Task FuegeZustaendigeMengeEinAsync(SqlTransaktion transaktion, IReadOnlyList<Neueaufgabe> zeilen, CancellationToken ct)
    {
        var paare = zeilen.SelectMany(zeile => zeile.PersonIds.Select(person => new { a = zeile.Id, p = person }));
        foreach (var scheibe in paare.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await transaktion.FuehreAusAsync(FuegeZustaendigeMengeEin, [new("@Zeilen", System.Text.Json.JsonSerializer.Serialize(scheibe))], ct);
        }
    }

    public async Task FuegeLabelsMengeEinAsync(SqlTransaktion transaktion, IReadOnlyList<Neueaufgabe> zeilen, CancellationToken ct)
    {
        var labelzeilen = zeilen.SelectMany(zeile => Enumerable.Range(0, zeile.Labels.Labelanzahl).Select(position =>
            new { a = zeile.Id, p = (byte)(position + 1), l = zeile.Labels[position].Text, f = zeile.Labels[position].Faltschluessel }));
        foreach (var scheibe in labelzeilen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await transaktion.FuehreAusAsync(FuegeLabelsMengeEin, [new("@Zeilen", System.Text.Json.JsonSerializer.Serialize(scheibe))], ct);
        }
    }

    public async Task FuegeHerkunftMengeEinAsync(SqlTransaktion transaktion, IReadOnlyList<Neueaufgabe> zeilen, CancellationToken ct)
    {
        var herkunft = zeilen.SelectMany(zeile => zeile.Herkunft.Select(eintrag => new { a = zeile.Id, n = eintrag.AnwendungId, v = eintrag.Verweis }));
        foreach (var scheibe in herkunft.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await transaktion.FuehreAusAsync(FuegeHerkunftMengeEin, [new("@Zeilen", System.Text.Json.JsonSerializer.Serialize(scheibe))], ct);
        }
    }

    public async Task TrageNummernMengeEinAsync(SqlTransaktion transaktion, int kreisId, IReadOnlyList<(Guid Aufgabe, long Nummer)> zeilen, CancellationToken ct)
    {
        foreach (var scheibe in zeilen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(scheibe.Select(zeile => new { a = zeile.Aufgabe, n = zeile.Nummer }));
            await transaktion.FuehreAusAsync(TrageNummernMengeEin, [new("@Zeilen", json), new("@KreisId", kreisId)], ct);
        }
    }

    public async Task NummerEintragenAsync(SqlTransaktion transaktion, Guid id, int kreisId, long nummer, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", id), new("@KreisId", kreisId), new("@Nummer", nummer)];
        var zeilen = await transaktion.FuehreAusAsync(TrageNummerEin, parameter, ct);
        var hatGenauEineZeileGetroffen = zeilen == 1;
        if (!hatGenauEineZeileGetroffen)
        {
            throw new InvalidOperationException("Die Nummer der Aufgabe ließ sich nicht eintragen: die Aufgabe fehlt oder trägt schon eine Nummer.");
        }
    }

    // Die Nummer, die die Aufgabe heute trägt (beide leer, solange sie noch keinen Platz hatte); null, wenn es die Aufgabe nicht gibt.
    public async Task<Aufgabennummernstand?> SperreNummerAsync(SqlTransaktion transaktion, Guid id, CancellationToken ct)
    {
        var staende = await transaktion.LiesAsync(SperreNummer, [new("@AufgabeId", id)],
            leser => new Aufgabennummernstand(leser.IsDBNull(0) ? null : leser.GetInt32(0), leser.IsDBNull(1) ? null : leser.GetInt64(1)), ct);
        return staende.SingleOrDefault();
    }

    public async Task<GesperrterAufgabenstand?> SperreStandAsync(SqlTransaktion transaktion, Guid id, CancellationToken ct)
    {
        var staende = await transaktion.LiesAsync(SperreStand, [new("@AufgabeId", id)], LiesStand, ct);
        return staende.SingleOrDefault();
    }

    public async Task<Aufgabensperre> SperreFuerZugAsync(SqlTransaktion transaktion, Guid id, bool darfWarten, CancellationToken ct)
    {
        var sql = SperreFuerZug;
        if (!darfWarten)
        {
            sql = SperreFuerZugOhneWarten;
        }

        try
        {
            var staende = await transaktion.LiesAsync(sql, [new("@AufgabeId", id)], leser => leser.GetInt32(0), ct);
            if (staende.Count == 0)
            {
                return new Aufgabensperre.Fehlt();
            }

            return new Aufgabensperre.Gesperrt(staende[0]);
        }
        catch (SqlException fehler) when (fehler.Number == FehlernummerSperrfrist)
        {
            return new Aufgabensperre.Belegt();
        }
    }

    // Sammelwege (A00152): die Zeilen einer Scheibe in der Reihenfolge der Liste sperren und lesen. Die Aufrufer geben die Scheiben aufsteigend nach der Ordnung des Servers.
    public async Task<IReadOnlyList<GesperrteAufgabe>> SperreStaendeAsync(SqlTransaktion transaktion, IReadOnlyList<Guid> scheibe, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(scheibe.Select(kennung => kennung.ToString("D")));
        var zeilen = await transaktion.LiesAsync(SperreStaende, [new("@Aufgaben", json)], leser => new Sperrzeile(leser.GetGuid(0), leser.GetInt32(1), leser.GetString(2),
            leser.IsDBNull(3) ? null : leser.GetInt32(3), leser.IsDBNull(4) ? null : leser.GetFieldValue<DateOnly>(4)), ct);
        var klassen = zeilen.Where(zeile => zeile.KlasseId is not null).Select(zeile => zeile.KlasseId!.Value).Distinct().ToArray();
        var schluessel = new Dictionary<int, string>();
        if (klassen.Length > 0)
        {
            var klassenjson = System.Text.Json.JsonSerializer.Serialize(klassen);
            foreach (var zeile in await transaktion.LiesAsync(LiesKlassenschluessel, [new("@Klassen", klassenjson)], leser => (leser.GetInt32(0), leser.GetString(1)), ct))
            {
                schluessel[zeile.Item1] = zeile.Item2;
            }
        }

        return zeilen.Select(zeile => new GesperrteAufgabe(zeile.Id,
            new GesperrterAufgabenstand(zeile.Version, "", zeile.Titel, zeile.KlasseId, zeile.KlasseId is int klasse ? schluessel[klasse] : null, zeile.Faellig))).ToList();
    }

    // Die Beschreibungstexte der genannten Aufgaben (nur die, die eine haben), unter den Sperren der Aufgabenzeilen.
    public async Task<Dictionary<Guid, string>> LiesBeschreibungenAsync(SqlTransaktion transaktion, IReadOnlyCollection<Guid> aufgaben, CancellationToken ct)
    {
        var texte = new Dictionary<Guid, string>();
        foreach (var scheibe in aufgaben.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(scheibe.Select(kennung => kennung.ToString("D")));
            foreach (var zeile in await transaktion.LiesAsync(LiesBeschreibungen, [new("@Aufgaben", json)], leser => (leser.GetGuid(0), leser.GetString(1)), ct))
            {
                texte[zeile.Item1] = zeile.Item2;
            }
        }

        return texte;
    }

    // Die Labels der genannten Aufgaben in einer Anweisung, in der Reihenfolge der Positionen.
    public async Task<Dictionary<Guid, Labelliste>> LiesLabelsDerAufgabenAsync(SqlTransaktion transaktion, IReadOnlyCollection<Guid> aufgaben, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(aufgaben.Select(kennung => kennung.ToString("D")));
        var zeilen = await transaktion.LiesAsync(LiesLabelsDerAufgaben, [new("@Aufgaben", json)],
            leser => (Aufgabe: leser.GetGuid(0), Label: new Aufgabenlabel(leser.GetString(1), leser.GetString(2))), ct);
        return zeilen.GroupBy(zeile => zeile.Aufgabe).ToDictionary(gruppe => gruppe.Key, gruppe => new Labelliste(gruppe.Select(zeile => zeile.Label)));
    }

    // Eine Anweisung je Scheibe zu höchstens Sammelgrenze.HoechstensZeilenJeAnweisung Zeilen (Eskalation der Sperren, ADR-0098 Entscheidung 3).
    public async Task SchreibeStaendeAsync(SqlTransaktion transaktion, IReadOnlyList<Standschreibung> zeilen, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        foreach (var scheibe in zeilen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(scheibe.Select(zeile => new
            {
                id = zeile.Id,
                version = zeile.GelesenerStand,
                titelSetzen = zeile.Aenderungen.Titel is not null,
                titel = zeile.Aenderungen.Titel?.Neu,
                klasseSetzen = zeile.Aenderungen.Klasse is not null,
                klasse = zeile.Aenderungen.Klasse?.Neu,
                faelligSetzen = zeile.Aenderungen.Faellig is not null,
                faellig = zeile.Aenderungen.Faellig?.Neu?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            }));
            Abfrageparameter[] parameter = [new("@Zeilen", json), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)];
            var geschrieben = await transaktion.FuehreAusAsync(SchreibeStaende, parameter, ct);
            if (geschrieben != scheibe.Length)
            {
                throw new InvalidOperationException("Der gesperrte Stand einer Aufgabe hat sich unter der Sperre verändert.");
            }
        }
    }

    public async Task ErsetzeLabelsAsync(SqlTransaktion transaktion, IReadOnlyList<(Guid Aufgabe, Labelliste Neu)> zeilen, CancellationToken ct)
    {
        foreach (var scheibe in zeilen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            var kennungen = System.Text.Json.JsonSerializer.Serialize(scheibe.Select(zeile => zeile.Aufgabe.ToString("D")));
            await transaktion.FuehreAusAsync(EntferneLabelsDerAufgaben, [new("@Aufgaben", kennungen)], ct);
        }

        var labelzeilen = zeilen.SelectMany(zeile => Enumerable.Range(0, zeile.Neu.Labelanzahl).Select(position =>
            new { a = zeile.Aufgabe, p = (byte)(position + 1), l = zeile.Neu[position].Text, f = zeile.Neu[position].Faltschluessel }));
        foreach (var scheibe in labelzeilen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await transaktion.FuehreAusAsync(FuegeLabelsDerAufgabenEin, [new("@Zeilen", System.Text.Json.JsonSerializer.Serialize(scheibe))], ct);
        }
    }

    // Eine leere Beschreibung entfernt ihre Zeile (wie SchreibeBeschreibungAsync), jede andere ersetzt oder legt sie an.
    public async Task SchreibeBeschreibungenAsync(SqlTransaktion transaktion, IReadOnlyList<(Guid Aufgabe, string Text)> zeilen, CancellationToken ct)
    {
        var zuEntfernen = zeilen.Where(zeile => zeile.Text.Length == 0).Select(zeile => zeile.Aufgabe.ToString("D")).ToArray();
        foreach (var scheibe in zuEntfernen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await transaktion.FuehreAusAsync(EntferneBeschreibungenDerAufgaben, [new("@Aufgaben", System.Text.Json.JsonSerializer.Serialize(scheibe))], ct);
        }

        var zuSetzen = zeilen.Where(zeile => zeile.Text.Length > 0).Select(zeile => new { id = zeile.Aufgabe, text = zeile.Text });
        foreach (var scheibe in zuSetzen.Chunk(Sammeln.Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await transaktion.FuehreAusAsync(ErsetzeBeschreibungenDerAufgaben, [new("@Zeilen", System.Text.Json.JsonSerializer.Serialize(scheibe))], ct);
        }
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

    private static GesperrterAufgabenstand LiesStand(SqlDataReader leser) => LiesStandAb(leser, 0);

    // Die Spalten Version, Text, Titel, KlasseId, Schluessel, Faellig ab der Stelle `beginn`.
    private static GesperrterAufgabenstand LiesStandAb(SqlDataReader leser, int beginn)
    {
        int? klasseId = null;
        string? klassenschluessel = null;
        var hatKlasse = !leser.IsDBNull(beginn + 3);
        if (hatKlasse)
        {
            klasseId = leser.GetInt32(beginn + 3);
            klassenschluessel = leser.GetString(beginn + 4);
        }

        DateOnly? faellig = null;
        var hatFaelligkeit = !leser.IsDBNull(beginn + 5);
        if (hatFaelligkeit)
        {
            faellig = leser.GetFieldValue<DateOnly>(beginn + 5);
        }

        return new GesperrterAufgabenstand(leser.GetInt32(beginn), leser.GetString(beginn + 1), leser.GetString(beginn + 2), klasseId, klassenschluessel, faellig);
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

// Ausgang einer Zugsperre: gesperrt mit dem Stand, den die Sperre schützt, von einem anderen gehalten (nur ohne Warten) oder keine solche Aufgabe.
internal abstract record Aufgabensperre
{
    private Aufgabensperre() { }

    public sealed record Gesperrt(int Version) : Aufgabensperre;
    public sealed record Belegt : Aufgabensperre;
    public sealed record Fehlt : Aufgabensperre;
}

internal sealed record GesperrterAufgabenstand(int Version, string Text, string Titel, int? KlasseId, string? Klassenschluessel, DateOnly? Faellig);

internal sealed record Sperrzeile(Guid Id, int Version, string Titel, int? KlasseId, DateOnly? Faellig);

internal sealed record GesperrteAufgabe(Guid Id, GesperrterAufgabenstand Stand);

// Eine geänderte Aufgabe für die Mengenschreibung: der gelesene Stand und die Felder, die sich ändern.
// Eine neue Aufgabe der Mengenform: alles, was die Blöcke des Anlegens je Zeile brauchen.
internal sealed record Neueaufgabe(Guid Id, string Titel, int? KlasseId, DateOnly? Faellig, IReadOnlyList<int> PersonIds, Labelliste Labels,
    IReadOnlyList<(int AnwendungId, string Verweis)> Herkunft);

internal sealed record Standschreibung(Guid Id, int GelesenerStand, Feldaenderungen Aenderungen);

internal sealed record Herkunftsbestand(int Anzahl, bool IstVorhanden);

internal sealed record Zustaendigenbestand(int Anzahl, bool IstGetragen);
