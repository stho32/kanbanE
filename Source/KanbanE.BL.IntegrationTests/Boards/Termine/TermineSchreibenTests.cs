using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Termine;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Boards.Termine;

// B1309–B1312 (ADR-0084 Entscheidungen 2, 3, 5, 7; Angriffsmatrix I0079 K, A, B, D, H): Setzen, Ändern und Entfernen — die Zeile, die Version, das Ereignis, der Weckruf und was bei
// jeder Abweisung nicht geschrieben wird.
[TestFixture]
public sealed class TermineSchreibenTests
{
    [Test]
    public async Task Wenn_ein_Termin_gesetzt_wird_dann_steht_er_mit_Version_1_ein_Ereignis_mit_Id_ohne_Name_und_ein_Weckruf_folgt_dem_Commit()
    {
        await using var welt = await Termine.WeltAsync();

        var ergebnis = await welt.LegeAnAsync("entwicklung", "Release", "2026-12-15", "red", "gestrichelt", "dick");

        var termin = ((Terminergebnis.Angelegt)ergebnis).Termin;
        Assert.That(termin, Is.EqualTo(new Termin(await welt.IdVonAsync("Release"), "Release", "2026-12-15", "red", "gestrichelt", "dick", 1)));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        var ereignisse = await welt.EreignisseAsync("board.termin-gesetzt");
        Assert.That(ereignisse, Has.Count.EqualTo(1));
        Assert.That(ereignisse[0].Neu, Is.EqualTo($$"""{"terminId":{{termin.Id}}}"""), "im Verlauf steht nur die Id, nie Name, Datum oder Farbe");
        var weckruf = welt.Verteiler.Meldungen.Single();
        Assert.That((weckruf.WarSichtbar, weckruf.Ereignis.Art), Is.EqualTo((true, "board.termin-gesetzt")), "der Weckruf kommt nach dem Commit");
        Assert.That(await AuditAsync(welt), Is.EqualTo((welt.Mi.Id, welt.Mi.Id)));
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_Recht_setzt_und_aendert_dann_gelingt_es_und_das_Audit_nennt_ihn_und_der_Anleger_bleibt()
    {
        await using var welt = await Termine.WeltAsync();
        var superadmin = welt.Welt.Superadmin;
        var angelegt = (Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Review", "2026-12-01", benutzer: superadmin);

        var geaendert = await welt.AendereAsync("entwicklung", angelegt.Termin.Id, "Review", "2026-12-02", "red", "gestrichelt", "dick", 1, welt.Mi);

        Assert.That(geaendert, Is.TypeOf<Terminergebnis.Geaendert>());
        Assert.That(await AuditAsync(welt), Is.EqualTo((superadmin.Id, welt.Mi.Id)), "der Anleger bleibt, der Handelnde wechselt");
    }

    [Test]
    public async Task Wenn_mi_aendert_und_dann_ra_mit_dem_alten_Stand_dann_gewinnt_mi_ra_bekommt_veraltet_und_nichts_wird_geschrieben()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var zweiter = await ZweiteAdministratorinAsync(welt);

        var mi = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1);
        var nachMi = await welt.ZustandAsync();
        var ra = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-15", "blue", "gestrichelt", "dick", 1, zweiter);

        Assert.That(((Terminergebnis.Geaendert)mi).Termin, Is.EqualTo(new Termin(id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 2)));
        Assert.That(ra, Is.EqualTo(new Terminergebnis.Veraltet(welt.Board.Id)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(nachMi), "die Abweisung schreibt nichts");
        Assert.That((await welt.EreignisseAsync("board.termin-geaendert")).Count, Is.EqualTo(1));
    }

    [TestCase(0L)]
    [TestCase(2L)]
    [TestCase(5L)]
    public async Task Wenn_die_Version_nicht_der_gespeicherte_Stand_ist_dann_ist_der_Termin_veraltet_auch_bei_einem_Stand_aus_der_Zukunft(long version)
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var vorher = await welt.ZustandAsync();

        var ergebnis = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", version);

        Assert.That(ergebnis, Is.EqualTo(version == 0 ? (Terminergebnis)new Terminergebnis.WertAbgewiesen(welt.Board.Id, "termin.version-ungueltig") : new Terminergebnis.Veraltet(welt.Board.Id)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Stand_zaehlt_dann_ist_ein_alter_Stand_mit_gleichen_Werten_veraltet_und_der_aktuelle_Stand_mit_gleichen_Werten_unveraendert_ohne_Ereignis_und_Weckruf()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1);
        var vorher = await welt.ZustandAsync();
        var ereignisseVorher = await welt.EreignisseGesamtAsync();
        welt.Verteiler.Meldungen.Clear();

        var alterStand = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1);
        var gleich = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 2);

