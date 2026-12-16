using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// B1844, B1845 (R00172 Kriterien 5–8; Angriffsmatrix I0128 B, C, E6, F, G, H, I): „ohne Board“ heißt auf keinem nicht gelöschten Board; sehen und bearbeiten darf die Aufgabe nur ihr Anleger
// (bei nur gelöschten Boards: solange er auf einem davon noch ein Recht hat, Q1 = B) und der Superadmin. Die Wahrheitstabelle ist EIN Fall über alle Fassungen der Frage: Seite (Zweig 1 und 2),
// Zahl, Einzelweg über die GUID, Nummernweg, Einzel- und Mengenabfrage der Plätze, SiehtDieAufgabe und Bearbeitungsrecht — jede Zelle hat dieselbe Antwort.
[TestFixture]
public sealed class AufgabeOhneBoardSichtTests
{
    private Ohneboardlagen _lagen = null!;

    private Ohneboardwelt Welt => _lagen.Welt;

    [OneTimeSetUp]
    public async Task Gegeben_die_Welt_der_Platzlagen() => _lagen = await Ohneboardlagen.BaueAsync();

    [OneTimeTearDown]
    public async Task Welt_wieder_abbauen() => await Welt.DisposeAsync();

    // Positivkontrolle der Erwartungstabelle: jede Lage der Welt steht in ihr und jede Zeile der Welt in der Lage.
    [Test]
    public void Die_Erwartungstabelle_nennt_jede_Lage_der_Welt()
    {
        Assert.That(Ohneboardlagen.Sichtbar.Keys, Is.EquivalentTo(_lagen.Aufgaben.Keys));
    }

    [Test]
    public async Task B1_Die_Seite_zeigt_je_Benutzer_genau_die_Aufgaben_der_Wahrheitstabelle()
    {
        foreach (var (name, benutzer) in Welt.Benutzerarten)
        {
            var geliefert = (await Welt.AlleAsync(benutzer, 7)).Select(element => element.Karte.Aufgabe).ToHashSet();
            var lagen = _lagen.Aufgaben.Where(lage => geliefert.Contains(lage.Value)).Select(lage => lage.Key).Order().ToList();
            var erwartet = Ohneboardlagen.Sichtbar.Where(lage => lage.Value.Contains(name)).Select(lage => lage.Key).Order().ToList();

            Assert.That(lagen, Is.EqualTo(erwartet), $"Seite für {name}");
        }
    }

    // Die Zahl ist die Länge der vereinigten Seiten, für jeden Aufrufer (nie größer: sonst ein Orakel über Verborgenes) — ohne Filter und mit ohneboard.
    [Test]
    public async Task D2_Die_Zahl_ist_je_Benutzer_die_Laenge_der_vereinigten_Seiten()
    {
        foreach (var (name, benutzer) in Welt.Benutzerarten)
        {
            var seiten = await Welt.AlleAsync(benutzer, 50);
            var ohneBoard = await Welt.AlleAsync(benutzer, 50, ("ohneboard", "ja"));

            Assert.That(await Welt.GesamtAsync(benutzer), Is.EqualTo(seiten.Count), $"gesamt für {name}");
            Assert.That(await Welt.GesamtAsync(benutzer, ("ohneboard", "ja")), Is.EqualTo(ohneBoard.Count), $"gesamt mit ohneboard für {name}");
            Assert.That(await Welt.GesamtAsync(benutzer, ("limit", "1")), Is.EqualTo(seiten.Count), $"gesamt hängt nicht von limit ab, {name}");
        }
    }

    [Test]
    public async Task B1_Der_Einzelweg_und_die_Plaetze_antworten_je_Zelle_wie_die_Tabelle()
    {
        foreach (var (name, benutzer) in Welt.Benutzerarten)
        {
            foreach (var (lage, aufgabe) in _lagen.Aufgaben)
            {
                var erwartet = _lagen.SiehtErwartet(lage, name);
                var plaetze = await new SqlZugriff().MitVerbindungAsync(Welt.Verbindung, sql => new PlatzRepository().LiesSichtbareDerAufgabeAsync(sql, benutzer, aufgabe, default));
                var mengenplaetze = await new SqlZugriff().MitVerbindungAsync(Welt.Verbindung, sql => sql.InTransaktionAsync(
                    tx => new PlatzRepository().LiesSichtbareJeAufgabeAsync(tx, benutzer, _lagen.Aufgaben.Values.ToList(), default), default));
                var gelesen = Aufgabenleseergebnis_ist_gelesen(await LiesAsync(benutzer, aufgabe.ToString()));

                Assert.That(plaetze.SiehtDieAufgabe, Is.EqualTo(erwartet), $"SiehtDieAufgabe {lage} für {name}");
                Assert.That(mengenplaetze[aufgabe].SiehtDieAufgabe, Is.EqualTo(erwartet), $"Mengenabfrage {lage} für {name}");
                Assert.That(gelesen, Is.EqualTo(erwartet), $"Einzelweg {lage} für {name}");
            }
        }
    }

