using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Aufgaben.Reservierung;

// R00145 B1490: Tabelle über alle Fälle der Freigabe.
[TestFixture]
public sealed class ReservierungsentscheidungTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);
    private static readonly Reservierungshalter Halter = new(1, "lauf-7");

    private static Reservierungszeile Lebend() => new(Halter, 10, Jetzt - TimeSpan.FromHours(1));

    private static Reservierungszeile Abgelaufen() => new(Halter, 10, Jetzt - TimeSpan.FromHours(24));

    [Test]
    public void Wenn_keine_Zeile_da_ist_dann_gibt_es_kein_Schloss_auch_fuer_einen_Menschen()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(null, Jetzt, Halter, Personenart.Mensch), Is.EqualTo(Freigabeentscheidung.OhneSchloss));
    }

    [Test]
    public void Wenn_die_Zeile_abgelaufen_ist_dann_gibt_es_kein_Schloss()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Abgelaufen(), Jetzt, new Reservierungshalter(9, "lauf-9"), Personenart.Agent),
            Is.EqualTo(Freigabeentscheidung.OhneSchloss));
    }

    [Test]
    public void Wenn_der_Halter_selbst_loest_dann_wird_geloest_auch_als_Agent()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, Halter, Personenart.Agent), Is.EqualTo(Freigabeentscheidung.Loesen));
    }

    [Test]
    public void Wenn_ein_Mensch_eine_fremde_Reservierung_loest_dann_wird_geloest_mit_und_ohne_Kennung()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, new Reservierungshalter(2, "lauf-9"), Personenart.Mensch),
            Is.EqualTo(Freigabeentscheidung.Loesen));
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, null, Personenart.Mensch), Is.EqualTo(Freigabeentscheidung.Loesen));
    }

    [Test]
    public void Wenn_ein_Agent_eine_fremde_Reservierung_loest_dann_ist_sie_vergeben()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, new Reservierungshalter(2, "lauf-9"), Personenart.Agent),
            Is.EqualTo(Freigabeentscheidung.Vergeben));
    }

    [Test]
    public void Wenn_der_Benutzer_gleich_aber_die_Kennung_anders_ist_dann_ist_sie_fuer_einen_Agenten_vergeben()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, new Reservierungshalter(1, "lauf-9"), Personenart.Agent),
            Is.EqualTo(Freigabeentscheidung.Vergeben));
    }

    [Test]
    public void Wenn_die_Kennung_gleich_aber_der_Benutzer_anders_ist_dann_ist_sie_fuer_einen_Agenten_vergeben()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, new Reservierungshalter(2, "lauf-7"), Personenart.Agent),
            Is.EqualTo(Freigabeentscheidung.Vergeben));
    }

    [Test]
    public void Wenn_ein_Agent_ohne_Kopf_eine_fremde_lebende_Reservierung_loest_dann_ist_sie_vergeben()
    {
        Assert.That(Reservierungsentscheidung.Entscheide(Lebend(), Jetzt, null, Personenart.Agent), Is.EqualTo(Freigabeentscheidung.Vergeben));
    }
}
