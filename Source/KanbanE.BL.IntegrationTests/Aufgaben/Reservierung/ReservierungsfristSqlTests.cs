using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// Äquivalenzwächter der Angriffsmatrix I0037 E1–E9 (ADR-0099 Festlegung 2): dieselbe Antwort in C# (Reservierungsfrist.Gilt), im Lesen (SQL-Sicht) und im Versuch
// einer anderen Instanz, über Offsets und Rundung. Genau 24 Stunden ist frei; eine Tick zu früh frei wäre eine doppelte Vergabe.
[TestFixture]
public sealed class ReservierungsfristSqlTests
{
    private static readonly TimeSpan Tag = TimeSpan.FromHours(24);

    public static IEnumerable<TestCaseData> Faelle()
    {
        var abstaende = new (string Name, TimeSpan Abstand, bool Lebend)[]
        {
            ("minus 24 h minus 1 Tick", -Tag - TimeSpan.FromTicks(1), false),
            ("minus 24 h", -Tag, false),
            ("minus 24 h plus 1 Tick", -Tag + TimeSpan.FromTicks(1), true),
            ("minus 24 h minus 1 ms", -Tag - TimeSpan.FromMilliseconds(1), false),
            ("minus 24 h plus 1 ms", -Tag + TimeSpan.FromMilliseconds(1), true),
            ("minus 24 h minus 1 µs", -Tag - TimeSpan.FromTicks(10), false),
            ("minus 24 h plus 1 µs", -Tag + TimeSpan.FromTicks(10), true),
            ("minus 23 h 59 min 59 s", -Tag + TimeSpan.FromSeconds(1), true),
            ("jetzt", TimeSpan.Zero, true),
            ("plus 1 h (Uhr sprang zurück)", TimeSpan.FromHours(1), true)
        };
        foreach (var offsetInStunden in new[] { 0, 14, -12 })
        {
            foreach (var (name, abstand, lebend) in abstaende)
            {
                yield return new TestCaseData(offsetInStunden, abstand, lebend).SetName($"E_Offset_{offsetInStunden}_{name}");
            }
        }
    }

    [TestCaseSource(nameof(Faelle))]
    public async Task Wenn_der_Beginn_zur_Grenze_liegt_dann_antworten_C_Lesen_und_Versuch_gleich(int offsetInStunden, TimeSpan abstand, bool erwartetLebend)
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var jetzt = Reservierungswelt.Jetzt.AddTicks(1234567);
        welt.Uhr.Jetzt = jetzt;
        var beginn = (jetzt + abstand).ToOffset(TimeSpan.FromHours(offsetInStunden));
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", beginn);

        var inCSharp = Reservierungsfrist.Gilt(beginn, jetzt);
        var gelesen = (await welt.LiestAsync(welt.Hu, welt.Login)).Kopf.Reservierung is not null;
        var versuch = await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");

        Assert.That(inCSharp, Is.EqualTo(erwartetLebend), "C#");
        Assert.That(gelesen, Is.EqualTo(erwartetLebend), "Lesen");
        var warVergeben = versuch is Reservierungsergebnis.Vergeben;
        Assert.That(warVergeben, Is.EqualTo(erwartetLebend), "Versuch");
        if (!erwartetLebend)
        {
            Assert.That(((Reservierungsergebnis.Reserviert)versuch).Art, Is.EqualTo(Reservierungsart.Uebernommen));
        }
    }

    [Test]
    public async Task Wenn_das_Lesen_nach_dem_Ablauf_geschieht_dann_gleicht_die_Antwort_byte_fuer_byte_einer_nie_reservierten_Aufgabe()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var nie = await welt.LiestAsync(welt.Hu, welt.Login);
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Reservierungswelt.Jetzt - Tag);

        var abgelaufen = await welt.LiestAsync(welt.Hu, welt.Login);

        Assert.That(abgelaufen.Kopf, Is.EqualTo(nie.Kopf));
        Assert.That(abgelaufen.DarfBearbeiten, Is.EqualTo(nie.DarfBearbeiten));
        Assert.That(abgelaufen.Kopf.Reservierung, Is.Null);
    }

    [Test]
    public async Task Wenn_die_eigene_Zeile_nach_25_oder_23_Stunden_reserviert_wird_dann_uebernimmt_sie_mit_Historie_oder_verlaengert_ohne()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Reservierungswelt.Jetzt.AddHours(-25));
        var uebernommen = (Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        Assert.That(uebernommen.Art, Is.EqualTo(Reservierungsart.Uebernommen));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        var alterWert = (string)(await KanbanE.BL.IntegrationTests.Testhilfen.Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT AlterWert FROM dbo.AufgabeEreignis WHERE Art = N'aufgabe.reserviert';"))!;
        Assert.That(alterWert, Does.Contain("\"instanz\":\"lauf-7\""));

        await welt.SetzeBeginnAsync(welt.Login, Reservierungswelt.Jetzt.AddHours(-23));
        var verlaengert = (Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

        Assert.That(verlaengert.Art, Is.EqualTo(Reservierungsart.Verlaengert));
        Assert.That(verlaengert.Bild.Beginn, Is.EqualTo(Reservierungswelt.Jetzt));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1), "Verlängern schreibt keine Historie");
    }

    [Test]
    public async Task Wenn_die_Uhr_auf_eine_Sommerzeitgrenze_faellt_dann_bleibt_die_Frist_absolut_24_Stunden()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var beginn = new DateTimeOffset(2026, 10, 24, 12, 0, 0, TimeSpan.Zero);
        welt.Uhr.Jetzt = beginn;
        var bild = ((Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7")).Bild;

        Assert.That(bild.LaeuftAb, Is.EqualTo(new DateTimeOffset(2026, 10, 25, 12, 0, 0, TimeSpan.Zero)));
        Assert.That(bild.LaeuftAb - bild.Beginn, Is.EqualTo(Tag));
    }

    [Test]
    public async Task Wenn_die_Uhr_Nachkommastellen_hat_dann_sind_Beginn_in_Antwort_und_Lesen_gleich_und_laeuftAb_genau_24_Stunden_danach()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        welt.Uhr.Jetzt = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero).AddTicks(1234567);

        var antwort = ((Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7")).Bild;
        var gelesen = (await welt.LiestAsync(welt.Hu, welt.Login)).Kopf.Reservierung;

        Assert.That(gelesen, Is.EqualTo(antwort));
        Assert.That(antwort.Beginn, Is.EqualTo(welt.Uhr.Jetzt));
        Assert.That(antwort.LaeuftAb - antwort.Beginn, Is.EqualTo(Tag));
    }
}