        Assert.That(alterStand, Is.TypeOf<Terminergebnis.Veraltet>(), "der Stand zählt, nicht der Wert");
        Assert.That(((Terminergebnis.Unveraendert)gleich).Termin.Version, Is.EqualTo(2));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "Version, GeaendertAm und GeaendertVon bleiben");
        Assert.That(await welt.EreignisseGesamtAsync(), Is.EqualTo(ereignisseVorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_nur_Leerraum_oder_die_zerlegte_Form_des_Namens_anders_ist_dann_ist_es_unveraendert_und_die_Antwort_traegt_den_gespeicherten_Namen()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Café")).Termin.Id;
        var vorher = await welt.ZustandAsync();

        var mitLeerraum = await welt.AendereAsync("entwicklung", id, "  Café ", "2026-12-15", "red", "gestrichelt", "dick", 1);
        var zerlegt = await welt.AendereAsync("entwicklung", id, "Café", "2026-12-15", "red", "gestrichelt", "dick", 1);

        Assert.That(((Terminergebnis.Unveraendert)mitLeerraum).Termin.Name, Is.EqualTo("Café"));
        Assert.That(((Terminergebnis.Unveraendert)zerlegt).Termin.Name, Is.EqualTo("Café"));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_Release_in_RELEASE_umbenannt_wird_dann_gelingt_es_und_review_ist_ein_anderer_Termin_dann_name_vergeben()
    {
        await using var welt = await Termine.WeltAsync();
        var release = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        await welt.LegeAnAsync("entwicklung", "Review", "2026-12-01");

        var gross = await welt.AendereAsync("entwicklung", release, "RELEASE", "2026-12-15", "red", "gestrichelt", "dick", 1);
        var gleichWieReview = await welt.AendereAsync("entwicklung", release, "review", "2026-12-15", "red", "gestrichelt", "dick", 2);

        Assert.That(((Terminergebnis.Geaendert)gross).Termin, Is.EqualTo(new Termin(release, "RELEASE", "2026-12-15", "red", "gestrichelt", "dick", 2)));
        Assert.That(gleichWieReview, Is.EqualTo(new Terminergebnis.NameVergeben(welt.Board.Id)));
    }

    [TestCase("release")]
    [TestCase("RELEASE")]
    [TestCase("Release ")]
    [TestCase("  Release")]
    [TestCase("Release")]
    public async Task Wenn_der_Name_auf_dem_Board_ohne_Gross_und_Klein_schon_vergeben_ist_dann_name_vergeben_und_nichts_wird_geschrieben(string name)
    {
        await using var welt = await Termine.WeltAsync();
        await welt.LegeAnAsync("entwicklung", "Release");
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.LegeAnAsync("entwicklung", name);

        Assert.That(ergebnis, Is.EqualTo(new Terminergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_zerlegte_Form_eines_vergebenen_Namens_kommt_dann_ist_er_vergeben_aber_Umlaut_ss_und_die_tuerkischen_i_bleiben_verschieden()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.LegeAnAsync("entwicklung", "Café");

        var zerlegt = await welt.LegeAnAsync("entwicklung", "Café");
        var strasse = await welt.LegeAnAsync("entwicklung", "Straße");
        var strasseGross = await welt.LegeAnAsync("entwicklung", "STRASSE");
        var punktI = await welt.LegeAnAsync("entwicklung", "İ");
        var i = await welt.LegeAnAsync("entwicklung", "i");
        var punktlosI = await welt.LegeAnAsync("entwicklung", "ı");

        Assert.That(zerlegt, Is.TypeOf<Terminergebnis.NameVergeben>());
        Assert.That(new[] { strasse, strasseGross, punktI, i, punktlosI }, Has.All.TypeOf<Terminergebnis.Angelegt>(), "kein 500 und kein falscher Treffer");
    }

    [Test]
    public async Task Wenn_derselbe_Name_auf_einem_anderen_Board_steht_dann_gelingt_das_Setzen()
    {
        await using var welt = await Termine.WeltAsync();
        var betrieb = await welt.Welt.MiLegtAnAsync("Betrieb");
        await welt.LegeAnAsync("entwicklung", "Release");

        var ergebnis = await welt.LegeAnAsync("betrieb", "Release");

        Assert.That(ergebnis, Is.TypeOf<Terminergebnis.Angelegt>());
        Assert.That(await welt.ZeilenAsync(betrieb.Id), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Board_20_Termine_hat_dann_ist_der_21_zu_viele_und_nach_dem_Entfernen_gelingt_das_Setzen_wieder()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(20);
        var vorher = await welt.ZeilenallerTabellenAsync();

        var einundzwanzigster = await welt.LegeAnAsync("entwicklung", "Zu viel");

        Assert.That(einundzwanzigster, Is.EqualTo(new Terminergebnis.ZuViele(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "die Abweisung schreibt nichts");

        var entfernt = await welt.EntferneAsync("entwicklung", await welt.IdVonAsync("Termin 7"));
        var wieder = await welt.LegeAnAsync("entwicklung", "Zu viel");

        Assert.That(entfernt, Is.TypeOf<Terminergebnis.Entfernt>());
        Assert.That(wieder, Is.TypeOf<Terminergebnis.Angelegt>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(20), "19 + 1");
    }

    [Test]
    public async Task Wenn_ein_anderes_Board_20_Termine_hat_dann_zaehlt_die_Grenze_nur_das_eigene_Board()
    {
        await using var welt = await Termine.WeltAsync();
        var betrieb = await welt.Welt.MiLegtAnAsync("Betrieb");
        await welt.FuelleAsync(20, betrieb.Id);

        var ergebnis = await welt.LegeAnAsync("entwicklung", "Release");

        Assert.That(ergebnis, Is.TypeOf<Terminergebnis.Angelegt>());
    }

    [Test]
    public async Task Wenn_mehrere_Abweisungen_zusammentreffen_dann_gilt_die_Folge_veraltet_vor_name_vergeben_vor_zu_viele_und_Wert_vor_Termin_unbekannt()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(20);
        var id = await welt.IdVonAsync("Termin 3");
        var unbekannt = id + 1000;

        var datumVorTermin = await welt.AendereAsync("entwicklung", unbekannt, "Neu", "15.12.2026", "red", "gestrichelt", "dick", 1);
        var terminVorVeraltet = await welt.AendereAsync("entwicklung", unbekannt, "Neu", "2026-12-15", "red", "gestrichelt", "dick", 9);
        var veraltetVorName = await welt.AendereAsync("entwicklung", id, "Termin 4", "2026-12-15", "red", "gestrichelt", "dick", 9);
        var nameVorZuViele = await welt.LegeAnAsync("entwicklung", "termin 4");
        var zuViele = await welt.LegeAnAsync("entwicklung", "Neu");

        Assert.That(datumVorTermin, Is.EqualTo(new Terminergebnis.WertAbgewiesen(welt.Board.Id, "termin.datum-ungueltig")));
        Assert.That(terminVorVeraltet, Is.EqualTo(new Terminergebnis.TerminUnbekannt(welt.Board.Id)));
        Assert.That(veraltetVorName, Is.EqualTo(new Terminergebnis.Veraltet(welt.Board.Id)));
        Assert.That(nameVorZuViele, Is.EqualTo(new Terminergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(zuViele, Is.EqualTo(new Terminergebnis.ZuViele(welt.Board.Id)));
    }

    [Test]
    public async Task Wenn_ein_Termin_entfernt_wird_dann_ist_die_Zeile_weg_ein_Ereignis_mit_Id_und_ein_Weckruf_folgen_und_das_zweite_Entfernen_ist_unbekannt()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        welt.Verteiler.Meldungen.Clear();

        var erstes = await welt.EntferneAsync("entwicklung", id);
        var vorherZweites = await welt.ZeilenallerTabellenAsync();
        var zweites = await welt.EntferneAsync("entwicklung", id);

        Assert.That(erstes, Is.EqualTo(new Terminergebnis.Entfernt(welt.Board.Id, id)));
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        var ereignisse = await welt.EreignisseAsync("board.termin-entfernt");
        Assert.That(ereignisse, Has.Count.EqualTo(1));
        Assert.That(ereignisse[0].Alt, Is.EqualTo($$"""{"terminId":{{id}}}"""));
        Assert.That(welt.Verteiler.Meldungen.Single().Ereignis.Art, Is.EqualTo("board.termin-entfernt"));
        Assert.That(zweites, Is.EqualTo(new Terminergebnis.TerminUnbekannt(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorherZweites));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1), "das zweite Entfernen weckt niemanden");
    }

    // Befund Muss (79, Datenverlust): das Entfernen gilt dem gesehenen Stand — veraltet ist veraltet (Zeile bleibt, kein Ereignis, kein Weckruf), ohne lesbaren Stand wird nichts gesucht.
    [Test]
    public async Task Wenn_das_Entfernen_einen_anderen_Stand_traegt_dann_ist_es_veraltet_oder_abgewiesen_und_nichts_wird_geschrieben_und_erst_der_aktuelle_Stand_entfernt()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        await welt.AendereAsync("entwicklung", id, "Release 2", "2026-12-19", "red", "gestrichelt", "dick", 1);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZeilenallerTabellenAsync();
        var zustand = await welt.ZustandAsync();
        var board = welt.Board.Id;

        var alt = await welt.EntferneAsync("entwicklung", id, version: 1);
        var zukunft = await welt.EntferneAsync("entwicklung", id, version: 3);
        var obergrenze = await welt.EntferneAsync("entwicklung", id, version: int.MaxValue);
        var ohneStand = await welt.EntferneAsync("entwicklung", id, version: null);
        var nichtPositiv = await welt.EntferneAsync("entwicklung", id, version: 0);
        var zuGross = await welt.EntferneAsync("entwicklung", id, version: long.MaxValue);
        var unbekannt = await welt.EntferneAsync("entwicklung", id + 1000, version: 2);

        Assert.That(new[] { alt, zukunft, obergrenze }, Has.All.EqualTo(new Terminergebnis.Veraltet(board)));
        Assert.That(ohneStand, Is.EqualTo(new Terminergebnis.AngabeFehlt(board)));
        Assert.That(new[] { nichtPositiv, zuGross }, Has.All.EqualTo(new Terminergebnis.WertAbgewiesen(board, "termin.version-ungueltig")));
        Assert.That(unbekannt, Is.EqualTo(new Terminergebnis.TerminUnbekannt(board)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "der geänderte Termin steht unverändert da");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty, "keine Abweisung weckt jemanden");

        var aktuell = await welt.EntferneAsync("entwicklung", id, version: 2);

        Assert.That(aktuell, Is.EqualTo(new Terminergebnis.Entfernt(board, id)));
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Id_zu_einem_anderen_Board_gehoert_dann_ist_sie_unbekannt_wie_eine_erfundene_und_der_fremde_Termin_bleibt_unveraendert()
    {
        await using var welt = await Termine.WeltAsync();
        var betrieb = await welt.Welt.MiLegtAnAsync("Betrieb");
        await welt.FuegeEinAsync("Termin A", "2026-12-15", "red", "gestrichelt", "dick", betrieb.Id);
        var fremd = await welt.IdVonAsync("Termin A", betrieb.Id);
        var vorher = await welt.ZustandAsync();
        var ereignisseVorher = await welt.EreignisseGesamtAsync();

        var aendern = await welt.AendereAsync("entwicklung", fremd, "Termin A", "2026-12-20", "blue", "gepunktet", "duenn", 1);
        var entfernen = await welt.EntferneAsync("entwicklung", fremd);
        var erfundenAendern = await welt.AendereAsync("entwicklung", fremd + 5000, "Termin A", "2026-12-20", "blue", "gepunktet", "duenn", 1);
        var erfundenEntfernen = await welt.EntferneAsync("entwicklung", fremd + 5000);

        Assert.That((aendern, entfernen), Is.EqualTo((erfundenAendern, erfundenEntfernen)));
        Assert.That(aendern, Is.EqualTo(new Terminergebnis.TerminUnbekannt(welt.Board.Id)));
        Assert.That(entfernen, Is.EqualTo(new Terminergebnis.TerminUnbekannt(welt.Board.Id)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "Termin A bleibt unverändert");
        Assert.That(await welt.EreignisseGesamtAsync(), Is.EqualTo(ereignisseVorher));
    }

    [Test]
    public async Task Wenn_mi_mit_eigenem_Key_Termine_einrichtet_dann_wirken_Anlegen_Aendern_und_Entfernen()
    {
        await using var welt = await Termine.WeltAsync();
        var key = welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        var ereignisse = await welt.EreignisseGesamtAsync();
        Assert.That(await welt.ZeilenAsync(), Is.Zero);

        var angelegt = (Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release", benutzer: key);
        var id = angelegt.Termin.Id;
        var erwartet = new Termin(id, "Release", "2026-12-15", "red", "gestrichelt", "dick", 1);
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Single(), Is.EqualTo(erwartet));

        var geaendert = await welt.AendereAsync("entwicklung", id, "Release", "2027-01-15", "red", "gestrichelt", "dick", 1, key);
        Assert.That(geaendert, Is.TypeOf<Terminergebnis.Geaendert>());
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Single(), Is.EqualTo(erwartet with { Datum = "2027-01-15", Version = 2 }));

        var entfernt = await welt.EntferneAsync("entwicklung", id, key, version: 2);
        Assert.That(entfernt, Is.EqualTo(new Terminergebnis.Entfernt(welt.Board.Id, id)));
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.EreignisseGesamtAsync(), Is.EqualTo(ereignisse + 3));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Wenn_ein_Agent_bis_in_den_Interactor_kommt_dann_wird_abgewiesen_ohne_eine_Abfrage_auf_Board_oder_Termine()
    {
        await using var welt = await Termine.WeltAsync();
        var key = welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        var agent = key with { Handelnde = new(7, "entw", "Entwicklung", Personenart.Agent) };
        var erlaubt = await welt.ErlaubtAsync("entwicklung", key);
        var ereignisse = await welt.EreignisseGesamtAsync();
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        var vorher = zaehler.Stand;
        Assert.That(vorher, Is.EqualTo(1), "Kontrollabfrage");

        var anlegen = await welt.Anlegen.AusfuehrenAsync(agent, erlaubt, "Release", "2026-12-15", "red", "gestrichelt", "dick", default);
        var aendern = await welt.Aendern.AusfuehrenAsync(agent, erlaubt, 1, "Release", "2026-12-15", "red", "gestrichelt", "dick", 1, default);
        var entfernen = await welt.Entfernen.AusfuehrenAsync(agent, erlaubt, 1, 1, default);

        Assert.That(new[] { anlegen, aendern, entfernen }, Has.All.TypeOf<Terminergebnis.SitzungErforderlich>());
        Assert.That(zaehler.Stand, Is.EqualTo(vorher));
        Assert.That(await welt.EreignisseGesamtAsync(), Is.EqualTo(ereignisse));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_das_Recht_zwischen_Vorpruefung_und_Sperre_entzogen_wird_dann_antwortet_die_Handlung_mit_404_oder_403_und_schreibt_nichts()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 3);
        var erlaubt = await welt.ErlaubtAsync("entwicklung", welt.Welt.Jb);
        await welt.Welt.EntziehAsync(welt.Board, welt.Welt.Jb);
        var vorher = await welt.ZeilenallerTabellenAsync();

        var entzogen = await welt.Anlegen.AusfuehrenAsync(welt.Welt.Jb, erlaubt, "Release", "2026-12-15", "red", "gestrichelt", "dick", default);
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var herabgestuft = await welt.Anlegen.AusfuehrenAsync(welt.Welt.Jb, erlaubt, "Release", "2026-12-15", "red", "gestrichelt", "dick", default);

        Assert.That(entzogen, Is.TypeOf<Terminergebnis.BoardUnbekannt>(), "das Recht wird unter der Sperre erneut gelesen");
        Assert.That(herabgestuft, Is.EqualTo(new Terminergebnis.KeinRecht(welt.Board.Id)));
        Assert.That((await welt.ZeilenallerTabellenAsync()).Split(',').Except(vorher.Split(',')).Count(), Is.EqualTo(1), "nur die Rechtezeile der Probe ist dazugekommen");
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_das_Board_zwischen_Vorpruefung_und_Sperre_archiviert_oder_geloescht_wird_dann_ist_es_unbekannt_und_kein_Termin_entsteht()
    {
        await using var welt = await Termine.WeltAsync();
        var erlaubt = await welt.ErlaubtAsync("entwicklung");
        await ArchiviereAsync(welt);

        var archiviert = await welt.Anlegen.AusfuehrenAsync(welt.Mi, erlaubt, "Release", "2026-12-15", "red", "gestrichelt", "dick", default);
        await HoleZurueckUndLoescheAsync(welt);
        var geloescht = await welt.Anlegen.AusfuehrenAsync(welt.Mi, erlaubt, "Release", "2026-12-15", "red", "gestrichelt", "dick", default);

        Assert.That(new[] { archiviert, geloescht }, Has.All.TypeOf<Terminergebnis.BoardUnbekannt>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [TestCase("", "2026-12-15", "red", "gestrichelt", "dick", "termin.name-leer")]
    [TestCase("a\nb", "2026-12-15", "red", "gestrichelt", "dick", "termin.name-ungueltig")]
    [TestCase("Release", "2026-12-15T10:00", "red", "gestrichelt", "dick", "termin.datum-ungueltig")]
    [TestCase("Release", "2026-12-15", "#ff0000", "gestrichelt", "dick", "termin.farbe-ungueltig")]
    [TestCase("Release", "2026-12-15", "red", "wellig", "dick", "termin.linie-ungueltig")]
    [TestCase("Release", "2026-12-15", "red", "gestrichelt", "fett", "termin.staerke-ungueltig")]
    public async Task Wenn_ein_Wert_ungueltig_ist_dann_wird_abgewiesen_in_der_Folge_der_Werte_und_nichts_wird_geschrieben(string name, string datum, string farbe, string linie, string staerke,
        string fehlercode)
    {
        await using var welt = await Termine.WeltAsync();
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.LegeAnAsync("entwicklung", name, datum, farbe, linie, staerke);

        Assert.That(ergebnis, Is.EqualTo(new Terminergebnis.WertAbgewiesen(welt.Board.Id, fehlercode)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Wert_fehlt_dann_fehlt_die_Angabe_und_nichts_wird_geschrieben()
    {
        await using var welt = await Termine.WeltAsync();
        var id = ((Terminergebnis.Angelegt)await welt.LegeAnAsync("entwicklung", "Release")).Termin.Id;
        var vorher = await welt.ZeilenallerTabellenAsync();

        var anlegen = await welt.LegeAnAsync("entwicklung", "Neu", linie: null);
        var aendern = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-15", "red", "gestrichelt", "dick", null);

        Assert.That(anlegen, Is.EqualTo(new Terminergebnis.AngabeFehlt(welt.Board.Id)));
        Assert.That(aendern, Is.EqualTo(new Terminergebnis.AngabeFehlt(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_ein_Name_mit_Markup_oder_Anweisungstext_gesetzt_wird_dann_steht_er_byte_gleich_in_der_Tabelle_und_die_Tabelle_bleibt()
    {
        await using var welt = await Termine.WeltAsync();
        string[] namen = ["<b>x</b>", "\"><img src=x onerror=window.__x=1>", "'; DROP TABLE dbo.BoardTermin;--", "' OR '1'='1", "{{7*7}} ${7*7}", "\\ \U0001F642 Ä", "%s%s"];

        foreach (var name in namen)
        {
            await welt.LegeAnAsync("entwicklung", name);
        }

        var gelesen = (await welt.Lesen.LiesAsync(welt.Board.Id)).Select(termin => termin.Name).Order(StringComparer.Ordinal);
        Assert.That(gelesen, Is.EqualTo(namen.Order(StringComparer.Ordinal)));
    }

    [Test]
    public async Task Wenn_der_Name_100_Zeichen_aus_zwei_Einheiten_hat_dann_wird_er_gespeichert_und_zurueckgelesen()
    {
        await using var welt = await Termine.WeltAsync();
        var hundert = string.Concat(Enumerable.Repeat("\U0001F600", 100));

        var ergebnis = await welt.LegeAnAsync("entwicklung", hundert);
        var einhunderteins = await welt.LegeAnAsync("entwicklung", hundert + "x");

        Assert.That(((Terminergebnis.Angelegt)ergebnis).Termin.Name, Is.EqualTo(hundert));
        Assert.That(einhunderteins, Is.EqualTo(new Terminergebnis.WertAbgewiesen(welt.Board.Id, "termin.name-zu-lang")));
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Single().Name, Is.EqualTo(hundert));
    }

    [Test]
    public async Task Wenn_die_Version_an_der_int_Grenze_steht_dann_antwortet_das_Aendern_definiert_und_ohne_Ueberlauf()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick", version: int.MaxValue);
        var id = await welt.IdVonAsync("Release");

        var ergebnis = await welt.AendereAsync("entwicklung", id, "Release", "2026-12-19", "red", "gestrichelt", "dick", int.MaxValue);

        Assert.That(ergebnis, Is.EqualTo(new Terminergebnis.Veraltet(welt.Board.Id)));
    }

    [Test]
    public async Task Wenn_ein_Termin_in_der_Vergangenheit_gesetzt_wird_dann_gelingt_es_und_die_Uhr_des_Servers_spielt_keine_Rolle()
    {
        await using var welt = await Termine.WeltAsync();

        var vergangen = await welt.LegeAnAsync("entwicklung", "Review", "2026-12-01");
        var frueh = await welt.LegeAnAsync("entwicklung", "Anfang", "2000-01-01");
        var spaet = await welt.LegeAnAsync("entwicklung", "Ende", "2100-12-31");

        Assert.That(new[] { vergangen, frueh, spaet }, Has.All.TypeOf<Terminergebnis.Angelegt>());
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Select(termin => termin.Datum), Is.EqualTo(new[] { "2000-01-01", "2026-12-01", "2100-12-31" }));
    }

    private static async Task<(int AngelegtVon, int GeaendertVon)> AuditAsync(Termine welt)
    {
        var angelegt = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT TOP 1 AngelegtVonBenutzerId FROM dbo.BoardTermin ORDER BY Id;");
        var geaendert = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT TOP 1 GeaendertVonBenutzerId FROM dbo.BoardTermin ORDER BY Id;");
        return (angelegt, geaendert);
    }

    private static Task ArchiviereAsync(Termine welt) =>
        Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {welt.Mi.Id} WHERE Id = {welt.Board.Id};");

    private static Task HoleZurueckUndLoescheAsync(Termine welt) =>
        Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = NULL, ArchiviertVonBenutzerId = NULL, GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Board.Id};");

    // ra: zweite Administratorin desselben Boards mit eigener Sitzung (hier: ein zweiter Benutzer mit der Stufe Administrator).
    private static async Task<KanbanE.BL.Benutzer.AngemeldeterBenutzer> ZweiteAdministratorinAsync(Termine welt)
    {
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 3);
        return welt.Welt.Jb;
    }
}
