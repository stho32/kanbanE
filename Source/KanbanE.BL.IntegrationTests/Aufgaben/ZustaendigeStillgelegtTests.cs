using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Personen.Zustand;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben;

// B0645 (R00054, Angriffsmatrix I0134 L4–L7, W1): eine Stillgelegte wird nie neu zuständig — auch nicht, wenn das Stilllegen zwischen Auflösung
// und Schreiben der Zuständigkeit kommt (RCSI: der Filter allein verliert, die Sperre der Auflösung gewinnt).
[TestFixture]
public sealed class ZustaendigeStillgelegtTests
{
    [Test]
    public async Task Wenn_entw_stillgelegt_ist_dann_weist_das_Anlegen_ab_ohne_Aufgabe_Nummer_und_Ereignis_und_nach_dem_Zurueckholen_gelingt_derselbe_Aufruf()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        await StilleLegAsync(welt, "entw");
        var vorher = await welt.AnlagestandAsync();

        var abgewiesen = await welt.VersucheAufgabeAsync(welt.Mi, "Testfall schreiben", "mi", "entw");
        var nachAbweisung = await welt.AnlagestandAsync();
        await new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Mi, "entw", "aktiv", default);
        var nachZurueckholen = await welt.VersucheAufgabeAsync(welt.Mi, "Testfall schreiben", "mi", "entw");

        Assert.That(abgewiesen, Is.TypeOf<Aufgabenanlageergebnis.StillgelegteZustaendige>());
        Assert.That(Kuerzel(abgewiesen), Is.EqualTo(new[] { "entw" }));
        Assert.That(nachAbweisung, Is.EqualTo(vorher), "keine Aufgabe, keine Zuständigkeit, keine Nummer, kein Ereignis");
        Assert.That(nachZurueckholen, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>(), "Positivkontrolle");
    }

    [Test]
    public async Task Wenn_mehrere_Stillgelegte_genannt_werden_dann_nennt_die_Abweisung_alle_in_Eingabereihenfolge_ohne_Dublette()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        await StilleLegAsync(welt, "entw");
        await new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Superadmin, "hk", "stillgelegt", default);

        var zwei = await welt.VersucheAufgabeAsync(welt.Mi, "Zwei", "mi", "entw", "hk");
        var umgekehrt = await welt.VersucheAufgabeAsync(welt.Mi, "Umgekehrt", "hk", "arch", "entw", "hk");
        var geloeschterBenutzer = await welt.VersucheAufgabeAsync(welt.Mi, "Benutzer weg", "tk");

        Assert.That(Kuerzel(zwei), Is.EqualTo(new[] { "entw", "hk" }));
        Assert.That(Kuerzel(umgekehrt), Is.EqualTo(new[] { "hk", "entw" }));
        Assert.That(Kuerzel(geloeschterBenutzer), Is.EqualTo(new[] { "tk" }), "die Person eines gelöschten Benutzers ist stillgelegt und wird nie neu zuständig");
    }

    [Test]
    public async Task Wenn_ein_unbekanntes_und_ein_stillgelegtes_Kuerzel_vorkommen_dann_gilt_unbekannt_und_ohne_Recht_gilt_das_Recht_zuerst()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        await StilleLegAsync(welt, "entw");

        var gemischt = await welt.VersucheAufgabeAsync(welt.Mi, "Gemischt", "zz", "entw");
        var ohneBoardRecht = await welt.VersucheAufgabeAsync(welt.Jb, "Ohne Recht", "entw");

        Assert.That(gemischt, Is.TypeOf<Aufgabenanlageergebnis.UnbekannteZustaendige>());
        Assert.That(ohneBoardRecht, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>(), "kein Urteil über Zuständige ohne Recht auf das Board");
    }

    [Test]
    public async Task Wenn_entw_nach_dem_Anlegen_der_Karte_stillgelegt_wird_dann_bleibt_die_Zustaendigkeit_bestehen()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        await welt.LegeAufgabeAnAsync("Login reparieren", "entw", "hk");
        var entw = await welt.PersonIdAsync("entw");

        await StilleLegAsync(welt, "entw");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE PersonId = {entw};"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_Stilllegen_zwischen_Aufloesung_und_Schreiben_kommt_dann_wartet_es_auf_das_Anlegen_und_entsteht_nie_eine_Zustaendigkeit_nach_ihm()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        Task<Zustandssetzung>? stilllegen = null;
        var blockiertGeblieben = false;
        var anleger = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid)
        {
            NachDerAufloesung = async () =>
            {
                stilllegen = Task.Run(() => new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Mi, "entw", "stillgelegt", default));
                blockiertGeblieben = await WarteBisBlockiertOderFertigAsync(welt, stilllegen);
            }
        };
        var anfrage = new Aufgabenanfrage("Wettlauf", welt.Entwicklung.Slug, ["entw"], Boardwelt.Spalte(welt.Entwicklung, Zustandswelt.Spalte).Id);

        var ergebnis = await anleger.AusfuehrenAsync(welt.Mi, anfrage);
        var gesetzt = await stilllegen!;

        Assert.That(blockiertGeblieben, Is.True, "das Stilllegen wartet auf die Sperre der Auflösung und committet nicht vor dem Anlegen");
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>(), "die Zuständigkeit entstand vor dem Stilllegen: zulässige serielle Reihenfolge");
        Assert.That(gesetzt, Is.TypeOf<Zustandssetzung.Gesetzt>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige;"), Is.EqualTo(1));
        Assert.That(await welt.ZeileDerPersonAsync("entw"), Does.Not.EndWith("|aktiv"));
    }

    [Test]
    public async Task Wenn_das_Stilllegen_zuerst_die_Person_haelt_dann_endet_das_Anlegen_ohne_Ausnahme_und_ohne_Verklemmung_in_einer_seriellen_Reihenfolge()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        Task<Aufgabenanlageergebnis>? anlegen = null;
        var stillgelegt = new PersonZustandSetzen(welt.Verbindung, welt.Uhr, new Zustandshaken(async () =>
        {
            anlegen = Task.Run(() => welt.VersucheAufgabeAsync(welt.Mi, "Gegenlauf", "entw"));
            await Task.WhenAny(anlegen, Task.Delay(TimeSpan.FromSeconds(1)));
        }));

        var gesetzt = await stillgelegt.AusfuehrenAsync(welt.Mi, "entw", "stillgelegt", default);
        var ergebnis = await anlegen!;

        Assert.That(gesetzt, Is.TypeOf<Zustandssetzung.Gesetzt>());
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>().Or.TypeOf<Aufgabenanlageergebnis.StillgelegteZustaendige>());
        Assert.That(await welt.EreignisseAsync(), Does.StartWith($"{await welt.PersonIdAsync("entw")}|person.stillgelegt|"));
    }

    [Test]
    public async Task Wenn_zwanzigmal_Anlegen_und_Stilllegen_gleichzeitig_laufen_dann_endet_jeder_Lauf_ohne_Ausnahme_und_mit_genau_einem_Ereignis_je_Person()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 SELECT CONCAT(N'r', value), CONCAT(N'Rennagent ', value), 2, SYSDATETIMEOFFSET()
                   FROM GENERATE_SERIES(1, 20);
            """);
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);

        var aufgabenVorher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;");
        var angelegt = 0;
        var abgewiesen = 0;
        var anlegenZuerst = 0;
        var stillZuerst = 0;
        for (var lauf = 1; lauf <= 20; lauf++)
        {
            var kuerzel = $"r{lauf}";
            Task<Aufgabenanlageergebnis> anlegen;
            Task<Zustandssetzung> stilllegen;
            if (lauf % 2 == 0)
            {
                stilllegen = Task.Run(() => interactor.AusfuehrenAsync(welt.Mi, kuerzel, "stillgelegt", default));
                anlegen = Task.Run(() => welt.VersucheAufgabeAsync(welt.Mi, $"Lauf {lauf}", kuerzel));
                stillZuerst++;
            }
            else
            {
                anlegen = Task.Run(() => welt.VersucheAufgabeAsync(welt.Mi, $"Lauf {lauf}", kuerzel));
                stilllegen = Task.Run(() => interactor.AusfuehrenAsync(welt.Mi, kuerzel, "stillgelegt", default));
                anlegenZuerst++;
            }

            var ergebnis = await anlegen;
            var gesetzt = await stilllegen;

            Assert.That(gesetzt, Is.TypeOf<Zustandssetzung.Gesetzt>(), $"Lauf {lauf}");
            Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>().Or.TypeOf<Aufgabenanlageergebnis.StillgelegteZustaendige>(), $"Lauf {lauf}");
            if (ergebnis is Aufgabenanlageergebnis.AufgabeAngelegt)
            {
                angelegt++;
            }
            else
            {
                abgewiesen++;
            }
        }

        Assert.That((anlegenZuerst, stillZuerst), Is.EqualTo((10, 10)), "beide Reihenfolgen laufen je zehnmal");
        Assert.That(angelegt + abgewiesen, Is.EqualTo(20), "je Lauf genau eine Anlage, ausgewertet");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;"), Is.EqualTo(aufgabenVorher + angelegt),
            "genau die angelegten Aufgaben stehen in der Datenbank, keine für eine Abgewiesene");
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(20), "ein Wechsel je Person");
    }

    private static string[] Kuerzel(Aufgabenanlageergebnis ergebnis)
    {
        var stillgelegte = (Aufgabenanlageergebnis.StillgelegteZustaendige)ergebnis;
        var kuerzel = new List<string>();
        foreach (var eintrag in stillgelegte.Kuerzel)
        {
            kuerzel.Add(eintrag);
        }

        return kuerzel.ToArray();
    }

    private static async Task StilleLegAsync(Zustandswelt welt, string kuerzel)
    {
        var ergebnis = await new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Mi, kuerzel, "stillgelegt", default);
        Assert.That(ergebnis, Is.TypeOf<Zustandssetzung.Gesetzt>());
    }

    private static async Task<bool> WarteBisBlockiertOderFertigAsync(Zustandswelt welt, Task wartender)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!frist.IsCancellationRequested && !wartender.IsCompleted)
        {
            var blockiert = await Datenbank.ZaehleAsync(welt.Verbindung,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID();");
            if (blockiert > 0)
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }

        return false;
    }
}
