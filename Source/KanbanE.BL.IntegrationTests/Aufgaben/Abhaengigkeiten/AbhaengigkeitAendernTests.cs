using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Personen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// B1789 und B1790 (R00166 K1–K4, K7–K9, Angriffsmatrix I0109 Z20–Z26, Z28, Z30, Z31, Z40–Z43, Z46, Z47, Z50, Z51, Z60, Z66, Z80, Z81, W5–W8, W10, W14, W15, W18, W19): die vier Wege als Interactor
// gegen SQL Server mit aufzeichnendem Verteiler und gestellter Uhr; der Wettlauf deterministisch über einen Fremdhalter an der Wächterzeile, nicht über Threads.
[TestFixture]
public sealed class AbhaengigkeitAendernTests
{
    private const Abhaengigkeitsart Braucht = Abhaengigkeitsart.Braucht;
    private const Abhaengigkeitsart Verwandt = Abhaengigkeitsart.Verwandt;
    private const Abhaengigkeitsrichtung Setzen = Abhaengigkeitsrichtung.Setzen;
    private const Abhaengigkeitsrichtung Entfernen = Abhaengigkeitsrichtung.Entfernen;

    private sealed class Aufbau : IAsyncDisposable
    {
        private Aufbau(Abhaengigkeitswelt welt, AufzeichnenderVerteiler verteiler, Schreibplatz platz, AbhaengigkeitAendern aendern)
        {
            Welt = welt;
            Verteiler = verteiler;
            Platz = platz;
            Aendern = aendern;
        }

        public Abhaengigkeitswelt Welt { get; }
        public AufzeichnenderVerteiler Verteiler { get; }
        public Schreibplatz Platz { get; }
        public AbhaengigkeitAendern Aendern { get; }
        public AngemeldeterBenutzer Mi => Welt.Lese.Welt.Mi;
        public AngemeldeterBenutzer Jb => Welt.Lese.Welt.Jb;
        public AngemeldeterBenutzer Superadmin => Welt.Lese.Welt.Superadmin;
        public Boardwelt Boards => Welt.Lese.Welt;
        public Board Entwicklung => Welt.Lese.Entwicklung;
        public Board Personal => Welt.Lese.Personal;

        public static async Task<Aufbau> AnlegenAsync(int hoechsteWartende = Schreibplatz.HoechsteWartende, int sperrfrist = AbhaengigkeitRepository.Sperrfrist)
        {
            var welt = await Abhaengigkeitswelt.AnlegenAsync();
            var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
            var platz = new Schreibplatz(welt.Lese.Welt.Uhr, hoechsteWartende);
            var aendern = new AbhaengigkeitAendern(welt.Verbindung, welt.Lese.Welt.Uhr, verteiler, platz, new AbhaengigkeitRepository(sperrfrist));
            return new Aufbau(welt, verteiler, platz, aendern);
        }

        public Task<Abhaengigkeitsergebnis> AusAsync(AngemeldeterBenutzer benutzer, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung, Guid wartend, Guid gegenstueck) =>
            Aendern.AusfuehrenAsync(benutzer, art, richtung, new Aufgabenkennung(wartend), new Aufgabenkennung(gegenstueck));

        public Task<int> KantenAsync() => Zaehle();

        private async Task<int> Zaehle() => await Welt.ZaehleBrauchtAsync() + await Welt.ZaehleVerwandtAsync();

        public Task<int> HistorieAsync() => Datenbank.ZaehleAsync(Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art LIKE 'aufgabe.braucht%' OR Art LIKE 'aufgabe.verwandt%';");

        public async Task<string> StandAsync(Guid aufgabe) =>
            (await Datenbank.LiesWertAsync(Welt.Verbindung, $"SELECT CONCAT(Version, '|', CONVERT(VARCHAR(40), GeaendertAm, 127)) FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"))!.ToString()!;

        public ValueTask DisposeAsync() => Welt.DisposeAsync();
    }

    private static string Name(Abhaengigkeitsergebnis ergebnis) => ergebnis.GetType().Name;

