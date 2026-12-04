using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using Serilog;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0828 (R00078 CR-M1; Angriffsmatrix I0201 G20–G29): der Stand der Warnung gilt bis unter die Registersperre. Wird die Anwendung
// zwischen Vorprüfung und Sperre ausgetauscht, kommt 412 statt 404 — und die Ersatzanwendung wird nie umbenannt. Der Austausch geschieht
// über die Wege der Anwendung (Entfernen, Anlegen), der Wechsel hält am Haken vor der Registersperre.
[TestFixture]
public sealed class AnwendungskuerzelStandImFensterTests
{
    private const string Ersatzname = "Andere Anwendung";
    private static readonly AnwendungskuerzelErgebnis.Abgewiesen Ausgetauscht = new("anwendung.ausgetauscht");
    private static readonly AnwendungskuerzelErgebnis.Abgewiesen Unbekannt = new("anwendung.unbekannt");

    [Test]
    public async Task G20_Wenn_die_Anwendung_zwischen_Vorpruefung_und_Registersperre_ausgetauscht_wird_dann_kommt_412_und_die_Ersatzanwendung_bleibt()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(fenster.Stand, async () =>
        {
            await fenster.TauscheAusAsync();
            fenster.MerkeZustandNachEingriff(await fenster.ZustandAsync());
        });

