using KanbanE.BL.Aufgaben.Verlauf;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Verlauf;

// B1807 (R00169 K1–K5, K11; Angriffsmatrix I0113 B4–B9, D1–D2, E1–E4, E8): der lesende Zugang gegen eine echte Datenbank — Folge, Faltung, Seiten, Anzahl, Sicht je Zeile.
[TestFixture]
public sealed class AufgabenverlaufRepositoryTests
{
    private Verlaufswelt _w = null!;

    [SetUp]
    public async Task SetUp() => _w = await Verlaufswelt.AnlegenAsync();

    [TearDown]
    public async Task TearDown() => await _w.DisposeAsync();

    // T1 des Grundfalls: angelegt (10:00) mit Anlegezugang, Titel (11:00), zwei Bewegungen (12:00, 13:00) — fünf Zeilen, vier Einträge.
    private async Task<Guid> GrundfallAsync()
    {
        var aufgabe = await _w.LegeAnAsync(_w.Welt.E, "Login");
        var mi = _w.Welt.Ad;
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.titel", "2026-11-28T11:00:00+00:00", "Login", "Login reparieren", mi, mi.EigenePersonId);
        await _w.FuegeBewegungAsync(aufgabe, _w.Welt.E, "In Arbeit", "Erledigt", "2026-11-28T12:00:00+00:00", mi, mi.EigenePersonId);
        await _w.FuegeBewegungAsync(aufgabe, _w.Welt.E, "Erledigt", "Zu erledigen", "2026-11-28T13:00:00+00:00", mi, mi.EigenePersonId);
        return aufgabe;
    }

    // T2: auf E, danach Zugang (14:00) und Bewegung (15:00) auf P, auf dem ei kein Recht hat.
    private async Task<Guid> AufZweiBoardsAsync()
    {
        var aufgabe = await GrundfallAsync();
        var sa = _w.Welt.Sa;
        await _w.PlatziereZusaetzlichAsync(aufgabe, _w.Welt.P, "In Arbeit");
        await _w.FuegeZugangAsync(aufgabe, _w.Welt.P, "In Arbeit", "2026-11-28T14:00:00+00:00", sa, sa.EigenePersonId);
        await _w.FuegeBewegungAsync(aufgabe, _w.Welt.P, "In Arbeit", "Erledigt", "2026-11-28T15:00:00+00:00", sa, sa.EigenePersonId);
        return aufgabe;
    }

    private static string[] Arten(Verlauflesung lesung) => lesung.Zeilen.Select(zeile => zeile.Art).ToArray();

    [Test]
    public async Task B1807_Der_Grundfall_liefert_vier_Eintraege_neueste_zuerst_und_faltet_den_Anlegezugang()
    {
        var aufgabe = await GrundfallAsync();

        var lesung = await _w.LiesAsync(_w.Welt.Ad, aufgabe);

        Assert.That(Arten(lesung), Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.bewegt", "aufgabe.titel", "aufgabe.angelegt" }));
        Assert.That(lesung.Anzahl, Is.EqualTo(4), "5 Zeilen der Historie − 1 gefalteter Anlegezugang");
        Assert.That(lesung.Weiter, Is.Null);
        Assert.That(lesung.Zeilen.Select(zeile => zeile.Zeitpunkt.UtcDateTime.Hour), Is.EqualTo(new[] { 13, 12, 11, 10 }));
        var ersteBewegung = lesung.Zeilen[0];
        Assert.That(ersteBewegung.Herkunft, Is.EqualTo(Verlaufsherkunft.Spaltenwechsel));
        Assert.That(ersteBewegung.VonSpalteId, Is.EqualTo(_w.Spalte(_w.Welt.E, "Erledigt")));
        Assert.That(ersteBewegung.NachSpalteId, Is.EqualTo(_w.Spalte(_w.Welt.E, "Zu erledigen")));
        Assert.That(lesung.Zeilen[2].AlterWert, Is.EqualTo("Login"));
        Assert.That(lesung.Zeilen[2].NeuerWert, Is.EqualTo("Login reparieren"));
        Assert.That(lesung.Zeilen.Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Voll));
    }

