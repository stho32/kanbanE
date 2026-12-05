using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// Testwelt aus R00051: mi bearbeitet „Entwicklung“, jb ist dort eingeladen; „Login reparieren“ (T1) liegt auf „Entwicklung“ und „Personal“,
// „Gehalt prüfen“ (T3) nur auf „Personal“ (Superadmin), „Zweite“ (T6) auf „Entwicklung“.
internal sealed class Teilaufgabenwelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Zehn = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    private Teilaufgabenwelt(Aufgabenlesewelt lese, Guid login, Guid gehalt, Guid zweite)
    {
        Lese = lese;
        Login = login;
        Gehalt = gehalt;
        Zweite = zweite;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
    }

    public Aufgabenlesewelt Lese { get; }

    public Guid Login { get; }

    public Guid Gehalt { get; }

    public Guid Zweite { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public static async Task<Teilaufgabenwelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
            var login = await lese.LegeAnAsync(lese.Entwicklung, "Login reparieren", "In Arbeit");
            await lese.LegeAuchAufAsync(lese.Personal, "In Arbeit", login);
            var gehalt = await lese.LegeAnAsync(lese.Personal, "Gehalt prüfen", "Zu erledigen");
            var zweite = await lese.LegeAnAsync(lese.Entwicklung, "Zweite", "In Arbeit");
            lese.Welt.Uhr.Jetzt = Zehn;
            return new Teilaufgabenwelt(lese, login, gehalt, zweite);
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public Task<Teilaufgabenergebnis> LegeAnAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string? text, Guid? id = null, Teilaufgabenhaken? haken = null) =>
        new TeilaufgabeAnlegen(Verbindung, Lese.Welt.Uhr, Verteiler, Guid.NewGuid, haken ?? Teilaufgabenhaken.Keine)
            .AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), new Teilaufgabenanlage(KennungOderNull(id), text));

    public Task<Teilaufgabenergebnis> AendereAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, Guid teilaufgabe, Teilaufgabenaenderung aenderung,
        Teilaufgabenhaken? haken = null) =>
        new TeilaufgabeAendern(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Teilaufgabenhaken.Keine)
            .AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), new Teilaufgabenkennung(teilaufgabe), aenderung);

    public Task<Teilaufgabenergebnis> HakeAbAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, Guid teilaufgabe, bool erledigt = true) =>
        AendereAsync(benutzer, aufgabe, teilaufgabe, new Teilaufgabenaenderung(null, erledigt, null, null));

    public Task<Teilaufgabenergebnis> VerschiebeAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, Guid teilaufgabe, Guid? hinter) =>
        AendereAsync(benutzer, aufgabe, teilaufgabe, new Teilaufgabenaenderung(null, null, new Teilaufgabennach(KennungOderNull(hinter)), null));

    public Task<Teilaufgabenergebnis> EntferneAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, IReadOnlyList<Entfernungswunsch> wuensche,
        Teilaufgabenhaken? haken = null) =>
        new TeilaufgabenEntfernen(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Teilaufgabenhaken.Keine).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), wuensche);

    public Task<Teilaufgabenergebnis> StelleWiederHerAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, IReadOnlyList<Guid> kennungen, Teilaufgabenhaken? haken = null) =>
        new TeilaufgabenWiederherstellen(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Teilaufgabenhaken.Keine)
            .AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), kennungen.Select(id => new Teilaufgabenkennung(id)).ToArray());

    public static Entfernungswunsch Wunsch(Guid id, int? version = null) => new(new Teilaufgabenkennung(id), version);

    // Schreibt ein Ereignis der Testumgebung in den Verlauf (etwa einen alten Text, den die heutige Regel abweist).
    public Task<long> SchreibeEreignisAsync(Guid aufgabe, string art, object? alterWert, object? neuerWert = null) =>
        new SqlZugriff().MitVerbindungAsync(Verbindung, sql => sql.InTransaktionAsync(
            tx => new EreignisRepository().AufgabeTeilaufgabeAnhaengenAsync(tx, aufgabe, Mi, art, alterWert, neuerWert, Zehn, CancellationToken.None), CancellationToken.None));

    // Alles, was „unverändert“ heißt: alle Teilaufgaben aller Aufgaben, die Zahl der Teilaufgabenereignisse und der Stand der Aufgaben.
    public async Task<string> GesamtstandAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT CONCAT(
                       (SELECT STRING_AGG(CAST(CONCAT(t.AufgabeId, N'|', t.Id, N'|', t.Position, N'|', t.Text, N'|', t.Erledigt, N'|', t.Version) AS NVARCHAR(MAX)), N'~')
                               WITHIN GROUP (ORDER BY t.Id) FROM dbo.AufgabeTeilaufgabe t), N'#',
                       (SELECT COUNT(*) FROM dbo.AufgabeEreignis e WHERE e.Art LIKE N'teilaufgabe.%'), N'#',
                       (SELECT STRING_AGG(CAST(CONCAT(a.Id, N'|', a.Version, N'|', FORMAT(a.GeaendertAm, 'O')) AS NVARCHAR(MAX)), N'~') WITHIN GROUP (ORDER BY a.Id) FROM dbo.Aufgabe a));
            """))!;

    // Legt an und liefert die Kennung; jedes andere Ergebnis ist ein Fehler der Probe.
    public async Task<Guid> LegeAnUndLiesAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string text)
    {
        var ergebnis = await LegeAnAsync(benutzer, aufgabe, text);
        Assert.That(ergebnis, Is.TypeOf<Teilaufgabenergebnis.Angelegt>());
        return ((Teilaufgabenergebnis.Angelegt)ergebnis).Teilaufgabe.Id;
    }

    public static Teilaufgabeneintrag Eintrag(Teilaufgabenergebnis ergebnis) => ergebnis switch
    {
        Teilaufgabenergebnis.Angelegt angelegt => angelegt.Teilaufgabe,
        Teilaufgabenergebnis.Geaendert geaendert => geaendert.Teilaufgabe,
        Teilaufgabenergebnis.Unveraendert unveraendert => unveraendert.Teilaufgabe,
        _ => throw new AssertionException($"Kein Teilaufgabeneintrag im Ergebnis {ergebnis}.")
    };

    public void StelleUhr(DateTimeOffset jetzt) => Lese.Welt.Uhr.Jetzt = jetzt;

    public string[] Meldungen() =>
        Verteiler.Meldungen.Select(meldung =>
            $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

    // Reihenfolge der Aufgabe als Text in Positionsfolge.
    public async Task<string[]> ReihenfolgeAsync(Guid aufgabe)
    {
        var text = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(Text AS NVARCHAR(MAX)), '~') WITHIN GROUP (ORDER BY Position)
              FROM dbo.AufgabeTeilaufgabe
             WHERE AufgabeId = '{aufgabe}';
            """);
        if (text is not string zeilen)
        {
            return [];
        }

        return zeilen.Split('~');
    }

    // Position|Kennung|Text|erledigt|Stand je Zeile; Positionen müssen 1…n sein (O2).
    public async Task<string[]> ZeilenAsync(Guid aufgabe)
    {
        var text = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(CONCAT(Position, '|', LOWER(CONVERT(VARCHAR(36), Id)), '|', Text, '|', Erledigt, '|', Version) AS NVARCHAR(MAX)), '~')
                   WITHIN GROUP (ORDER BY Position)
              FROM dbo.AufgabeTeilaufgabe
             WHERE AufgabeId = '{aufgabe}';
            """);
        if (text is not string zeilen)
        {
            return [];
        }

        return zeilen.Split('~');
    }

    // Wartet, bis eine zweite Sitzung dieser Datenbank an einer Sperre hängt (belegter Eintritt in die Sperre der Aufgabe), statt eine Zeit zu raten.
    public async Task WarteBisEinZugriffAnDerSperreHaengtAsync()
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            var wartende = await Datenbank.ZaehleAsync(Verbindung, """
                SELECT COUNT(*)
                  FROM sys.dm_exec_requests
                 WHERE database_id = DB_ID()
                   AND blocking_session_id <> 0
                   AND wait_type LIKE N'LCK[_]M[_]%';
                """);
            if (wartende > 0)
            {
                return;
            }

            await Task.Delay(25);
        }

        Assert.Fail("Kein Zugriff hängte innerhalb von 30 Sekunden an der Sperre der Aufgabe.");
    }

    // Liest die Zeilen einer Aufgabe auch aus einer noch offenen Transaktion (Dirty Read): beweist, was zwischen zwei Schritten schon eingefügt ist.
    public Task<int> ZaehleUnbestaetigteAsync(Guid aufgabe) =>
        Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeTeilaufgabe WITH (NOLOCK) WHERE AufgabeId = '{aufgabe}';");

    public Task<int> AnzahlAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeTeilaufgabe;");

    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var text = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(CONCAT(Art, '|', ISNULL(AlterWert, N'-'), '|', ISNULL(NeuerWert, N'-'), '|', BenutzerId, '|', PersonId) AS NVARCHAR(MAX)), '~')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}'
               AND Art LIKE 'teilaufgabe.%';
            """);
        if (text is not string zeilen)
        {
            return [];
        }

        return zeilen.Split('~');
    }

    public async Task<string> StandAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Version, '|', FORMAT(GeaendertAm, 'yyyy-MM-ddTHH:mm:ss.fffffffzzz'), '|', GeaendertVonBenutzerId)
              FROM dbo.Aufgabe
             WHERE Id = '{aufgabe}';
            """))!;

    // Füllt eine Aufgabe bis zur Zahl mit Teilaufgaben, am Schreibweg vorbei (die Obergrenze ist 100).
    public Task FuelleAsync(Guid aufgabe, int anzahl) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                            GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
        SELECT NEWID(), '{aufgabe}', n.Zahl, CONCAT(N'T', n.Zahl), SYSDATETIMEOFFSET(), b.Id, b.PersonId, SYSDATETIMEOFFSET(), b.Id, b.PersonId
          FROM (SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Zahl FROM sys.all_objects) n
          CROSS JOIN (SELECT TOP (1) Id, PersonId FROM dbo.Benutzer ORDER BY Id) b;
        """);

    public Task<Aufgabenleseergebnis> LiesAsync(AngemeldeterBenutzer benutzer, Guid aufgabe) => Lese.LiestAsync(benutzer, aufgabe.ToString("D"));

    private static Teilaufgabenkennung? KennungOderNull(Guid? id)
    {
        if (id is Guid wert)
        {
            return new Teilaufgabenkennung(wert);
        }

        return null;
    }

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
