using KanbanE.BL.Vorlieben;
using KanbanE.BL.Tests.Benutzer;

namespace KanbanE.BL.Tests.Vorlieben;

// B0967 (R00099, Angriffsmatrix I0163 B3, B10, E2–E10): Form und Wert werden vor jedem Zugriff geprüft; abgewiesen heißt: Zähler 0.
public sealed class VorliebenTests
{
    private static readonly Vorliebenfeld Dunkel = new("thema", "dunkel");

    [Test]
    public async Task Ohne_Zeile_gilt_die_Vorgabe_system_und_Lesen_legt_nichts_an()
    {
        var zugriff = new FakeVorliebenzugriff();

        var satz = await new VorliebenAuskunft(zugriff).LiesAsync(7);

        Assert.That(satz, Is.EqualTo(new Anzeigevorlieben(Thema.System)));
        Assert.That(zugriff.Schreibvorgaenge, Is.Zero);
        Assert.That(zugriff.Zeilen, Is.Empty, "H6: kein Anlegen beim Lesen");
    }

    [Test]
    public async Task Setzen_liefert_den_vollstaendigen_Satz_und_schreibt_nur_fuer_den_Benutzer_der_Sitzung()
    {
        var zugriff = new FakeVorliebenzugriff();

        var ergebnis = await Setzen(zugriff).SetzeAsync(7, [Dunkel]);

        Assert.That(ergebnis, Is.EqualTo(new Vorliebenergebnis.Gesetzt(new Anzeigevorlieben(Thema.Dunkel))));
        Assert.That(zugriff.Zeilen, Is.EqualTo(new Dictionary<int, Thema> { [7] = Thema.Dunkel }));
        Assert.That((await new VorliebenAuskunft(zugriff).LiesAsync(8)).Thema, Is.EqualTo(Thema.System), "ein anderer Benutzer sieht es nie");
    }

    [Test]
    public async Task Jeder_der_drei_Werte_geht_in_beide_Richtungen_und_der_gleiche_Wert_bleibt_eine_Zeile()
    {
        var zugriff = new FakeVorliebenzugriff();

        foreach (var wort in new[] { "dunkel", "system", "hell", "hell" })
        {
            var ergebnis = await Setzen(zugriff).SetzeAsync(7, [new("thema", wort)]);
            Assert.That(ergebnis, Is.EqualTo(new Vorliebenergebnis.Gesetzt(new Anzeigevorlieben(Themaregel.Lies(wort)!.Value))), wort);
        }

        Assert.That(zugriff.Zeilen, Has.Count.EqualTo(1));
    }

