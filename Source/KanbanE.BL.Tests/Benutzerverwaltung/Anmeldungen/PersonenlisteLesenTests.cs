using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.Boards.Rechte.Verwaltung;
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

    private static readonly Personenzeile Al = new("al", "Alma Lind", Personenart.Mensch, true, Personenzustand.Stillgelegt);
    private static readonly Personenzeile Zw = new("zw", "Zora Weiss", Personenart.Mensch, true, Personenzustand.Stillgelegt);
    private static readonly Anmeldedaten AnmeldungVonAl = new("alind", Benutzerzustand.Geloescht, new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero), false);
    private static readonly Anmeldedaten AnmeldungVonZw = new("zweiter", Benutzerzustand.Geloescht, new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero), false);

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
        var lesen = new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen, new ZaehlenderVerwaisteBoardsLeser());

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(true, Zugangsart.Sitzung), Wert("nichts"), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(((Personenlistenergebnis.MitAnmeldungen)ergebnis).Anmeldungen, Is.Empty);
        Assert.That(anmeldungen.Lesezugriffe, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_seite_geloeschte_traegt_dann_liest_der_superadmin_ihre_boards_einmal_und_ordnet_sie_nach_der_benutzerkennung_zu()
    {
        var (lesen, verwaiste) = AufbauMitZweiGeloeschten();

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(true, Zugangsart.Sitzung), Wert(null), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        var mit = (Personenlistenergebnis.MitAnmeldungen)ergebnis;
        Assert.That(verwaiste.Aufrufe, Has.Count.EqualTo(1), "eine gebündelte Abfrage für alle Gelöschten");
        Assert.That(verwaiste.Aufrufe[0], Is.EquivalentTo(new[] { 22, 33 }), "die Kennungen der Gelöschten der Seite, sonst keine");
        Assert.That(Titel(mit.Anmeldungen[1]), Is.EqualTo(new[] { "Altsystem", "Archiv <b>2019</b>" }), "al");
        Assert.That(Titel(mit.Anmeldungen[2]), Is.EqualTo(new[] { "Zweitboard" }), "zw");
        Assert.That(mit.Anmeldungen[0]!.VerwaisteBoards, Is.Null, "jb ist nicht gelöscht: das Feld fehlt, es ist nicht leer");
        Assert.That(mit.Anmeldungen[3], Is.Null, "pk ohne Benutzer");
        Assert.That(mit.Lesezaehlung.Abfragen, Is.EqualTo(4), "zwei der Seite, eine der Anmeldungen, eine der Boards");
    }

    [Test]
    public async Task Wenn_ein_geloeschter_keine_verwaisten_boards_hat_dann_traegt_seine_anmeldung_eine_leere_liste()
    {
        var personen = new ZaehlendesPersonenverzeichnis(Al);
        var anmeldungen = new ZaehlendesAnmeldungsverzeichnis(new Dictionary<int, Anmeldedaten> { [1] = AnmeldungVonAl }, new Dictionary<int, int> { [1] = 22 });
        var lesen = new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen, new ZaehlenderVerwaisteBoardsLeser());

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(true, Zugangsart.Sitzung), Wert(null), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        var verwaiste = ((Personenlistenergebnis.MitAnmeldungen)ergebnis).Anmeldungen[0]!.VerwaisteBoards;
        Assert.That(verwaiste, Is.Not.Null, "leer, nicht fehlend");
        Assert.That(verwaiste!.Anzahl, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_seite_keine_geloeschten_traegt_dann_liest_der_superadmin_keine_boards_und_zaehlt_drei_abfragen()
    {
        var (lesen, personen, anmeldungen) = Aufbau();
        var verwaiste = new ZaehlenderVerwaisteBoardsLeser();
        lesen = new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen, verwaiste);

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(true, Zugangsart.Sitzung), Wert(null), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(verwaiste.Aufrufe, Is.Empty);
        Assert.That(((Personenlistenergebnis.MitAnmeldungen)ergebnis).Lesezaehlung.Abfragen, Is.EqualTo(3));
    }

    [TestCase(true, Zugangsart.Key)]
    [TestCase(false, Zugangsart.Sitzung)]
    [TestCase(false, Zugangsart.Key)]
    [TestCase(true, UnbekannteVierteArt)]
    [TestCase(false, UnbekannteVierteArt)]
    public async Task Wenn_ein_anderer_zugang_liest_dann_liest_er_nie_boards_auch_wenn_die_seite_geloeschte_traegt(bool istSuperadmin, Zugangsart zugang)
    {
        var personen = new ZaehlendesPersonenverzeichnis(Jb, Al);
        var anmeldungen = new ZaehlendesAnmeldungsverzeichnis(new Dictionary<int, Anmeldedaten> { [2] = AnmeldungVonAl }, new Dictionary<int, int> { [2] = 22 });
        var verwaiste = new ZaehlenderVerwaisteBoardsLeser((22, new VerwaistesBoard(5, "altsystem", "Altsystem")));
        var lesen = new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen, verwaiste);

        var ergebnis = await lesen.AusfuehrenAsync(Aufrufer(istSuperadmin, zugang), Wert(null), Wert(null), Wert(null), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(ergebnis, Is.TypeOf<Personenlistenergebnis.Oeffentlich>());
        Assert.That((verwaiste.Aufrufe.Count, anmeldungen.Lesezugriffe), Is.EqualTo((0, 0)), "nichts gelesen, was nicht gesendet werden darf");
        Assert.That(((Personenlistenergebnis.Oeffentlich)ergebnis).Lesezaehlung.Abfragen, Is.EqualTo(2));
    }

    private static List<string> Titel(Anmeldedaten? anmeldung)
    {
        var titel = new List<string>();
        foreach (var board in anmeldung!.VerwaisteBoards!)
        {
            titel.Add(board.Titel);
        }

        return titel;
    }

    private static (PersonenlisteLesen Lesen, ZaehlendesPersonenverzeichnis Personen, ZaehlendesAnmeldungsverzeichnis Anmeldungen) Aufbau()
    {
        var personen = new ZaehlendesPersonenverzeichnis(Jb, Pk);
        var anmeldungen = new ZaehlendesAnmeldungsverzeichnis(new Dictionary<int, Anmeldedaten> { [1] = AnmeldungVonJb });
        return (new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen, new ZaehlenderVerwaisteBoardsLeser()), personen, anmeldungen);
    }

    // R00095 / Angriffsmatrix I0233 O6, O8, O10: zwei Gelöschte, zwei verschiedene Boards; die Zuordnung folgt der Benutzerkennung, nicht der Reihenfolge.
    private static (PersonenlisteLesen Lesen, ZaehlenderVerwaisteBoardsLeser Verwaiste) AufbauMitZweiGeloeschten()
    {
        var personen = new ZaehlendesPersonenverzeichnis(Jb, Al, Zw, Pk);
        var anmeldungen = new ZaehlendesAnmeldungsverzeichnis(
            new Dictionary<int, Anmeldedaten> { [1] = AnmeldungVonJb, [2] = AnmeldungVonAl, [3] = AnmeldungVonZw },
            new Dictionary<int, int> { [2] = 22, [3] = 33 });
        var verwaiste = new ZaehlenderVerwaisteBoardsLeser((33, new VerwaistesBoard(7, "zweitboard", "Zweitboard")), (22, new VerwaistesBoard(5, "altsystem", "Altsystem")),
            (22, new VerwaistesBoard(6, "archiv-2019", "Archiv <b>2019</b>")));
        return (new PersonenlisteLesen(new PersonenLesen(personen), anmeldungen, verwaiste), verwaiste);
    }

    private static AngemeldeterBenutzer Aufrufer(bool istSuperadmin, Zugangsart zugang) => new(1, "probe", "pr", istSuperadmin, "idhash", false, null, zugang);

    private static Abfragewert Wert(string? text)
    {
        if (text is null)
        {
            return Abfragewert.Aus([]);
        }

        return Abfragewert.Aus([text]);
    }
}