        Assert.That(ergebnis, Is.EqualTo(Ausgetauscht));
        Assert.That(await fenster.NameUnterAsync("kd"), Is.EqualTo(Ersatzname));
        Assert.That(await fenster.AnzahlAbgeloesterAsync(), Is.Zero);
        Assert.That(await fenster.ZustandAsync(), Is.EqualTo(fenster.ZustandNachEingriff), "das Wechseln hat nichts geschrieben");
    }

    [Test]
    public async Task G21_Wenn_die_Anwendung_im_Fenster_nur_entfernt_wird_dann_kommt_404_und_nichts_ist_geschrieben()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(fenster.Stand, async () =>
        {
            await fenster.Bestand.EntfernenAsync("kd");
            fenster.MerkeZustandNachEingriff(await fenster.ZustandAsync());
        });

        Assert.That(ergebnis, Is.EqualTo(Unbekannt), "es gibt kein Kürzel mehr, das ausgetauscht sein könnte");
        Assert.That(await fenster.ZustandAsync(), Is.EqualTo(fenster.ZustandNachEingriff));
    }

    [Test]
    public async Task G22_Wenn_im_Fenster_nichts_geschieht_dann_gelingt_der_Wechsel_mit_einem_abgeloesten_Kuerzel()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(fenster.Stand, () => Task.CompletedTask);

        Assert.That(ergebnis, Is.EqualTo(new AnwendungskuerzelErgebnis.Gewechselt(new Anwendung("kx", "kanbanD", null), fenster.KdId)));
        Assert.That(await fenster.AnzahlAbgeloesterAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task G23_Wenn_ohne_If_Match_im_Fenster_ausgetauscht_wird_dann_kommt_404_und_die_Ersatzanwendung_wird_nie_umbenannt()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(null, async () =>
        {
            await fenster.TauscheAusAsync();
            fenster.MerkeZustandNachEingriff(await fenster.ZustandAsync());
        });

        Assert.That(ergebnis, Is.EqualTo(Unbekannt));
        Assert.That(await fenster.NameUnterAsync("kd"), Is.EqualTo(Ersatzname), "die Id-Prüfung unter der Sperre gilt unabhängig vom Stand");
        Assert.That(await fenster.NameUnterAsync("kx"), Is.Null);
        Assert.That(await fenster.ZustandAsync(), Is.EqualTo(fenster.ZustandNachEingriff));
    }

    [Test]
    public async Task G24_Wenn_die_Anwendung_im_Fenster_mehrfach_ausgetauscht_wird_dann_kommt_412_und_die_letzte_Ersatzanwendung_bleibt()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(fenster.Stand, async () =>
        {
            await fenster.TauscheAusAsync();
            await fenster.TauscheAusAsync();
        });

        Assert.That(ergebnis, Is.EqualTo(Ausgetauscht));
        Assert.That(await fenster.NameUnterAsync("kd"), Is.EqualTo(Ersatzname));
        Assert.That(await fenster.NameUnterAsync("kx"), Is.Null);
    }

    [Test]
    public async Task G25_Wenn_dieselbe_Anwendung_im_Fenster_umbenannt_wird_dann_kommt_404_und_nur_das_alte_Kuerzel_ist_abgeloest()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(fenster.Stand, async () =>
        {
            var ziel = await fenster.Wechsel.LiesZielAsync("kd", default);
            var umbenannt = await fenster.Wechsel.WechsleAsync(ziel!, "kz", fenster.SuperadminId, fenster.Jetzt, default);
            Assert.That(umbenannt, Is.TypeOf<AnwendungskuerzelErgebnis.Gewechselt>(), "der Eingriff selbst gelingt");
        }, neu: "ky");

        Assert.That(ergebnis, Is.EqualTo(Unbekannt), "die Anwendung ist nicht ausgetauscht, nur umbenannt: 412 wäre die falsche Auskunft");
        Assert.That(await fenster.NameUnterAsync("kz"), Is.EqualTo("kanbanD"));
        Assert.That(await fenster.AnzahlAbgeloesterAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task G26_Wenn_im_Fenster_ausgetauscht_und_das_neue_Kuerzel_vergeben_wird_dann_kommt_412_vor_der_Vergabe()
    {
        await using var fenster = await Fenster.AnlegenAsync();

        var ergebnis = await fenster.WechsleImFensterAsync(fenster.Stand, async () =>
        {
            await fenster.TauscheAusAsync();
            await fenster.LegeAnAsync(new Anwendung("kx", "Vergeben im Fenster", null));
        });

        Assert.That(ergebnis, Is.EqualTo(Ausgetauscht), "der Stand wird vor der Vergabe geprüft, wie in der Vorprüfung");
    }

    [Test]
    public async Task G27_Wenn_der_Stand_der_kuenftigen_Ersatzanwendung_kommt_dann_weist_schon_die_Vorpruefung_ab_und_nichts_wird_geschrieben()
    {
        await using var fenster = await Fenster.AnlegenAsync();
        var standDerErsatz = AnwendungskuerzelAendern.StandVon(fenster.KdId + 1);

        var ergebnis = await fenster.Interactor.AendereAsync(fenster.Superadmin, "kd", "kx", true, standDerErsatz, default);
        await fenster.TauscheAusAsync();

        Assert.That(ergebnis, Is.EqualTo(Ausgetauscht));
        Assert.That(fenster.HakenErreicht, Is.False, "die Vorprüfung hat schon abgewiesen");
        Assert.That(await fenster.NameUnterAsync("kd"), Is.EqualTo(Ersatzname));
        Assert.That(await fenster.AnzahlAbgeloesterAsync(), Is.Zero);
    }

    [Test]
    public async Task G28_Wenn_der_Vergleich_geschehen_ist_dann_haelt_die_Sperre_bis_zum_Schreiben_und_niemand_ersetzt_die_Anwendung()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var kdId = await welt.RegistriereAsync("kd", "kanbanD");
        var steht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var interactor = new AnwendungskuerzelAendern(welt.Welt.Verbindung, welt.Welt.Uhr, protokoll, ct =>
        {
            steht.SetResult();
            return weiter.Task.WaitAsync(ct);
        }, null);
        var wechsel = interactor.AendereAsync(welt.Welt.Superadmin, "kd", "kx", true, AnwendungskuerzelAendern.StandVon(kdId), default);
        await steht.Task.WaitAsync(TimeSpan.FromSeconds(15));

        try
        {
            await ErwarteGesperrtAsync(welt.Welt.Verbindung, "DELETE FROM dbo.Anwendung WHERE Kuerzel = 'kd';");
            await ErwarteGesperrtAsync(welt.Welt.Verbindung, "UPDATE dbo.Anwendung SET Name = N'Fremd' WHERE Kuerzel = 'kd';");
        }
        finally
        {
            weiter.SetResult();
        }

        Assert.That(await wechsel, Is.EqualTo(new AnwendungskuerzelErgebnis.Gewechselt(new Anwendung("kx", "kanbanD", null), kdId)));
    }

    [Test]
    public async Task G29_Wenn_Wechsel_und_Austausch_gleichzeitig_laufen_dann_ist_der_Ausgang_200_404_oder_412_nie_ein_Fehler_und_nie_die_Ersatzanwendung_umbenannt()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var interactor = new AnwendungskuerzelAendern(welt.Welt.Verbindung, welt.Welt.Uhr, protokoll);
        var bestand = new AnwendungRepository(welt.Welt.Verbindung);
        var ausgaenge = new List<string>();

        for (var lauf = 0; lauf < 20; lauf++)
        {
            var kuerzel = $"k{lauf}";
            var neu = $"n{lauf}";
            var kdId = await welt.RegistriereAsync(kuerzel, $"kanbanD {lauf}");
            var wechselZuerst = lauf % 2 == 1;
            var wechsel = Task.Run(async () =>
            {
                if (!wechselZuerst)
                {
                    await Task.Delay(30);
                }

                return await interactor.AendereAsync(welt.Welt.Superadmin, kuerzel, neu, true, AnwendungskuerzelAendern.StandVon(kdId), default);
            });
            var austausch = Task.Run(async () =>
            {
                if (wechselZuerst)
                {
                    await Task.Delay(30);
                }

                await bestand.EntfernenAsync(kuerzel);
                await bestand.AnlegenAsync(new Anwendung(kuerzel, $"{Ersatzname} {lauf}", null), welt.Welt.Superadmin.Id, welt.Welt.Uhr.GetUtcNow());
            });

            var ergebnis = await wechsel;
            await austausch;

            ausgaenge.Add(ErgebnisName(ergebnis, lauf));
            var ersatz = await NameAsync(welt.Welt.Verbindung, kuerzel);
            var original = await NameAsync(welt.Welt.Verbindung, neu);
            if (ausgaenge[^1] == "200")
            {
                Assert.That(original, Is.EqualTo($"kanbanD {lauf}"), $"Lauf {lauf}: die ursprüngliche Anwendung trägt {neu}");
                Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"SELECT Id FROM dbo.Anwendung WHERE Kuerzel = '{neu}'"), Is.EqualTo(kdId));
            }
            else
            {
                Assert.That(ersatz, Is.EqualTo($"{Ersatzname} {lauf}"), $"Lauf {lauf}: die Ersatzanwendung heißt weiter {kuerzel}");
                Assert.That(original, Is.Null, $"Lauf {lauf}: niemand heißt {neu}");
            }
        }

        Assert.That(ausgaenge, Does.Contain("200").And.Some.Matches<string>(ausgang => ausgang is "404" or "412"), "Positivkontrolle: beide Seiten kamen vor");
    }

    private static string ErgebnisName(AnwendungskuerzelErgebnis ergebnis, int lauf)
    {
        if (ergebnis is AnwendungskuerzelErgebnis.Gewechselt)
        {
            return "200";
        }

        if (ergebnis.Equals(Unbekannt))
        {
            return "404";
        }

        if (ergebnis.Equals(Ausgetauscht))
        {
            return "412";
        }

        throw new AssertionException($"Lauf {lauf}: unerwarteter Ausgang {ergebnis}");
    }

    private static async Task<string?> NameAsync(string verbindung, string kuerzel) =>
        (string?)await Datenbank.LiesWertAsync(verbindung, $"SELECT Name FROM dbo.Anwendung WHERE Kuerzel = '{kuerzel}'");

    private static async Task ErwarteGesperrtAsync(string verbindung, string sql)
    {
        await using var probe = new SqlConnection(verbindung);
        await probe.OpenAsync();
        await using var befehl = probe.CreateCommand();
        befehl.CommandText = "SET LOCK_TIMEOUT 0;\n" + sql;
        var fehler = Assert.ThrowsAsync<SqlException>(async () => await befehl.ExecuteNonQueryAsync(), sql);
        Assert.That(fehler!.Number, Is.EqualTo(1222), sql);
    }

    // Die Welt der Proben: kd „kanbanD“ im Register, ein Wechsel kd → kx, gehalten vor der Registersperre.
    private sealed class Fenster : IAsyncDisposable
    {
        private readonly Aufgabenlesewelt _welt;
        private readonly TaskCompletionSource _steht = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _weiter = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private Fenster(Aufgabenlesewelt welt, int kdId)
        {
            _welt = welt;
            KdId = kdId;
            Bestand = new AnwendungRepository(welt.Welt.Verbindung);
            Wechsel = new AnwendungskuerzelRepository(welt.Welt.Verbindung);
            Interactor = new AnwendungskuerzelAendern(welt.Welt.Verbindung, welt.Welt.Uhr, new LoggerConfiguration().CreateLogger(), null, ct =>
            {
                _steht.TrySetResult();
                return _weiter.Task.WaitAsync(ct);
            });
        }

        public int KdId { get; }

        public AnwendungRepository Bestand { get; }

        public AnwendungskuerzelRepository Wechsel { get; }

        public AnwendungskuerzelAendern Interactor { get; }

        public string Stand => AnwendungskuerzelAendern.StandVon(KdId);

        public AngemeldeterBenutzer Superadmin => _welt.Welt.Superadmin;

        public int SuperadminId => _welt.Welt.Superadmin.Id;

        public DateTimeOffset Jetzt => _welt.Welt.Uhr.GetUtcNow();

        public string ZustandNachEingriff { get; private set; } = "";

        public bool HakenErreicht => _steht.Task.IsCompleted;

        public static async Task<Fenster> AnlegenAsync()
        {
            var welt = await Aufgabenlesewelt.AnlegenAsync();
            try
            {
                return new Fenster(welt, await welt.RegistriereAsync("kd", "kanbanD"));
            }
            catch
            {
                await welt.DisposeAsync();
                throw;
            }
        }

        // Hält den Wechsel kd → neu nach der Vorprüfung vor der Registersperre, führt den Eingriff aus und gibt ihn frei.
        public async Task<AnwendungskuerzelErgebnis> WechsleImFensterAsync(string? stand, Func<Task> eingriff, string neu = "kx")
        {
            var wechsel = Interactor.AendereAsync(Superadmin, "kd", neu, true, stand, default);
            await _steht.Task.WaitAsync(TimeSpan.FromSeconds(15));
            try
            {
                await eingriff();
            }
            finally
            {
                _weiter.TrySetResult();
            }

            return await wechsel;
        }

        // Entfernen und neu Anlegen über die Wege der Anwendung: die neue Anwendung bekommt eine neue Id.
        public async Task TauscheAusAsync()
        {
            await Bestand.EntfernenAsync("kd");
            await LegeAnAsync(new Anwendung("kd", Ersatzname, null));
        }

        public async Task LegeAnAsync(Anwendung anwendung) =>
            Assert.That(await Bestand.AnlegenAsync(anwendung, SuperadminId, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));

        public void MerkeZustandNachEingriff(string zustand) => ZustandNachEingriff = zustand;

        public async Task<string> ZustandAsync() =>
            string.Join(' ', await Task.WhenAll(new[] { "Anwendung", "Anwendungskuerzelregister", "AufgabeHerkunft" }.Select(async tabelle =>
                (string?)await Datenbank.LiesWertAsync(_welt.Welt.Verbindung,
                    $"SELECT CONCAT(COUNT(*), '|', ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0)) FROM dbo.{tabelle};") ?? "")));

        public Task<string?> NameUnterAsync(string kuerzel) => NameAsync(_welt.Welt.Verbindung, kuerzel);

        public async Task<int> AnzahlAbgeloesterAsync() =>
            await Datenbank.ZaehleAsync(_welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.Anwendungskuerzelregister WHERE AbgeloestAm IS NOT NULL");

        public ValueTask DisposeAsync() => _welt.DisposeAsync();
    }
}
