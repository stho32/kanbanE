using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

[TestFixture]
public sealed class SpaltenAnlegenUmbenennenTests
{
    // R00117 F0078, erster Test: „Prüfung“ mit 2 Karten und 2 Wechseln wird zu „Review“ — dieselbe Id, nichts anderes geändert.
    [Test]
    public async Task Wenn_Mi_Pruefung_in_Review_umbenennt_dann_bleiben_Id_Plaetze_Wechsel_und_Ereignisse_unveraendert_und_es_gibt_ein_Ereignis_und_einen_Weckruf()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var pruefung = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Prüfung", 1)).SpalteId;
        await GegebenZweiKartenUndZweiWechselAsync(welt, pruefung);
        var historieVorher = await welt.ZeilenAsync("dbo.Spaltenwechsel");
        var plaetzeVorher = await PlaetzeAsync(welt);
        var wechselVorher = await WechselAsync(welt);
        var ereignisseVorher = await EreignisseAsync(welt);
        welt.Verteiler.Meldungen.Clear();
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddMinutes(5);

        var ergebnis = await welt.BenenneUmAsync(pruefung, "Review");

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.Umbenannt(welt.Board.Id, pruefung, "Review")));
        Assert.That(await welt.IdAsync("Review"), Is.EqualTo(pruefung), "dieselbe Id");
        Assert.That(await welt.ZeilenAsync("dbo.Spaltenwechsel"), Is.EqualTo(historieVorher));
        Assert.That(await PlaetzeAsync(welt), Is.EqualTo(plaetzeVorher), "die Plätze sind zeilengleich");
        Assert.That(await WechselAsync(welt), Is.EqualTo(wechselVorher), "die Wechsel sind zeilengleich");
        Assert.That(await EreignisseAsync(welt), Does.StartWith(ereignisseVorher), "frühere Ereignisse bleiben, ein neues kommt dazu");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(s.Name, N'|')
              FROM dbo.Spaltenwechsel w
              JOIN dbo.Spalte s ON s.Id = w.NachSpalteId
             WHERE w.NachSpalteId = {pruefung};
            """), Is.EqualTo("Review|Review"), "beide Wechsel nennen beim Lesen Review");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE SpalteId = {pruefung};"), Is.EqualTo(2));
        var werte = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT CONCAT(AlterWert, '|', NeuerWert)
              FROM dbo.BoardEreignis
             WHERE Art = 'spalte.umbenannt';
            """))!;
        var teile = werte.Split('|');
        using var alt = System.Text.Json.JsonDocument.Parse(teile[0]);
        using var neu = System.Text.Json.JsonDocument.Parse(teile[1]);
        Assert.That(alt.RootElement.GetProperty("spalteId").GetInt32(), Is.EqualTo(pruefung));
        Assert.That(alt.RootElement.GetProperty("name").GetString(), Is.EqualTo("Pr\u00fcfung"));
        Assert.That(neu.RootElement.GetProperty("spalteId").GetInt32(), Is.EqualTo(pruefung));
        Assert.That(neu.RootElement.GetProperty("name").GetString(), Is.EqualTo("Review"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'spalte.umbenannt';"), Is.EqualTo(1));
        var weckruf = welt.Verteiler.Meldungen.Single();
        Assert.That(weckruf.WarSichtbar, Is.True, "der Weckruf kommt erst nach dem Commit");
        Assert.That(weckruf.Ereignis.Art, Is.EqualTo("spalte.umbenannt"));
        var rahmen = Strommeldung.Bilde(weckruf.Ereignis, "entwicklung")!;
        Assert.That(rahmen, Does.Not.Contain("Review").And.Not.Contain("Prüfung"));
        Assert.That(rahmen, Does.Contain($"\"spalte\":{pruefung}"));
    }

    [Test]
    public async Task Wenn_der_Name_gleich_bleibt_dann_gibt_es_kein_Ereignis_und_keinen_Weckruf_und_eine_neue_Schreibweise_aendert_ihn()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var review = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Review")).SpalteId;
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spaltenvorher = await welt.SpaltenzeilenAsync();

        var gleich = await welt.BenenneUmAsync(review, "  Review ");

        Assert.That(gleich, Is.EqualTo(new Spaltenergebnis.NameUnveraendert(review, "Review")));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spaltenvorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);

        var kleinGeschrieben = await welt.BenenneUmAsync(review, "review");

        Assert.That(kleinGeschrieben, Is.EqualTo(new Spaltenergebnis.Umbenannt(welt.Board.Id, review, "review")));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt|review"));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Blockiert_angelegt_wird_dann_steht_sie_am_Ende_ist_Abschlussspalte_und_es_gibt_ein_Ereignis()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.LegeAnAsync("Blockiert");

        var angelegt = (Spaltenergebnis.Angelegt)ergebnis;
        Assert.That(angelegt.Index, Is.EqualTo(3));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt|Blockiert"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3,4"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT NeuerWert
              FROM dbo.BoardEreignis
             WHERE Art = 'spalte.angelegt';
            """), Is.EqualTo($"{{\"spalteId\":{angelegt.SpalteId},\"name\":\"Blockiert\",\"stelle\":3}}"));
        Assert.That(welt.Verteiler.Meldungen.Single().Ereignis.SpalteId, Is.EqualTo(angelegt.SpalteId));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT AngelegtVonBenutzerId
              FROM dbo.Spalte
             WHERE Id = {angelegt.SpalteId};
            """), Is.EqualTo(welt.Welt.Mi.Id));
    }

    [Test]
    public async Task Wenn_ein_Name_unter_den_aktiven_schon_vergeben_ist_dann_gilt_der_Vergleich_in_C_und_entfernte_Namen_sind_frei()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await welt.LegeAnAsync("Review");
        var qa = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("QA")).SpalteId;
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {qa};");
        await welt.LegeAnAsync("Straße");
        await welt.LegeAnAsync("Café");
        var vorher = await welt.ZeilenallerTabellenAsync();

        Assert.That(await welt.LegeAnAsync("review"), Is.EqualTo(new Spaltenergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(await welt.LegeAnAsync("STRAßE"), Is.EqualTo(new Spaltenergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(await welt.LegeAnAsync("Café"), Is.EqualTo(new Spaltenergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(await welt.BenenneUmAsync(await welt.IdAsync("Erledigt"), "REVIEW"), Is.EqualTo(new Spaltenergebnis.NameVergeben(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");

        Assert.That(await welt.LegeAnAsync("qa"), Is.TypeOf<Spaltenergebnis.Angelegt>(), "der Name der entfernten Spalte ist frei");
        Assert.That(await welt.LegeAnAsync("STRASSE"), Is.TypeOf<Spaltenergebnis.Angelegt>(), "ß und SS bleiben verschieden");
        Assert.That(await welt.LegeAnAsync("Prüfung"), Is.TypeOf<Spaltenergebnis.Angelegt>());
        Assert.That(await welt.LegeAnAsync("Prufung"), Is.TypeOf<Spaltenergebnis.Angelegt>(), "keine akzentunempfindliche Kollation");
    }

    [Test]
    public async Task Wenn_50_aktive_Spalten_da_sind_dann_ist_die_51_abgewiesen_und_entfernte_zaehlen_nicht()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        for (var nummer = 4; nummer <= 49; nummer++)
        {
            await welt.LegeAnAsync($"Spalte {nummer}");
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId, EntferntAm)
                 VALUES ({welt.Board.Id}, N'alt 1', 1, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET()),
                        ({welt.Board.Id}, N'alt 2', 2, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET()),
                        ({welt.Board.Id}, N'alt 3', 3, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET());
            """);
        Assert.That(await welt.PositionenAsync(), Is.EqualTo(string.Join(',', Enumerable.Range(1, 49))));

        Assert.That(await welt.LegeAnAsync("Fünfzigste"), Is.TypeOf<Spaltenergebnis.Angelegt>(), "49 aktive und 3 entfernte: die 50. gelingt");
        var vorher = await welt.ZeilenallerTabellenAsync();

        Assert.That(await welt.LegeAnAsync("Einundfünfzigste"), Is.EqualTo(new Spaltenergebnis.ZuViele(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Name_100_Zeichen_hat_dann_wird_er_gespeichert_und_sonst_mit_Grund_abgewiesen()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var hundertEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 100));
        var vorher = await welt.ZeilenallerTabellenAsync();

        Assert.That(await welt.LegeAnAsync(new string('x', 101)), Is.EqualTo(new Spaltenergebnis.NameAbgewiesen(welt.Board.Id, Spaltennamengrund.ZuLang)));
        Assert.That(await welt.LegeAnAsync("   "), Is.EqualTo(new Spaltenergebnis.NameAbgewiesen(welt.Board.Id, Spaltennamengrund.Leer)));
        Assert.That(await welt.LegeAnAsync("a\nb"), Is.EqualTo(new Spaltenergebnis.NameAbgewiesen(welt.Board.Id, Spaltennamengrund.Ungueltig)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));

        var angelegt = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync(hundertEmoji);
        Assert.That(angelegt.Name, Is.EqualTo(hundertEmoji));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Name FROM dbo.Spalte WHERE Id = {angelegt.SpalteId};"), Is.EqualTo(hundertEmoji));
        var getrimmt = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync(" Review ");
        Assert.That(getrimmt.Name, Is.EqualTo("Review"));
    }

    [Test]
    public async Task Wenn_zwei_Schreiber_gleichzeitig_QA_anlegen_dann_gelingt_einer_und_der_andere_ist_vergeben()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var ergebnisse = await Task.WhenAll(welt.LegeAnAsync("QA"), welt.LegeAnAsync("qa", benutzer: welt.Welt.Superadmin));

        Assert.That(ergebnisse.Count(e => e is Spaltenergebnis.Angelegt), Is.EqualTo(1));
        Assert.That(ergebnisse.Count(e => e is Spaltenergebnis.NameVergeben), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spalte WHERE Name = N'QA' AND EntferntAm IS NULL;"), Is.EqualTo(1));
    }

    [TestCase(Boardstufe.Eingeladen)]
    [TestCase(Boardstufe.Bearbeiten)]
    [TestCase(null)]
    public async Task Wenn_das_Administratorrecht_fehlt_dann_schreiben_weder_Sitzung_noch_Key_eine_Spalte(Boardstufe? stufe)
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var jb = welt.Welt.Jb;
        Spaltenzugriff zugriff = new Spaltenzugriff.BoardUnbekannt();
        Spaltenergebnis abweisung = new Spaltenergebnis.BoardUnbekannt();
        if (stufe.HasValue)
        {
            await welt.Welt.GewaehreAsync(welt.Board, jb, (byte)stufe.Value);
            zugriff = new Spaltenzugriff.KeinRecht(welt.Board.Id);
            abweisung = new Spaltenergebnis.KeinRecht(welt.Board.Id);
        }

        var erlaubt = await welt.ErlaubtAsync(welt.Welt.Mi);
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spalten = await welt.SpaltenzeilenAsync();
        foreach (var wer in new[] { jb, jb with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() } })
        {
            Assert.That(await welt.Zugang.PruefeAsync(wer, "entwicklung", default), Is.EqualTo(zugriff));
            Assert.That(await welt.Zugang.PruefeAsync(wer, "gibt-es-nicht", default), Is.TypeOf<Spaltenzugriff.BoardUnbekannt>());

            var ergebnis = await welt.Anlegen.AusfuehrenAsync(wer, erlaubt, "Neu", null, default);

            Assert.That(ergebnis, Is.EqualTo(abweisung));
            Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
            Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten));
            Assert.That(welt.Verteiler.Meldungen, Is.Empty);
        }
    }

    [Test]
    public async Task Wenn_mi_mit_eigenem_Key_einrichtet_dann_wirken_alle_vier_Spaltenhandlungen()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var key = welt.Welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        var board = welt.Board.Id;
        var vorher = await welt.FolgeAsync();
        var ereignisse = await welt.ZeilenAsync("dbo.BoardEreignis");
        Assert.That(await welt.Zugang.PruefeAsync(key, "entwicklung", default), Is.EqualTo(new Spaltenzugriff.Erlaubt(board)));
        Assert.That(await welt.Zugang.PruefeAsync(key, "gibt-es-nicht", default), Is.TypeOf<Spaltenzugriff.BoardUnbekannt>());
        Assert.That(await welt.Zugang.PruefeAsync(welt.Welt.Mi, "gibt-es-nicht", default), Is.TypeOf<Spaltenzugriff.BoardUnbekannt>());

        var angelegt = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Neu", benutzer: key);
        var id = angelegt.SpalteId;
        Assert.That(await welt.IdAsync("Neu"), Is.EqualTo(id));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo($"{vorher}|Neu"));

        Assert.That(await welt.BenenneUmAsync(id, "Review", key), Is.EqualTo(new Spaltenergebnis.Umbenannt(board, id, "Review")));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo($"{vorher}|Review"));

        Assert.That(await welt.OrdneAsync(id, 0, key), Is.EqualTo(new Spaltenergebnis.Geordnet(board, id, 0)));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo($"Review|{vorher}"));

        Assert.That(await welt.EntferneAsync(id, key), Is.EqualTo(new Spaltenergebnis.Entfernt(board, id)));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.ZeilenAsync("dbo.BoardEreignis"), Is.EqualTo(ereignisse + 4));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(4));
    }

    [Test]
    public async Task Wenn_ein_Agent_einrichten_will_dann_weisen_Zugang_und_alle_vier_Handlungen_ihn_vor_jeder_Abfrage_ab()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var key = welt.Welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        var agent = key with { Handelnde = new(7, "entw", "Entwicklung", Personenart.Agent) };
        var erlaubt = await welt.ErlaubtAsync(key);
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spalten = await welt.SpaltenzeilenAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var inArbeit = await welt.IdAsync("In Arbeit");
        var start = befehle.Stand;
        Assert.That(start, Is.EqualTo(1), "Kontrollabfrage");

        Assert.That(await welt.Zugang.PruefeAsync(agent, "entwicklung", default), Is.TypeOf<Spaltenzugriff.SitzungErforderlich>());
        Assert.That(await welt.Zugang.PruefeAsync(agent, "gibt-es-nicht", default), Is.TypeOf<Spaltenzugriff.SitzungErforderlich>());
        var ergebnisse = new[]
        {
            await welt.Anlegen.AusfuehrenAsync(agent, erlaubt, "Neu", null, default),
            await welt.Umbenennen.AusfuehrenAsync(agent, erlaubt, inArbeit, "Neu", default),
            await welt.Ordnen.AusfuehrenAsync(agent, erlaubt, inArbeit, 0, default),
            await welt.Entfernen.AusfuehrenAsync(agent, erlaubt, inArbeit, default)
        };

        Assert.That(ergebnisse, Is.All.TypeOf<Spaltenergebnis.SitzungErforderlich>());
        Assert.That(befehle.Stand, Is.EqualTo(start), "keine Abfrage auf dbo.Board");
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_eigenes_Recht_umbenennt_dann_gelingt_es()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var ergebnis = await welt.BenenneUmAsync(await welt.IdAsync("In Arbeit"), "Bau", welt.Welt.Superadmin);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Umbenannt>());
    }

    [Test]
    public async Task Wenn_das_Recht_zwischen_Vorpruefung_und_Sperre_entzogen_wird_dann_wird_unter_der_Sperre_abgewiesen()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 3);
        var zugriff = await welt.ErlaubtAsync(welt.Welt.Jb);
        var umbenennen = new SpalteUmbenennen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler,
            _ => Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.BoardRecht SET Stufe = 2 WHERE BenutzerId = {welt.Welt.Jb.Id};"));
        var vorher = await welt.ZeilenallerTabellenAsync();

        var ergebnis = await umbenennen.AusfuehrenAsync(welt.Welt.Jb, zugriff, await welt.IdAsync("Erledigt"), "Fertig", default);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.KeinRecht(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_dem_Benutzer_zwischen_Vorpruefung_und_Sperre_jedes_Recht_entzogen_wird_dann_ist_das_Board_fuer_ihn_unbekannt()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 3);
        var zugriff = await welt.ErlaubtAsync(welt.Welt.Jb);
        var umbenennen = new SpalteUmbenennen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, _ => welt.Welt.EntziehAsync(welt.Board, welt.Welt.Jb));
        var spaltenvorher = await welt.SpaltenzeilenAsync();

        var ergebnis = await umbenennen.AusfuehrenAsync(welt.Welt.Jb, zugriff, await welt.IdAsync("Erledigt"), "Fertig", default);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.BoardUnbekannt>(), "wer das Board nicht mehr sieht, erfährt nichts darüber");
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spaltenvorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_ungueltiger_Name_gesendet_wird_dann_ist_Umbenennen_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var vorher = await welt.ZeilenallerTabellenAsync();

        var leer = await welt.BenenneUmAsync(await welt.IdAsync("In Arbeit"), "  ");
        var lang = await welt.BenenneUmAsync(await welt.IdAsync("In Arbeit"), new string('x', 101));

        Assert.That(leer, Is.EqualTo(new Spaltenergebnis.NameAbgewiesen(welt.Board.Id, Spaltennamengrund.Leer)));
        Assert.That(lang, Is.EqualTo(new Spaltenergebnis.NameAbgewiesen(welt.Board.Id, Spaltennamengrund.ZuLang)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_das_Board_zwischen_Vorpruefung_und_Sperre_archiviert_wird_dann_ist_es_unbekannt()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var zugriff = await welt.ErlaubtAsync(welt.Welt.Mi);
        var anlegen = new SpalteAnlegen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler,
            _ => Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {welt.Welt.Mi.Id};"));

        var ergebnis = await anlegen.AusfuehrenAsync(welt.Welt.Mi, zugriff, "Neu", null, default);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.BoardUnbekannt>());
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt"));
    }

    [Test]
    public async Task Wenn_eine_Spalte_eines_anderen_Boards_oder_eine_unbekannte_oder_entfernte_Id_genannt_wird_dann_ist_sie_unbekannt()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var fremdesBoard = await welt.Welt.MiLegtAnAsync("Bau");
        var fremdeSpalte = Boardwelt.Spalte(fremdesBoard, "Zu erledigen").Id;
        var entfernt = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Alt")).SpalteId;
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {entfernt};");
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spaltenvorher = await SpaltenallerBoardsAsync(welt);
        var unbekannt = new Spaltenergebnis.SpalteUnbekannt(welt.Board.Id);

        foreach (var id in new[] { fremdeSpalte, entfernt, int.MaxValue })
        {
            Assert.That(await welt.BenenneUmAsync(id, "Neu"), Is.EqualTo(unbekannt), $"Umbenennen {id}");
            Assert.That(await welt.OrdneAsync(id, 0), Is.EqualTo(unbekannt), $"Ordnen {id}");
            Assert.That(await welt.EntferneAsync(id), Is.EqualTo(unbekannt), $"Entfernen {id}");
        }

        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(await SpaltenallerBoardsAsync(welt), Is.EqualTo(spaltenvorher), "weder die fremde noch die entfernte Spalte änderte sich");
    }

    [Test]
    public async Task Wenn_das_Board_3_oder_50_Spalten_hat_dann_kostet_Anlegen_und_Umbenennen_gleich_viele_Anweisungen()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var beiDrei = await MissAsync(welt, befehle, "Drei");
        for (var nummer = 5; nummer <= 49; nummer++)
        {
            await welt.LegeAnAsync($"Spalte {nummer}");
        }

        var beiFuenfzig = await MissAsync(welt, befehle, "Fünfzig");

        Assert.That(beiFuenfzig, Is.EqualTo(beiDrei));
    }

    private static async Task<(long Anlegen, long Umbenennen)> MissAsync(Spaltenwelt welt, Befehlszaehler befehle, string name)
    {
        var start = befehle.Stand;
        var angelegt = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync($"neu {name}");
        var nachAnlegen = befehle.Stand;
        await welt.BenenneUmAsync(angelegt.SpalteId, $"umbenannt {name}");
        return (nachAnlegen - start, befehle.Stand - nachAnlegen);
    }

    private static async Task GegebenZweiKartenUndZweiWechselAsync(Spaltenwelt welt, int spalte)
    {
        var mi = welt.Welt.Mi.Id;
        var karten = new[] { Guid.NewGuid(), Guid.NewGuid() };
        await welt.PlatziereAsync(spalte, 1024, karten[0]);
        await welt.PlatziereAsync(spalte, 2048, karten[1]);
        foreach (var karte in karten)
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
                INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
                     VALUES (SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, {mi}, '{karte}', {welt.Board.Id}, NULL, {spalte});
                """);
        }
    }

    private static async Task<string> PlaetzeAsync(Spaltenwelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(BoardId, ',', SpalteId, ',', Position, ',', AufgabeId), ';') WITHIN GROUP (ORDER BY AufgabeId)
              FROM dbo.Platz;
            """))!;

    private static async Task<string> WechselAsync(Spaltenwelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Nr, ',', AufgabeId, ',', VonSpalteId, ',', NachSpalteId, ',', Zeitpunkt), ';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.Spaltenwechsel;
            """))!;

    private static async Task<string> EreignisseAsync(Spaltenwelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Nr, ',', Art, ',', AlterWert, ',', NeuerWert), N';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis;
            """))!;

    private static async Task<string> SpaltenallerBoardsAsync(Spaltenwelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Id, ',', BoardId, ',', Name, ',', Position, ',', GeaendertAm, ',', ISNULL(CONVERT(NVARCHAR(40), EntferntAm), N'-')), N';')
                   WITHIN GROUP (ORDER BY Id)
              FROM dbo.Spalte;
            """))!;
}
