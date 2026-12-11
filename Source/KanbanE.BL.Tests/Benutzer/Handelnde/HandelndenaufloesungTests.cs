using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Benutzer.Handelnde;

// R00111 K1–K3, K10, K11 (F0063 B1107/B1108, F0065 B1121): wer wen vertreten darf, mit Nähten statt Datenbank.
[TestFixture]
public sealed class HandelndenaufloesungTests
{
    private static readonly AngemeldeterBenutzer Eigentuemer = new(1, "stefan.h", "st", false, "", false, 10, Zugangsart.Key, Guid.NewGuid());

    [Test]
    public async Task Wenn_kein_Kopf_gesendet_wird_dann_handelt_der_Eigentuemer_ohne_jede_Abfrage()
    {
        var naht = new Personennaht();

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, [], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Eigene));
        Assert.That(naht.Abfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Kopf_das_eigene_Kuerzel_nennt_dann_handelt_der_Eigentuemer_ohne_Abfrage()
    {
        var naht = new Personennaht();

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["st"], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Eigene));
        Assert.That(naht.Abfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Kopf_einen_aktiven_Agenten_nennt_dann_handelt_der_Agent_nach_einer_Abfrage()
    {
        var naht = new Personennaht();
        naht.Personen["entw"] = new PersonZuKuerzel(20, "entw", "Entwickler", Personenart.Agent, null);

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["entw"], default);

        Assert.That(ergebnis.Handelnder, Is.EqualTo(new Handelnder(20, "entw", "Entwickler", Personenart.Agent)));
        Assert.That(ergebnis.IstAbgewiesen, Is.False);
        Assert.That(naht.Abfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Kopf_einen_anderen_Menschen_nennt_dann_ist_es_keine_Vertretung_auch_ohne_Benutzer_und_stillgelegt()
    {
        var naht = new Personennaht();
        naht.Personen["mi"] = new PersonZuKuerzel(30, "mi", "Mia", Personenart.Mensch, null);
        naht.Personen["lb"] = new PersonZuKuerzel(31, "lb", "Lena", Personenart.Mensch, null);
        naht.Personen["ex"] = new PersonZuKuerzel(32, "ex", "Ehemals", Personenart.Mensch, DateTimeOffset.UnixEpoch);

        foreach (var kuerzel in new[] { "mi", "lb", "ex" })
        {
            var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, [kuerzel], default);
            Assert.That(ergebnis.Abweisungscode, Is.EqualTo(Wercodes.KeineVertretung), kuerzel);
            Assert.That(ergebnis.Handelnder, Is.Null, kuerzel);
        }
    }

    [Test]
    public async Task Wenn_der_Agent_stillgelegt_ist_dann_ist_es_wer_stillgelegt()
    {
        var naht = new Personennaht();
        naht.Personen["alt"] = new PersonZuKuerzel(21, "alt", "Alt", Personenart.Agent, DateTimeOffset.UnixEpoch);

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["alt"], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Abgewiesen(Wercodes.Stillgelegt)));
    }

    [Test]
    public async Task Wenn_der_Agent_zurueckgeholt_wurde_dann_gilt_der_naechste_Aufruf_ohne_Zwischenspeicher()
    {
        var naht = new Personennaht();
        naht.Personen["alt"] = new PersonZuKuerzel(21, "alt", "Alt", Personenart.Agent, DateTimeOffset.UnixEpoch);
        var vorher = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["alt"], default);
        naht.Personen["alt"] = new PersonZuKuerzel(21, "alt", "Alt", Personenart.Agent, null);

        var nachher = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["alt"], default);

        Assert.That(vorher.Abweisungscode, Is.EqualTo(Wercodes.Stillgelegt));
        Assert.That(nachher.Handelnder?.PersonId, Is.EqualTo(21));
        Assert.That(naht.Abfragen, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_keine_Person_das_Kuerzel_traegt_und_das_Register_es_kennt_dann_ist_es_wer_umbenannt()
    {
        var naht = new Personennaht();
        naht.Abgeloeste.Add("pk");

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["pk"], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Abgewiesen(Wercodes.Umbenannt)));
        Assert.That(naht.Abfragen, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_keine_Person_und_kein_Registereintrag_passen_dann_ist_es_wer_unbekannt()
    {
        var naht = new Personennaht();

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["xyz"], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Abgewiesen(Wercodes.Unbekannt)));
        Assert.That(naht.Abfragen, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_das_neue_Kuerzel_eine_Person_traegt_dann_wird_das_Register_nicht_gefragt()
    {
        var naht = new Personennaht();
        naht.Personen["pko"] = new PersonZuKuerzel(22, "pko", "Probe", Personenart.Agent, null);
        naht.Abgeloeste.Add("pk");

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["pko"], default);

        Assert.That(ergebnis.Handelnder?.Kuerzel, Is.EqualTo("pko"));
        Assert.That(naht.Registerabfragen, Is.Zero);
    }

    [TestCase("")]
    [TestCase("ENTW")]
    [TestCase("entw ")]
    public async Task Wenn_die_Form_verletzt_ist_dann_ist_es_wer_ungueltig_vor_jeder_Abfrage(string wert)
    {
        var naht = new Personennaht();

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, [wert], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Abgewiesen(Wercodes.Ungueltig)));
        Assert.That(naht.Abfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Kopf_zweimal_kommt_dann_ist_es_wer_ungueltig_vor_jeder_Abfrage()
    {
        var naht = new Personennaht();

        var ergebnis = await naht.Aufloesung.AufloesenAsync(Eigentuemer, ["entw", "entw"], default);

        Assert.That(ergebnis, Is.EqualTo(Handelndenergebnis.Abgewiesen(Wercodes.Ungueltig)));
        Assert.That(naht.Abfragen, Is.Zero);
    }

    private sealed class Personennaht
    {
        public Dictionary<string, PersonZuKuerzel> Personen { get; } = [];

        public HashSet<string> Abgeloeste { get; } = [];

        public int Abfragen { get; private set; }

        public int Registerabfragen { get; private set; }

        public Handelndenaufloesung Aufloesung => new(LiesPerson, IstAbgeloest);

        private Task<PersonZuKuerzel?> LiesPerson(string kuerzel, CancellationToken ct)
        {
            Abfragen++;
            Personen.TryGetValue(kuerzel, out var person);
            return Task.FromResult(person);
        }

        private Task<bool> IstAbgeloest(string kuerzel, CancellationToken ct)
        {
            Abfragen++;
            Registerabfragen++;
            return Task.FromResult(Abgeloeste.Contains(kuerzel));
        }
    }
}
