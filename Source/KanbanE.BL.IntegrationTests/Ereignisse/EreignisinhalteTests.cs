using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Aufgaben.Aufgabensignale;
using KanbanE.BL.Aufgaben.Zustaendige;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Neusetzen;
using KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boardklassen;
using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Boards.Umbenennen;
using KanbanE.BL.IntegrationTests.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Signale;
using Serilog.Core;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Ereignisse;

// B0508: neue Ereigniswerte nennen Personen und Boards über ihre Id (R00044 US-4, Angriffsmatrix I0196 C4).
// Abgetastet werden alle Schreibstellen eines Ereigniswerts; welche das sind, hält ArchitekturTests
// (R4_Ereigniswerte_entstehen_nur_an_den_bekannten_Schreibstellen) fest — eine neue Schreibstelle muss hier mitlaufen.
// Ausnahmen der Abtastung: `aufgabe.beschreibung` und `aufgabe.titel` tragen Freitext (ADR-0048 Entscheidung 7), `aufgabe.faellig`
// ein Datum JJJJ-MM-TT — keine strukturierten Werte; Benutzer und Person stehen per Primärschlüssel in den Spalten der Zeile
// (R00043 B0496). Die Klasse steht per Primärschlüssel als {"klasseId": n} (R00045 K1, ADR-0049).
[TestFixture]
public sealed class EreignisinhalteTests
{
    private static readonly IReadOnlyList<string> FachlicheSchluessel = ["kuerzel", "slug", "schluessel", "zustaendige"];
    private static readonly IReadOnlyList<string> Textarten = ["aufgabe.beschreibung", "aufgabe.titel", "aufgabe.faellig"];
    private const string Beschreibung = "## Plan\nmi prüft";

    [Test]
    public async Task Wenn_jede_Schreibstelle_ein_Ereignis_schreibt_dann_enthaelt_kein_Wert_einen_Kuerzel_Slug_oder_Zustaendige_Schluessel()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var verbindung = welt.Verbindung;
        await Datenbank.FuehreAusAsync(verbindung,
            "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'kd', N'kanbanD-Agent', 2, SYSDATETIMEOFFSET()), (N'hm', N'Hanna Mensch', 1, SYSDATETIMEOFFSET());");
        var kd = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'kd';"))!;
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var repository = new BenutzerRepository(verbindung);
        await welt.LegeBoardAnAsync(welt.Sa, "Planung");
        var entwurf = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var umbenannt = await new BoardUmbenennen(verbindung, welt.Uhr, verteiler)
            .AusfuehrenAsync(welt.Mi, "entwicklung", "Bau");
        const string kopiertitel = "Kopie \"A\" \\ Plan";
        var kopie = await new BoardDuplizieren(verbindung, welt.Uhr, verteiler)
            .AusfuehrenAsync(welt.Mi, entwurf.Slug, kopiertitel);
        Assert.That(kopie, Is.TypeOf<Kopierergebnis.Dupliziert>());

