using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Aendern;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Sammelwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// R00144 (Angriffsmatrix I0036 B1–B11, C2, C3, C5, C6, M5–M8): dieselbe Entscheidung je Eintrag wie am Einzelweg, über die ganze Welt — Aufgabe × Akteur —, die Reihenfolge der
// Prüfungen je Eintrag und das Fehlen jeder Auskunft über verborgene Aufgaben.
[TestFixture]
public sealed class SammelRechteTests
{
    private static string Aufgabenname(int stelle) => stelle switch { 0 => "aE", 1 => "aP", 2 => "aEP", 3 => "aAR", 4 => "aGL", 5 => "aEAR", 6 => "aV", _ => "aX" };

    // Die Matrix der Angriffsmatrix I0036 (Abschnitt B): Aufgabe → Akteur, 200 / 403 / 404 wie am Einzelweg. Seit ADR-0123 Nachtrag (PO #128) ist aGL (nur auf gelöschtem Board) ohne Board:
    // der Superadmin ändert sie (200); aV und aGL hat der Superadmin angelegt, für die Profile mi und jb sind sie Fremdes (404).
    [TestCase("SA", "200,200,200,404,200,200,200,404")]
    [TestCase("BE", "200,404,200,404,404,200,404,404")]
    [TestCase("MX", "200,403,200,404,404,200,404,404")]
    [TestCase("EI", "403,404,403,404,404,403,404,404")]
    [TestCase("EE", "403,403,403,404,404,403,404,404")]
    [TestCase("KE", "404,404,404,404,404,404,404,404")]
    [TestCase("FR", "404,200,200,404,404,404,404,404")]
    public async Task B1_B7_B10_Wenn_ein_Akteur_eine_Aufgabe_der_Welt_aendert_dann_urteilt_der_Sammelweg_wie_die_Matrix_und_der_Einzelweg_an_jeder_Stelle(string profil, string erwartet)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var akteur = await welt.SetzeProfilAsync(profil);
        var aufgaben = welt.Aufgaben;
        var urteile = erwartet.Split(',');
        var erlaubte = aufgaben.Where((_, stelle) => urteile[stelle] == "200").ToArray();