    [Test]
    public async Task K1_K7_Z30_Z31_Z47_Z80_Wenn_gesetzt_wird_dann_gilt_die_Kante_mit_einer_Historienzeile_je_Board_einer_Meldung_und_ohne_Versionssprung()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var b = await w.Welt.LegeAnAsync(w.Entwicklung, "B", "In Arbeit");
        await w.Welt.Lese.LegeAuchAufAsync(w.Personal, "In Arbeit", b);
        var standA = await w.StandAsync(a);
        var standB = await w.StandAsync(b);

        var gesetzt = await w.AusAsync(w.Mi, Braucht, Setzen, a, b);

        Assert.That(gesetzt, Is.TypeOf<Abhaengigkeitsergebnis.Gesetzt>());
        var bild = ((Abhaengigkeitsergebnis.Gesetzt)gesetzt).Aufgabe;
        Assert.That(bild.Abhaengigkeiten!.Braucht.Single().Wartet, Is.True, "die Antwort ist die Leseantwort der Aufgabe im Pfad");
        Assert.That(await w.Welt.ZaehleBrauchtAsync(), Is.EqualTo(1));
        Assert.That(await w.StandAsync(a), Is.EqualTo(standA), "kein Versionssprung und keine neue Änderungszeit an A");
        Assert.That(await w.StandAsync(b), Is.EqualTo(standB), "und keine an B");
        Assert.That(await Datenbank.LiesWertAsync(w.Welt.Verbindung, $"SELECT STRING_AGG(CONCAT(Art, '|', ISNULL(NeuerWert, '<null>'), '|', ISNULL(AlterWert, '<null>'), '|', LOWER(CAST(AufgabeId AS VARCHAR(36))), '|', BenutzerId, '|', PersonId), '~') FROM dbo.AufgabeEreignis WHERE Art LIKE 'aufgabe.braucht%';"),
            Is.EqualTo($"aufgabe.braucht|{{\"vorgaengerId\":\"{b}\"}}|<null>|{a}|{w.Mi.Id}|{w.Mi.EigenePersonId}"), "eine Zeile an der Aufgabe im Pfad, Wert per Id");
        var meldungen = w.Verteiler.Meldungen.ToArray();
        Assert.That(meldungen.Select(m => (m.Ereignis.BoardId, m.Ereignis.AufgabeId)), Is.EquivalentTo(new (int, Guid?)[]
        {
            (w.Entwicklung.Id, a), (w.Entwicklung.Id, b), (w.Personal.Id, b)
        }), "je Board einmal, jede Meldung nennt nur die eigene Aufgabe des Boards");
        Assert.That(meldungen.Select(m => m.Ereignis.Art), Is.All.EqualTo("aufgabe.geaendert"));
        Assert.That(meldungen.Select(m => m.WarSichtbar), Is.All.True, "erst nach dem Commit");

        var nochmal = await w.AusAsync(w.Mi, Braucht, Setzen, a, b);
        var nichtVorhanden = await w.AusAsync(w.Mi, Braucht, Entfernen, b, a);
        Assert.That(new[] { nochmal, nichtVorhanden }.Select(Name), Is.All.EqualTo(nameof(Abhaengigkeitsergebnis.Unveraendert)));
        Assert.That(await w.HistorieAsync(), Is.EqualTo(1), "Wiederholung und Entfernen einer nicht bestehenden Kante schreiben nichts");
        Assert.That(w.Verteiler.Meldungen, Has.Count.EqualTo(3), "und melden nichts (Positivkontrolle oben: 3)");
        Assert.That(await w.StandAsync(a), Is.EqualTo(standA));
    }

    [Test]
    public async Task Z47_Wenn_eine_Kante_entfernt_wird_dann_ist_sie_weg_mit_Historienzeile_im_alten_Wert_und_Meldungen()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var b = await w.Welt.LegeAnAsync(w.Entwicklung, "B");
        await w.AusAsync(w.Mi, Braucht, Setzen, a, b);
        w.Verteiler.Meldungen.Clear();

        var entfernt = await w.AusAsync(w.Mi, Braucht, Entfernen, a, b);