        var anlage = await new AufgabeAnlegen(verbindung, welt.Uhr, verteiler, Guid.NewGuid)
            .AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("Login reparieren", "entwicklung", ["mi", "kd"], null));
        var aufgabe = ((Aufgabenanlageergebnis.AufgabeAngelegt)anlage).Aufgabe.Id;
        var beschrieben = await new AufgabeAendern(verbindung, welt.Uhr, verteiler)
            .AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), new Aenderungsanfrage(Beschreibung, 1));
        await new KlassenvorgabePflegen(new KlassenRepository(verbindung), welt.Uhr, Logger.None).AnlegenAsync(welt.Sa, "bug", "Fehler", "red");
        var bug = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Klasse WHERE Schluessel = 'bug';"))!;
        var felder = await new AufgabeAendern(verbindung, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe),
            new Aenderungsanfrage(null, 2, "Login absichern", new Feldwert("bug"), ["ui", "Team Web"], new Feldwert("2026-12-24")));
        await Datenbank.FuehreAusAsync(verbindung, $"""
            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ('kd', N'kanbanD', SYSDATETIMEOFFSET(), {welt.Sa.Id});
            """);
        var herkunft = new AufgabenherkunftAendern(verbindung, welt.Uhr, verteiler);
        var herkunftGesetzt = await herkunft.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), "kd:I0007", Aufgabenherkunftsrichtung.Setzen);
        var herkunftEntfernt = await herkunft.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), "kd:I0007", Aufgabenherkunftsrichtung.Entfernen);
        var gegenstueck = ((Aufgabenanlageergebnis.AufgabeAngelegt)await new AufgabeAnlegen(verbindung, welt.Uhr, verteiler, Guid.NewGuid)
            .AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("Gegenstück", "entwicklung", ["mi"], null))).Aufgabe.Id;
        var abhaengigkeit = new AbhaengigkeitAendern(verbindung, welt.Uhr, verteiler);
        var abhaengigkeitErgebnisse = new List<Abhaengigkeitsergebnis>();
        foreach (var (art, richtung) in new[] { (Abhaengigkeitsart.Braucht, Abhaengigkeitsrichtung.Setzen), (Abhaengigkeitsart.Braucht, Abhaengigkeitsrichtung.Entfernen),
                     (Abhaengigkeitsart.Verwandt, Abhaengigkeitsrichtung.Setzen), (Abhaengigkeitsart.Verwandt, Abhaengigkeitsrichtung.Entfernen) })
        {
            abhaengigkeitErgebnisse.Add(await abhaengigkeit.AusfuehrenAsync(welt.Mi, art, richtung, new Aufgabenkennung(aufgabe), new Aufgabenkennung(gegenstueck)));
        }

        Assert.That(abhaengigkeitErgebnisse.Select(e => e.GetType().Name), Is.EqualTo(new[] { "Gesetzt", "Entfernt", "Gesetzt", "Entfernt" }));
        await new SignalePflegen(new SignalRepository(verbindung), welt.Uhr, Logger.None).AnlegenAsync(welt.Sa, "fragen", "Ich habe Fragen", "violet");
        var fragen = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Signal WHERE Schluessel = 'fragen';"))!;
        var signal = new AufgabensignalAendern(verbindung, welt.Uhr, verteiler);
        var signalGesetzt = await signal.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), "fragen", Aufgabensignalrichtung.Setzen);
        var signalZurueck = await signal.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), "fragen", Aufgabensignalrichtung.Zuruecknehmen);
        var zustaendige = new AufgabeZustaendigeAendern(verbindung, welt.Uhr, verteiler);
        var zustaendigeGesetzt = await zustaendige.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), "hm", Zustaendigenrichtung.Setzen);
        var zustaendigeEntfernt = await zustaendige.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), "hm", Zustaendigenrichtung.Entfernen);
        var teilaufgaben = new TeilaufgabeAnlegen(verbindung, welt.Uhr, verteiler);
        var teilaufgabeAngelegt = await teilaufgaben.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), new Teilaufgabenanlage(null, "Plan prüfen"));
        var teilaufgabe = ((Teilaufgabenergebnis.Angelegt)teilaufgabeAngelegt).Teilaufgabe.Id;
        var zweiteAngelegt = await teilaufgaben.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), new Teilaufgabenanlage(null, "Zweite"));
        var zweiteTeilaufgabe = ((Teilaufgabenergebnis.Angelegt)zweiteAngelegt).Teilaufgabe.Id;
        var teilaufgabeAendern = new TeilaufgabeAendern(verbindung, welt.Uhr, verteiler);
        await teilaufgabeAendern.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), new Teilaufgabenkennung(zweiteTeilaufgabe), new Teilaufgabenaenderung(null, null, new Teilaufgabennach(null), null));
        await teilaufgabeAendern.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), new Teilaufgabenkennung(teilaufgabe), new Teilaufgabenaenderung("Plan prüfen 2", true, null, null));
        await teilaufgabeAendern.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe), new Teilaufgabenkennung(teilaufgabe), new Teilaufgabenaenderung(null, false, null, null));
        var entfernt = await new TeilaufgabenEntfernen(verbindung, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe),
            [new Entfernungswunsch(new Teilaufgabenkennung(zweiteTeilaufgabe), null)]);
        var wiederhergestellt = await new TeilaufgabenWiederherstellen(verbindung, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe),
            [new Teilaufgabenkennung(zweiteTeilaufgabe)]);
        var ausgegliedert = await new TeilaufgabeAusgliedern(verbindung, welt.Uhr, verteiler, Guid.NewGuid).AusfuehrenAsync(welt.Mi, new Aufgabenkennung(aufgabe),
            new Teilaufgabenkennung(teilaufgabe), new Ausgliederungsanfrage("entwicklung", 3, null));
        var ab = await new BenutzerAnlegen(repository, new GestelltesPasswortverfahren(), welt.Uhr)
            .AnlegenAsync(welt.Sa, new Benutzerrohangaben("anmeldung-ab2", "ab2", "Anna Berg", "Marke-7f3a-Passwort"));
        var eingerichtet = await new AnmeldungEinrichten(verbindung, new GestelltesPasswortverfahren(), new Fehlversuchsbremse(welt.Uhr), welt.Uhr)
            .AusfuehrenAsync(welt.Sa, "hm", "anmeldung-hm", "Marke-7f3a-Passwort", default);
        var setzen = new RechtSetzen(verbindung, welt.Uhr, verteiler);
        var gewaehrt = await setzen.AusfuehrenAsync(welt.Sa, "planung", "ab2", Koerper("eingeladen"), default);
        var geaendert = await setzen.AusfuehrenAsync(welt.Sa, "planung", "ab2", Koerper("bearbeiten"), default);
        var entzogen = await new RechtEntziehen(verbindung, welt.Uhr, verteiler).AusfuehrenAsync(welt.Sa, "planung", "ab2", default);
        await repository.SetzePasswortUndBeendeSitzungenAsync(new Passwortsetzung(welt.Jb.Id, new Passworthash("neu-gesetzt"), welt.Sa.Id, Rechtewelt.Zehn), default);
        await repository.AendereHashUndBeendeAndereSitzungenAsync(welt.Jb.Id, new Passworthash("neu-gesetzt"), new Passworthash("selbst-ersetzt"),
            "idhash-jb", new Pflichtwechsel(true, Rechtewelt.Zehn), default);
        await repository.ErsetzeSuperadminPasswortAsync(new Passworthash("notweg"), "probe", Rechtewelt.Zehn, default);
        await setzen.AusfuehrenAsync(welt.Sa, "planung", "tk", Koerper("bearbeiten"), default);
        var geloescht = await new BenutzerLoeschen(verbindung, welt.Uhr, verteiler, new Fehlversuchsbremse(welt.Uhr)).LoescheAsync(welt.Sa, "tk", default);
        var klassenzugang = new Boardklassenzugang(verbindung);
        var klassenrecht = (Einstellungszugriff.Erlaubt)await klassenzugang.PruefeAsync(welt.Mi, entwurf.Slug, default);
        var klassenquelle = await new KlassenquelleSetzen(klassenzugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, klassenrecht, "eigene", null, default);
        var klasseAngelegt = await new BoardklasseAnlegen(klassenzugang, new KlassenRepository(verbindung), welt.Uhr, verteiler)
            .AusfuehrenAsync(welt.Mi, klassenrecht, "risiko", "Risiko", "orange", default);
        var klasseGeaendert = await new BoardklasseAendern(klassenzugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, klassenrecht, "risiko", "Wagnis", "red", null, default);
        var klasseEntfernt = await new BoardklasseEntfernen(klassenzugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, klassenrecht, "risiko", null, default);

        var bindungszugang = new Anwendungsbindungszugang(verbindung);
        var bindungsrecht = (Einstellungszugriff.Erlaubt)await bindungszugang.PruefeAsync(welt.Mi, entwurf.Slug, default);
        var gebunden = await new AnwendungBinden(bindungszugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, bindungsrecht, "kd", default);
        var geloest = await new AnwendungLoesen(bindungszugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, bindungsrecht, "kd", default);
        Assert.That(gebunden, Is.TypeOf<Anwendungsbindungsergebnis.Gebunden>());
        Assert.That(geloest, Is.TypeOf<Anwendungsbindungsergebnis.Geloest>());

        var berichtszugang = new Berichtsbasiszugang(verbindung);
        var berichtsrecht = (Einstellungszugriff.Erlaubt)await berichtszugang.PruefeAsync(welt.Mi, entwurf.Slug, default);
        var rechnenAb = await new RechnenAbSetzen(berichtszugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, berichtsrecht, new DateOnly(2026, 11, 1), default);
        var erledigtHeisst = await new ErledigtHeisstSetzen(berichtszugang, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, berichtsrecht, entwurf.Spalten.Abschlussspalte.Id, default);
        Assert.That(rechnenAb, Is.TypeOf<Berichtsbasisergebnis.Gesetzt>());
        Assert.That(erledigtHeisst, Is.TypeOf<Berichtsbasisergebnis.Gesetzt>());
        Assert.That(klassenquelle, Is.TypeOf<Boardklassenergebnis.QuelleGesetzt>());
        Assert.That(klasseAngelegt, Is.TypeOf<Boardklassenergebnis.Angelegt>());
        Assert.That(klasseGeaendert, Is.TypeOf<Boardklassenergebnis.Geaendert>());
        Assert.That(klasseEntfernt, Is.TypeOf<Boardklassenergebnis.Entfernt>());
        Assert.That(anlage, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(umbenannt, Is.TypeOf<Umbenennergebnis.Umbenannt>());
        Assert.That(ab.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        Assert.That(eingerichtet, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
        Assert.That(gewaehrt, Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(geaendert, Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(entzogen, Is.TypeOf<Entzugsergebnis.Entzogen>());
        Assert.That(geloescht, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(entfernt, Is.TypeOf<Teilaufgabenergebnis.Entfernt>());
        Assert.That(wiederhergestellt, Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>());
        Assert.That(ausgegliedert, Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>());
        Assert.That(beschrieben, Is.TypeOf<Aenderungsergebnis.AufgabeGeaendert>());
        Assert.That(felder, Is.TypeOf<Aenderungsergebnis.AufgabeGeaendert>());
        Assert.That(herkunftGesetzt, Is.TypeOf<Aufgabenherkunftsergebnis.HerkunftGeaendert>());
        Assert.That(herkunftEntfernt, Is.TypeOf<Aufgabenherkunftsergebnis.HerkunftGeaendert>());
        Assert.That(signalGesetzt, Is.TypeOf<Aufgabensignalergebnis.SignalGeaendert>());
        Assert.That(signalZurueck, Is.TypeOf<Aufgabensignalergebnis.SignalGeaendert>());
        Assert.That(zustaendigeGesetzt, Is.TypeOf<Zustaendigenergebnis.ZustaendigeGeaendert>());
        Assert.That(zustaendigeEntfernt, Is.TypeOf<Zustaendigenergebnis.ZustaendigeGeaendert>());
        var archivierung = new Boardarchivierung(verbindung, welt.Uhr, verteiler);
        Assert.That(await archivierung.ArchiviereAsync(welt.Mi, entwurf.Slug, default), Is.TypeOf<Boardarchivergebnis.Archiviert>());
        Assert.That(await archivierung.HoleZurueckAsync(welt.Mi, entwurf.Slug, default), Is.TypeOf<Boardarchivergebnis.Zurueckgeholt>());
        var archivereignisseOhneWerte = await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM dbo.BoardEreignis
             WHERE Art IN ('board.archiviert', 'board.zurueckgeholt')
               AND AlterWert IS NULL
               AND NeuerWert IS NULL;
            """);
        Assert.That(archivereignisseOhneWerte, Is.EqualTo(2));
        var werte = await AlleEreigniswerteAsync(verbindung);
        Assert.That(werte.Select(wert => wert.Art).Distinct().Order(StringComparer.Ordinal), Is.EqualTo(new[]
        {
            "aufgabe.angelegt", "aufgabe.ausgegliedert", "aufgabe.beschreibung", "aufgabe.braucht", "aufgabe.braucht-entfernt", "aufgabe.faellig", "aufgabe.herkunft", "aufgabe.klasse", "aufgabe.labels", "aufgabe.signal", "aufgabe.titel", "aufgabe.verwandt", "aufgabe.verwandt-entfernt", "aufgabe.zustaendige", "benutzer.angelegt", "benutzer.anmeldung-eingerichtet", "benutzer.geloescht", "benutzer.passwort-ersetzt", "benutzer.passwort-gesetzt", "benutzer.passwort-notweg",
            "board.angelegt", "board.anwendung-gebunden", "board.anwendung-geloest", "board.dupliziert", "board.erledigt-heisst-gesetzt", "board.rechnen-ab-gesetzt", "board.umbenannt", "klasse.angelegt", "klasse.entfernt", "klasse.geaendert", "klassen.quelle-gesetzt", "recht.entzogen", "recht.geaendert", "recht.gewaehrt", "teilaufgabe.angelegt", "teilaufgabe.entfernt", "teilaufgabe.erledigt", "teilaufgabe.geoeffnet", "teilaufgabe.text", "teilaufgabe.verschoben",
            "teilaufgabe.wiederhergestellt"
        }), "jede Schreibstelle hat geschrieben");
        Assert.That(werte.Where(wert => Textarten.Contains(wert.Art)).Select(wert => wert.Json),
            Is.EquivalentTo(new[] { Beschreibung, "Login reparieren", "Login absichern", "2026-12-24" }), "Text unverändert, Beschreibung ohne alten Wert");
        Assert.That(werte.Where(wert => wert.Art.StartsWith("aufgabe.braucht", StringComparison.Ordinal)).Select(wert => wert.Json),
            Is.EqualTo(new[] { $"{{\"vorgaengerId\":\"{gegenstueck}\"}}", $"{{\"vorgaengerId\":\"{gegenstueck}\"}}" }), "Kante per Id des Gegenstücks, nie Nummer oder Titel");
        Assert.That(werte.Where(wert => wert.Art.StartsWith("aufgabe.verwandt", StringComparison.Ordinal)).Select(wert => wert.Json),
            Is.EqualTo(new[] { $"{{\"andereId\":\"{gegenstueck}\"}}", $"{{\"andereId\":\"{gegenstueck}\"}}" }));
        Assert.That(werte.Where(wert => wert.Art == "aufgabe.klasse").Select(wert => wert.Json), Is.EqualTo(new[] { $"{{\"klasseId\":{bug}}}", $"{{\"klasseId\":{bug}}}" }),
            "Klasse per Primärschlüssel, ohne Klasse kein Wert; die zweite Zeile trägt die übernommene Klasse der ausgegliederten Aufgabe");
        foreach (var wert in werte.Where(wert => !Textarten.Contains(wert.Art)))
        {
            Assert.That(FachlicheSchluesselIn(wert.Json), Is.Empty, $"{wert.Art}: {wert.Json}");
        }

        var kdIdBindung = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Anwendung WHERE Kuerzel = 'kd';"))!;
        var zustaendigeIds = werte.First(wert => wert.Art == "aufgabe.angelegt").Json;
        Assert.That(zustaendigeIds, Does.Contain($"\"zustaendigeIds\":[{welt.Mi.EigenePersonId},{kd}]"));
        Assert.That(werte.Where(wert => wert.Art == "board.angelegt").Select(wert => wert.Json),
            Is.EqualTo(new[] { """{"titel":"Planung"}""", """{"titel":"Entwicklung"}""" }));
        Assert.That(werte.Where(wert => wert.Art == "board.umbenannt").Select(wert => wert.Json),
            Is.EquivalentTo(new[] { """{"titel":"Entwicklung"}""", """{"titel":"Bau"}""" }));
        using var kopierwert = JsonDocument.Parse(werte.Single(wert => wert.Art == "board.dupliziert").Json);
        Assert.That(kopierwert.RootElement.GetProperty("vorlageBoardId").GetInt32(), Is.EqualTo(entwurf.Id));
        Assert.That(kopierwert.RootElement.GetProperty("titel").GetString(), Is.EqualTo(kopiertitel));
        Assert.That(werte.Where(wert => wert.Art is "board.anwendung-gebunden" or "board.anwendung-geloest").Select(wert => wert.Json),
            Is.EqualTo(new[] { $"{{\"anwendungId\":{kdIdBindung}}}", $"{{\"anwendungId\":{kdIdBindung}}}" }), "gebunden (neuer Wert) und gelöst (alter Wert): nur die Id der Anwendung, nie Kürzel oder Name (R00132 Matrix I)");
        Assert.That(werte.Single(wert => wert.Art == "benutzer.angelegt").Json, Is.EqualTo("{}"));
        Assert.That(werte.Single(wert => wert.Art == "benutzer.anmeldung-eingerichtet").Json, Is.EqualTo("{\"wiedereingerichtet\":false}"),
            "Ersteinrichtung: nur das Merkmal, nie Kürzel, Anmeldename, Name oder Hash (Angriffsmatrix I0206 H1)");
        var kdId = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Anwendung WHERE Kuerzel = 'kd';"))!;
        Assert.That(werte.Where(wert => wert.Art == "aufgabe.herkunft").Select(wert => wert.Json),
            Is.EqualTo(new[] { $"{{\"anwendungId\":{kdId},\"verweis\":\"I0007\"}}", $"{{\"anwendungId\":{kdId},\"verweis\":\"I0007\"}}" }),
            "gesetzt (neuer Wert) und entfernt (alter Wert) per Id der Anwendung");
        Assert.That(werte.Where(wert => wert.Art.StartsWith("teilaufgabe.", StringComparison.Ordinal)).Select(wert => wert.Json), Has.All.Matches<string>(wert => wert.Contains($"\"teilaufgabeId\":\"{teilaufgabe}\"") || wert.Contains($"\"teilaufgabeId\":\"{zweiteTeilaufgabe}\"")),
            "Teilaufgaben stehen per Kennung der Teilaufgabe, nie per Position");
        var mengenwerte = werte.Where(wert => wert.Art is "teilaufgabe.entfernt" or "teilaufgabe.wiederhergestellt").ToArray();
        Assert.That(mengenwerte.Select(wert => wert.Art), Is.EqualTo(new[] { "teilaufgabe.entfernt", "teilaufgabe.wiederhergestellt", "teilaufgabe.entfernt" }),
            "Positivkontrolle: beide Arten stehen im Verlauf, und das Ausgliedern entfernt zuletzt");
        foreach (var wert in mengenwerte.Take(2))
        {
            using var dokument = JsonDocument.Parse(wert.Json);
            Assert.That(dokument.RootElement.EnumerateObject().Select(feld => feld.Name).Order(StringComparer.Ordinal),
                Is.EqualTo(new[] { "erledigt", "nach", "teilaufgabeId", "text", "version" }), $"{wert.Art}: Kennungen, Zahlen, Wahrheitswerte und der Text, nie eine Position ({wert.Json})");
        }

        using (var ausgeglieder = JsonDocument.Parse(mengenwerte[2].Json))
        {
            Assert.That(ausgeglieder.RootElement.EnumerateObject().Select(feld => feld.Name).Order(StringComparer.Ordinal),
                Is.EqualTo(new[] { "erledigt", "nach", "neueAufgabeId", "teilaufgabeId", "text", "version" }), $"mit der Kennung der neuen Aufgabe, nie eine Position ({mengenwerte[2].Json})");
        }

        var ausgegliedertWerte = werte.Where(wert => wert.Art == "aufgabe.ausgegliedert").Select(wert => wert.Json).ToArray();
        Assert.That(ausgegliedertWerte, Has.Length.EqualTo(1));
        using (var spur = JsonDocument.Parse(ausgegliedertWerte[0]))
        {
            Assert.That(spur.RootElement.EnumerateObject().Select(feld => feld.Name).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "quelleAufgabeId", "teilaufgabeId" }),
                "nur Kennungen: weder Titel noch Slug noch Nummer");
        }

        Assert.That(werte.Where(wert => wert.Art == "aufgabe.signal").Select(wert => wert.Json),
            Is.EqualTo(new[] { $"{{\"signalId\":{fragen}}}", $"{{\"signalId\":{fragen}}}" }), "gesetzt und zurückgenommen per Id der Identität");
        var hm = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'hm';"))!;
        Assert.That(werte.Where(wert => wert.Art == "aufgabe.zustaendige").Select(wert => wert.Json),
            Is.EqualTo(new[] { $"{{\"personId\":{hm}}}", $"{{\"personId\":{hm}}}" }), "gesetzt und entfernt per Primärschlüssel der Person, nie per Kürzel");
    }

    [TestCase("""{"Kuerzel":"jb"}""", "Kuerzel")]
    [TestCase("""{"a":{"slug":"x"}}""", "slug")]
    [TestCase("""{"a":[{"ZUSTAENDIGE":[1]}]}""", "ZUSTAENDIGE")]
    [TestCase("""{"zustaendigeIds":[1],"titel":"kuerzel slug"}""", null)]
    public void Wenn_ein_Wert_geprueft_wird_dann_findet_die_Abtastung_fachliche_Schluessel_rekursiv_und_ohne_Gross_Klein(string json, string? erwartet)
    {
        var gefunden = FachlicheSchluesselIn(json);

        if (erwartet is null)
        {
            Assert.That(gefunden, Is.Empty);
            return;
        }

        Assert.That(gefunden, Is.EqualTo(new[] { erwartet }));
    }

    private static async Task<List<Ereigniswert>> AlleEreigniswerteAsync(string verbindung)
    {
        var zeilen = (string?)await Datenbank.LiesWertAsync(verbindung, """
            SELECT
                   (
                       SELECT q.Art, q.Wert
                         FROM
                              (
                                  SELECT Nr, Art, AlterWert AS Wert FROM dbo.AufgabeEreignis WHERE AlterWert IS NOT NULL
                                   UNION ALL
                                  SELECT Nr, Art, NeuerWert FROM dbo.AufgabeEreignis WHERE NeuerWert IS NOT NULL
                                   UNION ALL
                                  SELECT Nr, Art, AlterWert FROM dbo.BoardEreignis WHERE AlterWert IS NOT NULL
                                   UNION ALL
                                  SELECT Nr, Art, NeuerWert FROM dbo.BoardEreignis WHERE NeuerWert IS NOT NULL
                                   UNION ALL
                                  SELECT Nr, Art, AlterWert FROM dbo.BenutzerEreignis WHERE AlterWert IS NOT NULL
                                   UNION ALL
                                  SELECT Nr, Art, NeuerWert FROM dbo.BenutzerEreignis WHERE NeuerWert IS NOT NULL
                              ) q
                        ORDER BY q.Nr
                          FOR JSON PATH
                   );
            """);
        var werte = new List<Ereigniswert>();
        using var liste = JsonDocument.Parse(zeilen ?? "[]");
        foreach (var zeile in liste.RootElement.EnumerateArray())
        {
            werte.Add(new Ereigniswert(zeile.GetProperty("Art").GetString()!, zeile.GetProperty("Wert").GetString()!));
        }

        return werte;
    }

    private static List<string> FachlicheSchluesselIn(string json)
    {
        using var dokument = JsonDocument.Parse(json);
        var gefunden = new List<string>();
        SammleFachlicheSchluessel(dokument.RootElement, gefunden);
        return gefunden;
    }

    private static void SammleFachlicheSchluessel(JsonElement element, List<string> gefunden)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var eintrag in element.EnumerateArray())
            {
                SammleFachlicheSchluessel(eintrag, gefunden);
            }

            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var feld in element.EnumerateObject())
        {
            var istFachlicherSchluessel = FachlicheSchluessel.Contains(feld.Name, StringComparer.OrdinalIgnoreCase);
            if (istFachlicherSchluessel)
            {
                gefunden.Add(feld.Name);
            }

            SammleFachlicheSchluessel(feld.Value, gefunden);
        }
    }

    private sealed record Ereigniswert(string Art, string Json);
}