    [Test]
    public async Task Wenn_die_Historie_Aufgaben_aufloest_dann_entspricht_die_Menge_je_Leser_der_Wahrheitstabelle()
    {
        var aufgaben = _lagen.Aufgaben.Values.ToList();
        var angaben = new AufgabenangabenRepository();
        foreach (var (name, benutzer) in Welt.Benutzerarten)
        {
            var sichtbar = await new SqlZugriff().MitVerbindungAsync(Welt.Verbindung,
                sql => angaben.LiesSichtbareAsync(sql, benutzer, aufgaben, default));

            var erwartet = _lagen.Aufgaben.Where(lage => _lagen.SiehtErwartet(lage.Key, name)).Select(lage => lage.Value);
            Assert.That(sichtbar.Keys, Is.EquivalentTo(erwartet), $"Aufgaben der Historie für {name}");
        }
    }

    // B3/M11: der Nummernweg fragt dieselbe Frage; der Kreis der Werkbank ist für jeden sichtbar, der dort bearbeiten darf (Kreissichtbarkeit bleibt unverändert).
    [Test]
    public async Task B3_Der_Nummernweg_antwortet_fuer_die_Aufgaben_ohne_Board_wie_die_GUID()
    {
        foreach (var lage in new[] { "O1", "O2", "O3", "O4" })
        {
            var (kreis, nummer) = await Welt.NummerAsync(_lagen.Aufgaben[lage]);
            foreach (var (name, benutzer) in Welt.Benutzerarten)
            {
                var darfDenKreisSehen = name is "sa" or "mi" or "jb" or "dr" or "mq";
                var erwartet = _lagen.SiehtErwartet(lage, name) && darfDenKreisSehen;

                var gelesen = Aufgabenleseergebnis_ist_gelesen(await LiesAsync(benutzer, $"{kreis}#{nummer}"));

                Assert.That(gelesen, Is.EqualTo(erwartet), $"{kreis}#{nummer} für {name}");
            }
        }
    }

    // B1/F2 und Q4: die Aufgabe nur auf einem gelöschten Board hat eine Nummer im Kreis dieses Boards. Der Kreis eines gelöschten Boards ist für niemanden außer dem Superadmin sichtbar
    // (ADR-0112 gilt unverändert): der Nummernweg bleibt dort 404 für den Anleger, die GUID liest.
    [Test]
    public async Task Q4_Der_Kreis_eines_geloeschten_Boards_bleibt_auf_dem_Nummernweg_verborgen()
    {
        var (kreis, nummer) = await Welt.NummerAsync(_lagen.Aufgaben["G1"]);

        Assert.That(Aufgabenleseergebnis_ist_gelesen(await LiesAsync(Welt.Mi, $"{kreis}#{nummer}")), Is.False, "Anleger über die Nummer");
        Assert.That(Aufgabenleseergebnis_ist_gelesen(await LiesAsync(Welt.Mi, _lagen.Aufgaben["G1"].ToString())), Is.True, "Anleger über die GUID");
        Assert.That(Aufgabenleseergebnis_ist_gelesen(await LiesAsync(Welt.Sa, $"{kreis}#{nummer}")), Is.True, "Superadmin über die Nummer");
    }

    // I1/I2/M20: die Antwort nennt nie ein gelöschtes oder unsichtbares Board.
    [Test]
    public async Task I1_Die_Antwort_nennt_nur_nicht_geloeschte_sichtbare_Boards()
    {
        foreach (var lage in new[] { "O1", "G1", "G7", "R3" })
        {
            var bild = Aufgabenlesewelt.Gelesen(await LiesAsync(Welt.Mi, _lagen.Aufgaben[lage].ToString()));
            Assert.That(bild.Boards.Platzanzahl, Is.Zero, $"{lage}: boards ist leer");
            Assert.That(bild.DarfBearbeiten, Is.True, $"{lage}: der Anleger darf bearbeiten");
        }

        var g4 = Aufgabenlesewelt.Gelesen(await LiesAsync(Welt.Mi, _lagen.Aufgaben["G4"].ToString()));
        Assert.That(Enumerable.Range(0, g4.Boards.Platzanzahl).Select(index => g4.Boards[index].Slug), Is.EqualTo(new[] { Welt.E.Slug }), "G4: nur E, nie das gelöschte Board");

        var liste = await Welt.AlleAsync(Welt.Mi, 50);
        Assert.That(liste.Single(element => element.Karte.Aufgabe == _lagen.Aufgaben["O1"]).Boards, Is.Empty, "I2: Liste, boards ist leer");
        Assert.That(liste.Single(element => element.Karte.Aufgabe == _lagen.Aufgaben["G1"]).Boards, Is.Empty, "I2: auch die Aufgabe nur auf einem gelöschten Board");
        Assert.That(liste.Single(element => element.Karte.Aufgabe == _lagen.Aufgaben["G4"]).Boards.Select(board => board.Slug), Is.EqualTo(new[] { Welt.E.Slug }));
    }

