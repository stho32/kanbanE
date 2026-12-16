using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Bewegen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Ereignisse.Nachtragen;

// F0072 B1149/B1150 und F0070 B1142, Angriffsmatrix I0041 K3, A1–A8, E1–E3, F1–F8, H2: Bewegen mit früherem Zeitpunkt gegen SQL Server.
[TestFixture]
public sealed class NachtragenBewegenTests
{
    private const string Mars2 = "2026-03-02T10:00:00+01:00";
    private static readonly DateTimeOffset T = Boardwelt.Zehn;

    [Test]
    public async Task Wenn_die_Administratorin_nachgetragen_bewegt_dann_traegt_der_Wechsel_den_Nachtrag_und_die_Lesung_nach_Zeitpunkt_ordnet_ihn_vor_den_heutigen()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var verteiler = new AufzeichnenderVerteiler(welt.Welt.Verbindung);
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, verteiler);
        var nr20 = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var nr21 = await welt.LegeAnOhneNachtragAsync("Heute");
        var inArbeit = welt.Spalte("In Arbeit");
        var heute = await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", Nachtragswelt.Zug(nr21, inArbeit));

        var ergebnis = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(nr20, inArbeit, Mars2));

        Assert.That(((Bewegungsergebnis.Bewegt)heute).Nachgetragen, Is.False);
        var bewegt = (Bewegungsergebnis.Bewegt)ergebnis;
        Assert.That(bewegt.Nachgetragen, Is.True);
        Assert.That(bewegt.Nach.Id, Is.EqualTo(inArbeit));
        var zweiterMarz = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
        var person = $"BenutzerId = {welt.Welt.Mi.Id} AND PersonId = {welt.Welt.Mi.EigenePersonId}";
        Assert.That(await welt.ZaehleHistorieAsync("dbo.Spaltenwechsel", nr20, zweiterMarz, T, true, $"VonSpalteId = {welt.Spalte("Zu erledigen")} AND NachSpalteId = {inArbeit} AND {person}"),
            Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"SELECT SpalteId FROM dbo.Platz WHERE AufgabeId = '{nr20}';"), Is.EqualTo(inArbeit));
        var reihenfolge = await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(CASE WHEN AufgabeId = '{nr20}' THEN 'A' ELSE 'B' END, ISNULL(CONVERT(VARCHAR(5), VonSpalteId), '-')), ',')
                   WITHIN GROUP (ORDER BY Zeitpunkt, Nr)
              FROM dbo.Spaltenwechsel
             WHERE BoardId = {welt.Board.Id};
            """);
        var zuErledigen = welt.Spalte("Zu erledigen");
        Assert.That(reihenfolge, Is.EqualTo($"A-,A{zuErledigen},B-,B{zuErledigen}"),
            "Zugang und Wechsel der Altlast stehen nach (BoardId, Zeitpunkt) vor Zugang und Wechsel der heutigen Karte");
        var meldung = verteiler.Meldungen.Select(eintrag => eintrag.Ereignis).Last(ereignis => ereignis.Art == "aufgabe.bewegt" && ereignis.AufgabeId == nr20);
        Assert.That(meldung.Zeitpunkt, Is.EqualTo(zweiterMarz));
        Assert.That(meldung.Schreibzeit, Is.EqualTo(T), "der Strom meldet die Schreibzeit");
        Assert.That(Strommeldung.Bilde(meldung, "entwicklung"), Does.Not.Contain("2026-03-02"));
    }

    [Test]
    public async Task Wenn_der_Zeitpunkt_vor_dem_letzten_Wechsel_liegt_dann_ist_es_vor_dem_Verlauf_und_gleich_ist_erlaubt()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var verteiler = new AufzeichnenderVerteiler(welt.Welt.Verbindung);
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, verteiler);
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var inArbeit = welt.Spalte("In Arbeit");
        var vorher = await welt.ZaehleAsync("dbo.Spaltenwechsel");
        var meldungenVorher = verteiler.Meldungen.Count;

        foreach (var zeit in new[] { "2026-03-01T07:59:59Z", "2026-03-01T07:59:59.9999999Z", "2026-03-01T08:59:59+01:00" })
        {
            var abgewiesen = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, zeit));
            Assert.That(abgewiesen, Is.EqualTo(new Bewegungsergebnis.ZugVorDemVerlauf(welt.Board.Id, aufgabe)), zeit);
        }

        Assert.That(await welt.ZaehleAsync("dbo.Spaltenwechsel"), Is.EqualTo(vorher));
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"SELECT SpalteId FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';"), Is.EqualTo(welt.Spalte("Zu erledigen")), "die Karte bleibt");
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(meldungenVorher), "kein Weckruf");

        var gleich = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, "2026-03-01T09:00:00+01:00"));

        Assert.That(((Bewegungsergebnis.Bewegt)gleich).Nachgetragen, Is.True);
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(ISNULL(CONVERT(VARCHAR(5), VonSpalteId), '-'), '>', NachSpalteId), ',') WITHIN GROUP (ORDER BY Zeitpunkt, Nr)
              FROM dbo.Spaltenwechsel
             WHERE AufgabeId = '{aufgabe}';
            """), Is.EqualTo($"->{welt.Spalte("Zu erledigen")},{welt.Spalte("Zu erledigen")}>{inArbeit}"), "bei Gleichheit steht der Wechsel nach dem Zugang");
    }

    [Test]
    public async Task Wenn_ein_Wechsel_heute_geschrieben_wurde_dann_ist_ein_frueherer_Nachtrag_vor_dem_Verlauf()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", Nachtragswelt.Zug(aufgabe, welt.Spalte("In Arbeit")));

        var ergebnis = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, welt.Spalte("Erledigt"), Mars2));

        Assert.That(ergebnis, Is.TypeOf<Bewegungsergebnis.ZugVorDemVerlauf>());
    }

    [Test]
    public async Task Wenn_dieselbe_Aufgabe_auf_einem_anderen_Board_spaeter_wechselte_dann_zaehlt_das_nicht_fuer_diese_Grenze()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var personal = await welt.Welt.MiLegtAnAsync("Personal");
        await new SqlZugriff().MitVerbindungAsync(welt.Welt.Verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var spalte = Boardwelt.Spalte(personal, "Zu erledigen").Id;
            var wechsel = new Wechselanlage(aufgabe, personal.Id, null, spalte, welt.Welt.Mi.Id, welt.Welt.Mi.EigenePersonId, Zeitangabe.Jetzt(T));
            return await new EreignisRepository().WechselAnhaengenAsync(tx, wechsel, CancellationToken.None);
        }, CancellationToken.None), CancellationToken.None);

        var ergebnis = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, welt.Spalte("In Arbeit"), Mars2));

        Assert.That(((Bewegungsergebnis.Bewegt)ergebnis).Nachgetragen, Is.True, "der spätere Zugang auf „Personal“ sperrt das Board „Entwicklung“ nicht");
    }

    [Test]
    public async Task Wenn_das_Recht_oder_die_Sicht_fehlt_dann_antwortet_die_Pruefreihenfolge_ohne_Auskunft_ueber_Uhr_und_Verlauf()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var inArbeit = welt.Spalte("In Arbeit");
        var vorher = await welt.ZaehleAsync("dbo.Spaltenwechsel");

        var ohneSicht = await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, "2026-03-02T09:00:00Z"));
        var unbekannt = await interactor.AusfuehrenAsync(welt.Welt.Jb, "gibt-es-nicht", Nachtragswelt.Zug(aufgabe, inArbeit, "2026-03-02T09:00:00Z"));
        var formOhneSicht = await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, "2026-03-01T09:00:00"));
        var formUnbekannt = await interactor.AusfuehrenAsync(welt.Welt.Jb, "gibt-es-nicht", Nachtragswelt.Zug(aufgabe, inArbeit, "2026-03-01T09:00:00"));
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 1);
        var eingeladen = await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, "2026-03-02T09:00:00Z"));
        await welt.Welt.EntziehAsync(welt.Board, welt.Welt.Jb);
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var bearbeiter = new[] { "2026-03-02T09:00:00Z", "2026-12-11T10:00:00Z", "2026-12-11T11:00:00Z", "1999-12-31T23:59:59Z", "2026-03-01T07:00:00Z" };
        var bearbeiterErgebnisse = new List<Bewegungsergebnis>();
        foreach (var zeit in bearbeiter)
        {
            bearbeiterErgebnisse.Add(await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, zeit)));
        }

        var zukunftVorSpalte = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, 999999, "2026-12-11T11:00:00Z"));
        var zukunftVorAufgabe = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(Guid.NewGuid(), inArbeit, "2026-12-11T11:00:00Z"));

        Assert.That(ohneSicht, Is.EqualTo(new Bewegungsergebnis.ZugOhneSichtbaresBoard()));
        Assert.That(unbekannt, Is.EqualTo(ohneSicht), "mit gültigem Wert: unsichtbar und unbekannt sind nicht zu unterscheiden");
        Assert.That(formOhneSicht, Is.EqualTo(new Bewegungsergebnis.UngueltigeForm("zeitpunkt.ungueltig", null)), "ein Formfehler hängt nie an der Sicht");
        Assert.That(formUnbekannt, Is.EqualTo(formOhneSicht));
        Assert.That(eingeladen, Is.TypeOf<Bewegungsergebnis.ZugOhneBearbeitungsrecht>(), "Bearbeitungsrecht vor Nachtragsrecht");
        Assert.That(bearbeiterErgebnisse, Is.All.EqualTo(new Bewegungsergebnis.ZugOhneNachtragsrecht(welt.Board.Id, aufgabe)),
            "das Recht hängt am Vorhandensein, nie am Wert; weder Zukunft noch Verlauf werden verraten");
        Assert.That(zukunftVorSpalte, Is.EqualTo(new Bewegungsergebnis.ZugMitAbgewiesenemZeitpunkt("zeitpunkt.zukunft", welt.Board.Id, aufgabe)));
        Assert.That(zukunftVorAufgabe, Is.TypeOf<Bewegungsergebnis.ZugMitAbgewiesenemZeitpunkt>());
        Assert.That(await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit, "1999-12-31T23:59:59Z")),
            Is.EqualTo(new Bewegungsergebnis.ZugMitAbgewiesenemZeitpunkt("zeitpunkt.zu-frueh", welt.Board.Id, aufgabe)));
        Assert.That(await welt.ZaehleAsync("dbo.Spaltenwechsel"), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_ein_Bearbeiter_ohne_Zeitpunkt_oder_mit_null_bewegt_dann_geht_es_wie_heute()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Heute");
        using var mitNull = System.Text.Json.JsonDocument.Parse($$"""{"aufgabe":"{{aufgabe}}","spalte":{{welt.Spalte("In Arbeit")}},"zeitpunkt":null}""");

        var ergebnis = await interactor.AusfuehrenAsync(welt.Welt.Jb, "entwicklung", mitNull.RootElement);

        Assert.That(((Bewegungsergebnis.Bewegt)ergebnis).Nachgetragen, Is.False);
        Assert.That(await welt.ZaehleHistorieAsync("dbo.Spaltenwechsel", aufgabe, T, T, false, $"NachSpalteId = {welt.Spalte("In Arbeit")}"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Zug_ohne_Spaltenwechsel_nachgetragen_wird_dann_schreibt_er_keinen_Nachtrag()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var altlast = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var heute = await welt.LegeAnOhneNachtragAsync("Heute");
        var vorher = await welt.ZaehleAsync("dbo.Spaltenwechsel");
        Assert.That(await ReihenfolgeAsync(welt), Is.EqualTo($"{heute};{altlast}"), "neue Karten kommen oben: Heute vor Altlast");

        var ergebnis = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(altlast, welt.Spalte("Zu erledigen"), Mars2));

        var bewegt = (Bewegungsergebnis.Bewegt)ergebnis;
        Assert.That(bewegt.HatSichBewegt, Is.True, "ein echter Platzwechsel innerhalb der Spalte");
        Assert.That(bewegt.Nachgetragen, Is.False, "ohne neue Zeile gibt es nichts zu vermerken");
        Assert.That(await ReihenfolgeAsync(welt), Is.EqualTo($"{altlast};{heute}"));
        Assert.That(await welt.ZaehleAsync("dbo.Spaltenwechsel"), Is.EqualTo(vorher));
    }

    // Kleingeschrieben wie Guid.ToString(): SQL Server liefert Großbuchstaben.
    private static async Task<string> ReihenfolgeAsync(Nachtragswelt welt)
    {
        var wert = await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT STRING_AGG(CONVERT(VARCHAR(36), AufgabeId), ';') WITHIN GROUP (ORDER BY Position)
              FROM dbo.Platz
             WHERE BoardId = {welt.Board.Id}
               AND SpalteId = {welt.Spalte("Zu erledigen")};
            """);
        return ((string)wert!).ToLowerInvariant();
    }

    [Test]
    public async Task Wenn_ein_zweiter_Nachtrag_an_der_Boardsperre_wartet_dann_prueft_er_gegen_den_Stand_nach_dem_ersten()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);

        var spaeterZuerst = await LaufeGleichzeitigAsync(welt, aufgabe, ersterWert: "2026-03-05T00:00:00Z", zweiterWert: "2026-03-04T00:00:00Z");
        Assert.That(spaeterZuerst.Erster, Is.TypeOf<Bewegungsergebnis.Bewegt>());
        Assert.That(spaeterZuerst.Zweiter, Is.TypeOf<Bewegungsergebnis.ZugVorDemVerlauf>(), "der zweite sieht den Wechsel des ersten");

        await using var andere = await Nachtragswelt.StarteAsync();
        var andereAufgabe = await andere.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var frueherZuerst = await LaufeGleichzeitigAsync(andere, andereAufgabe, ersterWert: "2026-03-04T00:00:00Z", zweiterWert: "2026-03-05T00:00:00Z");
        Assert.That(frueherZuerst.Erster, Is.TypeOf<Bewegungsergebnis.Bewegt>());
        Assert.That(frueherZuerst.Zweiter, Is.TypeOf<Bewegungsergebnis.Bewegt>(), "in umgekehrter Reihenfolge werden beide angenommen");
    }

    [Test]
    public async Task Wenn_ein_heutiges_Bewegen_die_Sperre_haelt_dann_wartet_der_Nachtrag_und_prueft_dagegen()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);

        var ergebnisse = await LaufeGleichzeitigAsync(welt, aufgabe, ersterWert: null, zweiterWert: "2026-03-02T00:00:00Z", erster: welt.Welt.Jb);

        Assert.That(ergebnisse.Erster, Is.TypeOf<Bewegungsergebnis.Bewegt>());
        Assert.That(ergebnisse.Zweiter, Is.TypeOf<Bewegungsergebnis.ZugVorDemVerlauf>());
    }

    [Test]
    public async Task Wenn_der_Nachtrag_nach_dem_Verlegen_scheitert_dann_bleiben_Platz_und_Historie_unveraendert()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var verteiler = new AufzeichnenderVerteiler(welt.Welt.Verbindung);
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, verteiler);
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var wechselVorher = await welt.ZaehleAsync("dbo.Spaltenwechsel");
        var meldungenVorher = verteiler.Meldungen.Count;
        var schritte = new Bewegungsschritte(_ => Task.CompletedTask, _ => Task.FromException(new InvalidOperationException("Abbruch nach dem Verlegen")));

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() =>
            interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, welt.Spalte("In Arbeit"), Mars2), schritte));

        Assert.That(fehler!.Message, Is.EqualTo("Abbruch nach dem Verlegen"));
        Assert.That(await welt.ZaehleAsync("dbo.Spaltenwechsel"), Is.EqualTo(wechselVorher));
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"SELECT SpalteId FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';"), Is.EqualTo(welt.Spalte("Zu erledigen")));
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(meldungenVorher));
    }

    [Test]
    public async Task Wenn_eine_Aktion_laeuft_dann_fragt_das_Bewegen_die_Uhr_genau_einmal()
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Altlast", Nachtragswelt.Fruehjahr);
        var uhr = new ZaehlendeUhr(T);
        var interactor = new KarteBewegen(welt.Welt.Verbindung, uhr, new LeererEreignisverteiler());

        await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, welt.Spalte("In Arbeit"), Mars2));

        Assert.That(uhr.Aufrufe, Is.EqualTo(1));
    }

    // Muss B1 (Code-Review I0041): Die Uhr wird erst unter der Boardsperre gelesen, auch im Toleranzfall (Zeitpunkt bis 60 s vor der Schreibzeit zählt als Schreibzeit).
    [TestCase(null, TestName = "Wenn_ein_Zug_vor_der_Boardsperre_haelt_und_ein_zweiter_ihn_ueberholt_dann_steht_die_Kette_in_Schreibfolge_ohne_Zeitpunkt")]
    [TestCase("T+30s", TestName = "Wenn_ein_Zug_vor_der_Boardsperre_haelt_und_ein_zweiter_ihn_ueberholt_dann_steht_die_Kette_in_Schreibfolge_mit_Zeitpunkt_in_der_Toleranz")]
    public async Task Wenn_ein_Zug_vor_der_Boardsperre_haelt_und_ein_zweiter_ihn_ueberholt_dann_steht_die_Kette_in_Schreibfolge(string? zeitpunktA)
    {
        await using var welt = await Nachtragswelt.StarteAsync();
        var aufgabe = await welt.LegeAnOhneNachtragAsync("Wettlauf");
        var interactor = new KarteBewegen(welt.Welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var inArbeit = welt.Spalte("In Arbeit");
        var erledigt = welt.Spalte("Erledigt");
        Task<Bewegungsergebnis>? zugB = null;
        var haken = new Bewegungsschritte(_ => Task.CompletedTask, _ => Task.CompletedTask, async () =>
        {
            welt.Welt.Uhr.Jetzt = T.AddSeconds(2);
            zugB = interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, inArbeit));
            await zugB;
            welt.Welt.Uhr.Jetzt = T.AddSeconds(3);
        });
        var wert = zeitpunktA is null ? null : T.AddSeconds(30).ToString("O");

        var zugA = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, erledigt, wert), haken);

        Assert.That(zugA, Is.TypeOf<Bewegungsergebnis.Bewegt>());
        Assert.That(await zugB!, Is.TypeOf<Bewegungsergebnis.Bewegt>());
        var kette = await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(VonSpalteId, '>', NachSpalteId, '@', DATEDIFF(SECOND, '{T:O}', Zeitpunkt)), ';') WITHIN GROUP (ORDER BY Zeitpunkt, Nr)
              FROM dbo.Spaltenwechsel
             WHERE AufgabeId = '{aufgabe}'
               AND VonSpalteId IS NOT NULL;
            """);
        Assert.That(kette, Is.EqualTo($"{welt.Spalte("Zu erledigen")}>{inArbeit}@2;{inArbeit}>{erledigt}@3"),
            "nach (Zeitpunkt, Nr) gelesen: Zu erledigen → In Arbeit → Erledigt, Zeitpunkte in Schreibfolge");
    }

    // Der erste Zug hält die Boardsperre, bis der zweite nachweislich daran wartet; erst dann liest und schreibt der erste weiter.
    private static async Task<(Bewegungsergebnis Erster, Bewegungsergebnis Zweiter)> LaufeGleichzeitigAsync(Nachtragswelt welt, Guid aufgabe,
        string? ersterWert, string zweiterWert, AngemeldeterBenutzer? erster = null)
    {
        var verbindung = welt.Welt.Verbindung;
        var interactor = new KarteBewegen(verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var ersterAnwender = erster ?? welt.Welt.Mi;
        Task<Bewegungsergebnis>? zweiter = null;
        var schritte = new Bewegungsschritte(async _ =>
        {
            zweiter = interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", Nachtragswelt.Zug(aufgabe, welt.Spalte("Erledigt"), zweiterWert));
            await WarteBisEineAnfrageBlockiertAsync(verbindung);
        }, _ => Task.CompletedTask);

        var ersterErgebnis = await interactor.AusfuehrenAsync(ersterAnwender, "entwicklung",
            Nachtragswelt.Zug(aufgabe, welt.Spalte("In Arbeit"), ersterWert), schritte);

        return (ersterErgebnis, await zweiter!);
    }

    private static async Task WarteBisEineAnfrageBlockiertAsync(string verbindung)
    {
        var katalog = new SqlConnectionStringBuilder(verbindung).InitialCatalog;
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            var blockierte = await Datenbank.ZaehleAsync(verbindung, $"""
                SELECT COUNT(*)
                  FROM sys.dm_exec_requests
                 WHERE blocking_session_id <> 0
                   AND database_id = DB_ID(N'{katalog}');
                """);
            if (blockierte > 0)
            {
                return;
            }

            await Task.Delay(25);
        }

        Assert.Fail("Der zweite Zug blockiert nicht an der Boardsperre.");
    }
}