    [Test]
    public async Task B1807_Ein_spaeterer_Zugang_desselben_Boards_bleibt_ein_Eintrag()
    {
        var aufgabe = await GrundfallAsync();
        await _w.FuegeZugangAsync(aufgabe, _w.Welt.E, "Erledigt", "2026-11-28T14:00:00+00:00", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId);

        var lesung = await _w.LiesAsync(_w.Welt.Ad, aufgabe);

        Assert.That(Arten(lesung).Count(art => art == "aufgabe.zugang"), Is.EqualTo(1), "nur der erste Zugang je Board ist das Anlegen");
        Assert.That(lesung.Anzahl, Is.EqualTo(5));
    }

    [Test]
    public async Task B1807_Der_Anlegezugang_auf_einem_verborgenen_Board_ist_gefaltet_und_kein_anonymer_Eintrag()
    {
        var aufgabe = await _w.LegeAnAsync(_w.Welt.P, "Einarbeitung");
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.titel", "2026-11-28T11:00:00+00:00", "Einarbeitung", "Einarbeitung jb", _w.Welt.Sa, _w.Welt.Sa.EigenePersonId);

        var lesung = await _w.LiesAsync(_w.Welt.Ei, aufgabe);

        Assert.That(Arten(lesung), Is.EqualTo(new[] { "aufgabe.titel", "aufgabe.angelegt" }), "Feldänderung voll, Anlegen ohne Ort, kein anonymer Zugang");
        Assert.That(lesung.Zeilen.Select(zeile => zeile.SqlSicht), Is.EqualTo(new[] { Verlaufssichtart.Voll, Verlaufssichtart.OhneOrt }));
        Assert.That(lesung.Anzahl, Is.EqualTo(2));
    }

    [Test]
    public async Task B1807_Bei_gleichem_Zeitpunkt_ordnet_die_Nummer_und_kein_Eintrag_fehlt_oder_kommt_doppelt()
    {
        var aufgabe = await _w.LegeAnAsync(_w.Welt.E, "Gleichzeitig");
        var mi = _w.Welt.Ad;
        for (var i = 1; i <= 5; i++)
        {
            await _w.FuegeFeldAsync(aufgabe, "aufgabe.titel", "2026-11-28T11:00:00+00:00", $"alt{i}", $"neu{i}", mi, mi.EigenePersonId);
        }

        var alle = await _w.AlleAsync(mi, aufgabe, 1);

        Assert.That(alle.Take(5).Select(zeile => zeile.NeuerWert), Is.EqualTo(new[] { "neu5", "neu4", "neu3", "neu2", "neu1" }), "gleicher Zeitpunkt: höhere Nummer zuerst");
        Assert.That(alle, Has.Count.EqualTo(6), "5 Titel und das Anlegen, mit limit 1 durch alle Seiten");
    }

    [Test]
    public async Task B1807_Mit_limit_2_werden_drei_Zeilen_der_Seite_gelesen_und_weiter_nennt_die_letzte_gelieferte()
    {
        var aufgabe = await GrundfallAsync();

        var (lesung, gelesen, _) = await _w.LiesGezaehltAsync(_w.Welt.Ad, aufgabe, 2);

        Assert.That(gelesen, Is.EqualTo(3 + 1), "limit + 1 Zeilen der Seite und die eine Zeile der Zählung, nicht mehr");
        Assert.That(lesung.Zeilen, Has.Count.EqualTo(2));
        Assert.That(lesung.Weiter, Is.EqualTo(new Verlaufsschranke(lesung.Zeilen[1].Zeitpunkt.UtcTicks, lesung.Zeilen[1].Nr)));
        var zweite = await _w.LiesAsync(_w.Welt.Ad, aufgabe, 2, lesung.Weiter);
        Assert.That(Arten(zweite), Is.EqualTo(new[] { "aufgabe.titel", "aufgabe.angelegt" }));
        Assert.That(zweite.Weiter, Is.Null);
    }

