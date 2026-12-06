using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Personen.Zustand;
using KanbanE.BL.Tests.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Benutzerverwaltung.Anmeldungen;

// Angriffsmatrix I0233 R1 (eine Entscheidung je Aufruf), R2 (fail-closed), R4 (keine Anmeldungen lesen, die nicht gesendet werden dürfen), S1 (Suchbereich).
[TestFixture]
public sealed class PersonenlisteLesenTests
{
    private static readonly Personenzeile Jb = new("jb", "Jonas Bauer", Personenart.Mensch, true, Personenzustand.Aktiv);
    private static readonly Personenzeile Pk = new("pk", "Paula Koch", Personenart.Mensch, false, Personenzustand.Aktiv);
    private static readonly Anmeldedaten AnmeldungVonJb = new("jbauer", Benutzerzustand.MussPasswortAendern, new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero), false);

    private const Zugangsart UnbekannteVierteArt = (Zugangsart)99;

    [Test]
    public async Task Wenn_der_superadmin_mit_sitzung_liest_dann_tragen_die_zeilen_mit_benutzer_die_anmeldung_und_der_suchtext_trifft_den_anmeldenamen()
    {
        var (lesen, personen, anmeldungen) = Aufbau();

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(true, Zugangsart.Sitzung), Wert("jbauer"), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        var mit = ergebnis as Personenlistenergebnis.MitAnmeldungen;
        Assert.That(mit, Is.Not.Null, ergebnis.ToString());
        Assert.That(mit!.Anmeldungen, Is.EqualTo(new Anmeldedaten?[] { AnmeldungVonJb, null }), "je Zeile in Reihenfolge: jb mit, pk ohne Benutzer");
        Assert.That(personen.LetzteForm?.Suchbereich, Is.EqualTo(Suchbereich.NameKuerzelUndAnmeldename));
        Assert.That(anmeldungen.LetzteKennungen, Is.EqualTo(new[] { 1, 2 }), "die Kennungen stammen aus der gelesenen Seite");
        Assert.That(mit.Lesezaehlung, Is.EqualTo(new Lesezaehlung(3, 4)), "zwei Abfragen für die Seite und eine für die Anmeldungen");
    }

    [TestCase(true, Zugangsart.Key)]
    [TestCase(false, Zugangsart.Sitzung)]
    [TestCase(false, Zugangsart.Key)]
    [TestCase(true, UnbekannteVierteArt)]
    [TestCase(false, UnbekannteVierteArt)]
    public async Task Wenn_ein_anderer_zugang_liest_dann_gibt_es_keine_anmeldung_keine_anmeldenamensuche_und_keinen_zugriff_auf_die_anmeldungen(bool istSuperadmin,
        Zugangsart zugang)
    {
        var (lesen, personen, anmeldungen) = Aufbau();

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(istSuperadmin, zugang), Wert("jbauer"), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(ergebnis, Is.TypeOf<Personenlistenergebnis.Oeffentlich>());
        Assert.That(personen.LetzteForm?.Suchbereich, Is.EqualTo(Suchbereich.NameUndKuerzel));
        Assert.That(anmeldungen.Lesezugriffe, Is.Zero, "was nicht gesendet werden darf, wird nicht gelesen");
        Assert.That(((Personenlistenergebnis.Oeffentlich)ergebnis).Lesezaehlung, Is.EqualTo(new Lesezaehlung(2, 3)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_die_form_ungueltig_ist_dann_liest_weder_die_personenliste_noch_die_anmeldungen_und_beide_zugaenge_hoeren_dasselbe(bool istSuperadmin)
    {
        var (lesen, personen, anmeldungen) = Aufbau();

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(istSuperadmin, Zugangsart.Sitzung), Wert(null), Wert(null), Wert("x"), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Personenlistenergebnis.Abgewiesen(Personenlistenformgrund.Filter)));
        Assert.That((personen.Lesezugriffe, anmeldungen.Lesezugriffe), Is.EqualTo((0, 0)));
    }

    [Test]
    public async Task Wenn_die_seite_leer_ist_dann_liest_der_superadmin_keine_anmeldungen()
    {
        var personen = new ZaehlendesPersonenverzeichnis();
        var anmeldungen = new ZaehlendesAnmeldungsverzeichnis([]);
        var lesen = new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen);

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(true, Zugangsart.Sitzung), Wert("nichts"), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(((Personenlistenergebnis.MitAnmeldungen)ergebnis).Anmeldungen, Is.Empty);
        Assert.That(anmeldungen.Lesezugriffe, Is.Zero);
    }

    private static (PersonenlisteLesen Lesen, ZaehlendesPersonenverzeichnis Personen, ZaehlendesAnmeldungsverzeichnis Anmeldungen) Aufbau()
    {
        var personen = new ZaehlendesPersonenverzeichnis(Jb, Pk);
        var anmeldungen = new ZaehlendesAnmeldungsverzeichnis(new Dictionary<int, Anmeldedaten> { [1] = AnmeldungVonJb });
        return (new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen), personen, anmeldungen);
    }

    private static AngemeldeterBenutzer Aufrufer(bool istSuperadmin, Zugangsart zugang) => new(1, "probe", "pr", istSuperadmin, "idhash", false, null, zugang);

    private static Lesewert Wert(string? text)
    {
        if (text is null)
        {
            return Lesewert.Aus([]);
        }

        return Lesewert.Aus([text]);
    }
}
