using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Tests.Ereignisse.Nachtragen;

// F0070 B1141, Angriffsmatrix I0041 A2, B5, B6, D1–D4: Recht, Toleranz und Untergrenze als reine Entscheidung.
[TestFixture]
public sealed class NachtragsentscheidungTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_kein_Wunsch_vorliegt_dann_gilt_die_Schreibzeit_ohne_Recht_und_ohne_Nachtrag()
    {
        var ergebnis = Nachtragsentscheidung.Treffe(null, T, darfAdministrieren: false);

        Assert.That(ergebnis, Is.EqualTo(new Nachtragsergebnis.Entschieden(new Zeitangabe(T, T, false))));
    }

    [TestCase(0, false)]
    [TestCase(30, false)]
    [TestCase(60, false)]
    public void Wenn_der_Wunsch_bis_60_Sekunden_vorausgeht_dann_gilt_er_als_jetzt(int sekunden, bool nachgetragen)
    {
        var ergebnis = Nachtragsentscheidung.Treffe(new Nachtragswunsch(T.AddSeconds(sekunden)), T, true);

        Assert.That(ergebnis, Is.EqualTo(new Nachtragsergebnis.Entschieden(new Zeitangabe(T, T, nachgetragen))));
    }

    [Test]
    public void Wenn_der_Wunsch_ueber_60_Sekunden_vorausgeht_dann_ist_er_Zukunft()
    {
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(T.AddSeconds(61)), T, true), Is.TypeOf<Nachtragsergebnis.Zukunft>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(T.AddSeconds(60).AddTicks(1)), T, true), Is.TypeOf<Nachtragsergebnis.Zukunft>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(T.AddHours(1)), T, true), Is.TypeOf<Nachtragsergebnis.Zukunft>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(DateTimeOffset.MaxValue), T, true), Is.TypeOf<Nachtragsergebnis.Zukunft>());
    }

    [TestCase(-1)]
    [TestCase(-100)]
    public void Wenn_der_Wunsch_frueher_als_die_Schreibzeit_ist_dann_ist_er_nachgetragen_auch_um_Ticks(long ticks)
    {
        var wunsch = T.AddTicks(ticks);

        var ergebnis = Nachtragsentscheidung.Treffe(new Nachtragswunsch(wunsch), T, true);

        Assert.That(ergebnis, Is.EqualTo(new Nachtragsergebnis.Entschieden(new Zeitangabe(wunsch, T, true))));
    }

    [Test]
    public void Wenn_der_Wunsch_eine_Sekunde_frueher_ist_dann_ist_er_nachgetragen()
    {
        var ergebnis = Nachtragsentscheidung.Treffe(new Nachtragswunsch(T.AddSeconds(-1)), T, true);

        Assert.That(ergebnis, Is.EqualTo(new Nachtragsergebnis.Entschieden(new Zeitangabe(T.AddSeconds(-1), T, true))));
    }

    [Test]
    public void Wenn_der_Wunsch_vor_dem_Jahr_2000_liegt_dann_ist_er_zu_frueh_und_ab_dem_Jahr_2000_nachgetragen()
    {
        var grenze = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(grenze.AddSeconds(-1)), T, true), Is.TypeOf<Nachtragsergebnis.ZuFrueh>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(grenze.AddTicks(-1)), T, true), Is.TypeOf<Nachtragsergebnis.ZuFrueh>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(grenze), T, true),
            Is.EqualTo(new Nachtragsergebnis.Entschieden(new Zeitangabe(grenze, T, true))));
    }

    [Test]
    public void Wenn_die_Grenzen_mit_Versatz_gesendet_werden_dann_gilt_der_UTC_Augenblick_nicht_die_Wanduhr()
    {
        var zuFrueh = new DateTimeOffset(2000, 1, 1, 0, 30, 0, TimeSpan.FromHours(1));
        var angenommen = new DateTimeOffset(1999, 12, 31, 23, 30, 0, TimeSpan.FromHours(-1));
        var zukunftMitPlus = new DateTimeOffset(2026, 12, 11, 11, 1, 1, TimeSpan.FromHours(1));
        var zukunftMitMinus = new DateTimeOffset(2026, 12, 11, 9, 1, 1, TimeSpan.FromHours(-1));
        var toleranz = new DateTimeOffset(2026, 12, 11, 11, 0, 30, TimeSpan.FromHours(1));

        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(zuFrueh), T, true), Is.TypeOf<Nachtragsergebnis.ZuFrueh>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(angenommen), T, true), Is.TypeOf<Nachtragsergebnis.Entschieden>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(zukunftMitPlus), T, true), Is.TypeOf<Nachtragsergebnis.Zukunft>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(zukunftMitMinus), T, true), Is.TypeOf<Nachtragsergebnis.Zukunft>());
        Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(toleranz), T, true),
            Is.EqualTo(new Nachtragsergebnis.Entschieden(new Zeitangabe(T, T, false))));
    }

    [Test]
    public void Wenn_das_Recht_fehlt_dann_ist_es_fuer_jeden_Wert_ohne_Recht_und_vor_jeder_Zeitpruefung()
    {
        DateTimeOffset[] werte =
        [
            T, T.AddSeconds(30), T.AddSeconds(60), T.AddTicks(-1), T.AddSeconds(-1), T.AddSeconds(61), T.AddHours(1),
            new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero), new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero)
        ];

        foreach (var wert in werte)
        {
            Assert.That(Nachtragsentscheidung.Treffe(new Nachtragswunsch(wert), T, darfAdministrieren: false),
                Is.TypeOf<Nachtragsergebnis.OhneRecht>(), wert.ToString("O"));
        }
    }

    [Test]
    public void Wenn_der_Zeitpunkt_mit_Versatz_gesendet_wird_dann_traegt_die_Zeitangabe_UTC()
    {
        var wunsch = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.FromHours(1));

        var ergebnis = (Nachtragsergebnis.Entschieden)Nachtragsentscheidung.Treffe(new Nachtragswunsch(wunsch), T, true);

        Assert.That(ergebnis.Zeitangabe.Zeitpunkt.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That(ergebnis.Zeitangabe.Zeitpunkt, Is.EqualTo(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero)));
    }
}
