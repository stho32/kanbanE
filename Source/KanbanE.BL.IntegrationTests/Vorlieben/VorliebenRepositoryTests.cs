using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Vorlieben;

namespace KanbanE.BL.IntegrationTests.Vorlieben;

// B0966 (R00099; Angriffsmatrix I0163 B7, E10, G1, G2, H6, L3, L4): lesen und schreiben je Benutzer gegen SQL Server.
[TestFixture]
public sealed class VorliebenRepositoryTests
{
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

        var gesetzt = await welt.Repository.SetzeThemaAsync(welt.Mi, Thema.Dunkel, Jetzt, CancellationToken.None);

        Assert.That(gesetzt, Is.EqualTo(new Anzeigevorlieben(Thema.Dunkel)));
        Assert.That(await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None), Is.EqualTo(new Anzeigevorlieben(Thema.Dunkel)));
        Assert.That(await welt.Repository.LiesAsync(welt.Jb, CancellationToken.None), Is.Null, "jb sieht den Satz von mi nie");

        await welt.Repository.SetzeThemaAsync(welt.Mi, Thema.Hell, Jetzt.AddMinutes(1), CancellationToken.None);
        await welt.Repository.SetzeThemaAsync(welt.Mi, Thema.Hell, Jetzt.AddMinutes(2), CancellationToken.None);

        Assert.That(await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None), Is.EqualTo(new Anzeigevorlieben(Thema.Hell)));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "eine Zeile, auch nach dreimal Setzen");
        Assert.That(await welt.GeaendertAmAsync(welt.Mi), Is.EqualTo(Jetzt.AddMinutes(2)));
    }

    [Test]
    public async Task Eine_stillgelegte_Person_behaelt_ihre_Zeile_und_die_Zeile_von_jb_aendert_sich_nie()
    {
        await using var welt = await Welt.AnlegenAsync();
        await welt.Repository.SetzeThemaAsync(welt.Jb, Thema.Hell, Jetzt, CancellationToken.None);
        await welt.Repository.SetzeThemaAsync(welt.Mi, Thema.Dunkel, Jetzt, CancellationToken.None);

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
                return await welt.Repository.SetzeThemaAsync(benutzer, Thema.Hell, Jetzt, CancellationToken.None);
            });
            var dunkel = Task.Run(async () =>
            {
                await tor.Task;
                return await welt.Repository.SetzeThemaAsync(benutzer, Thema.Dunkel, Jetzt, CancellationToken.None);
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
            .Select(nummer => Task.Run(() => welt.Repository.SetzeThemaAsync(welt.Mi, werte[nummer % 3], Jetzt.AddSeconds(nummer), CancellationToken.None)));
        await Task.WhenAll(aufrufe);

        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That((await welt.Repository.LiesAsync(welt.Mi, CancellationToken.None))!.Thema, Is.AnyOf(Thema.Hell, Thema.Dunkel, Thema.System));
    }

    [Test]
    public async Task Ist_die_Datenbank_nicht_erreichbar_dann_wirft_das_Repository_ueberlastet_und_das_Lesen_ebenso()
    {
        var repository = new VorliebenRepository(SqlServerZugang.VerbindungszeichenfolgeMitDatenbank("kanbanE_Test_gibt_es_nicht"));

        Assert.ThrowsAsync<VorliebenUeberlastetException>(() => repository.SetzeThemaAsync(1, Thema.Dunkel, Jetzt, CancellationToken.None));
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