    private static IEnumerable<TestCaseData> Formfehler()
    {
        yield return new TestCaseData(new List<Vorliebenfeld>()).SetName("leere Änderung");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("andere", "dunkel") }).SetName("unbekanntes Feld allein");
        yield return new TestCaseData(new List<Vorliebenfeld> { Dunkel, new("x", "1") }).SetName("unbekanntes Feld neben thema");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("benutzerId", null) }).SetName("Kennung im Körper ohne thema");
        yield return new TestCaseData(new List<Vorliebenfeld> { Dunkel, new("benutzerId", null) }).SetName("Kennung im Körper neben thema");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("signaleOben", null) }).SetName("kein Weg für Signale oben (B10)");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("Thema", "dunkel") }).SetName("Großschreibung des Feldnamens");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("thema ", "dunkel") }).SetName("Leerzeichen im Feldnamen");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("thema", null) }).SetName("Wert null oder kein Text (D2)");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("thema", "hell"), new("thema", "dunkel") }).SetName("doppeltes Feld (D3)");
        yield return new TestCaseData(new List<Vorliebenfeld> { new("thema", "dunkel"), new("thema", null) }).SetName("doppeltes Feld mit Typfehler");
    }

    [TestCaseSource(nameof(Formfehler))]
    public async Task Eine_falsche_Form_wird_vor_dem_Zugriff_abgewiesen(List<Vorliebenfeld> felder)
    {
        var zugriff = new FakeVorliebenzugriff().MitZeile(7, Thema.Hell);

        var ergebnis = await Setzen(zugriff).SetzeAsync(7, felder);

        Assert.That(ergebnis, Is.EqualTo(new Vorliebenergebnis.FormUngueltig()));
        Assert.That(zugriff.Zugriffe, Is.Zero, "kein Lesen und kein Schreiben");
        Assert.That(zugriff.Zeilen[7], Is.EqualTo(Thema.Hell));
    }

    [TestCase("x"), TestCase("Hell"), TestCase("HELL"), TestCase("Dunkel"), TestCase("dark"), TestCase("light"), TestCase("auto"), TestCase(""),
     TestCase(" dunkel"), TestCase("dunkel "), TestCase("dunkel\n"), TestCase("dunkel\0"), TestCase("dünkel"), TestCase("dunke1"), TestCase("ｄｕｎｋｅｌ"),
     TestCase("dünkel"), TestCase("‮dunkel"), TestCase("<img src=x onerror=\"window.__x=1\">"), TestCase("dunkel'; DROP TABLE dbo.Benutzer;--"),
     TestCase("' OR 1=1--"), TestCase("%00"), TestCase("constructor"), TestCase("__proto__")]
    public async Task Ein_Text_der_kein_Thema_ist_wird_ohne_Kuerzen_und_ohne_Normalisieren_abgewiesen(string wert)
    {
        var zugriff = new FakeVorliebenzugriff().MitZeile(7, Thema.Hell);

        var ergebnis = await Setzen(zugriff).SetzeAsync(7, [new("thema", wert)]);

        Assert.That(ergebnis, Is.EqualTo(new Vorliebenergebnis.WertUngueltig()), wert);
        Assert.That(zugriff.Zugriffe, Is.Zero);
    }

    [Test]
    public async Task Ein_zehntausend_Zeichen_langer_Wert_wird_abgewiesen()
    {
        var zugriff = new FakeVorliebenzugriff();

        var ergebnis = await Setzen(zugriff).SetzeAsync(7, [new("thema", new string('x', 10_000))]);

        Assert.That(ergebnis, Is.EqualTo(new Vorliebenergebnis.WertUngueltig()));
        Assert.That(zugriff.Zugriffe, Is.Zero);
    }

    [Test]
    public async Task Antwortet_die_Datenbank_nicht_dann_ueberlastet_und_nichts_geschrieben()
    {
        var zugriff = new FakeVorliebenzugriff { Ausfall = true };

        var ergebnis = await Setzen(zugriff).SetzeAsync(7, [Dunkel]);

        Assert.That(ergebnis, Is.EqualTo(new Vorliebenergebnis.Ueberlastet()));
        Assert.That(zugriff.Zeilen, Is.Empty);
    }

    [Test]
    public void Beim_Lesen_reicht_der_Ausfall_als_Ausnahme_nach_oben()
    {
        var zugriff = new FakeVorliebenzugriff { Ausfall = true };

        Assert.ThrowsAsync<VorliebenUeberlastetException>(() => new VorliebenAuskunft(zugriff).LiesAsync(7));
    }

    [Test]
    public void Themaregel_kennt_genau_drei_Woerter_und_kehrt_sie_um()
    {
        foreach (var thema in Enum.GetValues<Thema>())
        {
            Assert.That(Themaregel.Lies(Themaregel.AlsWort(thema)), Is.EqualTo(thema));
        }

        Assert.That(Enum.GetValues<Thema>().Select(Themaregel.AlsWort), Is.EqualTo(new[] { "system", "hell", "dunkel" }), "dieselbe Liste prüft vorlieben.test.cjs im Browser");
        Assert.That(Themaregel.Lies(null), Is.Null);
        Assert.That(Enum.GetValues<Thema>(), Has.Length.EqualTo(3));
    }

    private static VorliebenSetzen Setzen(FakeVorliebenzugriff zugriff) => new(zugriff, new GestellteUhr(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero)));

    private sealed class FakeVorliebenzugriff : IVorliebenzugriff
    {
        public Dictionary<int, Thema> Zeilen { get; } = [];

        public int Zugriffe { get; private set; }

        public int Schreibvorgaenge { get; private set; }

        public bool Ausfall { get; init; }

        public FakeVorliebenzugriff MitZeile(int benutzerId, Thema thema)
        {
            Zeilen[benutzerId] = thema;
            return this;
        }

        public Task<Anzeigevorlieben?> LiesAsync(int benutzerId, CancellationToken ct)
        {
            Zugriffe++;
            if (Ausfall)
            {
                throw new VorliebenUeberlastetException(new InvalidOperationException("aus"));
            }

            Anzeigevorlieben? satz = null;
            if (Zeilen.TryGetValue(benutzerId, out var thema))
            {
                satz = new Anzeigevorlieben(thema);
            }

            return Task.FromResult(satz);
        }

        public Task<Anzeigevorlieben> SetzeThemaAsync(int benutzerId, Thema thema, DateTimeOffset jetzt, CancellationToken ct)
        {
            Zugriffe++;
            if (Ausfall)
            {
                throw new VorliebenUeberlastetException(new InvalidOperationException("aus"));
            }

            Schreibvorgaenge++;
            Zeilen[benutzerId] = thema;
            return Task.FromResult(new Anzeigevorlieben(thema));
        }
    }
}