    // B1845: das Bearbeitungsrecht folgt der Sicht — der Anleger und der Superadmin dürfen, wer nicht sieht, nie.
    [Test]
    public async Task B1845_Das_Bearbeitungsrecht_gilt_fuer_Anleger_und_Superadmin_an_der_Aufgabe_ohne_Board()
    {
        foreach (var lage in Ohneboardlagen.OhneBoard)
        {
            foreach (var (name, benutzer) in Welt.Benutzerarten)
            {
                var plaetze = await new SqlZugriff().MitVerbindungAsync(Welt.Verbindung, sql => new PlatzRepository().LiesSichtbareDerAufgabeAsync(sql, benutzer, _lagen.Aufgaben[lage], default));

                Assert.That(Bearbeitungsrecht.Gilt(benutzer, plaetze), Is.EqualTo(_lagen.SiehtErwartet(lage, name)), $"Bearbeitungsrecht {lage} für {name}");
            }
        }
    }

    // W1/G1/M4: der Anleger ist der Benutzer, nie die Person. Die Person von ex trägt die Benutzer.Id von mq: ein Vergleich über die Person ließe ex die Aufgabe O4 sehen.
    [Test]
    public async Task G1_Der_Anleger_wird_ueber_die_Benutzer_Id_erkannt_nie_ueber_die_Person()
    {
        var alsPerson = Welt.Jb with { Id = Welt.Jb.Id, EigenePersonId = Welt.Mq.Id };

        var jbMitPersonVonMq = (await Welt.AlleAsync(alsPerson, 50)).Select(element => element.Karte.Aufgabe);
        var exMitDerIdVonMq = (await Welt.AlleAsync(Welt.Ex, 50)).Select(element => element.Karte.Aufgabe);

        Assert.That(jbMitPersonVonMq, Does.Not.Contain(_lagen.Aufgaben["O4"]), "jb mit der Person-Id von mq sieht O4 nicht");
        Assert.That(exMitDerIdVonMq, Does.Not.Contain(_lagen.Aufgaben["O4"]), "ex (Person.Id = Benutzer.Id von mq) sieht O4 nicht");
        Assert.That((await Welt.AlleAsync(Welt.Mq, 50)).Select(element => element.Karte.Aufgabe), Does.Contain(_lagen.Aufgaben["O4"]), "mq sieht seine Aufgabe");
    }

    // H1: die Zuständige sieht nicht — weder Liste noch Zahl noch Einzelweg, auch nicht mit dem Filter auf sich selbst.
    [Test]
    public async Task H1_Die_Zuständige_einer_Aufgabe_ohne_Board_sieht_sie_nicht()
    {
        var o1 = _lagen.Aufgaben["O1"];

        var jbListe = await Welt.AlleAsync(Welt.Jb, 50, ("zustaendige", "jb"));

        Assert.That(jbListe.Select(element => element.Karte.Aufgabe), Does.Not.Contain(o1));
        Assert.That(Aufgabenleseergebnis_ist_gelesen(await LiesAsync(Welt.Jb, o1.ToString())), Is.False);
        Assert.That(await Welt.GesamtAsync(Welt.Jb, ("zustaendige", "jb")), Is.EqualTo(jbListe.Count));
        var miListe = await Welt.AlleAsync(Welt.Mi, 50, ("zustaendige", "jb"));
        Assert.That(miListe.Select(element => element.Karte.Aufgabe), Does.Contain(o1), "H2: der Anleger findet die Aufgabe unter dem Filter auf den Zuständigen");
    }

    // E6: der Anleger, der auf dem Board seiner Aufgabe kein Recht mehr hat, sieht sie nicht (sie hat ein Board) — kein Anleger-Weg hebt einen Entzug auf.
    [Test]
    public async Task E6_Wer_das_Recht_auf_dem_Board_der_Aufgabe_verloren_hat_sieht_sie_nicht_als_Anleger()
    {
        var ex = (await Welt.AlleAsync(Welt.Ex, 50)).Select(element => element.Karte.Aufgabe);

        Assert.That(ex, Does.Not.Contain(_lagen.Aufgaben["G6"]));
        Assert.That(ex, Does.Not.Contain(_lagen.Aufgaben["G2"]), "und auch nach dem Löschen eines Boards nicht, dessen Recht ihm vorher entzogen wurde (F1, Q1 = B)");
    }

    private Task<Aufgabenleseergebnis> LiesAsync(AngemeldeterBenutzer benutzer, string kennung) =>
        new AufgabeLesen(Welt.Verbindung, Welt.Welt.Uhr).AusfuehrenAsync(benutzer, kennung);

    private static bool Aufgabenleseergebnis_ist_gelesen(Aufgabenleseergebnis ergebnis) => ergebnis is Aufgabenleseergebnis.AufgabeGelesen;
}
