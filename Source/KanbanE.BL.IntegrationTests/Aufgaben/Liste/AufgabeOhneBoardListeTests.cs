using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// B1848, B1849 (R00172 Kriterien 1–3; Angriffsmatrix I0128 K1, E1–E5, D2–D4, I2, G5): die Welt aus dem Fertig-Kriterium — `mi` sieht „Entwicklung“, „Plattform“ und „Buchhaltung“ mit 120 Aufgaben
// (130 Karten, 10 Aufgaben liegen auf zwei Boards) und hat zwei Aufgaben ohne Board angelegt, `jb` eine. Die Aufgabe von `jb` entsteht zuletzt (Welt-Regel W2).
[TestFixture]
public sealed class AufgabeOhneBoardListeTests
{
    private Ohneboardwelt _welt = null!;
    private Guid[] _eigene = null!;
    private Guid _vonJb;

    [OneTimeSetUp]
    public async Task Gegeben_mi_sieht_drei_Boards_und_hat_zwei_Aufgaben_ohne_Board()
    {
        _welt = await Ohneboardwelt.AnlegenAsync();
        var plattform = await _welt.LegeBoardAnAsync("Plattform");
        var buchhaltung = await _welt.LegeBoardAnAsync("Buchhaltung");
        await _welt.GewaehreAsync(plattform, _welt.Mi, Boardstufe.Bearbeiten);
        await _welt.GewaehreAsync(buchhaltung, _welt.Mi, Boardstufe.Bearbeiten);
        var entwicklung = await _welt.Welt.PlatziereVieleAsync(_welt.E, Ohneboardwelt.Spalte, 70);
        await _welt.Welt.PlatziereVieleAsync(plattform, Ohneboardwelt.Spalte, 30);
        await _welt.Welt.PlatziereVieleAsync(buchhaltung, Ohneboardwelt.Spalte, 20);
        var position = 9_000_000;
        foreach (var aufgabe in entwicklung.Take(10))
        {
            position += 4096;
            await _welt.Welt.PlatziereAsync(plattform, Ohneboardwelt.Spalte, position, aufgabe);
        }

        _eigene = [await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "M1"), await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "M2")];
        _vonJb = await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Jb, "J1");
    }

    [OneTimeTearDown]
    public async Task Welt_wieder_abbauen() => await _welt.DisposeAsync();

    // Positivkontrolle der Welt: 130 Karten, 10 doppelte, 120 Aufgaben auf Boards.
    [Test]
    public async Task Die_Welt_hat_130_Karten_und_120_Aufgaben_auf_Boards()
    {
        Assert.That(await Datenbank.ZaehleAsync(_welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;"), Is.EqualTo(130));
        Assert.That(await Datenbank.ZaehleAsync(_welt.Verbindung, "SELECT COUNT(DISTINCT AufgabeId) FROM dbo.Platz;"), Is.EqualTo(120));
    }

    // E1, K1: jede der 122 Aufgaben genau einmal, neueste Anlage zuerst, an ihrer Stelle in der Anlagefolge; drei Seiten zu 50, 50 und 22; `gesamt` 122 auf der ersten Seite.
    [Test]
    public async Task E1_Wenn_mi_die_Seiten_abgeht_dann_kommen_122_Aufgaben_in_Anlagefolge_und_gesamt_nennt_122()
    {
        var erste = await _welt.SeiteAsync(_welt.Mi, ("limit", "50"), ("gesamt", "ja"));
        var zweite = await _welt.SeiteAsync(_welt.Mi, ("limit", "50"), ("nach", erste.Weiter!.AlsText()));
        var dritte = await _welt.SeiteAsync(_welt.Mi, ("limit", "50"), ("nach", zweite.Weiter!.AlsText()));

        Assert.That(new[] { erste.Aufgaben.Count, zweite.Aufgaben.Count, dritte.Aufgaben.Count }, Is.EqualTo(new[] { 50, 50, 22 }));
        Assert.That(erste.Gesamt, Is.EqualTo(122), "130 Karten − 10 doppelte + 2 ohne Board");
        Assert.That(zweite.Gesamt, Is.Null, "nur auf Wunsch");
        Assert.That(dritte.Weiter, Is.Null);
        var alle = erste.Aufgaben.Concat(zweite.Aufgaben).Concat(dritte.Aufgaben).Select(element => element.Karte.Aufgabe).ToList();
        Assert.That(alle, Is.Unique);
        Assert.That(alle, Is.SupersetOf(_eigene), "die zwei Aufgaben ohne Board kommen vor");
        Assert.That(alle, Does.Not.Contain(_vonJb), "die Aufgabe von jb nicht");
        var eingaenge = await LiesEingaengeAsync();
        Assert.That(alle.Select(aufgabe => eingaenge[aufgabe]), Is.Ordered.Descending, "neueste Anlage zuerst");
        Assert.That(alle.Take(2), Is.EqualTo(new[] { _eigene[1], _eigene[0] }), "M2 und M1 sind die zuletzt angelegten, die ein mi sieht — an ihrer Stelle in der Anlagefolge");
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(49)]
    [TestCase(121)]
    [TestCase(122)]
    [TestCase(123)]
    [TestCase(200)]
    public async Task E1_Jedes_limit_liefert_jede_Aufgabe_einmal_und_weiter_nur_vor_einer_nichtleeren_Seite(int limit)
    {
        var alle = await _welt.AlleAsync(_welt.Mi, limit);

        Assert.That(alle, Has.Count.EqualTo(122));
        var letzte = await LetzteSeiteAsync(_welt.Mi, limit);
        Assert.That(letzte.Weiter, Is.Null);
    }

    // E4, A1: mit `ohneboard=ja` nur Zweig 2 — die eigenen zwei, für den Superadmin alle drei, für `jb` seine eine, wer keine hat: leere Seite (200, weiter leer).
    [Test]
    public async Task E4_Mit_ohneboard_kommen_nur_die_eigenen_Aufgaben_ohne_Board()
    {
        var mi = await _welt.GelesenAsync(_welt.Mi, ("ohneboard", "ja"), ("gesamt", "ja"));
        var sa = await _welt.GelesenAsync(_welt.Sa, ("ohneboard", "ja"), ("gesamt", "ja"));
        var jb = await _welt.GelesenAsync(_welt.Jb, ("ohneboard", "ja"), ("gesamt", "ja"));
        var ke = await _welt.GelesenAsync(_welt.Ke, ("ohneboard", "ja"), ("gesamt", "ja"));

        Assert.That(mi.Seite.Aufgaben.Select(element => element.Karte.Aufgabe), Is.EquivalentTo(_eigene));
        Assert.That(mi.Seite.Gesamt, Is.EqualTo(2));
        Assert.That(sa.Seite.Aufgaben.Select(element => element.Karte.Aufgabe), Is.EquivalentTo(_eigene.Append(_vonJb)));
        Assert.That(sa.Seite.Gesamt, Is.EqualTo(3));
        Assert.That(jb.Seite.Aufgaben.Select(element => element.Karte.Aufgabe), Is.EqualTo(new[] { _vonJb }));
        Assert.That(ke.Seite.Aufgaben, Is.Empty);
        Assert.That(ke.Seite.Weiter, Is.Null);
        Assert.That(ke.Seite.Gesamt, Is.Zero);
        Assert.That(mi.Seite.Aufgaben.All(element => element.Boards.Count == 0), Is.True, "I2: boards ist leer");
    }

    // E5: mit `board` liefert Zweig 2 nie etwas — die Aufgabe ohne Board liegt auf keinem Board.
    [Test]
    public async Task E5_Mit_board_kommt_nie_eine_Aufgabe_ohne_Board()
    {
        var entwicklung = await _welt.AlleAsync(_welt.Mi, 50, ("board", _welt.E.Slug));

        Assert.That(entwicklung, Has.Count.EqualTo(70));
        Assert.That(entwicklung.Select(element => element.Karte.Aufgabe), Does.Not.Contain(_eigene[0]).And.Not.Contain(_eigene[1]));
        Assert.That(await _welt.GesamtAsync(_welt.Mi, ("board", _welt.E.Slug)), Is.EqualTo(70), "die Zahl am Board gleich der Länge der Seiten");
        Assert.That(await _welt.GesamtAsync(_welt.Mi, ("board", "plattform")), Is.EqualTo(40));
    }

    // D2/D3: die Zahl ist die Länge der Seiten für jeden Benutzer und ändert sich für `mi` nicht, wenn ein Fremder Aufgaben ohne Board anlegt oder ein fremdes Board mit Aufgaben entsteht.
    [Test]
    public async Task D2_Die_Zahl_gleicht_der_Laenge_der_Seiten_fuer_jeden_Benutzer_und_Filter()
    {
        foreach (var (name, benutzer) in _welt.Benutzerarten)
        {
            var seiten = await _welt.AlleAsync(benutzer, 50);
            Assert.That(await _welt.GesamtAsync(benutzer), Is.EqualTo(seiten.Count), $"gesamt {name}");
        }

        Assert.That(await _welt.GesamtAsync(_welt.Sa), Is.EqualTo(123), "Superadmin: 120 auf Boards und 3 ohne Board");
        Assert.That(await _welt.GesamtAsync(_welt.Jb), Is.EqualTo(70 + 0 + 1), "jb sieht nur „Entwicklung“ (Bearbeiten) mit 70 und seine eigene Aufgabe ohne Board");
        Assert.That(await _welt.GesamtAsync(_welt.Ke), Is.EqualTo(70));
    }

    // J1: die Arbeit hängt nicht von der Zahl der Verborgenen ab — Abfragen und gelieferte Zeilen sind für `ke` mit und ohne die drei fremden Aufgaben ohne Board gleich.
    [Test]
    public async Task J1_Seite_und_Zahl_kosten_gleich_viele_Abfragen_fuer_jeden_limit_und_jede_Zahl_der_Verborgenen()
    {
        foreach (var limit in new[] { 1, 50, 200 })
        {
            var ohneZahl = await _welt.GelesenAsync(_welt.Mi, ("limit", limit.ToString()));
            var mitZahl = await _welt.GelesenAsync(_welt.Mi, ("limit", limit.ToString()), ("gesamt", "ja"));
            var fremd = await _welt.GelesenAsync(_welt.Ke, ("limit", limit.ToString()), ("gesamt", "ja"));

            Assert.That(ohneZahl.Mass.Abfragen, Is.EqualTo(2), $"Seite und Boards bei limit {limit}");
            Assert.That(mitZahl.Mass.Abfragen, Is.EqualTo(3), $"mit Zahl eine mehr bei limit {limit}");
            Assert.That(mitZahl.Mass.GelieferteZeilen - ohneZahl.Mass.GelieferteZeilen, Is.EqualTo(1), "die Zahl liefert genau eine Zeile");
            Assert.That(fremd.Mass.Abfragen, Is.EqualTo(3), $"ke bei limit {limit}");
        }

        var keOhneBoard = await _welt.GelesenAsync(_welt.Ke, ("ohneboard", "ja"), ("gesamt", "ja"));
        Assert.That(keOhneBoard.Mass.Abfragen, Is.EqualTo(2), "leere Seite: keine Boards-Abfrage, dazu die Zahl");
        Assert.That(keOhneBoard.Mass.GelieferteZeilen, Is.EqualTo(1), "nur die Zahl");
    }

    private async Task<Aufgabenseite> LetzteSeiteAsync(KanbanE.BL.Benutzer.AngemeldeterBenutzer benutzer, int limit)
    {
        var seite = await _welt.SeiteAsync(benutzer, ("limit", limit.ToString()));
        while (seite.Weiter is not null)
        {
            seite = await _welt.SeiteAsync(benutzer, ("limit", limit.ToString()), ("nach", seite.Weiter.AlsText()));
        }

        return seite;
    }

    private async Task<Dictionary<Guid, long>> LiesEingaengeAsync()
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(_welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id, Eingang FROM dbo.Aufgabe;";
        var eingaenge = new Dictionary<Guid, long>();
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            eingaenge[leser.GetGuid(0)] = leser.GetInt64(1);
        }

        return eingaenge;
    }
}
