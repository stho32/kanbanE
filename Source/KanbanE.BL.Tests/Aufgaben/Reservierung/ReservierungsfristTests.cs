using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.BL.Tests.Aufgaben.Reservierung;

// R00145 B1482: lebend genau dann, wenn weniger als 24 Stunden seit dem Beginn vergangen sind.
[TestFixture]
public sealed class ReservierungsfristTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_die_Dauer_gefragt_wird_dann_sind_es_genau_24_Stunden()
    {
        Assert.That(Reservierungsfrist.Dauer, Is.EqualTo(TimeSpan.FromHours(24)));
    }

    [TestCase(0, false)]
    [TestCase(-1, false)]
    [TestCase(1, true)]
    public void Wenn_der_Beginn_um_den_Tick_um_24_Stunden_verschoben_ist_dann_entscheidet_die_Grenze(long tickZugabe, bool erwartetLebend)
    {
        var beginn = Jetzt - TimeSpan.FromHours(24) + TimeSpan.FromTicks(tickZugabe);
        var istLebend = Reservierungsfrist.Gilt(beginn, Jetzt);

        Assert.That(istLebend, Is.EqualTo(erwartetLebend), $"Beginn = jetzt - 24 h + {tickZugabe} Tick");
    }

    [Test]
    public void Wenn_der_Beginn_jetzt_oder_in_der_Zukunft_liegt_dann_ist_die_Reservierung_lebend()
    {
        Assert.That(Reservierungsfrist.Gilt(Jetzt, Jetzt), Is.True);
        Assert.That(Reservierungsfrist.Gilt(Jetzt + TimeSpan.FromHours(1), Jetzt), Is.True);
        Assert.That(Reservierungsfrist.Gilt(Jetzt - TimeSpan.FromHours(23) - TimeSpan.FromMinutes(59) - TimeSpan.FromSeconds(59), Jetzt), Is.True);
    }

    [Test]
    public void Wenn_der_Beginn_ueber_24_Stunden_zurueckliegt_dann_ist_sie_frei()
    {
        Assert.That(Reservierungsfrist.Gilt(Jetzt - TimeSpan.FromHours(24), Jetzt), Is.False);
        Assert.That(Reservierungsfrist.Gilt(Jetzt - TimeSpan.FromHours(24) - TimeSpan.FromTicks(1), Jetzt), Is.False);
        Assert.That(Reservierungsfrist.Gilt(Jetzt - TimeSpan.FromDays(30), Jetzt), Is.False);
    }

    [Test]
    public void Wenn_der_Beginn_einen_anderen_Offset_traegt_dann_zaehlt_der_Zeitpunkt_nicht_die_Wanduhr()
    {
        var gleicherZeitpunktMitOffset = (Jetzt - TimeSpan.FromHours(24) + TimeSpan.FromTicks(1)).ToOffset(TimeSpan.FromHours(14));

        Assert.That(Reservierungsfrist.Gilt(gleicherZeitpunktMitOffset, Jetzt), Is.True);
        Assert.That(Reservierungsfrist.Gilt((Jetzt - TimeSpan.FromHours(24)).ToOffset(TimeSpan.FromHours(-12)), Jetzt), Is.False);
    }

    [Test]
    public void Wenn_das_Ablaufdatum_gefragt_wird_dann_ist_es_Beginn_plus_24_Stunden_absolut()
    {
        Assert.That(Reservierungsfrist.LaeuftAb(Jetzt), Is.EqualTo(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero)));
        var ueberZeitumstellung = new DateTimeOffset(2026, 10, 24, 12, 0, 0, TimeSpan.FromHours(2));
        Assert.That(Reservierungsfrist.LaeuftAb(ueberZeitumstellung) - ueberZeitumstellung, Is.EqualTo(TimeSpan.FromHours(24)));
    }
}
