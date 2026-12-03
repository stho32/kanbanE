using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungskuerzelWettlaufTests
{
    [TestCase("Anlegen", false)]
    [TestCase("Anlegen", true)]
    [TestCase("Anderer Wechsel", false)]
    [TestCase("Anderer Wechsel", true)]
    [TestCase("Gleiche Anwendung", false)]
    [TestCase("Ringwechsel", false)]
    [TestCase("Entfernen", false)]
    [TestCase("Entfernen", true)]
    public async Task F5_bis_F9_Wenn_zwei_Schreibwege_ueberlappen_dann_zaehlt_die_Reihenfolge_der_Sperre(string zweiterWeg, bool umgekehrt)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var wiederholungen = 2;
        if (zweiterWeg is "Anlegen" or "Anderer Wechsel")
        {
            wiederholungen = 20;
        }
        await PruefeSchreibreihenfolgeAsync(verbindung, wiederholungen, zweiterWeg, umgekehrt, mitHaken: false);

        for (var lauf = 0; lauf < wiederholungen; lauf++)
        {
            await PruefeSchreibreihenfolgeAsync(verbindung, lauf, zweiterWeg, umgekehrt);
        }
    }

    private static async Task PruefeSchreibreihenfolgeAsync(string verbindung, int lauf, string zweiterWeg, bool umgekehrt, bool mitHaken = true)
    {
        var a = new Anwendung($"a{lauf}", $"Anwendung A {lauf}", null);
        var b = new Anwendung($"b{lauf}", $"Anwendung B {lauf}", null);
        var neu = $"n{lauf}";
        var bestand = new AnwendungRepository(verbindung);
        var wechsel = new AnwendungskuerzelRepository(verbindung);
        Assert.That(await bestand.AnlegenAsync(a, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await bestand.AnlegenAsync(b, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        var zielA = await wechsel.LiesZielAsync(a.Kuerzel, default);
        var zielB = await wechsel.LiesZielAsync(b.Kuerzel, default);
        Assert.That(zielA, Is.Not.Null);
        Assert.That(zielB, Is.Not.Null);

        var steht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task WarteAsync(CancellationToken ct)
        {
            steht.SetResult();
            return weiter.Task.WaitAsync(ct);
        }

        Func<CancellationToken, Task>? haken = null;
        if (mitHaken)
        {
            haken = WarteAsync;
        }

        var wartenderBestand = new AnwendungRepository(verbindung, haken);
        var wartenderWechsel = new AnwendungskuerzelRepository(verbindung, haken);
        var erster = StarteErsteAktion();
        Task<string> zweiter;
        try
        {
            if (mitHaken)
            {
                var haeltSperre = await Task.WhenAny(erster, steht.Task).WaitAsync(TimeSpan.FromSeconds(15));
                Assert.That(haeltSperre, Is.SameAs(steht.Task));
                await ErwarteBlockiertenSchreibplatzAsync(verbindung);
            }
            else
            {
                await erster.WaitAsync(TimeSpan.FromSeconds(15));
            }

            zweiter = StarteZweiteAktion();
            if (mitHaken)
            {
                await WarteAufKonkurrierendenSchreibwegAsync(verbindung, zweiter);
            }
        }
        finally
        {
            weiter.TrySetResult();
            await erster.WaitAsync(TimeSpan.FromSeconds(15));
        }

        Assert.That(await erster, Is.EqualTo("Erfolg"), zweiterWeg);
        var erwartet = "KuerzelVergeben";
        if (zweiterWeg is "Gleiche Anwendung" or "Entfernen")
        {
            erwartet = "Unbekannt";
        }
        Assert.That(await zweiter.WaitAsync(TimeSpan.FromSeconds(15)), Is.EqualTo(erwartet), zweiterWeg);
        var aktuelle = await bestand.LiesAsync();
        var wurdeEntfernt = umgekehrt && zweiterWeg == "Entfernen";
        var erwarteteAnzahl = 1;
        if (wurdeEntfernt)
        {
            erwarteteAnzahl = 0;
        }

        Assert.That(aktuelle.Count(anwendung => anwendung.Kuerzel == neu), Is.EqualTo(erwarteteAnzahl));
        Assert.That(aktuelle.Any(anwendung => anwendung.Kuerzel == a.Kuerzel),
            Is.EqualTo(umgekehrt && zweiterWeg is "Anlegen" or "Anderer Wechsel"));
        Assert.That(await LiesRegisterAsync(verbindung, a.Kuerzel, b.Kuerzel, neu, $"m{lauf}"),
            Is.EqualTo(await ErwartetesRegisterAsync(verbindung, zweiterWeg, umgekehrt, a.Kuerzel, b.Kuerzel, neu, zielA!.Id, zielB!.Id)),
            $"{zweiterWeg} umgekehrt={umgekehrt}: das Register hat genau die erwarteten Zeilen, keine verwaiste und keine doppelte");
        foreach (var kuerzel in new[] { neu, b.Kuerzel, a.Kuerzel })
        {
            await bestand.EntfernenAsync(kuerzel);
        }

        Task<string> StarteErsteAktion()
        {
            if (umgekehrt)
            {
                return ZweiterWegAsync(wartenderBestand, wartenderWechsel);
            }

            return WechsleAsync(wartenderWechsel, zielA!, neu);
        }

        Task<string> StarteZweiteAktion()
        {
            if (umgekehrt)
            {
                return WechsleAsync(wechsel, zielA!, neu);
            }

            return ZweiterWegAsync(bestand, wechsel);
        }

        Task<string> ZweiterWegAsync(AnwendungRepository pflege, AnwendungskuerzelRepository sichererWechsel) =>
            zweiterWeg switch
            {
                "Anlegen" => LegeAnAsync(pflege, new Anwendung(neu, $"Konkurrenz {lauf}", null)),
                "Anderer Wechsel" => WechsleAsync(sichererWechsel, zielB!, neu),
                "Gleiche Anwendung" => WechsleAsync(sichererWechsel, zielA!, $"m{lauf}"),
                "Ringwechsel" => WechsleAsync(sichererWechsel, zielB!, a.Kuerzel),
                "Entfernen" => EntferneAsync(pflege, a.Kuerzel),
                _ => throw new ArgumentOutOfRangeException(nameof(zweiterWeg))
            };
    }

    private static async Task<string> LiesRegisterAsync(string verbindung, params string[] kuerzel) =>
        (string)(await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT COALESCE(STRING_AGG(CONCAT(Kuerzel, '|', AnwendungId, '|', CASE WHEN AbgeloestAm IS NULL THEN 'aktuell' ELSE 'abgeloest' END), ',')
                            WITHIN GROUP (ORDER BY Kuerzel), '')
              FROM dbo.Anwendungskuerzelregister
             WHERE Kuerzel IN ({string.Join(", ", kuerzel.Select(wert => $"'{wert}'"))});
            """))!;

    // Je Ausgang der Matrix (F5–F9) steht fest, welche Registerzeilen übrig bleiben: abgelöst nur das Kürzel, das wirklich gewechselt wurde.
    private static async Task<string> ErwartetesRegisterAsync(string verbindung, string zweiterWeg, bool umgekehrt, string a, string b, string neu,
        int idA, int idB)
    {
        var anlegenZuerst = umgekehrt && zweiterWeg == "Anlegen";
        if (anlegenZuerst)
        {
            var idNeu = await Datenbank.LiesWertAsync(verbindung, $"SELECT Id FROM dbo.Anwendung WHERE Kuerzel = '{neu}';");
            return $"{a}|{idA}|aktuell,{b}|{idB}|aktuell,{neu}|{idNeu}|aktuell";
        }

        if (umgekehrt && zweiterWeg == "Anderer Wechsel")
        {
            return $"{a}|{idA}|aktuell,{b}|{idB}|abgeloest,{neu}|{idB}|aktuell";
        }

        if (umgekehrt && zweiterWeg == "Entfernen")
        {
            return $"{b}|{idB}|aktuell";
        }

        return $"{a}|{idA}|abgeloest,{b}|{idB}|aktuell,{neu}|{idA}|aktuell";
    }

    private static async Task<string> LegeAnAsync(AnwendungRepository repository, Anwendung anwendung) =>
        (await repository.AnlegenAsync(anwendung, 1, Jetzt)).ToString();

    private static async Task<string> EntferneAsync(AnwendungRepository repository, string kuerzel) =>
        (await repository.EntfernenAsync(kuerzel)).Ausgang.ToString();

    private static async Task<string> WechsleAsync(AnwendungskuerzelRepository repository, AnwendungskuerzelZiel ziel, string neu)
    {
        var ergebnis = await repository.WechsleAsync(ziel, neu, 1, Jetzt, default);
        return ergebnis switch
        {
            AnwendungskuerzelErgebnis.Gewechselt => "Erfolg",
            AnwendungskuerzelErgebnis.Abgewiesen { Fehler: "anwendung.unbekannt" } => "Unbekannt",
            AnwendungskuerzelErgebnis.Abgewiesen { Fehler: "anwendung.kuerzel-vergeben" } => "KuerzelVergeben",
            _ => throw new InvalidOperationException($"Unerwarteter Ausgang: {ergebnis}")
        };
    }

    private static async Task ErwarteBlockiertenSchreibplatzAsync(string verbindung)
    {
        await using var probe = new SqlConnection(verbindung);
        await probe.OpenAsync();
        await using var befehl = probe.CreateCommand();
        befehl.CommandText = """
            SET LOCK_TIMEOUT 0;
            SELECT COUNT(*)
              FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Anwendung));
            """;
        var fehler = Assert.ThrowsAsync<SqlException>(async () => await befehl.ExecuteScalarAsync());
        Assert.That(fehler!.Number, Is.EqualTo(1222));
    }

    private static async Task WarteAufKonkurrierendenSchreibwegAsync(string verbindung, Task<string> zweiter)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (!zweiter.IsCompleted)
        {
            var wartet = await Datenbank.ZaehleAsync(verbindung, """
                SELECT COUNT(*)
                  FROM sys.dm_exec_requests
                 WHERE database_id = DB_ID()
                   AND blocking_session_id <> 0;
                """);
            if (wartet > 0)
            {
                return;
            }

            await Task.Delay(20, frist.Token);
        }

        Assert.Fail("Der zweite Schreibweg war fertig, während der erste noch am Haken hielt.");
    }
}
