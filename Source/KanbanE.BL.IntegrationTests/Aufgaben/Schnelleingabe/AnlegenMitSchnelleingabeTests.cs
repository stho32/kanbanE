using KanbanE.BL.Aufgaben;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schnelleingabe;

// F0124 (R00150 US-1): mit `schnelleingabe: true` deutet `AufgabeAnlegen` den Titel in seiner Transaktion; ohne Flag bleibt jeder Titel wörtlich.
[TestFixture]
public sealed class AnlegenMitSchnelleingabeTests
{
    [Test]
    public async Task Wenn_beim_Nachtragen_Mitternacht_verstreicht_dann_gilt_der_Serverkalendertag_der_Schreibzeit()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var schreibzeit = new DateTimeOffset(2026, 12, 16, 4, 59, 59, TimeSpan.Zero);
        var uhr = new Sekundenuhr(schreibzeit);
        var anlegen = new AufgabeAnlegen(welt.Verbindung, uhr, welt.Verteiler, () => new Guid("963ba5ef-0d03-4018-a7a5-26a025a15413"));
        var nachtrag = new Nachtragswunsch(schreibzeit.AddMonths(-1));
        var anfrage = welt.Anfrage("Abgabe due:heute", new Anlagefelder(Schnelleingabe: true)) with { Nachtrag = nachtrag };

        var ergebnis = await anlegen.AusfuehrenAsync(welt.Mi, anfrage);

