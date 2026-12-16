using KanbanE.BL.Flut;
using KanbanE.BL.Tests.Instanz;

namespace KanbanE.BL.Tests.Flut;

// R00161 (I0047, F0137, B1682, B1683): höchstens N angenommene Anfragen je Schlüssel in jedem Zeitraum von 1 s (gleitendes Fenster),
// abgewiesene tragen nichts ein, Zeit nur über die monotone Uhr (Angriffsmatrix-I0047 T1–T4, T11, T15–T19).
[TestFixture]
public sealed class TaktgrenzeTests
{
    private const int Grenze = 20;
    private static readonly DateTimeOffset Wanduhr = new(2026, 12, 16, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_zwanzig_Anfragen_angenommen_sind_dann_wird_die_einundzwanzigste_abgewiesen()
    {
        var takt = new Taktgrenze<string>(Grenze, new Monotoneuhr(Wanduhr));

        for (var nummer = 1; nummer <= Grenze; nummer++)
        {
            Assert.That(takt.Pruefe("A"), Is.True, "Anfrage " + nummer);
        }

        Assert.That(takt.Pruefe("A"), Is.False);
    }

    [Test]
    public void Wenn_Schluessel_A_an_der_Grenze_ist_dann_wird_Schluessel_B_angenommen()
    {
        var takt = new Taktgrenze<string>(Grenze, new Monotoneuhr(Wanduhr));
        Belege(takt, "A", Grenze);

        Assert.That(takt.Pruefe("A"), Is.False);
        Assert.That(takt.Pruefe("B"), Is.True);
    }

    [Test]
    public void Wenn_die_Anfragen_ueber_zweihundert_Millisekunden_verteilt_sind_dann_gilt_die_Grenze_bis_999_ms_und_faellt_bei_1000_ms()
    {
        var uhr = new Monotoneuhr(Wanduhr);
        var takt = new Taktgrenze<string>(Grenze, uhr);
        for (var schritt = 0; schritt < Grenze; schritt++)
        {
            Assert.That(takt.Pruefe("A"), Is.True, "t = " + (schritt * 10));
            uhr.Vor(TimeSpan.FromMilliseconds(10));
        }

        Assert.That(takt.Pruefe("A"), Is.False, "t = 200 ms, die 21.");
        uhr.Vor(TimeSpan.FromMilliseconds(799));
        Assert.That(takt.Pruefe("A"), Is.False, "t = 999 ms");
        uhr.Vor(TimeSpan.FromMilliseconds(1));
        Assert.That(takt.Pruefe("A"), Is.True, "t = 1000 ms: die Anfrage von t = 0 ist hinausgealtert (19 + 1 = 20)");
        Assert.That(takt.Pruefe("A"), Is.False, "t = 1000 ms, die zweite");
    }

    [Test]
    public void Wenn_eine_Welle_bei_900_ms_und_eine_zweite_bei_1000_ms_kommt_dann_ist_die_zweite_ganz_abgewiesen_und_frei_wird_erst_ab_1900_ms()
    {
        var uhr = new Monotoneuhr(Wanduhr);
        var takt = new Taktgrenze<string>(Grenze, uhr);
        uhr.Vor(TimeSpan.FromMilliseconds(900));
        Belege(takt, "A", Grenze);
        uhr.Vor(TimeSpan.FromMilliseconds(100));

        for (var nummer = 1; nummer <= Grenze; nummer++)
        {
            Assert.That(takt.Pruefe("A"), Is.False, "t = 1000 ms, Anfrage " + nummer);
        }

        uhr.Vor(TimeSpan.FromMilliseconds(100));
        Assert.That(takt.Pruefe("A"), Is.False, "t = 1100 ms");
        uhr.Vor(TimeSpan.FromMilliseconds(799));
        Assert.That(takt.Pruefe("A"), Is.False, "t = 1899 ms");
        uhr.Vor(TimeSpan.FromMilliseconds(1));
        Assert.That(takt.Pruefe("A"), Is.True, "t = 1900 ms");
    }

    [Test]
    public void Wenn_zwanzig_angenommen_und_tausend_abgewiesen_sind_dann_sind_nach_einer_Sekunde_wieder_zwanzig_frei_und_der_Schluessel_haelt_nie_mehr_als_zwanzig_Zeitstempel()
    {
        var uhr = new Monotoneuhr(Wanduhr);
        var takt = new Taktgrenze<string>(Grenze, uhr);
        Belege(takt, "A", Grenze);
        for (var nummer = 0; nummer < 1000; nummer++)
        {
            Assert.That(takt.Pruefe("A"), Is.False);
            uhr.Vor(TimeSpan.FromMilliseconds(0.9));
        }

        Assert.That(takt.ZeitstempelVon("A"), Is.EqualTo(Grenze));
        uhr.Vor(TimeSpan.FromMilliseconds(1000));
        Belege(takt, "A", Grenze);
        Assert.That(takt.Pruefe("A"), Is.False);
    }

    [Test]
    public void Wenn_19_belegt_sind_und_ein_Aufruf_zwischen_Entscheiden_und_Eintragen_haelt_dann_wartet_der_zweite_und_genau_einer_wird_angenommen()
    {
        var takt = new Taktgrenze<string>(Grenze, new Monotoneuhr(Wanduhr));
        Belege(takt, "A", Grenze - 1);
        Task<bool>? zweiter = null;
        var zweiterWarteteAmHaken = false;
        takt.NachEntscheidung = () =>
        {
            takt.NachEntscheidung = null;
            zweiter = Task.Run(() => takt.Pruefe("A"));
            zweiterWarteteAmHaken = !zweiter.Wait(TimeSpan.FromMilliseconds(300));
        };

        var erster = takt.Pruefe("A");

        Assert.That(zweiterWarteteAmHaken, Is.True, "der zweite Aufruf darf nicht durch, solange der erste zwischen Entscheiden und Eintragen steht");
        Assert.That(erster, Is.True);
        Assert.That(zweiter!.Result, Is.False);
    }

    [Test]
    public void Wenn_zwanzig_Threads_um_den_letzten_Platz_ringen_dann_wird_genau_einer_angenommen()
    {
        var takt = new Taktgrenze<string>(Grenze, new Monotoneuhr(Wanduhr));
        Belege(takt, "A", Grenze - 1);

        var ergebnisse = Enumerable.Range(0, 20).AsParallel().WithDegreeOfParallelism(20).Select(_ => takt.Pruefe("A")).ToList();

        Assert.That(ergebnisse.Count(angenommen => angenommen), Is.EqualTo(1));
    }

    [Test]
    public void Wenn_hunderttausend_Schluessel_je_einmal_angenommen_sind_dann_raeumt_erst_eine_Minute_spaeter_ein_Aufruf_auf_und_nur_der_Anfragende_bleibt()
    {
        var uhr = new Monotoneuhr(Wanduhr);
        var takt = new Taktgrenze<int>(Grenze, uhr);
        for (var schluessel = 0; schluessel < 100_000; schluessel++)
        {
            takt.Pruefe(schluessel);
        }

        uhr.Vor(TimeSpan.FromSeconds(30));
        takt.Pruefe(-1);
        Assert.That(takt.Schluessel, Is.EqualTo(100_001), "nach 30 s läuft kein Aufräumlauf");

        uhr.Vor(TimeSpan.FromSeconds(30));
        takt.Pruefe(-2);
        Assert.That(takt.Schluessel, Is.EqualTo(1), "nach 60 s bleibt nur der Anfragende");
        Assert.That(takt.ZeitstempelVon(-2), Is.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_Schluessel_juenger_als_eine_Sekunde_ist_dann_ueberlebt_seine_Belegung_den_Aufraeumlauf()
    {
        var uhr = new Monotoneuhr(Wanduhr);
        var takt = new Taktgrenze<string>(Grenze, uhr);
        uhr.Vor(TimeSpan.FromMilliseconds(59_500));
        Belege(takt, "A", Grenze);
        uhr.Vor(TimeSpan.FromMilliseconds(500));

        Assert.That(takt.Pruefe("B"), Is.True, "dieser Aufruf löst den Aufräumlauf aus");

        Assert.That(takt.Schluessel, Is.EqualTo(2), "A (jünger als 1 s) und B");
        Assert.That(takt.Pruefe("A"), Is.False, "der Lauf schenkt keine Grenze");
    }

    [Test]
    public void Wenn_die_Wanduhr_eine_Stunde_zurueck_und_vor_springt_dann_aendert_sich_keine_Belegung()
    {
        var uhr = new Monotoneuhr(Wanduhr);
        var takt = new Taktgrenze<string>(Grenze, uhr);
        Belege(takt, "A", Grenze);

        uhr.WanduhrSpringt(TimeSpan.FromHours(-1));
        Assert.That(takt.Pruefe("A"), Is.False, "Sprung zurück: die Belegung bleibt");
        uhr.WanduhrSpringt(TimeSpan.FromHours(2));
        Assert.That(takt.Pruefe("A"), Is.False, "Sprung vor: kein Eintrag verfällt vor der Zeit");
        uhr.Vor(TimeSpan.FromMilliseconds(1000));
        Assert.That(takt.Pruefe("A"), Is.True, "nach 1 s monotoner Zeit ist der Schlüssel frei");
    }

    [Test]
    public void Wenn_die_Grenze_eins_ist_dann_wird_der_zweite_Aufruf_in_einer_Sekunde_abgewiesen()
    {
        var takt = new Taktgrenze<string>(1, new Monotoneuhr(Wanduhr));

        Assert.That(takt.Pruefe("A"), Is.True);
        Assert.That(takt.Pruefe("A"), Is.False);
    }

    private static void Belege(Taktgrenze<string> takt, string schluessel, int anzahl)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            Assert.That(takt.Pruefe(schluessel), Is.True, $"Belegung {nummer} von {anzahl}");
        }
    }
}
