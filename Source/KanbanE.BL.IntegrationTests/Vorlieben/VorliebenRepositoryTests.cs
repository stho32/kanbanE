using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Vorlieben;

namespace KanbanE.BL.IntegrationTests.Vorlieben;

// B0966 (R00099; Angriffsmatrix I0163 B7, E10, G1, G2, H6, L3, L4): lesen und schreiben je Benutzer gegen SQL Server.
[TestFixture]
public sealed class VorliebenRepositoryTests
{
    [Test]
    public async Task Wenn_die_Datenbank_beim_Schreiben_abweist_dann_bleiben_beide_Felder_wie_zuvor()
    {
        await using var welt = await Welt.AnlegenAsync();
        var vorher = await welt.Repository.SetzeAsync(welt.Mi, new(Thema.Hell, true), Jetzt, default);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            ALTER TABLE dbo.Benutzervorliebe ADD CONSTRAINT CK_Schreibprobe CHECK (Tastenkuerzel = 1);
            """);
        var setzen = new VorliebenSetzen(welt.Repository, TimeProvider.System);

        var antwort = await setzen.SetzeAsync(welt.Mi, [new("thema", "dunkel"), new("tastenkuerzel", null, false)]);

        Assert.That(antwort, Is.TypeOf<Vorliebenergebnis.Ueberlastet>());
        Assert.That(await welt.Repository.LiesAsync(welt.Mi, default), Is.EqualTo(vorher));
        Assert.That(await welt.GeaendertAmAsync(welt.Mi), Is.EqualTo(Jetzt));
    }

    [Test]
    public void Wenn_die_Wahl_gespeichert_wird_dann_ist_sie_kein_Recht_und_kein_SQL_Text()
    {
        var quelle = Welt.Quellordner();
        foreach (var projekt in new[] { "KanbanE.BL", "KanbanE.Web" })
        {
            var fremde = Directory.GetFiles(Path.Combine(quelle, projekt), "*.cs", SearchOption.AllDirectories)
                .Where(p => !p.Contains("/Vorlieben/") && !p.Contains("/obj/"));
            foreach (var datei in fremde)
                Assert.That(File.ReadAllText(datei), Does.Not.Contain("Tastenkuerzel").IgnoreCase, datei);
        }
        var text = File.ReadAllText(Path.Combine(quelle, "KanbanE.BL", "Vorlieben", "VorliebenRepository.cs"));
        var aenderungen = System.Text.RegularExpressions.Regex.Matches(text, @"UPDATE dbo\.Benutzervorliebe\s+SET ([^;]+?)OUTPUT");
        var felder = aenderungen.Select(treffer => treffer.Groups[1].Value).ToArray();
        Assert.That(felder.Count(s => s.Contains("Thema")), Is.EqualTo(2));
        Assert.That(felder.Count(s => s.Contains("Tastenkuerzel")), Is.EqualTo(2));
        Assert.That(felder, Has.Length.EqualTo(3), "Je eine feste Anweisung für Thema, Tastenwahl und beide gemeinsam");
        Assert.That(text, Does.Contain("@Tastenkuerzel").And.Not.Contain("Vorliebenfeld").And.Not.Contain("$\""));
        Assert.That(text, Does.Contain("WITH (UPDLOCK, HOLDLOCK)").And.Contain("InTransaktionAsync"));
    }

    [Test]
    public async Task Wenn_zwei_erste_Teilwahlen_konkurrieren_dann_bleibt_eine_vollstaendige_Zeile()
    {
        await using var welt = await Welt.AnlegenAsync();
        var setzen = new VorliebenSetzen(welt.Repository, TimeProvider.System);
        for (var lauf = 0; lauf < 150; lauf++)
        {
            var id = await welt.LegeFrischenBenutzerAnAsync(lauf);
            var tor = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var erste = (lauf % 3) switch
            {
                0 => new Vorliebenfeld("thema", "dunkel"),
                1 => new Vorliebenfeld("thema", "hell"),
                _ => new Vorliebenfeld("tastenkuerzel", null, true)
            };
            var zweite = new Vorliebenfeld("tastenkuerzel", null, false);
            async Task Schreibe(Vorliebenfeld feld)
            {
                await tor.Task;
                Assert.That(await setzen.SetzeAsync(id, [feld]), Is.TypeOf<Vorliebenergebnis.Gesetzt>());
            }
            if (lauf % 2 == 0) (erste, zweite) = (zweite, erste);
            var beide = Task.WhenAll(Schreibe(erste), Schreibe(zweite));
            tor.SetResult();
            await beide;
            var satz = await welt.Repository.LiesAsync(id, CancellationToken.None);
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(lauf + 1));
            Assert.That(satz!.Thema, Is.EqualTo(new[] { Thema.Dunkel, Thema.Hell, Thema.System }[lauf % 3]));
            if (lauf % 3 != 2) Assert.That(satz.Tastenkuerzel, Is.False);
        }
    }

    [Test]
    public async Task Wenn_eine_Teilwahl_auf_fuenfzig_andere_trifft_dann_bleibt_sie_erhalten()
    {
        await using var welt = await Welt.AnlegenAsync();
        var setzen = new VorliebenSetzen(welt.Repository, TimeProvider.System);
        async Task Schreibe(params Vorliebenfeld[] felder) =>
            Assert.That(await setzen.SetzeAsync(welt.Mi, felder), Is.TypeOf<Vorliebenergebnis.Gesetzt>());
        Vorliebenfeld dunkel = new("thema", "dunkel");
        Vorliebenfeld hell = new("thema", "hell");
        Vorliebenfeld an = new("tastenkuerzel", null, true);
        Vorliebenfeld aus = new("tastenkuerzel", null, false);
        for (var lauf = 0; lauf < 50; lauf++)
        {
            await Schreibe(dunkel, an);
            var themen = new[] { hell, new("thema", "system") };
            await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Schreibe(themen[i % 2])).Append(Schreibe(aus)));
            Assert.That((await welt.Repository.LiesAsync(welt.Mi, default))!.Tastenkuerzel, Is.False);
            var tasten = new[] { aus, an };
            await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Schreibe(tasten[i % 2])).Append(Schreibe(dunkel)));
            Assert.That((await welt.Repository.LiesAsync(welt.Mi, default))!.Thema, Is.EqualTo(Thema.Dunkel));
        }
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.Repository.LiesAsync(welt.Jb, default), Is.Null);
    }

    private static readonly DateTimeOffset Jetzt = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Ohne_Zeile_liest_das_Repository_null_und_legt_beim_Lesen_nichts_an()
    {
        await using var welt = await Welt.AnlegenAsync();

        var satz = await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None);

        Assert.That(satz, Is.Null);
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Mi_setzt_dunkel_dann_liest_mi_dunkel_und_jb_nichts_und_ein_zweites_Setzen_ersetzt_die_Zeile()
    {
        await using var welt = await Welt.AnlegenAsync();

        var gesetzt = await welt.Repository.SetzeAsync(welt.Mi, new(Thema.Dunkel, null), Jetzt, CancellationToken.None);

        Assert.That(gesetzt, Is.EqualTo(new Anzeigevorlieben(Thema.Dunkel)));
        Assert.That(await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None), Is.EqualTo(new Anzeigevorlieben(Thema.Dunkel)));
        Assert.That(await welt.Repository.LiesAsync(welt.Jb, CancellationToken.None), Is.Null, "jb sieht den Satz von mi nie");

        await welt.Repository.SetzeAsync(welt.Mi, new(Thema.Hell, null), Jetzt.AddMinutes(1), CancellationToken.None);
        await welt.Repository.SetzeAsync(welt.Mi, new(Thema.Hell, null), Jetzt.AddMinutes(2), CancellationToken.None);

        Assert.That(await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None), Is.EqualTo(new Anzeigevorlieben(Thema.Hell)));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "eine Zeile, auch nach dreimal Setzen");
        Assert.That(await welt.GeaendertAmAsync(welt.Mi), Is.EqualTo(Jetzt.AddMinutes(2)));
    }

    [Test]
    public async Task Eine_stillgelegte_Person_behaelt_ihre_Zeile_und_die_Zeile_von_jb_aendert_sich_nie()
    {
        await using var welt = await Welt.AnlegenAsync();
        await welt.Repository.SetzeAsync(welt.Jb, new(Thema.Hell, null), Jetzt, CancellationToken.None);
        await welt.Repository.SetzeAsync(welt.Mi, new(Thema.Dunkel, null), Jetzt, CancellationToken.None);

        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Anmeldename = N'mi';");

        Assert.That(await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None), Is.EqualTo(new Anzeigevorlieben(Thema.Dunkel)));
        Assert.That(await welt.Repository.LiesAsync(welt.Jb, CancellationToken.None), Is.EqualTo(new Anzeigevorlieben(Thema.Hell)));
    }

    [Test]
    public async Task Zwei_erste_Schreibvorgaenge_gleichzeitig_legen_eine_Zeile_an_und_beide_gelingen()
    {
        await using var welt = await Welt.AnlegenAsync();
        for (var lauf = 0; lauf < 20; lauf++)
        {
            var benutzer = await welt.LegeFrischenBenutzerAnAsync(lauf);
            var tor = new TaskCompletionSource();

            var hell = Task.Run(async () =>
            {
                await tor.Task;
                return await welt.Repository.SetzeAsync(benutzer, new(Thema.Hell, null), Jetzt, CancellationToken.None);
            });
            var dunkel = Task.Run(async () =>
            {
                await tor.Task;
                return await welt.Repository.SetzeAsync(benutzer, new(Thema.Dunkel, null), Jetzt, CancellationToken.None);
            });
            tor.SetResult();
            await Task.WhenAll(hell, dunkel);

            var gelesen = await welt.Repository.LiesAsync(benutzer, CancellationToken.None);
            Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Benutzervorliebe WHERE BenutzerId = {benutzer};"), Is.EqualTo(1),
                $"Lauf {lauf}: genau eine Zeile");
            Assert.That(gelesen!.Thema, Is.AnyOf(Thema.Hell, Thema.Dunkel), $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Fuenfzig_gleichzeitige_Schreibvorgaenge_enden_ohne_Fehler_mit_einem_der_gesendeten_Werte()
    {
        await using var welt = await Welt.AnlegenAsync();
        Thema[] werte = [Thema.Hell, Thema.Dunkel, Thema.System];

        var aufrufe = Enumerable.Range(0, 50)
            .Select(nummer => Task.Run(() => welt.Repository.SetzeAsync(welt.Mi, new(werte[nummer % 3], null), Jetzt.AddSeconds(nummer), CancellationToken.None)));
        await Task.WhenAll(aufrufe);

        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That((await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None))!.Thema, Is.AnyOf(Thema.Hell, Thema.Dunkel, Thema.System));
    }

    [Test]
    public async Task Ist_die_Datenbank_nicht_erreichbar_dann_wirft_das_Repository_ueberlastet_und_das_Lesen_ebenso()
    {
        var repository = new VorliebenRepository(SqlServerZugang.VerbindungszeichenfolgeMitDatenbank("kanbanE_Test_gibt_es_nicht"));

        Assert.ThrowsAsync<VorliebenUeberlastetException>(() => repository.SetzeAsync(1, new(Thema.Dunkel, null), Jetzt, CancellationToken.None));
        Assert.ThrowsAsync<VorliebenUeberlastetException>(() => repository.LiesAsync(1, CancellationToken.None));
        await Task.CompletedTask;
    }

    [Test]
    public void Nur_das_Repository_beruehrt_die_Tabelle_und_jede_Abfrage_traegt_die_Benutzerbindung()
    {
        var quelle = File.ReadAllText(Path.Combine(Welt.Quellordner(), "KanbanE.BL", "Vorlieben", "VorliebenRepository.cs"));

        Assert.That(System.Text.RegularExpressions.Regex.Matches(quelle, @"BenutzerId\s*=\s*@BenutzerId").Count, Is.GreaterThanOrEqualTo(3),
            "Lesen, Sperre und Ändern binden je an den Benutzer");
        var fremde = Directory.GetFiles(Welt.Quellordner(), "*.cs", SearchOption.AllDirectories)
            .Where(datei => !datei.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !datei.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(datei => !datei.Contains("Tests") && !datei.EndsWith("VorliebenRepository.cs", StringComparison.Ordinal))
            .Where(datei => File.ReadAllText(datei).Contains("dbo.Benutzervorliebe", StringComparison.Ordinal))
            .ToList();
        Assert.That(fremde, Is.Empty, "kein anderer Typ benutzt die Tabelle (L3)");
    }

    private sealed class Welt : IAsyncDisposable
    {
        private readonly Testdatenbank _datenbank;

        private Welt(Testdatenbank datenbank, int mi, int jb)
        {
            _datenbank = datenbank;
            Mi = mi;
            Jb = jb;
            Repository = new VorliebenRepository(datenbank.Verbindungszeichenfolge);
        }

        public int Mi { get; }

        public int Jb { get; }

        public VorliebenRepository Repository { get; }

        public string Verbindung => _datenbank.Verbindungszeichenfolge;

        public static async Task<Welt> AnlegenAsync()
        {
            var datenbank = await Testdatenbank.AnlegenAsync();
            var verbindung = datenbank.Verbindungszeichenfolge;
            await new MigrationenEinspielen().EinspielenAsync(verbindung, Jetzt);
            await Datenbank.FuehreAusAsync(verbindung, """
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                     VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET()), (N'jb', N'Jb', 1, SYSDATETIMEOFFSET());

                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET()
                       FROM dbo.Person p;
                """);
            var mi = Convert.ToInt32(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi';"));
            var jb = Convert.ToInt32(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'jb';"));
            return new Welt(datenbank, mi, jb);
        }

        public async Task<int> LegeFrischenBenutzerAnAsync(int nummer)
        {
            var kuerzel = $"f{nummer}";
            await Datenbank.FuehreAusAsync(Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'{kuerzel}', N'Frisch', 1, SYSDATETIMEOFFSET());
                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET() FROM dbo.Person p WHERE p.Kuerzel = N'{kuerzel}';
                """);
            return Convert.ToInt32(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'{kuerzel}';"));
        }

        public Task<int> ZeilenAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.Benutzervorliebe;");

        public async Task<DateTimeOffset> GeaendertAmAsync(int benutzerId) =>
            (DateTimeOffset)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT GeaendertAm FROM dbo.Benutzervorliebe WHERE BenutzerId = {benutzerId};"))!;

        // Der Quelltext liegt im Arbeitsbaum, die Programme im Build-Ziel: der Pfad dieser Datei führt zum Ordner Source.
        public static string Quellordner([System.Runtime.CompilerServices.CallerFilePath] string dieseDatei = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(dieseDatei)!, "..", ".."));

        public ValueTask DisposeAsync() => _datenbank.DisposeAsync();
    }
}
