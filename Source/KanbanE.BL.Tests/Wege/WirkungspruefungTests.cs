using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Wege;

namespace KanbanE.BL.Tests.Wege;

[TestFixture]
public class WirkungspruefungTests
{
    private static readonly Wegwirkung Titel = Wegwirkung.Board(Boardstufe.Administrator);
    private static readonly Wegwirkung LiesBoard = Wegwirkung.BoardLesend(Boardstufe.Eingeladen);

    [Test]
    public void Wenn_ein_schreibweg_keine_wirkung_nennt_dann_nennt_der_verstoss_methode_und_muster()
    {
        var wege = new[] { Weg(["POST"], "/api/probe") };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("POST /api/probe").And.Contain("0 Wirkungen"));
    }

    [Test]
    public void Wenn_ein_schreibweg_seine_wirkung_nennt_dann_gibt_es_keinen_verstoss()
    {
        var wege = new[] { Weg(["PUT"], "/api/boards/{slug}/titel", Titel) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Is.Empty);
    }

    [Test]
    public void Wenn_ein_lesender_weg_keine_wirkung_nennt_dann_nennt_der_verstoss_methode_und_muster()
    {
        var wege = new[] { Weg(["GET"], "/api/probe") };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("GET /api/probe").And.Contain("0 Wirkungen"));
    }

    [Test]
    public void Wenn_ein_lesender_weg_mit_head_keine_wirkung_nennt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["GET", "HEAD"], "/api/wer") };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_lesender_weg_seine_wirkung_nennt_dann_gibt_es_keinen_verstoss()
    {
        var wege = new[]
        {
            Weg(["GET"], "/api/boards/{slug}", LiesBoard), Weg(["GET"], "/api/boards/{slug}/rechte", Wegwirkung.BoardLesend(Boardstufe.Administrator)),
            Weg(["GET"], "/api/aufgaben/{guid}", Wegwirkung.AufgabeLesend(Boardstufe.Eingeladen)), Weg(["GET"], "/api/boards", Wegwirkung.Sichtbare),
            Weg(["GET"], "/api/benutzer", Wegwirkung.Instanz), Weg(["GET"], "/api/personen", Wegwirkung.Offen), Weg(["GET"], "/api/wer", Wegwirkung.Eigen),
            Weg(["GET"], "/api/instanz", Wegwirkung.Anonym, anonym: true)
        };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Is.Empty);
    }

    [Test]
    public void Wenn_ein_lesender_weg_eine_schreibstufe_verlangt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["GET"], "/api/boards/{slug}", Wegwirkung.Board(Boardstufe.Bearbeiten)) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("GET /api/boards/{slug}").And.Contain("lesender Weg"));
    }

    [Test]
    public void Wenn_ein_schreibweg_nur_die_lesestufe_eingeladen_verlangt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["PUT"], "/api/boards/{slug}/titel", LiesBoard) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("Schreibweg").And.Contain("eingeladen"));
    }

    [Test]
    public void Wenn_ein_schreibweg_die_wirkung_sichtbare_nennt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["POST"], "/api/boards", Wegwirkung.Sichtbare) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("sichtbare"));
    }

    [TestCase("/api/boards/{slug}")]
    [TestCase("/api/aufgaben/{guid}")]
    public void Wenn_der_pfad_ein_board_oder_eine_aufgabe_traegt_und_die_lesewirkung_offen_heisst_dann_ist_es_ein_verstoss(string muster)
    {
        var wege = new[] { Weg(["GET"], muster, Wegwirkung.Offen) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_lesender_weg_mit_board_im_pfad_sichtbare_heisst_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["GET"], "/api/boards/{slug}/termine", Wegwirkung.Sichtbare) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_weg_ausserhalb_von_api_anonym_nennt_dann_startet_er_auch_ohne_anonyme_kennzeichnung()
    {
        var wege = new[] { Weg(["GET"], "/index.html", Wegwirkung.Anonym) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Is.Empty);
    }

    [Test]
    public void Wenn_ein_weg_mit_boardabfrage_offen_heisst_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["GET"], "/api/ereignisse", Wegwirkung.Offen, boardabfrage: true), Weg(["GET"], "/api/ereignisse", LiesBoard, boardabfrage: true) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("Boardabfrage"));
    }

    [Test]
    public void Wenn_ein_lesender_weg_mit_boardabfrage_sichtbare_heisst_dann_ist_es_kein_verstoss_und_mit_den_anderen_Wirkungen_schon()
    {
        var sichtbar = new[] { Weg(["GET"], "/api/aufgaben", Wegwirkung.Sichtbare, boardabfrage: true) };
        var eigen = new[] { Weg(["GET"], "/api/probe", Wegwirkung.Eigen, boardabfrage: true) };
        var anonym = new[] { Weg(["GET"], "/api/probe", Wegwirkung.Anonym, boardabfrage: true) };

        Assert.That(Wirkungspruefung.Verstoesse(sichtbar), Is.Empty);
        Assert.That(Wirkungspruefung.Verstoesse(eigen).Any(verstoss => verstoss.Contains("Boardabfrage", StringComparison.Ordinal)), Is.True);
        Assert.That(Wirkungspruefung.Verstoesse(anonym).Any(verstoss => verstoss.Contains("Boardabfrage", StringComparison.Ordinal)), Is.True);
    }

    [Test]
    public void Wenn_ein_weg_keine_methode_nennt_dann_gilt_er_als_schreibweg()
    {
        var wege = new[] { Weg([], "/api/probe2") };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.StartWith("* /api/probe2"));
    }

    [Test]
    public void Wenn_ein_weg_mit_lesender_und_schreibender_methode_keine_wirkung_hat_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["GET", "POST"], "/api/gemischt") };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [TestCase(Wirkungsausnahme.Fangweg)]
    [TestCase(Wirkungsausnahme.Startseite)]
    public void Wenn_ein_weg_ausdruecklich_ausgenommen_ist_dann_braucht_er_keine_wirkung(Wirkungsausnahme ausnahme)
    {
        var wege = new[] { Weg([], "/api/{**rest}", ausnahme: ausnahme) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Is.Empty);
    }

    [Test]
    public void Wenn_ein_zweiter_weg_nur_dasselbe_muster_wie_der_fangweg_hat_dann_wird_er_verweigert()
    {
        var wege = new[] { Weg([], "/api/{**rest}", ausnahme: Wirkungsausnahme.Fangweg), Weg([], "/api/{**rest}") };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_ausgenommener_weg_eine_wirkung_traegt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg([], "/api/{**rest}", Titel, Wirkungsausnahme.Fangweg) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_schreibweg_ausserhalb_von_api_keine_wirkung_hat_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["POST"], "/index.html") };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_weg_zwei_wirkungen_nennt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["PUT"], "/api/boards/{slug}/titel", Titel, Wegwirkung.Eigen) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("2 Wirkungen"));
    }

    [Test]
    public void Wenn_ein_nicht_anonymer_weg_die_wirkung_anonym_nennt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["PUT"], "/api/probe", Wegwirkung.Anonym) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("Anonymität"));
    }

    [Test]
    public void Wenn_ein_anonymer_weg_eine_andere_wirkung_nennt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["POST"], "/api/sitzung", Wegwirkung.Eigen, anonym: true) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_anonymer_weg_anonym_nennt_dann_startet_er()
    {
        var wege = new[] { Weg(["POST"], "/api/sitzung", Wegwirkung.Anonym, anonym: true) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Is.Empty);
    }

    [Test]
    public void Wenn_ein_instanzweg_einen_key_annimmt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg(["POST"], "/api/nummernkreise", Wegwirkung.Instanz, key: true) };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("Key"));
    }

    [TestCase("/api/boards/{slug}/titel")]
    [TestCase("/api/aufgaben/{guid}/kommentare")]
    public void Wenn_der_pfad_ein_board_oder_eine_aufgabe_traegt_und_die_wirkung_eigen_heisst_dann_ist_es_ein_verstoss(string muster)
    {
        var wege = new[] { Weg(["PUT"], muster, Wegwirkung.Eigen) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_die_nutzungsmarke_eigen_heisst_dann_startet_sie_aber_ein_anderer_weg_mit_slug_nicht()
    {
        var nutzungsmarke = Weg(["POST"], "/api/boards/{slug}/benutzt", Wegwirkung.Eigen);
        var anderer = Weg(["POST"], "/api/boards/{slug}/benutzt2", Wegwirkung.Eigen);

        Assert.That(Wirkungspruefung.Verstoesse([nutzungsmarke]), Is.Empty);
        Assert.That(Wirkungspruefung.Verstoesse([anderer]), Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_ein_weg_mit_slug_instanz_heisst_dann_startet_er()
    {
        var wege = new[] { Weg(["PUT"], "/api/boards/{slug}/nummernkreis", Wegwirkung.Instanz) };

        Assert.That(Wirkungspruefung.Verstoesse(wege), Is.Empty);
    }

    [Test]
    public void Wenn_mehrere_wege_verstossen_dann_meldet_jeder_einen_eigenen_verstoss()
    {
        var wege = new[] { Weg(["POST"], "/api/a"), Weg(["PUT"], "/api/b", Titel), Weg(["DELETE"], "/api/c") };

        var verstoesse = Wirkungspruefung.Verstoesse(wege);

        Assert.That(verstoesse, Has.Count.EqualTo(2));
        Assert.That(verstoesse.Any(verstoss => verstoss.Contains("/api/b", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public void Wenn_die_mindeststufe_eingeladen_heisst_dann_wirft_die_wirkung()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wegwirkung.Board(Boardstufe.Eingeladen));
    }

    [Test]
    public void Wenn_die_lesestufe_bearbeiten_heisst_dann_wirft_die_lesewirkung()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wegwirkung.BoardLesend(Boardstufe.Bearbeiten));
        Assert.Throws<ArgumentOutOfRangeException>(() => Wegwirkung.AufgabeLesend(Boardstufe.Bearbeiten));
    }

    [Test]
    public void Wenn_eine_lesewirkung_stufen_traegt_dann_nennt_sie_art_und_stufe_als_text()
    {
        Assert.That(Wegwirkung.BoardLesend(Boardstufe.Eingeladen).ArtText, Is.EqualTo("board"));
        Assert.That(Wegwirkung.BoardLesend(Boardstufe.Eingeladen).MindeststufeText, Is.EqualTo("eingeladen"));
        Assert.That(Wegwirkung.BoardLesend(Boardstufe.Administrator).MindeststufeText, Is.EqualTo("administrator"));
        Assert.That(Wegwirkung.AufgabeLesend(Boardstufe.Eingeladen).ArtText, Is.EqualTo("aufgabe"));
        Assert.That(Wegwirkung.Sichtbare.ArtText, Is.EqualTo("sichtbare"));
        Assert.That(Wegwirkung.Sichtbare.MindeststufeText, Is.Null);
        Assert.That(Wegwirkung.BoardLesend(Boardstufe.Eingeladen).NachtragsstufeText, Is.Null);
    }

    [Test]
    public void Wenn_die_nachtragsstufe_nicht_ueber_der_mindeststufe_liegt_dann_wirft_die_wirkung()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wegwirkung.Board(Boardstufe.Administrator, Boardstufe.Administrator));
        Assert.Throws<ArgumentOutOfRangeException>(() => Wegwirkung.Aufgabe(Boardstufe.Administrator, Boardstufe.Bearbeiten));
    }

    [Test]
    public void Wenn_eine_wirkung_stufen_traegt_dann_nennt_sie_art_und_stufen_als_text()
    {
        var bewegen = Wegwirkung.Board(Boardstufe.Bearbeiten, Boardstufe.Administrator);

        Assert.That(bewegen.ArtText, Is.EqualTo("board"));
        Assert.That(bewegen.MindeststufeText, Is.EqualTo("bearbeiten"));
        Assert.That(bewegen.NachtragsstufeText, Is.EqualTo("administrator"));
        Assert.That(Wegwirkung.Aufgabe(Boardstufe.Bearbeiten).ArtText, Is.EqualTo("aufgabe"));
        Assert.That(Wegwirkung.Instanz.MindeststufeText, Is.Null);
        Assert.That(Wegwirkung.Offen.ArtText, Is.EqualTo("offen"));
    }

    private static Wirkungsweg Weg(string[] methoden, string muster, Wegwirkung? wirkung = null, Wirkungsausnahme ausnahme = Wirkungsausnahme.Keine,
        bool anonym = false, bool key = false, bool boardabfrage = false) =>
        new(methoden, muster, wirkung is null ? Array.Empty<Wegwirkung>() : new[] { wirkung }, ausnahme, anonym, key, boardabfrage);

    private static Wirkungsweg Weg(string[] methoden, string muster, Wegwirkung erste, Wegwirkung zweite) =>
        new(methoden, muster, [erste, zweite], Wirkungsausnahme.Keine, false, false, false);
}