    [Test]
    public async Task B1807_anzahl_ist_auf_jeder_Seite_die_Gesamtzahl_unabhaengig_von_nach()
    {
        var aufgabe = await GrundfallAsync();
        Verlaufsschranke? nach = null;
        var anzahlen = new List<long>();
        for (var seite = 0; seite < 4; seite++)
        {
            var lesung = await _w.LiesAsync(_w.Welt.Ad, aufgabe, 1, nach);
            anzahlen.Add(lesung.Anzahl);
            nach = lesung.Weiter;
        }

        Assert.That(anzahlen, Is.EqualTo(new long[] { 4, 4, 4, 4 }), "nicht der Rest ab der Schranke");
        Assert.That(nach, Is.Null, "die vierte Seite ist die letzte");
    }

    [Test]
    public async Task B1807_weiter_ist_null_wenn_nach_der_Seite_nur_noch_ein_verborgener_Eintrag_folgt()
    {
        var aufgabe = await GrundfallAsync();
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.board-entfernt", "2026-11-28T09:00:00+00:00", null, "{\"verbleibend\":1}", _w.Welt.Sa, _w.Welt.Sa.EigenePersonId, _w.Welt.Gl.Id);

        var lesung = await _w.LiesAsync(_w.Welt.Ad, aufgabe, 4);

        Assert.That(lesung.Zeilen, Has.Count.EqualTo(4));
        Assert.That(lesung.Weiter, Is.Null, "die Probe mit limit + 1 benutzt dasselbe Prädikat: ein verborgener Eintrag ist kein Folgeeintrag");
        Assert.That(lesung.Anzahl, Is.EqualTo(4), "board-entfernt zählt nie");
        Assert.That(Arten(lesung), Does.Not.Contain("aufgabe.board-entfernt"));
    }

