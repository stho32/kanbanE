using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

[TestFixture]
public sealed class RechtSetzenTests
{
    [Test]
    public async Task Wenn_mi_drei_Kollegen_je_eine_Stufe_gibt_dann_entstehen_drei_Zeilen_und_drei_Ereignisse_nach_dem_Commit()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, verteiler);
        welt.Uhr.Jetzt = Rechtewelt.Zehn.AddMinutes(5);

        var jb = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default);
        var tk = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("bearbeiten"), default);
        var ab = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "ab", Koerper("administrator"), default);

        var seit = Rechtewelt.Zehn.AddMinutes(5);
        Assert.That(jb, Is.EqualTo(new Rechtergebnis.RechtGesetzt(board.Id, new Rechteintrag(welt.Jb.Id, "jb", "Jonas Bauer", Boardstufe.Eingeladen, seit, false),
            null, true)));
        Assert.That(tk, Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(ab, Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("ab=3,jb=1,mi=3,tk=2"));
        Assert.That(await welt.SeitAsync(board, welt.Tk), Is.EqualTo(seit));
        var ereignisse = await welt.RechtereignisseAsync(board);
        Assert.That(ereignisse.Select(e => (e.Art, e.AlterWert, e.NeuerWert)), Is.EqualTo(new[]
        {
            ("recht.gewaehrt", (string?)null, (string?)Wert(welt.Jb, "eingeladen")),
            ("recht.gewaehrt", null, Wert(welt.Tk, "bearbeiten")),
            ("recht.gewaehrt", null, Wert(welt.Ab, "administrator"))
        }));
        Assert.That(ereignisse.All(e => e.BenutzerId == welt.Mi.Id && e.PersonId == welt.Mi.EigenePersonId && !e.Nachgetragen && e.Zeitpunkt == seit),
            Is.True, "Handelnde ist mi, nichts nachgetragen, Zeit aus der Uhr");
        Assert.That(verteiler.Meldungen.Select(m => (m.Ereignis.Art, m.WarSichtbar)),
            Is.EqualTo(Enumerable.Repeat(("recht.gewaehrt", true), 3)), "gemeldet erst nach dem Commit");
    }

    [Test]
    public async Task Wenn_die_Stufe_gleich_bleibt_dann_bleibt_Seit_und_es_entsteht_kein_Ereignis()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, verteiler);
        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default);
        var vorher = await welt.ZustandAsync();
        welt.Uhr.Jetzt = Rechtewelt.Zehn.AddDays(2);

        var gleich = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default);

        Assert.That(gleich, Is.EqualTo(new Rechtergebnis.RechtGesetzt(board.Id,
            new Rechteintrag(welt.Jb.Id, "jb", "Jonas Bauer", Boardstufe.Eingeladen, Rechtewelt.Zehn, false), Boardstufe.Eingeladen, false)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Stufe_wechselt_dann_beginnt_Seit_neu_und_genau_ein_recht_geaendert_nennt_alt_und_neu()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung));

        welt.Uhr.Jetzt = Rechtewelt.Zehn.AddHours(1);
        var herab = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("eingeladen"), default);
        welt.Uhr.Jetzt = Rechtewelt.Zehn.AddHours(2);
        var hinauf = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("administrator"), default);

        Assert.That(((Rechtergebnis.RechtGesetzt)herab).Vorher, Is.EqualTo(Boardstufe.Bearbeiten));
        Assert.That(((Rechtergebnis.RechtGesetzt)herab).Eintrag.Seit, Is.EqualTo(Rechtewelt.Zehn.AddHours(1)));
        Assert.That(((Rechtergebnis.RechtGesetzt)hinauf).Vorher, Is.EqualTo(Boardstufe.Eingeladen));
        Assert.That(await welt.SeitAsync(board, welt.Tk), Is.EqualTo(Rechtewelt.Zehn.AddHours(2)));
        var ereignisse = await welt.RechtereignisseAsync(board);
        Assert.That(ereignisse.Select(e => (e.Art, e.AlterWert, e.NeuerWert)), Is.EqualTo(new[]
        {
            ("recht.geaendert", (string?)Wert(welt.Tk, "bearbeiten"), (string?)Wert(welt.Tk, "eingeladen")),
            ("recht.geaendert", Wert(welt.Tk, "eingeladen"), Wert(welt.Tk, "administrator"))
        }));
    }

    [Test]
    public async Task Wenn_Ziel_Stufe_oder_Kuerzel_nicht_passen_dann_bleibt_alles_wie_es_war()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, verteiler);
        var vorher = await welt.ZustandAsync();

        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "sa", Koerper("eingeladen"), default),
            Is.EqualTo(new Rechtergebnis.ZielSuperadmin(board.Id)));
        Assert.That(await setzen.AusfuehrenAsync(welt.Sa, "entwicklung", "sa", Koerper("administrator"), default),
            Is.EqualTo(new Rechtergebnis.ZielSuperadmin(board.Id)));
        foreach (var kuerzel in new[] { "zz87zz", "JB", "../", "%2e%2e", "abcdefghi", "jb\n", "marke-kuerzel-87" })
        {
            Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", kuerzel, Koerper("eingeladen"), default),
                Is.EqualTo(new Rechtergebnis.ZielUnbekannt(board.Id)), kuerzel);
        }

        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "JB", RoherKoerper("""{"stufe":3}"""), default),
            Is.EqualTo(new Rechtergebnis.KoerperUngueltig(board.Id, "stufe.ungueltig")), "400 vor dem Ziel");
        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", RoherKoerper("""{"stufe":"eingeladen","kuerzel":"tk"}"""), default),
            Is.EqualTo(new Rechtergebnis.KoerperUngueltig(board.Id, "anfrage.ungueltig")));
        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", _ => Task.FromResult<Rohkoerper>(new Rohkoerper.KoerperAbgewiesen("anfrage.zu-gross")), default),
            Is.EqualTo(new Rechtergebnis.KoerperUngueltig(board.Id, "anfrage.zu-gross")));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_jemand_das_Board_nicht_verwaltet_dann_wird_weder_der_Koerper_gelesen_noch_etwas_geschrieben()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var marketing = await welt.LegeBoardAnAsync(welt.Xa, "Marketing");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        await welt.GibAsync(board, welt.Jb, Boardstufe.Eingeladen);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung));
        var vorher = await welt.ZustandAsync();
        var koerper = new GezaehlterKoerper("administrator");

        Assert.That(await setzen.AusfuehrenAsync(welt.Tk, "entwicklung", "tk", koerper.LiesAsync, default), Is.EqualTo(new Rechtergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await setzen.AusfuehrenAsync(welt.Jb, "entwicklung", "fr", koerper.LiesAsync, default), Is.EqualTo(new Rechtergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await setzen.AusfuehrenAsync(welt.Fr, "entwicklung", "fr", koerper.LiesAsync, default), Is.EqualTo(new Rechtergebnis.BoardUnbekannt()));
        Assert.That(await setzen.AusfuehrenAsync(welt.Xa, "entwicklung", "fr", koerper.LiesAsync, default), Is.EqualTo(new Rechtergebnis.BoardUnbekannt()));
        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "board-gibt-es-nicht", "fr", koerper.LiesAsync, default), Is.EqualTo(new Rechtergebnis.BoardUnbekannt()));
        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "Entwicklung", "fr", koerper.LiesAsync, default), Is.EqualTo(new Rechtergebnis.BoardUnbekannt()));

        Assert.That(koerper.Lesungen, Is.Zero);
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(await setzen.AusfuehrenAsync(welt.Xa, "marketing", "fr", koerper.LiesAsync, default), Is.TypeOf<Rechtergebnis.RechtGesetzt>(),
            "Positivkontrolle: xa verwaltet Marketing");
        Assert.That(koerper.Lesungen, Is.EqualTo(1));
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("jb=1,mi=3,tk=2"), "Entwicklung bleibt unberührt");
        Assert.That(await welt.RechteAsync(marketing), Is.EqualTo("fr=3,xa=3"));
    }

    [Test]
    public async Task Wenn_mi_tk_vergibt_aendert_und_entzieht_dann_verweisen_die_drei_Ereignisse_per_Benutzer_Id_und_nie_per_Kuerzel()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("bearbeiten"), default);
        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("eingeladen"), default);
        await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default);

        var ereignisse = await welt.RechtereignisseAsync(board);
        Assert.That(ereignisse.Select(e => e.Art), Is.EqualTo(new[] { "recht.gewaehrt", "recht.geaendert", "recht.entzogen" }));
        Assert.That(ereignisse.Select(e => (e.AlterWert, e.NeuerWert)), Is.EqualTo(new[]
        {
            ((string?)null, (string?)Wert(welt.Tk, "bearbeiten")),
            (Wert(welt.Tk, "bearbeiten"), Wert(welt.Tk, "eingeladen")),
            (Wert(welt.Tk, "eingeladen"), (string?)null)
        }));
        var texte = string.Concat(ereignisse.Select(e => $"{e.AlterWert}{e.NeuerWert}"));
        Assert.That(texte, Does.Not.Contain("kuerzel").And.Not.Contain("\"tk\"").And.Not.Contain(Rechtewelt.MarkeAnmeldename).And.Not.Contain("\"tom\""));
    }

    [Test]
    public async Task Wenn_der_Koerper_eines_Aufrufs_haengt_dann_sind_Vergabe_und_Entzug_anderer_Aufrufe_trotzdem_fertig()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var freigabe = new TaskCompletionSource<Rohkoerper>(TaskCreationOptions.RunContinuationsAsynchronously);
        var haengt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", _ =>
        {
            haengt.SetResult();
            return freigabe.Task;
        }, default);
        try
        {
            await haengt.Task.WaitAsync(TimeSpan.FromSeconds(10));

            var vergabe = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("eingeladen"), default).WaitAsync(TimeSpan.FromSeconds(5));
            var entzug = await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(vergabe, Is.TypeOf<Rechtergebnis.RechtGesetzt>(), "die Board-Sperre ist frei, solange der erste Körper noch nicht da ist");
            Assert.That(entzug, Is.TypeOf<Entzugsergebnis.Entzogen>());
            Assert.That(erster.IsCompleted, Is.False, "Gegenprobe: der erste Aufruf hängt wirklich noch am Körper");
        }
        finally
        {
            freigabe.SetResult(new Rohkoerper.KoerperGelesen(System.Text.Encoding.UTF8.GetBytes("""{"stufe":"eingeladen"}""")));
        }

        Assert.That(await erster.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("jb=1,mi=3"));
    }

    [Test]
    public async Task Wenn_das_Schreiben_des_Ereignisses_scheitert_dann_bleiben_weder_Zeile_noch_Ereignis_noch_Meldung()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var scheitert = new RechtSetzen(welt.Verbindung, welt.Uhr, verteiler, NachDemSchreiben(() => throw new TimeoutException("Haken")));
        var vorher = await welt.ZustandAsync();

        Assert.ThrowsAsync<TimeoutException>(() => scheitert.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default));
        Assert.ThrowsAsync<TimeoutException>(() => scheitert.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("eingeladen"), default));

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(verteiler.Meldungen, Is.Empty);
        var ohneHaken = new RechtSetzen(welt.Verbindung, welt.Uhr, verteiler);
        Assert.That(await ohneHaken.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default), Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(1), "Positivkontrolle: ohne Haken entstehen Zeile, Ereignis und Meldung");
        Assert.That(await welt.RechtereignisseAsync(board), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_zwischen_Vorpruefung_und_Sperre_herabgestuft_wird_dann_schreibt_ihre_Aktion_nichts()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
        var abStuftMiHerab = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), NachDerVorpruefung(async () =>
            await abStuftMiHerab.AusfuehrenAsync(welt.Ab, "entwicklung", "mi", Koerper("bearbeiten"), default)));

        var ergebnis = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "fr", Koerper("administrator"), default);

        Assert.That(ergebnis, Is.EqualTo(new Rechtergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("ab=3,mi=2"));
        Assert.That((await welt.RechtereignisseAsync(board)).Select(e => e.Art), Is.EqualTo(new[] { "recht.geaendert" }));
        Assert.That(await abStuftMiHerab.AusfuehrenAsync(welt.Ab, "entwicklung", "fr", Koerper("administrator"), default),
            Is.TypeOf<Rechtergebnis.RechtGesetzt>(), "Positivkontrolle: ohne Haken gelingt dieselbe Vergabe");
    }

    [Test]
    public async Task Wenn_die_einzige_Administratorin_sich_herabstuft_dann_bleibt_sie_auch_gegen_den_Superadmin()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var vorher = await welt.ZustandAsync();

        foreach (var (aufrufer, stufe) in new[] { (welt.Mi, "bearbeiten"), (welt.Mi, "eingeladen"), (welt.Sa, "bearbeiten") })
        {
            Assert.That(await setzen.AusfuehrenAsync(aufrufer, "entwicklung", "mi", Koerper(stufe), default),
                Is.EqualTo(new Rechtergebnis.LetzterAdministrator(board.Id)), $"{aufrufer.Kuerzel} {stufe}");
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("administrator"), default), Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "mi", Koerper("bearbeiten"), default), Is.TypeOf<Rechtergebnis.RechtGesetzt>(),
            "mit zweitem Administrator gelingt dasselbe");
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("mi=2,tk=3"));
    }

    [Test]
    public async Task Wenn_der_Superadmin_auf_einem_Board_ohne_Zeilen_einen_Administrator_benennt_dann_bekommt_er_selbst_nie_eine_Zeile()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Sa, "Verwaltung");
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung));
        Assert.That(await welt.RechteAsync(board), Is.Empty);

        Assert.That(await setzen.AusfuehrenAsync(welt.Sa, "verwaltung", "mi", Koerper("administrator"), default), Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await setzen.AusfuehrenAsync(welt.Sa, "verwaltung", "mi", Koerper("bearbeiten"), default),
            Is.EqualTo(new Rechtergebnis.LetzterAdministrator(board.Id)));

        Assert.That(await welt.RechteAsync(board), Is.EqualTo("mi=3"));
        var ereignis = (await welt.RechtereignisseAsync(board)).Single();
        Assert.That((ereignis.BenutzerId, ereignis.PersonId), Is.EqualTo((welt.Sa.Id, welt.Sa.EigenePersonId)), "der Superadmin steht als Handelnder");
    }

    [Test]
    public async Task Wenn_zwei_Administratoren_sich_gleichzeitig_herabstufen_dann_bleibt_in_zwanzig_Laeufen_immer_einer()
    {
        for (var lauf = 0; lauf < 20; lauf++)
        {
            await using var welt = await Rechtewelt.AnlegenAsync();
            var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
            await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
            var treffpunkt = new Treffpunkt(2);
            var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), NachDerVorpruefung(treffpunkt.AnkommenAsync));

            var ergebnisse = await Task.WhenAll(
                setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "mi", Koerper("bearbeiten"), default),
                setzen.AusfuehrenAsync(welt.Ab, "entwicklung", "ab", Koerper("bearbeiten"), default));

            Assert.That(ergebnisse.Count(e => e is Rechtergebnis.RechtGesetzt), Is.EqualTo(1), $"Lauf {lauf}");
            Assert.That(ergebnisse.Count(e => e is Rechtergebnis.LetzterAdministrator), Is.EqualTo(1), $"Lauf {lauf}");
            Assert.That(await welt.AdministratorenAsync(board), Is.EqualTo(1), $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Wenn_zwei_Administratoren_sich_nacheinander_herabstufen_dann_scheitert_der_zweite()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        Assert.That(await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "mi", Koerper("bearbeiten"), default), Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await setzen.AusfuehrenAsync(welt.Ab, "entwicklung", "ab", Koerper("bearbeiten"), default),
            Is.EqualTo(new Rechtergebnis.LetzterAdministrator(board.Id)));
        Assert.That(await welt.AdministratorenAsync(board), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_dieselbe_Vergabe_zwanzigmal_gleichzeitig_kommt_dann_gibt_es_eine_Zeile_und_ein_Ereignis()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var ergebnisse = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("bearbeiten"), default)));

        Assert.That(ergebnisse, Is.All.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(ergebnisse.Count(e => ((Rechtergebnis.RechtGesetzt)e).WurdeGeaendert), Is.EqualTo(1));
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("jb=2,mi=3"));
        Assert.That(await welt.RechtereignisseAsync(board), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwei_Ziele_je_zwanzigmal_gleichzeitig_wechseln_dann_gelingt_jede_Aktion_ohne_Verklemmung()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var stufen = new[] { "eingeladen", "bearbeiten" };
        var aufrufer = new[] { welt.Mi, welt.Mi, welt.Ab, welt.Ab };
        var ziele = new[] { "jb", "tk" };

        var aufrufe = Enumerable.Range(0, 40).Select(nummer => setzen.AusfuehrenAsync(
            aufrufer[nummer % 4], "entwicklung", ziele[nummer % 2], Koerper(stufen[nummer / 2 % 2]), default));
        var ergebnisse = await Task.WhenAll(aufrufe);

        Assert.That(ergebnisse, Is.All.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await welt.AdministratorenAsync(board), Is.EqualTo(2));
    }
}
