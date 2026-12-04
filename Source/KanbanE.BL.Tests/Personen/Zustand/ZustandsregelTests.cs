using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Tests.Personen.Zustand;

// B0640 (R00054, Angriffsmatrix I0134 A1, A3, E4, K5): Recht vor Benutzerstand vor Zustand; jede Zelle des Kreuzprodukts hat genau einen Ausgang.
[TestFixture]
public sealed class ZustandsregelTests
{
    private const int PersonId = 4;
    private const string Name = "Entwickler";

    // Je Zeile: Aufrufer ist Superadmin, Art, Benutzer der Person → Ausgang, wenn die Rechte- und Benutzerfrage keinen Wechsel verbietet.
    // Der Ausgang „Weiter“ heißt: der Zustand entscheidet zwischen Setzen und Unveraendert.
    private static readonly (bool Superadmin, Personenart Art, Benutzerstand Benutzer, Zustandsentscheid? Ausgang)[] Rechtezeilen =
    [
        (false, Personenart.Agent, Benutzerstand.Keiner, null),
        (true, Personenart.Agent, Benutzerstand.Keiner, null),
        (false, Personenart.Mensch, Benutzerstand.Keiner, Zustandsentscheid.KeinRecht),
        (true, Personenart.Mensch, Benutzerstand.Keiner, null),
        (false, Personenart.Mensch, Benutzerstand.Aktiv, Zustandsentscheid.KeinRecht),
        (true, Personenart.Mensch, Benutzerstand.Aktiv, Zustandsentscheid.HatBenutzer),
        (false, Personenart.Mensch, Benutzerstand.Geloescht, Zustandsentscheid.KeinRecht),
        (true, Personenart.Mensch, Benutzerstand.Geloescht, Zustandsentscheid.BenutzerGeloescht),
        (false, Personenart.Agent, Benutzerstand.Aktiv, Zustandsentscheid.HatBenutzer),
        (true, Personenart.Agent, Benutzerstand.Aktiv, Zustandsentscheid.HatBenutzer),
        (false, Personenart.Agent, Benutzerstand.Geloescht, Zustandsentscheid.BenutzerGeloescht),
        (true, Personenart.Agent, Benutzerstand.Geloescht, Zustandsentscheid.BenutzerGeloescht)
    ];

    private static readonly (Personenzustand Ziel, Personenzustand Heute, Zustandsentscheid Ausgang)[] Zustandszeilen =
    [
        (Personenzustand.Stillgelegt, Personenzustand.Aktiv, Zustandsentscheid.Setzen),
        (Personenzustand.Stillgelegt, Personenzustand.Stillgelegt, Zustandsentscheid.Unveraendert),
        (Personenzustand.Aktiv, Personenzustand.Stillgelegt, Zustandsentscheid.Setzen),
        (Personenzustand.Aktiv, Personenzustand.Aktiv, Zustandsentscheid.Unveraendert)
    ];

    public static IEnumerable<TestCaseData> AlleZellen()
    {
        foreach (var rechtezeile in Rechtezeilen)
        {
            foreach (var zustandszeile in Zustandszeilen)
            {
                var ausgang = zustandszeile.Ausgang;
                if (rechtezeile.Ausgang is Zustandsentscheid verboten)
                {
                    ausgang = verboten;
                }

                var merkmale = new Personenmerkmale(PersonId, Name, rechtezeile.Art, rechtezeile.Benutzer, zustandszeile.Heute);
                yield return new TestCaseData(rechtezeile.Superadmin, merkmale, zustandszeile.Ziel, ausgang)
                    .SetName($"Superadmin={rechtezeile.Superadmin} {rechtezeile.Art} Benutzer={rechtezeile.Benutzer} {zustandszeile.Heute}->{zustandszeile.Ziel}");
            }
        }
    }

    [TestCaseSource(nameof(AlleZellen))]
    public void Wenn_Aufrufer_Person_und_Ziel_gegeben_sind_dann_entscheidet_die_Regel_je_Zelle_des_Kreuzprodukts(
        bool aufruferIstSuperadmin, Personenmerkmale person, Personenzustand ziel, Zustandsentscheid erwartet)
    {
        Assert.That(Zustandsregel.Entscheide(aufruferIstSuperadmin, person, ziel), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_das_Kreuzprodukt_gezaehlt_wird_dann_sind_es_alle_48_Zellen()
    {
        Assert.That(AlleZellen().Count(), Is.EqualTo(2 * 2 * 3 * 2 * 2));
    }

    [Test]
    public void Wenn_der_Aufrufer_keinen_Menschen_stilllegen_darf_dann_haengt_die_Antwort_nicht_am_Zustand_des_Menschen()
    {
        var aktiv = new Personenmerkmale(PersonId, Name, Personenart.Mensch, Benutzerstand.Keiner, Personenzustand.Aktiv);
        var still = aktiv with { Zustand = Personenzustand.Stillgelegt };

        foreach (var ziel in new[] { Personenzustand.Aktiv, Personenzustand.Stillgelegt })
        {
            Assert.That(Zustandsregel.Entscheide(false, aktiv, ziel), Is.EqualTo(Zustandsentscheid.KeinRecht));
            Assert.That(Zustandsregel.Entscheide(false, still, ziel), Is.EqualTo(Zustandsentscheid.KeinRecht));
        }
    }

    [TestCase("stillgelegt", Personenzustand.Stillgelegt)]
    [TestCase("aktiv", Personenzustand.Aktiv)]
    public void Wenn_der_Zielzustand_eines_der_zwei_Woerter_ist_dann_wird_er_gelesen(string text, Personenzustand erwartet)
    {
        Assert.That(Zustandsregel.LiesZiel(text), Is.EqualTo(erwartet));
    }

    [TestCase("Stillgelegt")]
    [TestCase("STILLGELEGT")]
    [TestCase("Aktiv")]
    [TestCase("stillgelegt ")]
    [TestCase(" aktiv")]
    [TestCase("inaktiv")]
    [TestCase("geloescht")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    [TestCase("aktiv\n")]
    [TestCase("aktiv​")]
    public void Wenn_der_Zielzustand_nicht_genau_eines_der_zwei_Woerter_ist_dann_ist_er_ungueltig(string? text)
    {
        Assert.That(Zustandsregel.LiesZiel(text), Is.Null);
    }
}