    [Test]
    public async Task B1807_Ein_Cursor_aus_einer_fremden_Aufgabe_ist_nur_eine_Schranke_im_Pfad_dieser_Aufgabe()
    {
        var aufgabe = await GrundfallAsync();
        var fremde = await _w.LegeAnAsync(_w.Welt.E, "Fremd");
        await _w.FuegeFeldAsync(fremde, "aufgabe.titel", "2026-11-28T12:30:00+00:00", "Fremd", "Fremd neu", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId);
        var fremderCursor = (await _w.LiesAsync(_w.Welt.Ad, fremde, 1)).Weiter!;

        var lesung = await _w.LiesAsync(_w.Welt.Ad, aufgabe, 50, fremderCursor);

        Assert.That(lesung.Zeilen.All(zeile => zeile.Zeitpunkt.UtcTicks <= fremderCursor.Ticks), Is.True);
        Assert.That(Arten(lesung), Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.titel", "aufgabe.angelegt" }), "nur Zeilen dieser Aufgabe vor dem Zeitpunkt des Cursors");
        var zukunft = await _w.LiesAsync(_w.Welt.Ad, aufgabe, 50, new Verlaufsschranke(DateTime.MaxValue.Ticks, long.MaxValue));
        Assert.That(zukunft.Zeilen, Has.Count.EqualTo(4), "ein Cursor aus der Zukunft liefert alles, nie eine fremde Zeile");
        var vorAllem = await _w.LiesAsync(_w.Welt.Ad, aufgabe, 50, new Verlaufsschranke(0, 0));
        Assert.That(vorAllem.Zeilen, Is.Empty);
        Assert.That(vorAllem.Weiter, Is.Null);
        Assert.That(vorAllem.Anzahl, Is.EqualTo(4), "anzahl bleibt die Gesamtzahl auch bei leerer Seite");
    }

    [Test]
    public async Task B1807_Ein_verborgenes_Board_liefert_anonyme_Eintraege_fuer_Zugang_und_Bewegung_die_zaehlen()
    {
        var aufgabe = await AufZweiBoardsAsync();

        var ei = await _w.LiesAsync(_w.Welt.Ei, aufgabe);
        var sa = await _w.LiesAsync(_w.Welt.Sa, aufgabe);

        Assert.That(ei.Anzahl, Is.EqualTo(6), "4 von E + 2 anonyme");
        Assert.That(sa.Anzahl, Is.EqualTo(6));
        Assert.That(ei.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Anonym));
        Assert.That(ei.Zeilen.Take(2).Select(zeile => zeile.BoardIstSichtbar), Is.All.False);
        Assert.That(sa.Zeilen.Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Voll), "der Superadmin sieht das aktive Board");
        Assert.That(ei.Zeilen.Select(Verlaufssicht.Beurteile), Is.EqualTo(ei.Zeilen.Select(zeile => zeile.SqlSicht)), "die Abfrage ordnet wie die reine Funktion");
    }

    [Test]
    public async Task B1807_Recht_erteilt_oder_entzogen_wirkt_beim_naechsten_Lesen_auch_zwischen_zwei_Seiten()
    {
        var aufgabe = await AufZweiBoardsAsync();
        var erste = await _w.LiesAsync(_w.Welt.Ei, aufgabe, 3);
        Assert.That(erste.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Anonym));

        await _w.GibRechtAsync(_w.Welt.P, _w.Welt.Ei, Boardstufe.Eingeladen);
        var zweite = await _w.LiesAsync(_w.Welt.Ei, aufgabe, 3, erste.Weiter);
        var neuErste = await _w.LiesAsync(_w.Welt.Ei, aufgabe, 3);

        Assert.That(neuErste.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Voll), "erteilt: dieselben Stellen jetzt mit Ort");
        Assert.That(zweite.Zeilen.Select(zeile => zeile.Nr), Is.EqualTo((await _w.LiesAsync(_w.Welt.Ei, aufgabe, 6)).Zeilen.Skip(3).Select(zeile => zeile.Nr)), "der Cursor bleibt gültig");
        await _w.EntzieheRechtAsync(_w.Welt.P, _w.Welt.Ei);
        var nachEntzug = await _w.LiesAsync(_w.Welt.Ei, aufgabe);
        Assert.That(nachEntzug.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Anonym));
        Assert.That(nachEntzug.Anzahl, Is.EqualTo(6));
    }

    [Test]
    public async Task B1807_Ein_archiviertes_und_ein_gelöschtes_Board_ist_fuer_jeden_nicht_sichtbar_auch_fuer_den_Superadmin()
    {
        var aufgabe = await AufZweiBoardsAsync();

        await _w.ArchiviereAsync(_w.Welt.P);
        var archiviert = await _w.LiesAsync(_w.Welt.Sa, aufgabe);
        Assert.That(archiviert.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Anonym), "archiviert: auch für sa anonym");
        Assert.That(archiviert.Anzahl, Is.EqualTo(6));

        await _w.HoleZurueckAsync(_w.Welt.P);
        var zurueck = await _w.LiesAsync(_w.Welt.Sa, aufgabe);
        Assert.That(zurueck.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Voll), "nach dem Zurückholen wieder voll");

        await _w.FuegeFeldAsync(aufgabe, "aufgabe.board-entfernt", "2026-11-28T16:00:00+00:00", null, "{\"verbleibend\":1}", _w.Welt.Sa, _w.Welt.Sa.EigenePersonId, _w.Welt.P.Id);
        await _w.LoescheAsync(_w.Welt.P);
        var geloescht = await _w.LiesAsync(_w.Welt.Sa, aufgabe);
        Assert.That(geloescht.Zeilen.Take(2).Select(zeile => zeile.SqlSicht), Is.All.EqualTo(Verlaufssichtart.Anonym), "gelöscht: dauerhaft anonym");
        Assert.That(Arten(geloescht), Does.Not.Contain("aufgabe.board-entfernt"));
        Assert.That(geloescht.Anzahl, Is.EqualTo(6), "anzahl nach dem Löschen unverändert, die Zeile board-entfernt zählt nicht");
    }

    [Test]
    public async Task B1807_Die_Abfrage_stimmt_mit_der_reinen_Funktion_ueber_jede_Art_und_jedes_Boardzustand_ueberein()
    {
        var aufgabe = await AufZweiBoardsAsync();
        var sa = _w.Welt.Sa;
        foreach (var art in new[] { "aufgabe.titel", "aufgabe.labels", "teilaufgabe.angelegt", "aufgabe.neu-erfunden" })
        {
            await _w.FuegeFeldAsync(aufgabe, art, "2026-11-28T16:30:00+00:00", null, "{}", sa, sa.EigenePersonId);
            await _w.FuegeFeldAsync(aufgabe, art, "2026-11-28T16:31:00+00:00", null, "{}", sa, sa.EigenePersonId, _w.Welt.P.Id);
            await _w.FuegeFeldAsync(aufgabe, art, "2026-11-28T16:32:00+00:00", null, "{}", sa, sa.EigenePersonId, _w.Welt.E.Id);
        }

        foreach (var (name, benutzer) in _w.Welt.Benutzerarten)
        {
            var lesung = await _w.LiesAsync(benutzer, aufgabe, 100);

            Assert.That(lesung.Zeilen.Select(Verlaufssicht.Beurteile), Is.EqualTo(lesung.Zeilen.Select(zeile => zeile.SqlSicht)), name);
            Assert.That(lesung.Zeilen.Select(zeile => zeile.SqlSicht), Does.Not.Contain(Verlaufssichtart.Verborgen), name);
        }

        var ei = await _w.LiesAsync(_w.Welt.Ei, aufgabe, 100);
        Assert.That(ei.Zeilen.Count(zeile => zeile.Art == "aufgabe.neu-erfunden"), Is.EqualTo(2), "eine neue Art mit Ort auf dem verborgenen Board fehlt, ohne Ort und auf E steht sie");
    }

    [Test]
    public async Task B1807_Beschreibung_und_Commits_werden_nur_als_Laenge_und_Zahl_gelesen_der_Schluessel_wird_entfernt()
    {
        var aufgabe = await _w.LegeAnAsync(_w.Welt.E, "Werte");
        var mi = _w.Welt.Ad;
        var text = "Marke-Beschreibung-113 " + new string('x', 1210) + "   ";
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.beschreibung", "2026-11-28T11:00:00+00:00", null, text, mi, mi.EigenePersonId);
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.beschreibung", "2026-11-28T12:00:00+00:00", null, "", mi, mi.EigenePersonId);
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.commits", "2026-11-28T13:00:00+00:00", null, "{\"commits\":[{\"anwendungId\":1,\"hash\":\"abcdef1234567\"},{\"anwendungId\":1,\"hash\":\"abcdef7654321\"},{\"anwendungId\":2,\"hash\":\"abc\"}]}", mi, mi.EigenePersonId);
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.angelegt", "2026-11-28T14:00:00+00:00", null, "{\"titel\":\"T\",\"zustaendigeIds\":[],\"boardId\":1,\"spalteId\":1,\"key\":\"Marke-Schluessel-113\"}", mi, mi.EigenePersonId);

        var lesung = await _w.LiesAsync(mi, aufgabe);

        var werte = lesung.Zeilen.Where(zeile => zeile.Art is "aufgabe.beschreibung" or "aufgabe.commits").Select(zeile => zeile.Art + "=" + zeile.NeuerWert + "/" + zeile.AlterWert).ToArray();
        Assert.That(werte, Is.EqualTo(new[] { "aufgabe.commits=3/", "aufgabe.beschreibung=0/", "aufgabe.beschreibung=" + text.Length + "/" }));
        var alles = string.Concat(lesung.Zeilen.Select(zeile => zeile.NeuerWert + zeile.AlterWert));
        Assert.That(alles, Does.Not.Contain("Marke-Beschreibung-113").And.Not.Contain("abcdef1234567").And.Not.Contain("Marke-Schluessel-113"));
        Assert.That(lesung.Zeilen.Single(zeile => zeile.Art == "aufgabe.angelegt" && zeile.Zeitpunkt.Hour == 14).NeuerWert, Does.Contain("\"titel\":\"T\""), "das Anlegen behält seine übrigen Felder");
    }
}
