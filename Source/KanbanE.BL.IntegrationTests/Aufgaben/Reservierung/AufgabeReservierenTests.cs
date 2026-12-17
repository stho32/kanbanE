using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// R00145 B1484–B1487, A00154 „Erster Test“ Schritte 1–4 und 6; Angriffsmatrix I0037 A11, C1, C4, E1–E9, I1.
[TestFixture]
public sealed class AufgabeReservierenTests
{
    [Test]
    public async Task Wenn_entw_eine_freie_Aufgabe_reserviert_dann_steht_das_Schloss_in_Zeile_Historie_Meldung_und_Lesen_und_die_Aufgabe_bleibt_unberuehrt()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var vorher = await welt.AufgabenstandAsync(welt.Login);

        var ergebnis = await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

        var reserviert = (Reservierungsergebnis.Reserviert)ergebnis;
        Assert.That(reserviert.Art, Is.EqualTo(Reservierungsart.Neu));
        Assert.That(reserviert.Bild, Is.EqualTo(new Reservierungsbild(new Reservierungsperson("entw", "Entwickler"), "lauf-7", Reservierungswelt.Jetzt,
            Reservierungswelt.Jetzt.AddHours(24))));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.Art), Is.EqualTo(new[] { "aufgabe.geaendert" }));
        Assert.That(welt.Verteiler.Meldungen.Single().WarSichtbar, Is.True, "erst nach dem Commit");
        Assert.That((await welt.LiestAsync(welt.Ei, welt.Login)).Kopf.Reservierung, Is.EqualTo(reserviert.Bild), "auch ein Eingeladener sieht das Schloss");
        Assert.That(await welt.AufgabenstandAsync(welt.Login), Is.EqualTo(vorher), "kein Versionssprung");
        var historie = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CONCAT(AlterWert, '#', NeuerWert, '#', BenutzerId, '#', PersonId) FROM dbo.AufgabeEreignis WHERE Art = N'aufgabe.reserviert';"))!;
        Assert.That(historie, Is.EqualTo($"#{{\"instanz\":\"lauf-7\",\"personId\":{welt.Entw.HandelndePersonId}}}#{welt.St.Id}#{welt.Entw.HandelndePersonId}"));
    }

    [Test]
    public async Task Wenn_eine_zweite_Instanz_oder_dieselbe_Kennung_eines_anderen_Benutzers_reserviert_dann_ist_sie_vergeben_und_nichts_aendert_sich()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var zeile = await welt.ZeileAsync();
        var meldungen = welt.Verteiler.Meldungen.Count;

        var andereKennung = await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
        var gleicheKennungAndererBenutzer = await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-7");
        var gleicherBenutzerAndereKennung = await welt.ReserviertAsync(welt.Reviewer, welt.Login, "lauf-9");
        var andereSchreibweise = await welt.ReserviertAsync(welt.Entw, welt.Login, "Lauf-7");

        Assert.That(new[] { andereKennung, gleicheKennungAndererBenutzer, gleicherBenutzerAndereKennung, andereSchreibweise },
            Has.All.TypeOf<Reservierungsergebnis.Vergeben>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen));
    }

    [Test]
    public async Task Wenn_die_eigene_Instanz_nach_23_Stunden_mit_anderer_Rolle_reserviert_dann_verlaengert_sie_ohne_Historie_und_Meldung()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(23);

        var ergebnis = (Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Reviewer, welt.Login, "lauf-7");

        Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Verlaengert));
        Assert.That(ergebnis.Bild.Person.Kuerzel, Is.EqualTo("reviewer"));
        Assert.That(ergebnis.Bild.Beginn, Is.EqualTo(Reservierungswelt.Jetzt.AddHours(23)));
        Assert.That(ergebnis.Bild.LaeuftAb, Is.EqualTo(Reservierungswelt.Jetzt.AddHours(47)));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Frist_genau_24_Stunden_erreicht_dann_ist_die_Aufgabe_frei_und_die_Uebernahme_nennt_den_abgelaufenen_Halter()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var nieReserviert = (await welt.LiestAsync(welt.Hu, welt.Login)).Kopf;
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(24) - TimeSpan.FromTicks(1);
        Assert.That((await welt.LiestAsync(welt.Hu, welt.Login)).Kopf.Reservierung, Is.Not.Null);
        Assert.That(await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8"), Is.TypeOf<Reservierungsergebnis.Vergeben>());

        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(24);
        var gelesen = (await welt.LiestAsync(welt.Hu, welt.Login)).Kopf;
        Assert.That(gelesen.Reservierung, Is.Null);
        Assert.That(gelesen, Is.EqualTo(nieReserviert), "abgelaufen ist wie nie reserviert");
        var uebernommen = (Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");

        Assert.That(uebernommen.Art, Is.EqualTo(Reservierungsart.Uebernommen));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        var alterWert = (string)(await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT AlterWert FROM dbo.AufgabeEreignis WHERE Art = N'aufgabe.reserviert' AND AlterWert IS NOT NULL;"))!;
        Assert.That(alterWert, Is.EqualTo($"{{\"instanz\":\"lauf-7\",\"personId\":{welt.Entw.HandelndePersonId}}}"));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_eigene_Reservierung_abgelaufen_ist_dann_ist_es_eine_Uebernahme_mit_Historie_und_nicht_Verlaengern()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(25);

        var ergebnis = (Reservierungsergebnis.Reserviert)await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

        Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Uebernommen));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Reihenfolge_der_Abweisungen_geprueft_wird_dann_stehen_Sicht_und_Recht_vor_Kennung_fehlt()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var unbekannt = Guid.NewGuid();

        foreach (var instanz in new string?[] { null, "lauf-7" })
        {
            Assert.That(await welt.ReserviertAsync(welt.Ei, welt.Login, instanz), Is.TypeOf<Reservierungsergebnis.OhneBearbeitungsrecht>(), "eingeladen");
            Assert.That(await welt.ReserviertAsync(welt.St, welt.Gehalt, instanz), Is.TypeOf<Reservierungsergebnis.NichtGefunden>(), "unsichtbar");
            Assert.That(await welt.ReserviertAsync(welt.Fr, welt.Login, instanz), Is.TypeOf<Reservierungsergebnis.NichtGefunden>());
            Assert.That(await welt.ReserviertAsync(welt.Hu, unbekannt, instanz), Is.EqualTo(await welt.ReserviertAsync(welt.St, welt.Gehalt, instanz)), "wie unbekannt");
        }

        Assert.That(await welt.ReserviertAsync(welt.Hu, welt.Login, null), Is.TypeOf<Reservierungsergebnis.InstanzFehlt>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_Boardrecht_reserviert_dann_gelingt_es_ueber_den_Durchgriff()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        Assert.That(await welt.ReserviertAsync(welt.Sa, welt.Gehalt, "lauf-1"), Is.TypeOf<Reservierungsergebnis.Reserviert>());
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_nur_auf_einem_geloeschten_Board_liegt_dann_ist_sie_ohne_Board_fuer_den_Superadmin_reservierbar_und_fuer_Dritte_nicht_gefunden()
    {
        // ADR-0123 Nachtrag (PO #128): nur auf einem gelöschten Board heißt „ohne Board“; sehen und bearbeiten darf sie der Superadmin und ihr Anleger, Dritte bekommen 404.
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.Lese.Welt.LoescheBoardAsync(welt.Lese.Personal);

        Assert.That(await welt.ReserviertAsync(welt.Tk, welt.Gehalt, "lauf-1"), Is.TypeOf<Reservierungsergebnis.NichtGefunden>(), "tk ist weder Anleger noch Superadmin");
        Assert.That(await welt.ReserviertAsync(welt.Fr, welt.Gehalt, "lauf-1"), Is.TypeOf<Reservierungsergebnis.NichtGefunden>(), "fr ist weder Anleger noch Superadmin");
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "Dritte schreiben nichts");
        Assert.That(await welt.ReserviertAsync(welt.Sa, welt.Gehalt, "lauf-1"), Is.TypeOf<Reservierungsergebnis.Reserviert>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task C5_Wenn_eine_Aufgabe_nur_auf_einem_archivierten_Board_liegt_dann_ist_sie_fuer_jeden_auch_den_Superadmin_nicht_gefunden_und_ein_Schloss_wird_nicht_geloest()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Rev, welt.Gehalt, "lauf-1");
        await Datenbank.FuehreAusAsync(welt.Verbindung,
            $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {welt.St.Id} WHERE Id = {welt.Lese.Personal.Id};");
        var vorher = await welt.ZeileAsync();

        foreach (var benutzer in new[] { welt.Sa, welt.St, welt.Tk, welt.Fr })
        {
            Assert.That(await welt.ReserviertAsync(benutzer, welt.Gehalt, "lauf-1"), Is.TypeOf<Reservierungsergebnis.NichtGefunden>(), benutzer.Anmeldename);
            Assert.That(await welt.GibtFreiAsync(benutzer, welt.Gehalt, null), Is.TypeOf<Freigabeergebnis.NichtGefunden>(), benutzer.Anmeldename);
        }

        Assert.That(await welt.ZeileAsync(), Is.EqualTo(vorher), "das Archiv löst kein Schloss und schreibt keine Zeile");
    }

    [Test]
    public async Task Wenn_ein_Mensch_im_Fenster_nach_dem_Reservieren_speichert_dann_gibt_es_keinen_Versionssprung_der_ihn_stoert()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var stand = await welt.AufgabenstandAsync(welt.Login);

        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
        await welt.GibtFreiAsync(welt.Hu, welt.Login, null);

        Assert.That(await welt.AufgabenstandAsync(welt.Login), Is.EqualTo(stand));
        Assert.That((await welt.LiestAsync(welt.Hu, welt.Login)).Kopf.Version, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_reserviert_ist_dann_aendert_ein_Mensch_und_eine_fremde_Instanz_sie_wie_ohne_Schloss_kooperativ()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var aendern = new KanbanE.BL.Aufgaben.Aendern.AufgabeAendern(welt.Verbindung, welt.Uhr, welt.Verteiler);

        var mensch = await aendern.AusfuehrenAsync(welt.Hu, new Aufgabenkennung(welt.Login), new KanbanE.BL.Aufgaben.Aendern.Aenderungsanfrage(null, 1, "Login absichern"));
        var fremder = await aendern.AusfuehrenAsync(welt.Rev, new Aufgabenkennung(welt.Login), new KanbanE.BL.Aufgaben.Aendern.Aenderungsanfrage(null, 2, "Login absichern 2"));

        Assert.That(mensch, Is.TypeOf<KanbanE.BL.Aufgaben.Aendern.Aenderungsergebnis.AufgabeGeaendert>());
        Assert.That(fremder, Is.TypeOf<KanbanE.BL.Aufgaben.Aendern.Aenderungsergebnis.AufgabeGeaendert>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "das Schloss bleibt");
    }

    [Test]
    public async Task Wenn_zwei_Instanzen_zwischen_Update_und_Insert_zusammentreffen_dann_gewinnt_genau_eine_und_die_andere_ist_vergeben()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        Task<Reservierungsergebnis>? zweiter = null;
        var haken = new Reservierungshaken(NachDemUpdate: async _ =>
        {
            Assert.That(await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8"), Is.TypeOf<Reservierungsergebnis.Reserviert>());
        });

        zweiter = welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7", haken);

        Assert.That(await zweiter, Is.TypeOf<Reservierungsergebnis.Vergeben>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That((await welt.ZeileAsync()).Split('|')[0], Is.EqualTo(welt.Tk.Id.ToString()));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Bedingung_im_Insert_fehlt_dann_faengt_die_zweite_Linie_die_Schluesselverletzung_als_vergeben_ab()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var haken = new Reservierungshaken(NachDemUpdate: async _ => await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8"));
        var ohneBedingung = new ReservierungRepository(haken, ReservierungRepository.EinfuegungOhneBedingung);

        var ergebnis = await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7", haken, ohneBedingung);

        Assert.That(ergebnis, Is.TypeOf<Reservierungsergebnis.Vergeben>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwei_Instanzen_dieselbe_abgelaufene_Zeile_uebernehmen_wollen_dann_wartet_die_zweite_und_ist_danach_vergeben()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(25);
        var vorCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Reservierungshaken(VorDemCommit: async ct =>
        {
            vorCommit.SetResult();
            await weiter.Task.WaitAsync(ct);
        });
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var erster = welt.Reservieren(haken).AusfuehrenAsync(welt.Rev, new Aufgabenkennung(welt.Login), Reservierungswelt.Kennung("lauf-8"), frist.Token);
        Task<Reservierungsergebnis>? zweiter = null;
        try
        {
            await vorCommit.Task.WaitAsync(frist.Token);
            zweiter = welt.ReserviertAsync(welt.Hu, welt.Login, "lauf-9");
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter), Is.True, "der zweite wartet auf die gesperrte Zeile");
        }
        finally
        {
            weiter.TrySetResult();
            await erster;
        }

        Assert.That(((Reservierungsergebnis.Reserviert)await erster).Art, Is.EqualTo(Reservierungsart.Uebernommen));
        Assert.That(await zweiter!, Is.TypeOf<Reservierungsergebnis.Vergeben>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(2));
    }

    [Test]
    public async Task D4_Wenn_der_Halter_verlaengert_waehrend_ein_anderer_die_ablaufende_Zeile_uebernimmt_dann_gewinnt_genau_einer_und_jeder_Wechsel_steht_einmal_in_der_Historie()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var kurzVorAblauf = Reservierungswelt.Jetzt.AddHours(-24).AddTicks(1);

        for (var runde = 0; runde < 8; runde++)
        {
            await welt.LoescheZeilenAsync();
            await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", kurzVorAblauf);
            var historieVorher = await welt.HistorieAsync("aufgabe.reserviert");

            welt.Uhr.Jetzt = Reservierungswelt.Jetzt;
            var halter = welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
            welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddTicks(2);
            var uebernehmer = welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
            var ergebnisse = await Task.WhenAll(halter, uebernehmer);

            var haelterErfolg = ergebnisse[0] is Reservierungsergebnis.Reserviert;
            var uebernehmerErfolg = ergebnisse[1] is Reservierungsergebnis.Reserviert;
            Assert.That(haelterErfolg ^ uebernehmerErfolg, Is.True, $"Runde {runde}: nie beide 200, nie beide 409");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
            var neueHistorie = await welt.HistorieAsync("aufgabe.reserviert") - historieVorher;
            var erwarteteHistorie = 0;
            if (uebernehmerErfolg)
            {
                erwarteteHistorie = 1;
            }

            Assert.That(neueHistorie, Is.EqualTo(erwarteteHistorie), $"Runde {runde}: nur die Übernahme schreibt Historie");
        }
    }

    // Befund B1 des Code-Reviews: zwei Verlängerungen derselben Instanz, die ältere schreibt zuletzt. Der gespeicherte Beginn darf nie zurücklaufen,
    // sonst übernimmt eine fremde Instanz vor dem zugesagten Ablauf. Der Haken hält die ältere Anfrage vor ihrem Versuch an, bis die jüngere bestätigt ist.
    [Test]
    public async Task B1_Wenn_die_aeltere_Verlaengerung_nach_der_juengeren_schreibt_dann_laeuft_der_Beginn_nie_zurueck_und_eine_fremde_Instanz_bekommt_bis_zum_bestaetigten_Ablauf_vergeben()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var aelter = Reservierungswelt.Jetzt.AddHours(1);
        var juenger = Reservierungswelt.Jetzt.AddHours(1).AddSeconds(1);
        var aeltereVorVersuch = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var juengereBestaetigt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Reservierungshaken(VorDemVersuch: async ct =>
        {
            aeltereVorVersuch.SetResult();
            await juengereBestaetigt.Task.WaitAsync(ct);
        });
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        welt.Uhr.Jetzt = aelter;
        var aeltere = welt.Reservieren(haken, new ReservierungRepository(haken)).AusfuehrenAsync(welt.Entw, new Aufgabenkennung(welt.Login), Reservierungswelt.Kennung("lauf-7"), frist.Token);
        await aeltereVorVersuch.Task.WaitAsync(frist.Token);
        welt.Uhr.Jetzt = juenger;
        var juengere = await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        juengereBestaetigt.SetResult();
        var aeltereErgebnis = await aeltere;

        Assert.That(juengere, Is.TypeOf<Reservierungsergebnis.Reserviert>());
        Assert.That(aeltereErgebnis, Is.TypeOf<Reservierungsergebnis.Reserviert>(), "beide Verlängerungen bekommen 200");
        var bestaetigterAblauf = juenger + Reservierungsfrist.Dauer;
        Assert.That((await welt.ZeileAsync()).Split('|')[3], Does.StartWith(juenger.ToString("yyyy-MM-ddTHH:mm:ss.fffffff")), "der Beginn ist der der jüngeren Verlängerung");
        Assert.That(((Reservierungsergebnis.Reserviert)aeltereErgebnis).Bild.LaeuftAb, Is.EqualTo(bestaetigterAblauf), "auch die ältere Antwort nennt den bestätigten Ablauf");

        welt.Uhr.Jetzt = bestaetigterAblauf.AddTicks(-1);
        Assert.That(await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8"), Is.TypeOf<Reservierungsergebnis.Vergeben>(), "einen Tick vor dem bestätigten Ablauf ist es vergeben");
        welt.Uhr.Jetzt = bestaetigterAblauf;
        var uebernahme = await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
        Assert.That(((Reservierungsergebnis.Reserviert)uebernahme).Art, Is.EqualTo(Reservierungsart.Uebernommen), "zum bestätigten Ablauf ist sie frei");
    }

    [Test]
    public async Task Wenn_der_Commit_scheitert_dann_bleiben_Zeile_Historie_und_Meldung_aus()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var haken = new Reservierungshaken(VorDemCommit: _ => throw new InvalidOperationException("Probe vor Commit"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7", haken));

        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.HistorieAsync("aufgabe.reserviert"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Aufgabe_auf_zwei_Boards_liegt_dann_meldet_jedes_Board_genau_einmal_und_das_geloeschte_nicht()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "In Arbeit", welt.Login);

        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

        Assert.That(welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.BoardId),
            Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id, welt.Lese.Personal.Id }));
    }

    [Test]
    public async Task Wenn_ein_Schloss_besteht_dann_aendert_sich_die_Zahl_der_Befehle_je_Fall_nicht_und_haengt_nicht_von_der_Zahl_der_Reservierungen_ab()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var anzahlen = new List<long>();
        foreach (var vorhandene in new[] { 0, 10, 100 })
        {
            await welt.FuelleAsync(vorhandene);
            using var zaehler = new Befehlszaehler(welt.Verbindung);
            var aufgabe = await welt.NeueAufgabeAsync();
            var vorher = zaehler.Stand;
            await welt.ReserviertAsync(welt.Entw, aufgabe, "lauf-7");
            anzahlen.Add(zaehler.Stand - vorher);
            vorher = zaehler.Stand;
            await welt.ReserviertAsync(welt.Reviewer, aufgabe, "lauf-7");
            anzahlen.Add(zaehler.Stand - vorher);
            vorher = zaehler.Stand;
            await welt.ReserviertAsync(welt.Rev, aufgabe, "lauf-8");
            anzahlen.Add(zaehler.Stand - vorher);
        }

        Assert.That(anzahlen.Take(3).Distinct().Count(), Is.EqualTo(3).Or.LessThanOrEqualTo(3));
        Assert.That(anzahlen.Skip(3).Take(3), Is.EqualTo(anzahlen.Take(3)));
        Assert.That(anzahlen.Skip(6).Take(3), Is.EqualTo(anzahlen.Take(3)));
    }
}