        var aufgabe = Schnelleingabewelt.Angelegt(ergebnis);
        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo("Abgabe|1|-|2026-12-15|mi|-|-"));
        var meldung = welt.Verteiler.Meldungen.Single().Ereignis;
        Assert.That(meldung.Schreibzeit, Is.EqualTo(schreibzeit));
        Assert.That(meldung.Zeitpunkt, Is.EqualTo(schreibzeit.AddMonths(-1)));
        Assert.That(uhr.Aufrufe, Is.EqualTo(1));
    }

    private sealed class Sekundenuhr(DateTimeOffset start) : TimeProvider
    {
        private int _aufrufe;
        public int Aufrufe => _aufrufe;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        public override DateTimeOffset GetUtcNow() => start.AddSeconds(Interlocked.Increment(ref _aufrufe) - 1);
    }

    [Test]
    public async Task Wenn_der_Titel_des_Fertig_Kriteriums_mit_Flag_angelegt_wird_dann_gelten_die_fuenf_Felder_und_die_Vorbelegung_entfaellt()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var ergebnis = await welt.SchnellAsync("Login reparieren @jb class:bug label:ui due:morgen kd:I0007");

        var aufgabe = Schnelleingabewelt.Angelegt(ergebnis);
        Assert.That(aufgabe.Titel, Is.EqualTo("Login reparieren"));
        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo("Login reparieren|1|bug|2026-12-16|jb|ui|kd:I0007"));
        Assert.That((await welt.HistorieAsync(aufgabe.Id)).Select(zeile => zeile.Split('|')[0]),
            Is.EqualTo(new[] { "aufgabe.angelegt", "aufgabe.klasse", "aufgabe.labels", "aufgabe.faellig", "aufgabe.herkunft" }), "vier Feldzeilen");
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_nichts_besteht_dann_bleibt_der_Titel_unveraendert_und_die_Vorbelegung_gilt()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        const string titel = "Mail an hans@firma.de @jbb class:xyz due:29.02. Fehler:Login";

        var aufgabe = Schnelleingabewelt.Angelegt(await welt.SchnellAsync(titel));

        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo($"{titel}|1|-|-|mi|-|-"));
    }

    [TestCase("\\class:bug erklären", "class:bug erklären")]
    [TestCase("\\@jb erklären", "@jb erklären")]
    public async Task Wenn_ein_Rueckstrich_vor_dem_Wort_steht_dann_ist_es_Titeltext_ohne_Feld(string roh, string titel)
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var aufgabe = Schnelleingabewelt.Angelegt(await welt.SchnellAsync(roh));

        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo($"{titel}|1|-|-|mi|-|-"));
    }

    [Test]
    public async Task Wenn_ohne_Flag_angelegt_wird_dann_bleibt_jeder_Titel_woertlich_auch_mit_allen_Mustern()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        const string titel = "Login @jb due:morgen class:bug label:ui kd:I0007";

        var aufgabe = Schnelleingabewelt.Angelegt(await welt.LegeAnAsync(titel, new Anlagefelder(Schnelleingabe: false)));
        var ohneFelder = Schnelleingabewelt.Angelegt(await welt.LegeAnAsync(titel));

        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo($"{titel}|1|-|-|mi|-|-"));
        Assert.That(await welt.ZeileAsync(ohneFelder.Id), Is.EqualTo($"{titel}|1|-|-|mi|-|-"));
    }

    [Test]
    public async Task Wenn_ein_stillgelegter_Zustaendiger_genannt_wird_dann_ist_es_ein_Fehler_ohne_Aufgabe_und_ohne_Nummer()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();

        var ergebnis = await welt.SchnellAsync("Login @pk");

        var abgelehnt = (Aufgabenanlageergebnis.StillgelegteZustaendige)ergebnis;
        Assert.That(abgelehnt.Kuerzel.Kuerzelanzahl, Is.EqualTo(1));
        Assert.That(abgelehnt.Kuerzel[0], Is.EqualTo("pk"));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_nur_Token_im_Titel_stehen_dann_ist_der_Titel_ungueltig_und_nichts_entsteht()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();

        var ergebnis = await welt.SchnellAsync("@jb class:bug");

        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.TitelAbgelehnt>());
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Rohtext_2000_oder_2001_Codepunkte_hat_dann_wird_er_gedeutet_bzw_ist_zu_lang_aber_erst_nach_dem_Recht()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var zweitausend = "Login" + string.Concat(Enumerable.Repeat(" @jb", 498)) + " @m";
        var zweitausendEins = zweitausend + "m";
        var vorher = await welt.StandAsync();

        var gedeutet = await welt.SchnellAsync(zweitausend);
        var zuLang = await welt.SchnellAsync(zweitausendEins);
        var ohneRecht = await welt.SchnellAsync(zweitausendEins, wer: welt.Jb);

        Assert.That(zweitausend.EnumerateRunes().Count(), Is.EqualTo(2000));
        Assert.That(await welt.ZeileAsync(Schnelleingabewelt.Angelegt(gedeutet).Id), Is.EqualTo("Login @m|1|-|-|jb|-|-"));
        Assert.That(zuLang, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "schnelleingabe.zu-lang")));
        Assert.That(ohneRecht, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>(), "Recht vor Länge");
        Assert.That(vorher, Is.Not.EqualTo(await welt.StandAsync()), "Positivkontrolle: die gedeutete Anlage hat geschrieben");
    }

    [Test]
    public async Task Wenn_ein_Rohtext_ein_verbotenes_Zeichen_traegt_dann_ist_der_Titel_ungueltig()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        Assert.That(await welt.SchnellAsync("Login\u202e @jb"), Is.TypeOf<Aufgabenanlageergebnis.TitelAbgelehnt>());
        Assert.That(await welt.SchnellAsync("   "), Is.TypeOf<Aufgabenanlageergebnis.TitelAbgelehnt>());
    }

    [Test]
    public async Task Wenn_gesendete_Felder_und_Woerter_zusammentreffen_dann_ersetzen_Person_Klasse_und_Faelligkeit_und_Labels_und_Herkuenfte_ergaenzen_sich()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var felder = new Anlagefelder("feature", ["a"], "2027-01-01", ["kd:alt"], Schnelleingabe: true);

        var aufgabe = Schnelleingabewelt.Angelegt(await welt.LegeAnAsync("Login @jb class:bug label:b due:morgen kd:neu", felder, ["mi", "sa"]));

        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo("Login|1|bug|2026-12-16|jb|a,b|kd:alt,kd:neu"));
    }

    [Test]
    public async Task Wenn_ohne_erkannte_Person_gesendete_Zustaendige_gelten_dann_bleiben_sie_und_Fehler_ihrer_Aufloesung_wie_bisher()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var bleibt = Schnelleingabewelt.Angelegt(await welt.SchnellAsync("Login class:bug", ["mi", "sa"]));
        var unbekannt = await welt.SchnellAsync("Login @jbb", ["zz"]);

        Assert.That(await welt.ZeileAsync(bleibt.Id), Is.EqualTo("Login|1|bug|-|mi,sa|-|-"));
        Assert.That(unbekannt, Is.TypeOf<Aufgabenanlageergebnis.UnbekannteZustaendige>());
    }

    [Test]
    public async Task Wenn_mehr_als_20_Zustaendige_Labels_oder_Herkuenfte_genannt_werden_dann_ist_es_ein_Fehler_mit_dem_Code_des_Einzelwegs()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();
        string Woerter(Func<int, string> wort, int anzahl) => "Login " + string.Join(' ', Enumerable.Range(1, anzahl).Select(wort));

        var personen = await welt.SchnellAsync(Woerter(zahl => $"@a{zahl:000}", 21));
        var labels = await welt.SchnellAsync(Woerter(zahl => $"label:l{zahl}", 21));
        var herkuenfte = await welt.SchnellAsync(Woerter(zahl => $"kd:{zahl}", 21));
        var zwanzig = await welt.SchnellAsync(Woerter(zahl => $"label:l{zahl}", 20));

        Assert.That(personen, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "zustaendige.ungueltig")));
        Assert.That(labels, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "labels.ungueltig")));
        Assert.That(herkuenfte, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "herkunft.zu-viele")));
        Assert.That(zwanzig, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(await welt.StandAsync(), Is.Not.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_Vorschau_pk_aktiv_zeigte_und_pk_danach_stillgelegt_wird_dann_entscheidet_die_Anlage_und_verbraucht_keine_Nummer()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'hk', N'Hanna Kurz', 1, SYSDATETIMEOFFSET());");
        var vorschau = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login @hk"));
        var vorher = await welt.StandAsync();

        await welt.LegeStillAsync("hk");
        var ergebnis = await welt.SchnellAsync("Login @hk");

        Assert.That(vorschau.Fehler, Is.Empty, "die Vorschau sah hk aktiv");
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.StillgelegteZustaendige>());
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_Person_zwischen_Nachschlag_und_Schreiben_stillgelegt_werden_soll_dann_wartet_das_Stilllegen_und_die_Anlage_endet_gueltig()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'hk', N'Hanna Kurz', 1, SYSDATETIMEOFFSET());");
        Task<Zustandssetzung>? stilllegen = null;

        var ergebnis = await welt.SchnellAsync("Login @hk", nachDemNachschlag: async () =>
        {
            stilllegen = Task.Run(() => new PersonZustandSetzen(welt.Verbindung, welt.Lese.Welt.Uhr).AusfuehrenAsync(welt.Mi, "hk", "stillgelegt", default));
            await Task.WhenAny(stilllegen, Task.Delay(TimeSpan.FromSeconds(1)));
        });
        await stilllegen!;

        Assert.That(await welt.ZeileAsync(Schnelleingabewelt.Angelegt(ergebnis).Id), Is.EqualTo("Login|1|-|-|hk|-|-"), "die Sperre der Auflösung gewinnt: die Anlage war gültig");
    }

    // Matrix W7/L3: die Auflösung der Anlage kostet höchstens vier Abfragen mehr als eine Anlage ohne Wörter, gleich bei 5, 10 und 30 Wörtern.
    [Test]
    public async Task Wenn_5_10_und_30_Woerter_gedeutet_werden_dann_kostet_die_Aufloesung_hoechstens_vier_Abfragen_und_immer_gleich_viele()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var grundstand = await ZaehleStrukturiertAsync(welt, zaehler);
        var kosten = new List<long>();
        foreach (var gruppen in new[] { 1, 2, 6 })
        {
            var woerter = string.Concat(Enumerable.Repeat(" @jb class:bug label:ui due:morgen kd:I0007", gruppen));
            kosten.Add(await ZaehleAsync(welt, zaehler, "Login" + woerter) - grundstand);
        }

        Assert.That(kosten, Has.All.LessThanOrEqualTo(4), "Personen, Klasse, Anwendungen und die Sperre der Anwendung");
        Assert.That(kosten.Distinct().Count(), Is.EqualTo(1), $"unabhängig von der Zahl der Wörter: {string.Join(',', kosten)}");
        Assert.That(kosten[0], Is.GreaterThan(0), "Positivkontrolle: es wurde etwas aufgelöst");
    }

    // Dieselben Felder strukturiert gesendet: dasselbe Schreiben und dieselbe Auflösung der Anwendung und Klasse, ohne Wörter.
    private static async Task<long> ZaehleStrukturiertAsync(Schnelleingabewelt welt, Befehlszaehler zaehler)
    {
        var vorher = zaehler.Stand;
        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder("bug", ["ui"], "2026-12-16", ["kd:I0007"]), ["jb"]);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        return zaehler.Stand - vorher;
    }

    private static async Task<long> ZaehleAsync(Schnelleingabewelt welt, Befehlszaehler zaehler, string rohtext)
    {
        var vorher = zaehler.Stand;
        var ergebnis = await welt.SchnellAsync(rohtext, ["mi"]);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        return zaehler.Stand - vorher;
    }
}
