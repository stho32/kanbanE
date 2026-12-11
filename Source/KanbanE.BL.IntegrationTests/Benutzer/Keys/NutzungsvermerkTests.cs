using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Serilog;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

// R00111 K15 (I0032, F0066, B1126), PO 7, A00110: der Zeitpunkt wird auch bei einer Abweisung vermerkt, die Person nur bei einem zugelassenen Aufruf,
// höchstens eine Schreibung je Key und Minute. Gemessen wird mit dem Zähler der Schreibaufrufe, die SQL Server erreichen, nie mit der Wanduhr.
[TestFixture]
public sealed class NutzungsvermerkTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Test]
    public async Task K15a_Wenn_der_erste_Aufruf_der_Minute_abgewiesen_ist_dann_steht_der_Zeitpunkt_und_die_Person_bleibt_und_ein_zugelassener_Zweiter_schreibt_nicht_mehr()
    {
        await using var fall = await FallAsync();
        await fall.AufrufAsync(Beginn.AddMinutes(1), fall.Alt);
        fall.ZaehlerZuruecksetzen();

        await fall.AufrufAsync(Beginn.AddMinutes(5), null);

        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(5), fall.Alt)), "Zeitpunkt neu, Person unverändert");
        Assert.That(fall.Schreibaufrufe, Is.EqualTo(1));

        await fall.AufrufAsync(Beginn.AddMinutes(5).AddSeconds(30), fall.Entw);

        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(5), fall.Alt)), "(b) die Person ändert nach einer Abweisung derselben Minute niemand");
        Assert.That(fall.Schreibaufrufe, Is.EqualTo(1), "(b) Zähler bleibt 1");
    }

    [Test]
    public async Task K15c_Wenn_der_erste_Aufruf_der_Minute_zugelassen_ist_dann_stehen_Zeitpunkt_und_Person()
    {
        await using var fall = await FallAsync();
        await fall.AufrufAsync(Beginn.AddMinutes(1), fall.Alt);
        fall.ZaehlerZuruecksetzen();

        await fall.AufrufAsync(Beginn.AddMinutes(5), fall.Entw);

        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(5), fall.Entw)));
        Assert.That(fall.Schreibaufrufe, Is.EqualTo(1));
    }

    [Test]
    public async Task K15_Wenn_zehn_Personen_und_Abweisungen_in_derselben_Minute_rufen_dann_schreibt_der_Vermerk_einmal_und_die_Person_des_Ersten_bleibt()
    {
        await using var fall = await FallAsync();
        await fall.AufrufAsync(Beginn.AddMinutes(1), fall.Alt);
        fall.ZaehlerZuruecksetzen();
        int?[] personen = [fall.Entw, null, fall.Alt, null, fall.Entw, fall.Alt, null, fall.Entw, fall.Alt, fall.Entw];

        foreach (var (person, nummer) in personen.Select((person, nummer) => (person, nummer)))
        {
            await fall.AufrufAsync(Beginn.AddMinutes(10).AddSeconds(nummer), person);
        }

        Assert.That(fall.Schreibaufrufe, Is.EqualTo(1), "Mutant „alte Bedingung Person gewechselt“ ergäbe 10");
        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(10), fall.Entw)));

        await fall.AufrufAsync(Beginn.AddMinutes(11), fall.Alt);

        Assert.That(fall.Schreibaufrufe, Is.EqualTo(2), "die nächste Minute schreibt wieder");
        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(11), fall.Alt)));
    }

    [Test]
    public async Task K15_Wenn_ein_offener_Strom_den_Key_prueft_dann_schreibt_der_Herzschlag_nie()
    {
        await using var fall = await FallAsync();
        await fall.AufrufAsync(Beginn.AddMinutes(1), fall.Entw);
        fall.ZaehlerZuruecksetzen();

        for (var takt = 0; takt < 5; takt++)
        {
            fall.Uhr.Jetzt = Beginn.AddMinutes(20 + takt);
            Assert.That(await fall.Aufloesung.PruefeAsync(fall.KeyId, Ct), Is.Not.Null);
        }

        Assert.That(fall.Schreibaufrufe, Is.Zero);
        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(1), fall.Entw)));
    }

    [Test]
    public async Task K15_Wenn_der_allererste_Aufruf_abgewiesen_ist_dann_steht_ein_Zeitpunkt_ohne_Person()
    {
        await using var fall = await FallAsync();

        await fall.AufrufAsync(Beginn.AddMinutes(3), null);

        Assert.That(await fall.StandAsync(), Is.EqualTo(Stand(Beginn.AddMinutes(3), null)));
        var liste = await fall.Repository.LiesEigeneAsync(fall.BenutzerId, Ct);
        var eintraege = new List<Keyeintrag>();
        foreach (var key in liste)
        {
            eintraege.Add(key);
        }

        var eintrag = eintraege.Single();
        Assert.That(eintrag.ZuletztBenutztAm, Is.EqualTo(Beginn.AddMinutes(3)));
        Assert.That(eintrag.ZuletztAls, Is.Null, "die Liste zeigt „–“ statt einer erfundenen Person");
    }

    private static (DateTimeOffset? Zeit, int? Person) Stand(DateTimeOffset zeit, int? person) => (zeit, person);

    private static async Task<Vermerkfall> FallAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        try
        {
            await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Beginn, Ct);
            await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                     VALUES (N'mi', N'Person mi', 1, SYSDATETIMEOFFSET()), (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET()),
                            (N'alt', N'Alt', 2, SYSDATETIMEOFFSET());

                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     SELECT p.Id, N'mi', 'Test-Hash', 0, 0, SYSDATETIMEOFFSET()
                       FROM dbo.Person p
                      WHERE p.Kuerzel = N'mi';
                """);
            var fall = new Vermerkfall(datenbank);
            await fall.LegeKeyAnAsync();
            return fall;
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }

    private sealed class Vermerkfall(Testdatenbank datenbank) : IAsyncDisposable
    {
        private readonly GestellteZeit _uhr = new() { Jetzt = Beginn };
        private int _schreibaufrufe;
        private string _schluessel = "";

        public ApiKeyRepository Repository { get; } = new(datenbank.Verbindungszeichenfolge);

        public GestellteZeit Uhr => _uhr;

        public Guid KeyId { get; private set; }

        public int BenutzerId { get; private set; }

        public int Entw { get; private set; }

        public int Alt { get; private set; }

        public int Schreibaufrufe => _schreibaufrufe;

        public Schluesselaufloesung Aufloesung { get; private set; } = null!;

        public void ZaehlerZuruecksetzen() => _schreibaufrufe = 0;

        public async Task LegeKeyAnAsync()
        {
            BenutzerId = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer");
            Entw = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'entw'");
            Alt = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'alt'");
            var eintrag = new Keyeintrag(Guid.NewGuid(), "factory", Beginn, null);
            _schluessel = Schluesselwert.StelleAus(new Zufall().Bytes(Schluesselwert.ZufallInByte));
            var ausgang = await Repository.LegeAnAsync(BenutzerId, eintrag, Schluesselwert.HashVon(_schluessel), Ct);
            Assert.That(ausgang, Is.EqualTo(Keyanlegeausgang.Angelegt));
            KeyId = eintrag.Id;
            Aufloesung = new Schluesselaufloesung(Repository.FindeBenutzerZumKeyAsync, Repository.FindeBenutzerZurKeyIdAsync, async (key, minute, person, ct) =>
            {
                Interlocked.Increment(ref _schreibaufrufe);
                await Repository.VermerkeNutzungAsync(key, minute, person, ct);
            }, _uhr, new LoggerConfiguration().CreateLogger());
        }

        // Ein Aufruf mit gültigem Key: auflösen, dann genau ein Vermerk (personId null = abgewiesener Aufruf).
        public async Task AufrufAsync(DateTimeOffset zeit, int? personId)
        {
            _uhr.Jetzt = zeit;
            var ergebnis = await Aufloesung.AufloesenAsync(_schluessel, Ct);
            Assert.That(ergebnis.Nutzung, Is.Not.Null);
            await Aufloesung.VermerkeNutzungAsync(ergebnis.Nutzung!, personId, Ct);
        }

        public async Task<(DateTimeOffset? Zeit, int? Person)> StandAsync()
        {
            var zeile = await Repository.FindeBenutzerZurKeyIdAsync(KeyId, Ct);
            return (zeile?.ZuletztBenutztAm, zeile?.ZuletztAlsPersonId);
        }

        public ValueTask DisposeAsync() => datenbank.DisposeAsync();
    }

    private sealed class GestellteZeit : TimeProvider
    {
        public DateTimeOffset Jetzt { get; set; }

        public override DateTimeOffset GetUtcNow() => Jetzt;
    }
}