        for (var stelle = 0; stelle < aufgaben.Length; stelle++)
        {
            var einzel = Urteil(await welt.Sammel.Felder.AendertAsync(akteur, aufgaben[stelle], Felderwelt.Felder(titel: $"E{profil}{stelle}")));
            var allein = await welt.Sammel.FuehreAusAsync(akteur, Koerper((aufgaben[stelle], Titel($"S{profil}{stelle}"))));

            Assert.That(einzel, Is.EqualTo(urteile[stelle]), $"{profil} {Aufgabenname(stelle)}: der Einzelweg ist der Maßstab der Matrix");
            Assert.That(Urteil(allein), Is.EqualTo(urteile[stelle]), $"{profil} {Aufgabenname(stelle)}: allein");
            if (urteile[stelle] != "200")
            {
                Assert.That(Index(allein), Is.Zero, $"{profil} {Aufgabenname(stelle)}: der Index des einzigen Eintrags");
                await PruefeBeiFehlerAnPositionenAsync(welt, akteur, aufgaben[stelle], erlaubte, urteile[stelle], $"{profil} {Aufgabenname(stelle)}");
            }
        }
    }

    private static async Task PruefeBeiFehlerAnPositionenAsync(Rechtewelt welt, AngemeldeterBenutzer akteur, Guid ziel, Guid[] erlaubte, string urteil, string name)
    {
        var nachbarn = erlaubte.Take(3).ToArray();
        if (nachbarn.Length == 0)
        {
            return;
        }

        var vorher = await welt.ZustandAsync(nachbarn);
        var vorne = await welt.Sammel.FuehreAusAsync(akteur, Koerper([(ziel, Titel("neu")), .. nachbarn.Select(n => (n, Titel("neu")))]));
        var hinten = await welt.Sammel.FuehreAusAsync(akteur, Koerper([.. nachbarn.Select(n => (n, Titel("neu"))), (ziel, Titel("neu"))]));

        Assert.That((Urteil(vorne), Index(vorne)), Is.EqualTo((urteil, 0)), $"{name}: zuerst");
        Assert.That((Urteil(hinten), Index(hinten)), Is.EqualTo((urteil, nachbarn.Length)), $"{name}: zuletzt, hinter erlaubten Nachbarn");
        Assert.That(await welt.ZustandAsync(nachbarn), Is.EqualTo(vorher), $"{name}: kein erlaubter Nachbar ist geschrieben (Titel, Versionen, Verlauf, Meldungen)");
    }

    [Test]
    public async Task B2_Wenn_ein_Eingeladener_sendet_dann_403_mit_Index_und_nichts_geschrieben_auch_wenn_der_Eintrag_nichts_aendern_wuerde()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var jb = await welt.SetzeProfilAsync("EI");
        var ziel = welt.AE;
        var vorher = await welt.ZustandAsync([ziel]);
        var koerper = new[]
        {
            $"{{\"aenderungen\":[{{\"aufgabe\":\"{ziel}\",\"titel\":\"neu\"}}]}}",
            $"{{\"aenderungen\":[{{\"aufgabe\":\"{ziel}\",\"version\":1}}]}}",
            $"{{\"aenderungen\":[{{\"aufgabe\":\"{ziel}\"}}]}}",
            $"{{\"aenderungen\":[{{\"aufgabe\":\"{ziel}\",\"titel\":\"aE\"}}]}}",
            $"{{\"aenderungen\":[{{\"aufgabe\":\"{ziel}\",\"titel\":\"x\",\"beschreibung\":\"b\",\"klasse\":\"bug\",\"labels\":[\"ui\"],\"faellig\":\"2026-12-24\",\"version\":1}}]}}"
        };

        foreach (var text in koerper)
        {
            var ergebnis = await welt.Sammel.Aendern().AusfuehrenAsync(jb, System.Text.Encoding.UTF8.GetBytes(text));
            Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(0)), text);
        }

        Assert.That(await welt.ZustandAsync([ziel]), Is.EqualTo(vorher), "nichts geschrieben: weder Zeile noch Verlauf noch Meldung noch Version");
    }

    [Test]
    public async Task B2_Wenn_ein_Eingeladener_5000_Eintraege_sendet_dann_403_am_ersten_und_keine_Zeile_ist_geschrieben()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var jb = await welt.SetzeProfilAsync("EI");
        var viele = await welt.Sammel.LegeVieleAnAsync(4999, "Viele");
        var vorher = await welt.Sammel.VerlaufszeilenAsync();

        var ergebnis = await welt.Sammel.FuehreAusAsync(jb, Koerper([.. viele.Select(k => (k, Titel("neu"))), (welt.AE, Titel("neu"))]));

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(0)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Sammel.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Titel = N'neu';"), Is.Zero);
        Assert.That(await welt.Sammel.VerlaufszeilenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Sammel.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task B5_Wenn_zwei_Fehler_zugleich_kommen_dann_gewinnt_der_erste_der_Anfragereihenfolge_nicht_der_kleinste_der_Kennung()
    {
        await using var welt = await AnlegenAsync();
        var lese = welt.Felder.Lese;
        var klein = Kennung(1);
        var gross = Kennung(900);
        await welt.Welt.PlatziereAsync(lese.Personal, "Zu erledigen", 1, klein);
        await welt.Welt.PlatziereAsync(lese.Entwicklung, "In Arbeit", 2, gross);
        var versionen = await welt.VersionAsync(gross);

        var staendigerVorVerborgenem = await welt.FuehreAusAsync(welt.Mi, Koerper((gross, Titel("x") + $",\"version\":{versionen + 5}"), (klein, Titel("y"))));
        var verborgenerVorStaendigem = await welt.FuehreAusAsync(welt.Mi, Koerper((klein, Titel("y")), (gross, Titel("x") + $",\"version\":{versionen + 5}")));
        var eingeladenerVorVerborgenem = await welt.FuehreAusAsync(welt.Jb, Koerper((gross, Titel("x")), (klein, Titel("y"))));

        Assert.That(staendigerVorVerborgenem, Is.EqualTo(new Sammelaenderungsergebnis.EintragVeraltet(0)), "409 an Index 0 vor 404 an Index 1, obwohl die verborgene Kennung die kleinste ist");
        Assert.That(verborgenerVorStaendigem, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(0)));
        Assert.That(eingeladenerVorVerborgenem, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(0)));
    }

    [Test]
    public async Task B5_Wenn_unter_erlaubten_Eintraegen_eine_verborgene_Aufgabe_steht_dann_404_an_ihrem_Index()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");

        var ergebnis = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, Titel("a")), (welt.AEP, Titel("b")), (welt.AP, Titel("c")), (welt.AEAR, Titel("d"))));

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(2)));
    }

    [Test]
    public async Task B7_Wenn_der_Superadmin_eine_Aufgabe_mit_aktivem_und_archiviertem_Board_aendert_dann_meldet_nur_das_aktive_Board()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var ergebnis = await welt.Sammel.FuehreAusAsync(welt.Sammel.Superadmin, Koerper((welt.AEAR, Titel("neu"))));

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(1));
        var meldung = welt.Sammel.Verteiler.Meldungen.Single();
        Assert.That((meldung.BoardId, meldung.Zahl), Is.EqualTo((welt.Sammel.Felder.Lese.Entwicklung.Id, (int?)1)), "nur „Entwicklung“, nie das archivierte Board");
    }

    [Test]
    public async Task B7_Wenn_eine_Aufgabe_verwaist_ist_dann_sieht_sie_nur_der_Superadmin()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");

        var superadmin = await welt.Sammel.FuehreAusAsync(welt.Sammel.Superadmin, Koerper((welt.AV, Titel("sa"))));
        var bearbeiterin = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AV, Titel("mi"))));
        var nieAngelegt = await welt.Sammel.FuehreAusAsync(mi, Koerper((Guid.NewGuid(), Titel("mi"))));

        Assert.That(Geaendert(superadmin).Zeilen, Has.Count.EqualTo(1));
        Assert.That(bearbeiterin, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(0)));
        Assert.That(nieAngelegt, Is.EqualTo(bearbeiterin));
    }

    [Test]
    public async Task B6_M6_Wenn_Mi_auf_einer_Aufgabe_zwei_Plaetze_mit_verschiedener_Stufe_hat_dann_genuegt_irgendein_bearbeitbarer_und_der_erste_Platz_entscheidet_nicht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var lese = welt.Sammel.Felder.Lese;
        var erstPersonalDannEntwicklung = await lese.LegeAnAsync(lese.Personal, "P zuerst", "Zu erledigen");
        await lese.LegeAuchAufAsync(lese.Entwicklung, "In Arbeit", erstPersonalDannEntwicklung);
        await welt.Sammel.Welt.GewaehreAsync(lese.Personal, welt.Sammel.Mi, 1);
        await Datenbank.FuehreAusAsync(welt.Sammel.Verbindung, $"UPDATE dbo.Board SET Titel = N'Aaa nur lesen' WHERE Id = {lese.Personal.Id};");

        var ergebnis = await welt.Sammel.FuehreAusAsync(welt.Sammel.Mi, Koerper((erstPersonalDannEntwicklung, Titel("ok"))));
        var einzel = await welt.Sammel.Felder.AendertAsync(welt.Sammel.Mi, erstPersonalDannEntwicklung, Felderwelt.Felder(titel: "ok2"));

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(1));
        Assert.That(Urteil(einzel), Is.EqualTo("200"));
    }

    [Test]
    public async Task B9_Wenn_das_Recht_nach_dem_Sperren_entzogen_wird_dann_gilt_die_Antwort_von_Einzelweg_und_Sammelweg_gleich_und_nie_halb()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");
        var vorher = await welt.ZustandAsync([welt.AE, welt.AEP]);
        var haken = new Sammelhaken(async _ => await welt.Sammel.Welt.EntziehAsync(welt.Sammel.Felder.Lese.Entwicklung, welt.Sammel.Mi), null, null);

        var ergebnis = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, Titel("neu")), (welt.AEP, Titel("neu"))), haken);

        Assert.That(ergebnis, Is.TypeOf<Sammelaenderungsergebnis.Geaendert>().Or.TypeOf<Sammelaenderungsergebnis.EintragNichtGefunden>().Or.TypeOf<Sammelaenderungsergebnis.EintragOhneRecht>());
        if (ergebnis is not Sammelaenderungsergebnis.Geaendert)
        {
            Assert.That(await welt.ZustandAsync([welt.AE, welt.AEP]), Is.EqualTo(vorher), "ein Fehler hinterlässt nichts");
        }

        var danach = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, Titel("noch einmal"))));
        Assert.That(danach, Is.TypeOf<Sammelaenderungsergebnis.EintragNichtGefunden>(), "beim nächsten Aufruf wirkt der Entzug");
    }

    [Test]
    public async Task B10_Wenn_zwei_Welten_je_die_Aufgaben_der_anderen_nennen_dann_404_wie_fuer_nie_Angelegtes_und_die_eigenen_Eintraege_werden_nicht_geschrieben()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");
        var vorherE = await welt.ZustandAsync([welt.AE]);

        var fremd = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, Titel("eigen")), (welt.AP, Titel("fremd"))));
        var nieAngelegt = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, Titel("eigen")), (Guid.NewGuid(), Titel("fremd"))));
        var fr = await welt.SetzeProfilAsync("FR");
        var vorherP = await welt.ZustandAsync([welt.AP]);
        var frFremd = await welt.Sammel.FuehreAusAsync(fr, Koerper((welt.AP, Titel("eigen")), (welt.AE, Titel("fremd"))));
        var frNieAngelegt = await welt.Sammel.FuehreAusAsync(fr, Koerper((welt.AP, Titel("eigen")), (Guid.NewGuid(), Titel("fremd"))));

        Assert.That(fremd, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(1)));
        Assert.That(nieAngelegt, Is.EqualTo(fremd));
        Assert.That(frFremd, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(1)));
        Assert.That(frNieAngelegt, Is.EqualTo(frFremd));
        Assert.That(await welt.ZustandAsync([welt.AE]), Is.EqualTo(vorherE));
        Assert.That(await welt.ZustandAsync([welt.AP]), Is.EqualTo(vorherP));
    }

    [Test]
    public async Task B11_M8_Wenn_eine_Klasse_nur_ein_verborgenes_Board_fuehrt_dann_ist_sie_unbekannt_wie_eine_nie_eingefuehrte_und_gilt_nur_ueber_die_Boards_der_Aufgabe()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var lese = welt.Sammel.Felder.Lese;
        await Datenbank.FuehreAusAsync(welt.Sammel.Verbindung, $"""
            INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({lese.Personal.Id}, 'eigene', SYSDATETIMEOFFSET(), {welt.Sammel.Superadmin.Id});

            INSERT INTO dbo.Klasse (Schluessel) VALUES (N'kl-p');

            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {lese.Personal.Id}, k.Id, N'Nur Personal', 'red', 1, SYSDATETIMEOFFSET(), {welt.Sammel.Superadmin.Id}, SYSDATETIMEOFFSET(), {welt.Sammel.Superadmin.Id}
                   FROM dbo.Klasse k
                  WHERE k.Schluessel = N'kl-p';
            """);
        var mi = welt.Sammel.Mi;

        var verborgeneKlasse = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, "\"klasse\":\"kl-p\"")));
        var nieEingefuehrt = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, "\"klasse\":\"gibt-es-nicht\"")));
        var anUnsichtbarer = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AP, "\"klasse\":\"kl-p\"")));
        var anAufgabeAufBeidenBoards = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AEP, "\"klasse\":\"kl-p\"")));
        var kontrolle = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, "\"klasse\":\"bug\"")));
        var superadminSiehtBeide = await welt.Sammel.FuehreAusAsync(welt.Sammel.Superadmin, Koerper((welt.AEP, "\"klasse\":\"kl-p\"")));

        Assert.That(verborgeneKlasse, Is.EqualTo(new Sammelaenderungsergebnis.KlasseUnbekannt(0)));
        Assert.That(nieEingefuehrt, Is.EqualTo(verborgeneKlasse), "byte-gleich: kein Orakel für die Klassen eines verborgenen Boards");
        Assert.That(anUnsichtbarer, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(0)), "Sichtbarkeit vor Inhalt");
        Assert.That(anAufgabeAufBeidenBoards, Is.EqualTo(verborgeneKlasse), "mi sieht von aEP nur „Entwicklung“: die Klasse von „Personal“ gilt nicht");
        Assert.That(Geaendert(kontrolle).Zeilen, Has.Count.EqualTo(1));
        Assert.That(Geaendert(superadminSiehtBeide).Zeilen, Has.Count.EqualTo(1), "wer beide Boards der Aufgabe sieht, kennt die Klasse");
    }

    [Test]
    public async Task C2_Wenn_die_verborgene_Aufgabe_durch_eine_nie_angelegte_ersetzt_wird_dann_ist_die_Antwort_gleich_an_jeder_Stelle_und_der_Rest_haengt_nicht_von_ihr_ab()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");
        var a = new[] { welt.AE, welt.AEP, welt.AEAR };
        var mitVerborgen = new List<Sammelaenderungsergebnis>();
        foreach (var stelle in new[] { 0, 1, 2, 3 })
        {
            mitVerborgen.Add(await welt.Sammel.FuehreAusAsync(mi, Koerper(Eingefuegt(a, stelle, welt.AP, "x"))));
        }

        var ohneSieAnderWelt = new List<Sammelaenderungsergebnis>();
        foreach (var stelle in new[] { 0, 1, 2, 3 })
        {
            ohneSieAnderWelt.Add(await welt.Sammel.FuehreAusAsync(mi, Koerper(Eingefuegt(a, stelle, Guid.NewGuid(), "x"))));
        }

        Assert.That(ohneSieAnderWelt, Is.EqualTo(mitVerborgen), "verborgene Aufgabe und nie angelegte Kennung: dieselbe Antwort an derselben Stelle");
        Assert.That(mitVerborgen.Select(Index), Is.EqualTo(new[] { 0, 1, 2, 3 }));
        var ohneEintrag = await welt.Sammel.FuehreAusAsync(mi, Koerper(a.Select(k => (k, Titel("y"))).ToArray()));
        Assert.That(Geaendert(ohneEintrag).Zeilen.Select(z => z.Aufgabe), Is.EqualTo(a), "ohne den verborgenen Eintrag laufen die übrigen durch");
    }

    [Test]
    public async Task C3_C6_Wenn_die_verborgene_Aufgabe_an_Scheibenkanten_der_Sperrfolge_steht_dann_404_mit_dem_gesendeten_Index_und_nichts_ist_geschrieben()
    {
        await using var welt = await AnlegenAsync();
        var lese = welt.Felder.Lese;
        var sichtbare = await welt.LegeMitKennungenAnAsync(Enumerable.Range(0, 4999).Select(i => Kennung(2L * i + 2)).ToArray());
        var stellen = new[] { 0, 999, 1000, 1001, 1999, 2000, 4999 };
        foreach (var stelle in stellen)
        {
            await welt.Welt.PlatziereAsync(lese.Personal, "Zu erledigen", stelle, Kennung(2L * stelle + 1));
        }

        var probe = new[] { sichtbare[0], sichtbare[2500], sichtbare[4998] };
        var vorher = (await welt.TitelAsync(probe[0]), await welt.TitelAsync(probe[1]), await welt.TitelAsync(probe[2]), await welt.VerlaufszeilenAsync());
        foreach (var stelle in stellen)
        {
            var verborgen = Kennung(2L * stelle + 1);
            var aufsteigend = Einfuegen(sichtbare, stelle, verborgen);
            var absteigend = aufsteigend.Reverse().ToArray();

            var vorwaerts = await welt.FuehreAusAsync(welt.Mi, Koerper(aufsteigend.Select(k => (k, Titel("neu"))).ToArray()));
            var rueckwaerts = await welt.FuehreAusAsync(welt.Mi, Koerper(absteigend.Select(k => (k, Titel("neu"))).ToArray()));

            Assert.That(vorwaerts, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(stelle)), $"Stelle {stelle} der Sperrfolge, aufsteigend gesendet");
            Assert.That(rueckwaerts, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(4999 - stelle)), $"Stelle {stelle} der Sperrfolge, absteigend gesendet");
        }

        Assert.That((await welt.TitelAsync(probe[0]), await welt.TitelAsync(probe[1]), await welt.TitelAsync(probe[2]), await welt.VerlaufszeilenAsync()), Is.EqualTo(vorher));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Titel = N'neu';"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task C5_Wenn_ein_Eintrag_verborgen_ist_dann_404_unabhaengig_von_Version_Klasse_und_Inhalt_und_fuer_Eingeladene_403_vor_409()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");
        var felder = new[]
        {
            Titel("x"), Titel("x") + ",\"version\":99", "\"klasse\":\"gibt-es-nicht\"", Titel("x") + ",\"version\":99,\"klasse\":\"gibt-es-nicht\"", "\"labels\":[\"ui\"]", ""
        };

        foreach (var text in felder)
        {
            var ergebnis = await welt.Sammel.FuehreAusAsync(mi, Koerper((welt.AE, Titel("ok")), (welt.AP, text)));
            Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(1)), text);
        }

        var jb = await welt.SetzeProfilAsync("EI");
        var eingeladenVeraltet = await welt.Sammel.FuehreAusAsync(jb, Koerper((welt.AE, Titel("x") + ",\"version\":99")));
        var eingeladenUnbekannteKlasse = await welt.Sammel.FuehreAusAsync(jb, Koerper((welt.AE, "\"klasse\":\"gibt-es-nicht\"")));
        Assert.That(eingeladenVeraltet, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(0)), "403 vor 409");
        Assert.That(eingeladenUnbekannteKlasse, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(0)), "403 vor klasse.unbekannt");
    }

    [Test]
    public async Task C6_Wenn_die_verborgene_Aufgabe_an_Index_7_steht_dann_ist_der_Index_der_gesendete_und_kein_Wert_aus_dem_Zustand()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(9);
        var verborgen = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "verborgen", "Zu erledigen");
        var kennungen = a.Take(7).Append(verborgen).Append(a[8]).Concat(a.Skip(7).Take(1)).ToArray();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper(kennungen.Select(k => (k, Titel("neu"))).ToArray()));

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(7)));
    }

    [Test]
    public async Task I4_Wenn_nichts_geaendert_wird_oder_ein_Fehler_auftritt_dann_geht_keine_Meldung_hinaus()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var mi = await welt.SetzeProfilAsync("BE");
        var aufgaben = new[] { welt.AE, welt.AEP };
        var bodys = new[]
        {
            Koerper((welt.AE, ""), (welt.AEP, "")),
            Koerper((welt.AE, Titel("aE")), (welt.AEP, Titel("Login reparieren"))),
            Koerper((welt.AE, Titel("neu")), (welt.AP, Titel("neu"))),
            Koerper((welt.AE, Titel("neu")), (welt.AEP, "\"version\":99")),
            Koerper((welt.AE, Titel("neu")), (welt.AEP, Titel(new string('x', 201)))),
            Koerper((welt.AE, Titel("neu")), (welt.AE, Titel("neu2"))),
            "{\"aenderungen\":[]}", "{", "null"
        };

        foreach (var body in bodys)
        {
            await welt.Sammel.FuehreAusAsync(mi, body);
        }

        Assert.That(welt.Sammel.Verteiler.Meldungen, Is.Empty);
        Assert.That(await welt.Sammel.VerlaufszeilenAsync(), Is.Zero);
        Assert.That(await welt.Sammel.TitelAsync(aufgaben[0]), Is.EqualTo("aE"));
    }

    private static (Guid, string)[] Eingefuegt(Guid[] sichtbare, int stelle, Guid verborgen, string titel)
    {
        var liste = sichtbare.Select(k => (k, Titel(titel))).ToList();
        liste.Insert(stelle, (verborgen, Titel(titel)));
        return [.. liste];
    }

    // `sichtbare` ist in der Folge des Servers aufsteigend; die verborgene Kennung liegt zwischen ihren Nachbarn, also an derselben Stelle der Sperrfolge.
    private static Guid[] Einfuegen(Guid[] sichtbare, int stelle, Guid verborgen)
    {
        var liste = sichtbare.ToList();
        liste.Insert(stelle, verborgen);
        return [.. liste];
    }

    private static string Urteil(Sammelaenderungsergebnis ergebnis) => ergebnis switch
    {
        Sammelaenderungsergebnis.Geaendert or Sammelaenderungsergebnis.Unveraendert => "200",
        Sammelaenderungsergebnis.EintragNichtGefunden => "404",
        Sammelaenderungsergebnis.EintragOhneRecht => "403",
        Sammelaenderungsergebnis.EintragVeraltet => "409",
        _ => "400"
    };

    private static string Urteil(Aenderungsergebnis ergebnis) => ergebnis switch
    {
        Aenderungsergebnis.AufgabeGeaendert or Aenderungsergebnis.AufgabeUnveraendert => "200",
        Aenderungsergebnis.AenderungOhneSichtbareAufgabe => "404",
        Aenderungsergebnis.OhneBearbeitungsrecht => "403",
        Aenderungsergebnis.StandVeraltet => "409",
        _ => "400"
    };

    private static int Index(Sammelaenderungsergebnis ergebnis) => ergebnis switch
    {
        Sammelaenderungsergebnis.EintragNichtGefunden n => n.Eintrag,
        Sammelaenderungsergebnis.EintragOhneRecht o => o.Eintrag,
        Sammelaenderungsergebnis.EintragVeraltet v => v.Eintrag,
        Sammelaenderungsergebnis.KlasseUnbekannt k => k.Eintrag,
        Sammelaenderungsergebnis.EintragUngueltig u => u.Eintrag,
        Sammelaenderungsergebnis.Doppelt d => d.Eintrag,
        _ => -1
    };

    // Die Welt der Matrix I0036 B: acht Aufgaben und die Profile der Akteure.
    private sealed class Rechtewelt : IAsyncDisposable
    {
        private Rechtewelt(Sammelwelt sammel, Guid[] aufgaben)
        {
            Sammel = sammel;
            Aufgaben = aufgaben;
        }

        public Sammelwelt Sammel { get; }

        public Guid[] Aufgaben { get; }

        public Guid AE => Aufgaben[0];
        public Guid AP => Aufgaben[1];
        public Guid AEP => Aufgaben[2];
        public Guid AEAR => Aufgaben[5];
        public Guid AV => Aufgaben[6];

        public static async Task<Rechtewelt> AnlegenAsync()
        {
            var sammel = await Sammelwelt.AnlegenAsync();
            var lese = sammel.Felder.Lese;
            var ae = await lese.LegeAnAsync(lese.Entwicklung, "aE", "In Arbeit");
            var ap = await lese.LegeAnAsync(lese.Personal, "aP", "Zu erledigen");
            var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(sammel.Welt, "Archiv");
            var geloescht = await Aufgabenlesewelt.LegeBoardAnAsync(sammel.Welt, "Geloescht");
            foreach (var board in new[] { archiv, geloescht })
            {
                await sammel.Welt.GewaehreAsync(board, sammel.Mi, 2);
                await sammel.Welt.GewaehreAsync(board, sammel.Jb, 2);
            }

            var aar = await lese.LegeAnAsync(archiv, "aAR", "Zu erledigen");
            var agl = await lese.LegeAnAsync(geloescht, "aGL", "Zu erledigen");
            var aear = await lese.LegeAnAsync(lese.Entwicklung, "aEAR", "In Arbeit");
            await lese.LegeAuchAufAsync(archiv, "Zu erledigen", aear);
            var av = await lese.LegeOhnePlatzAnAsync("aV");
            await Datenbank.FuehreAusAsync(sammel.Verbindung,
                $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {sammel.Superadmin.Id} WHERE Id = {archiv.Id};");
            await sammel.Welt.LoescheBoardAsync(geloescht);
            return new Rechtewelt(sammel, [ae, ap, sammel.Felder.Login, aar, agl, aear, av, Guid.NewGuid()]);
        }

        // Stellt die Rechte des Profils her (nur mi und jb haben Rechte; SA ist der Superadmin) und liefert den Akteur.
        public async Task<AngemeldeterBenutzer> SetzeProfilAsync(string profil)
        {
            var welt = Sammel.Welt;
            var lese = Sammel.Felder.Lese;
            var mi = Sammel.Mi;
            var jb = Sammel.Jb;
            await welt.EntziehAsync(lese.Personal, mi);
            await welt.EntziehAsync(lese.Personal, jb);
            await welt.EntziehAsync(lese.Entwicklung, jb);
            switch (profil)
            {
                case "SA":
                    return Sammel.Superadmin;
                case "BE":
                    return mi;
                case "MX":
                    await welt.GewaehreAsync(lese.Personal, mi, 1);
                    return mi;
                case "EI":
                    await welt.GewaehreAsync(lese.Entwicklung, jb, 1);
                    return jb;
                case "EE":
                    await welt.GewaehreAsync(lese.Entwicklung, jb, 1);
                    await welt.GewaehreAsync(lese.Personal, jb, 1);
                    return jb;
                case "KE":
                    return jb;
                case "FR":
                    await welt.GewaehreAsync(lese.Personal, jb, 2);
                    return jb;
                default:
                    throw new ArgumentOutOfRangeException(nameof(profil), profil, "Unbekanntes Profil.");
            }
        }

        // Titel, Versionen, Zahl der Verlaufszeilen und der Meldungen: was ein Fehler nicht ändern darf.
        public async Task<string> ZustandAsync(IReadOnlyCollection<Guid> aufgaben)
        {
            var titel = new List<string>();
            foreach (var aufgabe in aufgaben)
            {
                titel.Add($"{await Sammel.TitelAsync(aufgabe)}#{await Sammel.VersionAsync(aufgabe)}");
            }

            return string.Join('|', titel) + $"|{await Sammel.VerlaufszeilenAsync()}|{Sammel.Verteiler.Meldungen.Count}";
        }

        public ValueTask DisposeAsync() => Sammel.DisposeAsync();
    }
}
