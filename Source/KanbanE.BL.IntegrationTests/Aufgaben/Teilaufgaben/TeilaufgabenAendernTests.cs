using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0600, B0601 (R00051 K1, K2; Angriffsmatrix I0104 Kontrollpaar K1, B1–B3, O1–O6, S4–S6, H1, H3) gegen SQL Server.
[TestFixture]
public sealed class TeilaufgabenAendernTests
{
    [Test]
    public async Task K1_Wenn_mi_anlegt_abhakt_den_Text_aendert_und_verschiebt_dann_stehen_C_A_B_die_Historie_hat_sechs_Zeilen_und_es_gehen_zwoelf_Meldungen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var standVorher = await welt.StandAsync(welt.Login);
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");

        var abgehakt = await welt.HakeAbAsync(welt.Mi, welt.Login, b);
        var text = await welt.AendereAsync(welt.Mi, welt.Login, c, new Teilaufgabenaenderung("[Doku](https://x)", null, null, 1));
        var verschoben = await welt.VerschiebeAsync(welt.Mi, welt.Login, c, null);
        var nochmal = await welt.HakeAbAsync(welt.Mi, welt.Login, b);

        Assert.That(new[] { abgehakt, text, verschoben }, Is.All.TypeOf<Teilaufgabenergebnis.Geaendert>());
        Assert.That(nochmal, Is.EqualTo(new Teilaufgabenergebnis.Unveraendert(new Teilaufgabeneintrag(b, "B", true, 2))));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{c}|[Doku](https://x)|0|3", $"2|{a}|A|0|1", $"3|{b}|B|1|2" }),
            "nur die bewegte Teilaufgabe erhöht ihren Stand");
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standVorher), "S5: Stand, GeaendertAm, GeaendertVonBenutzerId der Aufgabe bleiben");
        Assert.That((await welt.HistorieAsync(welt.Login)).Select(zeile => zeile.Split('|')[0]), Is.EqualTo(new[]
        {
            "teilaufgabe.angelegt", "teilaufgabe.angelegt", "teilaufgabe.angelegt", "teilaufgabe.erledigt", "teilaufgabe.text", "teilaufgabe.verschoben"
        }));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(12), "sechs Änderungen × zwei Boards; das zweite Abhaken schweigt");
        Assert.That(welt.Meldungen(), Is.All.EndsWith("|sichtbar"), "jede Meldung geht erst nach dem Commit: eine getrennte Verbindung sieht die Historienzeile schon");
        var beschreibung = await new AufgabeAendern(welt.Verbindung, welt.Lese.Welt.Uhr, welt.Verteiler)
            .AusfuehrenAsync(welt.Mi, new Aufgabenkennung(welt.Login), new Aenderungsanfrage("Plan", 1));
        Assert.That(beschreibung, Is.TypeOf<Aenderungsergebnis.AufgabeGeaendert>(), "ein Speichern der Beschreibung mit Stand 1 gelingt danach");
    }

    [Test]
    public async Task H1_O6_Wenn_geaendert_wird_dann_nennt_die_Historie_die_Kennung_der_Teilaufgabe_und_nie_eine_Position()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.AendereAsync(welt.Mi, welt.Login, b, new Teilaufgabenaenderung("B2", true, new Teilaufgabennach(null), null));
        await welt.VerschiebeAsync(welt.Mi, welt.Login, b, a);
        await welt.HakeAbAsync(welt.Mi, welt.Login, b, false);

        var historie = await welt.HistorieAsync(welt.Login);

        var u = $"{welt.Mi.Id}|{welt.Mi.EigenePersonId}";
        Assert.That(historie.Skip(2), Is.EqualTo(new[]
        {
            $"teilaufgabe.erledigt|-|{{\"teilaufgabeId\":\"{b}\"}}|{u}",
            $"teilaufgabe.text|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\"}}|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B2\"}}|{u}",
            $"teilaufgabe.verschoben|-|{{\"teilaufgabeId\":\"{b}\",\"nach\":null}}|{u}",
            $"teilaufgabe.verschoben|-|{{\"teilaufgabeId\":\"{b}\",\"nach\":\"{a}\"}}|{u}",
            $"teilaufgabe.geoeffnet|-|{{\"teilaufgabeId\":\"{b}\"}}|{u}"
        }));
        Assert.That(historie, Has.None.Contains("position").IgnoreCase.Or.Contain("index").IgnoreCase.Or.Contain("kuerzel").IgnoreCase);
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{b}|B2|0|4" }), "Text und Haken in einer Anfrage: ein Stand mehr");
    }

    [Test]
    public async Task S4_Wenn_der_Stand_verbraucht_ist_dann_wird_abgewiesen_ohne_Stand_gewinnt_der_letzte_und_zwei_gleichzeitige_mit_Stand_1_ergeben_einen_Sieger()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        await welt.AendereAsync(welt.Superadmin, welt.Login, a, new Teilaufgabenaenderung("A1", null, null, 1));

        var veraltet = await welt.AendereAsync(welt.Mi, welt.Login, a, new Teilaufgabenaenderung("A2", null, null, 1));
        var ohneStand = await welt.AendereAsync(welt.Mi, welt.Login, a, new Teilaufgabenaenderung("A3", null, null, null));
        var wettlauf = await Task.WhenAll(
            welt.AendereAsync(welt.Mi, welt.Login, a, new Teilaufgabenaenderung("X", null, null, 3)),
            welt.AendereAsync(welt.Superadmin, welt.Login, a, new Teilaufgabenaenderung("Y", null, null, 3)));

        Assert.That(veraltet, Is.EqualTo(new Teilaufgabenergebnis.StandVeraltet(new Aufgabenkennung(welt.Login))));
        Assert.That(ohneStand, Is.TypeOf<Teilaufgabenergebnis.Geaendert>());
        Assert.That(wettlauf.Count(ergebnis => ergebnis is Teilaufgabenergebnis.Geaendert), Is.EqualTo(1));
        Assert.That(wettlauf.Count(ergebnis => ergebnis is Teilaufgabenergebnis.StandVeraltet), Is.EqualTo(1));
        Assert.That((await welt.ZeilenAsync(welt.Login))[0], Does.StartWith($"1|{a}|").And.EndsWith("|0|4"));
    }

    [Test]
    public async Task S4_Wenn_die_zweite_Aenderung_mit_Stand_1_die_Sperre_betritt_dann_haengt_sie_belegt_an_ihr_und_wird_nach_der_ersten_als_veraltet_abgewiesen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var zweite = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            zweite = Task.Run<Teilaufgabenergebnis?>(async () => await welt.AendereAsync(welt.Superadmin, welt.Login, a, new Teilaufgabenaenderung("Y", null, null, 1)));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
            Assert.That(zweite.IsCompleted, Is.False, "die zweite hängt belegt an der Sperre der Aufgabe, bis die erste committet");
        });

        var erste = await welt.AendereAsync(welt.Mi, welt.Login, a, new Teilaufgabenaenderung("X", null, null, 1), haken);

        Assert.That(erste, Is.TypeOf<Teilaufgabenergebnis.Geaendert>());
        Assert.That(await zweite, Is.EqualTo(new Teilaufgabenergebnis.StandVeraltet(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|X|0|2" }));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "Anlage und eine Änderung × zwei Boards; die veraltete schweigt");
    }

    [Test]
    public async Task B2_Wenn_die_Teilaufgabe_einer_anderen_Aufgabe_im_Pfad_steht_dann_ist_jede_Antwort_gleich_und_die_fremde_Zeile_bleibt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");
        var z = Guid.NewGuid();
        var vorherG = await welt.ZeilenAsync(welt.Gehalt);
        var vorherE = await welt.ZeilenAsync(welt.Zweite);
        welt.Verteiler.Meldungen.Clear();
        var aenderungen = new[]
        {
            new Teilaufgabenaenderung(null, true, null, null), new Teilaufgabenaenderung("x", null, null, 1), new Teilaufgabenaenderung("x", null, null, 99),
            new Teilaufgabenaenderung(null, null, new Teilaufgabennach(null), null), new Teilaufgabenaenderung(null, null, new Teilaufgabennach(new Teilaufgabenkennung(a)), null)
        };

        var antworten = new List<Teilaufgabenergebnis>();
        foreach (var fremde in new[] { g, e, z })
        {
            foreach (var aenderung in aenderungen)
            {
                antworten.Add(await welt.AendereAsync(welt.Mi, welt.Login, fremde, aenderung));
            }
        }

        Assert.That(antworten, Is.All.EqualTo(new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login))), "nie 409, nie 200");
        Assert.That(await welt.ZeilenAsync(welt.Gehalt), Is.EqualTo(vorherG));
        Assert.That(await welt.ZeilenAsync(welt.Zweite), Is.EqualTo(vorherE));
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.HakeAbAsync(welt.Mi, welt.Login, a), Is.TypeOf<Teilaufgabenergebnis.Geaendert>(), "Positivkontrolle");
    }

    [Test]
    public async Task B1_Wenn_mi_an_der_unsichtbaren_Aufgabe_aendert_dann_ist_jede_Variante_aufgabe_nicht_gefunden_wie_bei_einer_unbekannten()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        var anderes = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "H");
        var vorher = await welt.ZeilenAsync(welt.Gehalt);
        welt.Verteiler.Meldungen.Clear();
        var aenderungen = new[]
        {
            new Teilaufgabenaenderung(null, true, null, null), new Teilaufgabenaenderung(null, false, null, null), new Teilaufgabenaenderung("x", null, null, 99),
            new Teilaufgabenaenderung(null, null, new Teilaufgabennach(new Teilaufgabenkennung(anderes)), null)
        };

        foreach (var aufgabe in new[] { welt.Gehalt, Guid.NewGuid() })
        {
            foreach (var aenderung in aenderungen)
            {
                Assert.That(await welt.AendereAsync(welt.Mi, aufgabe, g, aenderung), Is.EqualTo(new Teilaufgabenergebnis.AufgabeNichtGefunden()));
            }
        }

        Assert.That(await welt.ZeilenAsync(welt.Gehalt), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task B3_Wenn_jb_ohne_Recht_aendert_dann_kommt_Recht_fehlt_vor_unbekannt_veraltet_und_unveraendert()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        welt.Verteiler.Meldungen.Clear();
        var aenderungen = new[]
        {
            new Teilaufgabenaenderung(null, true, null, null), new Teilaufgabenaenderung(null, false, null, null), new Teilaufgabenaenderung("x", null, null, 9),
            new Teilaufgabenaenderung(null, null, new Teilaufgabennach(null), null)
        };

        foreach (var aenderung in aenderungen)
        {
            Assert.That(await welt.AendereAsync(welt.Jb, welt.Login, a, aenderung), Is.EqualTo(new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Login))));
        }

        Assert.That(await welt.AendereAsync(welt.Jb, welt.Login, Guid.NewGuid(), aenderungen[0]), Is.TypeOf<Teilaufgabenergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1" }));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task O1_O3_O5_Wenn_nach_auf_Fremdes_sich_selbst_oder_die_eigene_Stelle_zeigt_dann_wird_abgewiesen_bzw_nichts_geschrieben()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");
        var vorherAndere = new[] { await welt.ZeilenAsync(welt.Gehalt), await welt.ZeilenAsync(welt.Zweite) };
        welt.Verteiler.Meldungen.Clear();

        var unbekannt = new[] { g, e, Guid.NewGuid(), a }.Select(ziel => welt.VerschiebeAsync(welt.Mi, welt.Login, a, ziel)).ToArray();
        var ergebnisse = await Task.WhenAll(unbekannt);
        var eigeneStelle = await welt.VerschiebeAsync(welt.Mi, welt.Login, b, a);
        var ersteAmAnfang = await welt.VerschiebeAsync(welt.Mi, welt.Login, a, null);

        Assert.That(ergebnisse, Is.All.EqualTo(new Teilaufgabenergebnis.NachUnbekannt(new Aufgabenkennung(welt.Login))), "byte-gleich, kein Orakel");
        Assert.That(eigeneStelle, Is.TypeOf<Teilaufgabenergebnis.Unveraendert>());
        Assert.That(ersteAmAnfang, Is.TypeOf<Teilaufgabenergebnis.Unveraendert>());
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "A", "B" }));
        Assert.That(new[] { await welt.ZeilenAsync(welt.Gehalt), await welt.ZeilenAsync(welt.Zweite) }, Is.EqualTo(vorherAndere));
        Assert.That(welt.Meldungen(), Is.Empty, "keine Meldung, kein Stand, keine Zeile");
        await welt.VerschiebeAsync(welt.Mi, welt.Login, a, b);
        await welt.VerschiebeAsync(welt.Mi, welt.Login, b, a);
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "A", "B" }), "O3: ohne Zyklus, immer eine Reihenfolge");
    }

    [Test]
    public async Task O2_Wenn_200_zufaellige_Folgen_aus_Anlegen_Verschieben_und_Abhaken_laufen_dann_ist_die_Reihenfolge_nach_jedem_Schritt_1_bis_n_und_das_Modell_gleich()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var zufall = new Random(104);
        var modell = new List<Guid>();
        var zaehler = 0;

        for (var schritt = 0; schritt < 200; schritt++)
        {
            var wahl = zufall.Next(modell.Count < 2 ? 1 : 3);
            if (wahl == 0)
            {
                modell.Add(await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, $"T{zaehler++}"));
            }
            else if (wahl == 1)
            {
                var bewegte = modell[zufall.Next(modell.Count)];
                var hinter = modell[zufall.Next(modell.Count)];
                if (hinter == bewegte)
                {
                    continue;
                }

                var ergebnis = await welt.VerschiebeAsync(welt.Mi, welt.Login, bewegte, hinter);
                modell.Remove(bewegte);
                modell.Insert(modell.IndexOf(hinter) + 1, bewegte);
                Assert.That(ergebnis, Is.TypeOf<Teilaufgabenergebnis.Geaendert>().Or.TypeOf<Teilaufgabenergebnis.Unveraendert>());
            }
            else
            {
                var bewegte = modell[zufall.Next(modell.Count)];
                await welt.VerschiebeAsync(welt.Mi, welt.Login, bewegte, null);
                modell.Remove(bewegte);
                modell.Insert(0, bewegte);
            }

            var zeilen = (await welt.ZeilenAsync(welt.Login)).Select(zeile => zeile.Split('|')).ToArray();
            Assert.That(zeilen.Select(zeile => zeile[0]), Is.EqualTo(Enumerable.Range(1, modell.Count).Select(zahl => zahl.ToString())), $"Schritt {schritt}: 1…n");
            Assert.That(zeilen.Select(zeile => Guid.Parse(zeile[1])), Is.EqualTo(modell), $"Schritt {schritt}: Reihenfolge des Modells");
        }
    }

    [Test]
    public async Task S6_Wenn_ein_Haken_nach_dem_Umnummerieren_wirft_dann_bleibt_die_alte_Reihenfolge_und_der_alte_Stand()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var vorher = await welt.ZeilenAsync(welt.Login);
        welt.Verteiler.Meldungen.Clear();
        var historieVorher = await welt.HistorieAsync(welt.Login);
        var haken = new Teilaufgabenhaken(NachDemSchreiben: _ => throw new InvalidOperationException("Haken"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.AendereAsync(welt.Mi, welt.Login, b, new Teilaufgabenaenderung(null, null, new Teilaufgabennach(null), null), haken));

        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(vorher));
        Assert.That(await welt.HistorieAsync(welt.Login), Is.EqualTo(historieVorher));
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.VerschiebeAsync(welt.Mi, welt.Login, b, null), Is.TypeOf<Teilaufgabenergebnis.Geaendert>(), "Positivkontrolle");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "B", "A" }));
        Assert.That(a, Is.Not.EqualTo(b));
    }

    [TestCase("")]
    [TestCase("a\nb")]
    [TestCase("a\u0000b")]
    [TestCase("\u200b")]
    public async Task T1_Wenn_der_neue_Text_ungueltig_ist_dann_wird_abgewiesen_und_die_Zeile_bleibt(string text)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var vorher = await welt.ZeilenAsync(welt.Login);

        var ergebnis = await welt.AendereAsync(welt.Mi, welt.Login, a, new Teilaufgabenaenderung(text, null, null, null));

        Assert.That(ergebnis, Is.EqualTo(new Teilaufgabenergebnis.TextUngueltig()));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B4_Wenn_das_Recht_zwischen_den_Aufrufen_entzogen_wird_dann_gilt_es_sofort_und_ohne_Neuanmeldung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");

        Assert.That(await welt.HakeAbAsync(welt.Mi, welt.Login, a), Is.TypeOf<Teilaufgabenergebnis.Geaendert>());
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Mi, 1);
        Assert.That(await welt.HakeAbAsync(welt.Mi, welt.Login, a, false), Is.TypeOf<Teilaufgabenergebnis.OhneBearbeitungsrecht>(), "eingeladen darf nur sehen");
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        Assert.That(await welt.HakeAbAsync(welt.Mi, welt.Login, a, false), Is.TypeOf<Teilaufgabenergebnis.OhneBearbeitungsrecht>().Or.TypeOf<Teilaufgabenergebnis.AufgabeNichtGefunden>(),
            "ohne Recht am Board nur über Personal sichtbar: Login liegt auf beiden Boards");
        Assert.That((await welt.ZeilenAsync(welt.Login))[0], Does.EndWith("|1|2"), "der zweite Haken wurde nie geschrieben");
    }
}