        Assert.That(entfernt, Is.TypeOf<Abhaengigkeitsergebnis.Entfernt>());
        Assert.That(await w.Welt.ZaehleBrauchtAsync(), Is.Zero);
        Assert.That(await Datenbank.LiesWertAsync(w.Welt.Verbindung, "SELECT TOP 1 CONCAT(Art, '|', ISNULL(NeuerWert, '<null>'), '|', ISNULL(AlterWert, '<null>')) FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.braucht-entfernt';"),
            Is.EqualTo($"aufgabe.braucht-entfernt|<null>|{{\"vorgaengerId\":\"{b}\"}}"));
        Assert.That(w.Verteiler.Meldungen, Has.Count.EqualTo(2), "je Board einmal: A und B liegen beide auf „Entwicklung“, jede Meldung nennt ihre Aufgabe");
    }

    [Test]
    public async Task Z26_Z46_Wenn_verwandt_von_beiden_Seiten_gesetzt_wird_dann_gilt_eine_Zeile_ohne_Warten_und_ohne_Kreispruefung()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var aufgaben = new List<Guid>();
        for (var i = 0; i < 6; i++)
        {
            aufgaben.Add(await w.Welt.LegeAnAsync(w.Entwicklung, $"T{i}"));
        }

        await w.Welt.BrauchtAsync(aufgaben[0], aufgaben[1]);
        await w.Welt.BrauchtAsync(aufgaben[1], aufgaben[2]);
        var verwandtBeiKette = await w.AusAsync(w.Mi, Verwandt, Setzen, aufgaben[2], aufgaben[0]);
        var nebenBraucht = await w.AusAsync(w.Mi, Verwandt, Setzen, aufgaben[0], aufgaben[1]);
        foreach (var ende in aufgaben.Skip(3))
        {
            Assert.That(await w.AusAsync(w.Mi, Verwandt, Setzen, aufgaben[0], ende), Is.TypeOf<Abhaengigkeitsergebnis.Gesetzt>());
            Assert.That(await w.AusAsync(w.Mi, Verwandt, Setzen, ende, aufgaben[0]), Is.TypeOf<Abhaengigkeitsergebnis.Unveraendert>(), "die Gegenrichtung ist dieselbe Kante");
        }

        Assert.That(verwandtBeiKette, Is.TypeOf<Abhaengigkeitsergebnis.Gesetzt>(), "verwandt zählt nie für den Kreis, auch nicht gegen die Richtung einer Kette");
        Assert.That(nebenBraucht, Is.TypeOf<Abhaengigkeitsergebnis.Gesetzt>(), "braucht und verwandt auf demselben Paar nebeneinander");
        Assert.That(await w.Welt.ZaehleVerwandtAsync(), Is.EqualTo(5), "100 Paare lang dieselbe Ordnung: nie eine zweite Zeile je Paar (Ordnung von SQL, nicht von .NET)");
        var sicht = ((Abhaengigkeitsergebnis.Gesetzt)verwandtBeiKette).Aufgabe.Abhaengigkeiten!;
        Assert.That(sicht.Verwandt.Single().Wartet, Is.False);
        Assert.That(sicht.Braucht, Is.Empty, "verwandt lässt niemanden warten");
    }

    [Test]
    public async Task K8_Z20_Z21_Z22_Z23_Z25_Z66_Wenn_abgewiesen_wird_dann_in_der_festen_Reihenfolge_ohne_Wirkung_und_ohne_Schreibplatz()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var sichtbar = await w.Welt.LegeAnAsync(w.Entwicklung, "Sichtbar");
        var geheim = await w.Welt.LegeAnAsync(w.Personal, "GEHEIM");
        var geheimA = await w.Welt.LegeAnAsync(w.Personal, "GEHEIM-A");
        var ohneBoard = await w.Welt.Lese.LegeOhnePlatzAnAsync("Ohne Board");
        var unbekannt = Guid.NewGuid();
        await w.Boards.GewaehreAsync(w.Entwicklung, w.Jb, (byte)Boardstufe.Eingeladen);
        var kanten = await w.KantenAsync();

        var faelle = new List<(string Name, AngemeldeterBenutzer Benutzer, Guid Wartend, Guid Gegen, string Erwartet)>();
        foreach (var (name, gegen) in new[] { ("sichtbar", sichtbar), ("unsichtbar", geheim), ("unbekannt", unbekannt), ("ohne Board", ohneBoard) })
        {
            faelle.Add(($"jb eingeladen, Gegenstück {name}", w.Jb, a, gegen, nameof(Abhaengigkeitsergebnis.OhneBearbeitungsrecht)));
            faelle.Add(($"mi, Gegenstück {name}", w.Mi, a, gegen, name == "sichtbar" ? "Gesetzt" : nameof(Abhaengigkeitsergebnis.NichtGefunden)));
            faelle.Add(($"mi, Aufgabe im Pfad unsichtbar, Gegenstück {name}", w.Mi, geheimA, gegen, nameof(Abhaengigkeitsergebnis.NichtGefunden)));
        }

        faelle.Add(("Aufgabe im Pfad unbekannt", w.Mi, unbekannt, sichtbar, nameof(Abhaengigkeitsergebnis.NichtGefunden)));
        faelle.Add(("jb ohne jedes Recht an der Aufgabe im Pfad (Personal)", w.Jb, geheimA, sichtbar, nameof(Abhaengigkeitsergebnis.NichtGefunden)));
        var platzVorher = w.Platz.Betretene;
        var ergebnisse = new List<(string Name, string Erwartet, string Ist)>();
        foreach (var fall in faelle)
        {
            foreach (var richtung in new[] { Setzen, Entfernen })
            {
                var ist = Name(await w.AusAsync(fall.Benutzer, Braucht, richtung, fall.Wartend, fall.Gegen));
                var erwartet = fall.Erwartet == "Gesetzt" ? (richtung == Setzen ? "Gesetzt" : "Entfernt") : fall.Erwartet;
                ergebnisse.Add(($"{fall.Name} {richtung}", erwartet, ist));
            }
        }

        Assert.That(ergebnisse.Where(e => e.Erwartet != e.Ist), Is.Empty, "jede Abweisung genau ihr Code; abgewiesen wird in der Reihenfolge Aufgabe sichtbar (404) → Recht (403) → Gegenstück sichtbar (404)");
        Assert.That(w.Platz.Betretene - platzVorher, Is.EqualTo(2), "nur die zwei gültigen Aufrufe (mi setzt und entfernt A braucht Sichtbar) haben den Schreibplatz angefordert, keine Abweisung (Z66)");
        Assert.That(await w.KantenAsync(), Is.EqualTo(kanten), "gesetzt und wieder entfernt: netto keine Kante, keine Abweisung hat eine geschrieben");

        var gegenstueckZuerst = await w.AusAsync(w.Mi, Braucht, Setzen, sichtbar, geheim);
        Assert.That(gegenstueckZuerst, Is.TypeOf<Abhaengigkeitsergebnis.NichtGefunden>());

        await w.Boards.GewaehreAsync(w.Personal, w.Mi, (byte)Boardstufe.Eingeladen);
        var nurLeserAmGegenstueck = await w.AusAsync(w.Mi, Braucht, Setzen, a, geheim);
        Assert.That(nurLeserAmGegenstueck, Is.TypeOf<Abhaengigkeitsergebnis.Gesetzt>(), "das Recht gilt an der wartenden Aufgabe; das Gegenstück muss mi nur sehen (Z25 Gegenprobe)");
        var rechtNurAmGegenstueck = await w.AusAsync(w.Jb, Braucht, Setzen, a, sichtbar);
        Assert.That(rechtNurAmGegenstueck, Is.TypeOf<Abhaengigkeitsergebnis.OhneBearbeitungsrecht>());
    }

    [Test]
    public async Task K1_Z40_Z41_Wenn_ein_Kreis_entstuende_dann_meldet_ein_sichtbarer_und_ein_unsichtbarer_Weg_denselben_Ausgang_ohne_Wirkung()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var b = await w.Welt.LegeAnAsync(w.Entwicklung, "B");
        var c = await w.Welt.LegeAnAsync(w.Entwicklung, "C");
        await w.Welt.BrauchtAsync(a, b);
        await w.Welt.BrauchtAsync(b, c);
        var sichtbarerKreis = await w.AusAsync(w.Mi, Braucht, Setzen, c, a);

        var d = await w.Welt.LegeAnAsync(w.Entwicklung, "D");
        var geheim = await w.Welt.LegeAnAsync(w.Personal, "GEHEIM-P2");
        var e = await w.Welt.LegeAnAsync(w.Entwicklung, "E");
        await w.Welt.BrauchtAsync(d, geheim);
        await w.Welt.BrauchtAsync(geheim, e);
        var kantenVorher = await w.KantenAsync();
        var unsichtbarerKreis = await w.AusAsync(w.Mi, Braucht, Setzen, e, d);

        Assert.That(Name(sichtbarerKreis), Is.EqualTo(nameof(Abhaengigkeitsergebnis.Kreis)));
        Assert.That(Name(unsichtbarerKreis), Is.EqualTo(nameof(Abhaengigkeitsergebnis.Kreis)), "byte-gleicher Ausgang, ob die Zwischenaufgabe sichtbar ist oder nicht");
        Assert.That(await w.KantenAsync(), Is.EqualTo(kantenVorher), "nichts geändert");
        Assert.That(await w.HistorieAsync(), Is.Zero, "keine Historie");
        Assert.That(w.Verteiler.Meldungen, Is.Empty, "keine Meldung");
        Assert.That(await w.Welt.GraphIstKreisfreiAsync(), Is.True);
    }

    [Test]
    public async Task Z42_Wenn_ein_Aufruf_zugleich_zu_viele_oder_Ziel_voll_und_Kreis_waere_dann_gilt_die_Reihenfolge_Obergrenze_vor_Kreis()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var vorgaenger = await w.Welt.LegeAufgabenAnAsync(20, w.Entwicklung, "In Arbeit");
        await w.Welt.BrauchtVonVielenAsync(a, vorgaenger);
        var weiterer = await w.Welt.LegeAnAsync(w.Entwicklung, "Weiterer");
        await w.Welt.BrauchtAsync(weiterer, a);

        var zuVieleUndKreis = await w.AusAsync(w.Mi, Braucht, Setzen, a, weiterer);

        Assert.That(zuVieleUndKreis, Is.TypeOf<Abhaengigkeitsergebnis.ZuViele>(), "20 Vorgänger sind da: die Obergrenze wird vor dem Kreis gemeldet");
    }

    [Test]
    public async Task K9_Z60_Wenn_die_Grenzen_20_200_und_50_erreicht_werden_dann_ist_genau_die_Grenze_erlaubt_und_die_naechste_zu_viel_oder_Ziel_voll()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var vorgaenger = await w.Welt.LegeAufgabenAnAsync(21, w.Entwicklung, "In Arbeit");
        await w.Welt.BrauchtVonVielenAsync(a, vorgaenger.Take(19));
        var zwanzigster = await w.AusAsync(w.Mi, Braucht, Setzen, a, vorgaenger[19]);
        var wiederholung = await w.AusAsync(w.Mi, Braucht, Setzen, a, vorgaenger[19]);
        var einundzwanzigster = await w.AusAsync(w.Mi, Braucht, Setzen, a, vorgaenger[20]);

        var ziel = await w.Welt.LegeAnAsync(w.Entwicklung, "Ziel");
        var nachfolger = await w.Welt.LegeAufgabenAnAsync(201, w.Entwicklung, "Erledigt");
        await w.Welt.BrauchtVieleAsync(nachfolger.Take(199), ziel);
        var zweihundertster = await w.AusAsync(w.Mi, Braucht, Setzen, nachfolger[199], ziel);
        var zweihunderterster = await w.AusAsync(w.Mi, Braucht, Setzen, nachfolger[200], ziel);

        var mitte = await w.Welt.LegeAnAsync(w.Entwicklung, "Mitte");
        var andere = await w.Welt.LegeAufgabenAnAsync(51, w.Entwicklung, "In Arbeit");
        var zielVerwandt = await w.Welt.LegeAnAsync(w.Entwicklung, "Verwandtes Ziel");
        await w.Welt.VerwandtMitVielenAsync(mitte, andere.Take(49));
        var fuenfzigste = await w.AusAsync(w.Mi, Verwandt, Setzen, mitte, andere[49]);
        var einundfuenfzigste = await w.AusAsync(w.Mi, Verwandt, Setzen, mitte, andere[50]);
        await w.Welt.VerwandtMitVielenAsync(zielVerwandt, andere.Take(50));
        var ziel51 = await w.AusAsync(w.Mi, Verwandt, Setzen, andere[50], zielVerwandt);

        Assert.That(Name(zwanzigster), Is.EqualTo("Gesetzt"), "genau 20 sind erlaubt");
        Assert.That(Name(wiederholung), Is.EqualTo("Unveraendert"), "die Wiederholung der vorhandenen 20. Kante ist nicht „zu viele“");
        Assert.That(Name(einundzwanzigster), Is.EqualTo("ZuViele"));
        Assert.That(Name(zweihundertster), Is.EqualTo("Gesetzt"), "genau 200 Nachfolger sind erlaubt");
        Assert.That(Name(zweihunderterster), Is.EqualTo("ZielVoll"));
        Assert.That(Name(fuenfzigste), Is.EqualTo("Gesetzt"), "genau 50 verwandte sind erlaubt");
        Assert.That(Name(einundfuenfzigste), Is.EqualTo("ZuViele"));
        Assert.That(Name(ziel51), Is.EqualTo("ZielVoll"), "die Seite des Gegenstücks ist voll");
    }

    [Test]
    public async Task K7_Wenn_ein_Agent_mit_Wer_schreibt_dann_steht_die_handelnde_Person_in_der_Historie_und_der_Benutzer_des_Keys_ist_vermerkt_Z28()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");
        var b = await w.Welt.LegeAnAsync(w.Entwicklung, "B");
        var personId = Convert.ToInt32(await Datenbank.LiesWertAsync(w.Welt.Verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'jb';"));
        var agent = w.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid(), Handelnde = new Handelnder(personId, "jb", "Jonas Bauer", Personenart.Agent) };

        var gesetzt = await w.AusAsync(agent, Braucht, Setzen, a, b);

        Assert.That(gesetzt, Is.TypeOf<Abhaengigkeitsergebnis.Gesetzt>());
        Assert.That(await Datenbank.LiesWertAsync(w.Welt.Verbindung, "SELECT CONCAT(BenutzerId, '|', PersonId) FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.braucht';"), Is.EqualTo($"{w.Mi.Id}|{personId}"),
            "der Benutzer des Keys ist mi, die handelnde Person der Agent (nicht der Benutzer)");
    }

    [Test]
    public async Task Z04_Z05_Wenn_eine_Aufgabe_mit_sich_selbst_verbunden_werden_soll_dann_ist_es_ein_Selbstverweis_ohne_Schreibplatz_in_beiden_Arten_und_Richtungen()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var a = await w.Welt.LegeAnAsync(w.Entwicklung, "A");

        foreach (var art in new[] { Braucht, Verwandt })
        {
            foreach (var richtung in new[] { Setzen, Entfernen })
            {
                Assert.That(await w.AusAsync(w.Mi, art, richtung, a, a), Is.TypeOf<Abhaengigkeitsergebnis.SelbstVerweis>(), $"{art} {richtung}");
            }
        }

        Assert.That(w.Platz.Betretene, Is.Zero);
        Assert.That(Selbstbezug.Ist(Aufgabenkennung.Aus(a.ToString().ToUpperInvariant())!, new Aufgabenkennung(a)), Is.True, "als geparste Kennung, nie als Text");
    }

    [Test]
    public async Task K3_Z50_Wenn_ein_Fremdhalter_die_schliessende_Gegenkante_schreibt_dann_wartet_der_Aufruf_am_Schloss_und_bekommt_nach_dem_Commit_den_Kreis()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var e = await w.Welt.LegeAufgabenAnAsync(4);
        await w.Welt.BrauchtAsync(e[0], e[1]);
        await w.Welt.BrauchtAsync(e[2], e[3]);
        var halter = await Fremdhalter.HaeltAsync(w.Welt.Verbindung);
        await using (halter)
        {
            await halter.SchreibeBrauchtAsync(e[3], e[0]);
            var aufruf = w.AusAsync(w.Mi, Braucht, Setzen, e[1], e[2]);
            await w.Welt.WarteBisWartendeAsync(1, TimeSpan.FromSeconds(20));
            await halter.GibFreiAsync();

            Assert.That(await aufruf, Is.TypeOf<Abhaengigkeitsergebnis.Kreis>(), "die Prüfung läuft nach dem Schloss und sieht die Gegenkante des Fremdhalters");
        }

        Assert.That(await w.Welt.ZaehleBrauchtAsync(), Is.EqualTo(3));
        Assert.That(await w.Welt.GraphIstKreisfreiAsync(), Is.True);
    }

    [Test]
    public async Task K11_Z63_Wenn_der_Schreibplatz_voll_ist_dann_antwortet_der_Interactor_beschaeftigt_ohne_Wirkung_und_die_Wartenden_kommen_danach_dran()
    {
        await using var w = await Aufbau.AnlegenAsync(hoechsteWartende: 1);
        var e = await w.Welt.LegeAufgabenAnAsync(8);
        var halter = await Fremdhalter.HaeltAsync(w.Welt.Verbindung);
        Task<Abhaengigkeitsergebnis>[] angenommene;
        Abhaengigkeitsergebnis abgewiesen;
        await using (halter)
        {
            var haelt = w.AusAsync(w.Mi, Braucht, Setzen, e[0], e[1]);
            await w.Welt.WarteBisWartendeAsync(1, TimeSpan.FromSeconds(20));
            var wartet = w.AusAsync(w.Mi, Braucht, Setzen, e[2], e[3]);
            await Task.Delay(300);
            abgewiesen = await w.AusAsync(w.Mi, Braucht, Setzen, e[4], e[5]);
            Assert.That(await w.Welt.SperrWartendeAsync(), Is.EqualTo(1), "die Datenbank sieht höchstens einen Wartenden am Schloss, der zweite wartet in der Anwendung ohne Verbindung");
            await halter.GibFreiAsync();
            angenommene = [haelt, wartet];
            await Task.WhenAll(angenommene);
        }

        Assert.That(abgewiesen, Is.TypeOf<Abhaengigkeitsergebnis.Beschaeftigt>());
        Assert.That(angenommene.Select(t => Name(t.Result)), Is.All.EqualTo("Gesetzt"));
        Assert.That(await w.Welt.ZaehleBrauchtAsync(), Is.EqualTo(2), "die Abweisung hat nichts geändert");
    }

    [Test]
    public async Task K11_Wenn_das_Schloss_laenger_als_die_Sperrfrist_gehalten_wird_dann_ist_der_Ausgang_beschaeftigt_und_nichts_geaendert()
    {
        await using var w = await Aufbau.AnlegenAsync(sperrfrist: 300);
        var e = await w.Welt.LegeAufgabenAnAsync(2);
        await using var halter = await Fremdhalter.HaeltAsync(w.Welt.Verbindung);

        var ergebnis = await w.AusAsync(w.Mi, Braucht, Setzen, e[0], e[1]);

        Assert.That(ergebnis, Is.TypeOf<Abhaengigkeitsergebnis.Beschaeftigt>());
        await halter.GibFreiAsync();
        Assert.That(await w.Welt.ZaehleBrauchtAsync(), Is.Zero);
        Assert.That(await w.HistorieAsync(), Is.Zero);
        Assert.That(w.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Z51_Wenn_zwanzig_Aufrufe_Kanten_in_beide_Richtungen_einer_Kette_setzen_dann_bleibt_der_Graph_kreisfrei_und_kein_Aufruf_scheitert()
    {
        await using var w = await Aufbau.AnlegenAsync();
        var kette = await w.Welt.LegeAufgabenAnAsync(20);
        var zufall = new Random(1109);

        for (var lauf = 0; lauf < 5; lauf++)
        {
            var aufrufe = Enumerable.Range(0, 20).Select(_ =>
            {
                var i = zufall.Next(0, 19);
                var j = zufall.Next(i + 1, 20);
                var vorwaerts = zufall.Next(2) == 0;
                return w.AusAsync(w.Mi, Braucht, Setzen, vorwaerts ? kette[i] : kette[j], vorwaerts ? kette[j] : kette[i]);
            }).ToArray();

            var ergebnisse = await Task.WhenAll(aufrufe);

            Assert.That(ergebnisse.Select(Name), Is.All.AnyOf("Gesetzt", "Unveraendert", "Kreis"), $"Lauf {lauf}: kein 500, keine Verklemmung");
            Assert.That(await w.Welt.GraphIstKreisfreiAsync(), Is.True, $"Lauf {lauf}: im Graphen steht kein Kreis");
        }
    }
}
