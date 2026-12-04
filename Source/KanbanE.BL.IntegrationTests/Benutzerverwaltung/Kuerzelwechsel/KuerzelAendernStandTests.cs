using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;
using KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Kuerzelwechsel;

// B0825 (R00085 K3, K4, K5, K6; Angriffsmatrix I0199 G11, G20, G23, G30–G33, G36): die Bestätigung gilt der gesperrten Person
// aus der Warnung. Alles gegen echten SQL Server; der Austausch entsteht per Test-SQL (ein kontrollierter Zustand, kein Angriff).
[TestFixture]
public sealed class KuerzelAendernStandTests
{
    private const string Ersatz = "ersatz";

    [Test]
    public async Task G11_Wenn_der_Stand_einer_anderen_Person_kommt_dann_wird_jede_Person_abgewiesen_und_die_eigene_gewechselt()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var kuerzel = new[] { "pk", "entw", "mi", "ab", "7", "ax" };
        var staende = new Dictionary<string, string>();
        foreach (var eintrag in kuerzel)
        {
            staende[eintrag] = $"\"person-{await welt.PersonIdAsync(eintrag)}\"";
        }

        Assert.That(staende.Values.Distinct().Count(), Is.EqualTo(kuerzel.Length), "jede Person hat ihren eigenen Stand");
        var vorher = await ZustandAsync(welt);
        foreach (var ziel in kuerzel)
        {
            foreach (var fremd in kuerzel.Where(andere => andere != ziel))
            {
                var ergebnis = await interactor.AendereAsync(welt.Superadmin, ziel, "x1", true, default, staende[fremd]);

                Assert.That(ergebnis, Is.TypeOf<Kuerzelaenderung.Ausgetauscht>(), $"{ziel} mit dem Stand von {fremd}");
            }
        }

        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher), "keine Abweisung schreibt");
        foreach (var ziel in kuerzel)
        {
            var eigen = await interactor.AendereAsync(welt.Superadmin, ziel, $"{ziel}z", true, default, staende[ziel]);

            Assert.That(eigen, Is.TypeOf<Kuerzelaenderung.Gewechselt>(), $"Kontrolle: {ziel} mit dem eigenen Stand");
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Kuerzelregister WHERE AbgeloestAm IS NOT NULL"), Is.EqualTo(kuerzel.Length),
            "je Wechsel genau ein abgelöstes Kürzel");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BenutzerEreignis WHERE Art = N'benutzer.kuerzel-geaendert'"), Is.EqualTo(1),
            "nur der Benutzer mi bekommt einen Verlaufseintrag, die Agenten keinen");
    }

    [Test]
    public async Task G20_Wenn_der_Stand_fremd_ist_und_ein_zweiter_Fehler_vorliegt_dann_gilt_Recht_Person_Stand_neues_Kuerzel_Vergabe_Bestaetigung()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var fremd = $"\"person-{await welt.PersonIdAsync("entw")}\"";
        var eigen = $"\"person-{await welt.PersonIdAsync("pk")}\"";
        var vorher = await ZustandAsync(welt);

        var ausgangMitFremdemStand = new[]
        {
            await interactor.AendereAsync(welt.Mi, "pk", "x1", true, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "zz", "x1", true, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "PK", "x1", true, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "pk", "PKO", true, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "pk", "pk", true, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "pk", "entw", true, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "pk", "x1", false, default, fremd),
            await interactor.AendereAsync(welt.Superadmin, "pk", "x1", true, default, fremd)
        };
        var ausgangMitEigenemStand = new[]
        {
            await interactor.AendereAsync(welt.Superadmin, "pk", "PKO", true, default, eigen),
            await interactor.AendereAsync(welt.Superadmin, "pk", "pk", true, default, eigen),
            await interactor.AendereAsync(welt.Superadmin, "pk", "entw", true, default, eigen),
            await interactor.AendereAsync(welt.Superadmin, "pk", "x1", false, default, eigen)
        };

        Assert.That(ausgangMitFremdemStand, Is.EqualTo(new Kuerzelaenderung[]
        {
            new Kuerzelaenderung.OhneKuerzelrecht(), new Kuerzelaenderung.PersonUnbekannt(), new Kuerzelaenderung.PersonUnbekannt(),
            new Kuerzelaenderung.Ausgetauscht(), new Kuerzelaenderung.Ausgetauscht(), new Kuerzelaenderung.Ausgetauscht(),
            new Kuerzelaenderung.Ausgetauscht(), new Kuerzelaenderung.Ausgetauscht()
        }));
        Assert.That(ausgangMitEigenemStand, Is.EqualTo(new Kuerzelaenderung[]
        {
            new Kuerzelaenderung.NeuesUngueltig(), new Kuerzelaenderung.NeuesGleichAltes(), new Kuerzelaenderung.NeuesVergeben(),
            new Kuerzelaenderung.Unbestaetigt()
        }));
        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task G23_Wenn_ein_Wechsel_mit_fremdem_Stand_abgewiesen_wurde_dann_bleibt_keine_Sperre_zurueck()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var fremd = $"\"person-{await welt.PersonIdAsync("entw")}\"";

        for (var lauf = 0; lauf < 20; lauf++)
        {
            Assert.That(await interactor.AendereAsync(welt.Superadmin, "pk", "x1", true, default, fremd), Is.TypeOf<Kuerzelaenderung.Ausgetauscht>());
        }

        await ErwarteFreieSperrenAsync(welt.Verbindung);
        Assert.That(await interactor.AendereAsync(welt.Superadmin, "entw", "x2", true, default), Is.TypeOf<Kuerzelaenderung.Gewechselt>());
    }

    [Test]
    public async Task G30_Wenn_die_Person_nach_der_Warnung_unter_Umgehung_der_Anwendung_ersetzt_wurde_dann_gilt_die_Bestaetigung_nicht_der_neuen_Person()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var warnung = (Kuerzelaenderung.FolgenGezaehlt)await interactor.LiesFolgenAsync(welt.Superadmin, "ax", "ay", default);
        var alteId = await welt.PersonIdAsync("ax");
        await TauscheAusAsync(welt, "ax");
        var neueId = await welt.PersonIdAsync("ax");
        var vorher = await ZustandAsync(welt);

        var ergebnis = await interactor.AendereAsync(welt.Superadmin, "ax", "ay", true, default, warnung.Stand);

        Assert.That(ergebnis, Is.TypeOf<Kuerzelaenderung.Ausgetauscht>());
        Assert.That(neueId, Is.Not.EqualTo(alteId), "die neue Person hat eine neue Id");
        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Kuerzelregister WHERE AbgeloestAm IS NOT NULL"), Is.Zero);
        var kontrolle = await interactor.AendereAsync(welt.Superadmin, "ax", "ay", true, default, $"\"person-{neueId}\"");
        Assert.That(kontrolle, Is.TypeOf<Kuerzelaenderung.Gewechselt>(), "Kontrolle: mit dem Stand der neuen Person gelingt der Wechsel");
    }

    [Test]
    public async Task G31_Wenn_die_Person_vor_der_Sperre_ausgetauscht_wird_dann_kommt_412_beim_Entfernen_404_und_sonst_200()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var (haken, steht, weiter) = HakenVorDerSperre();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr, haken);
        var warnung = (Kuerzelaenderung.FolgenGezaehlt)await new KuerzelAendern(welt.Verbindung, welt.Uhr).LiesFolgenAsync(welt.Superadmin, "ax", "ay", default);
        var vorher = await ZustandAsync(welt);

        var ausgetauscht = await WechsleImFensterAsync(interactor, welt, steht, weiter, warnung.Stand, () => TauscheAusAsync(welt, "ax"));
        var nachAustausch = await ZustandAsync(welt);

        Assert.That(ausgetauscht, Is.TypeOf<Kuerzelaenderung.Ausgetauscht>(), "Austausch im Fenster");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'ax'"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Kuerzelregister WHERE AbgeloestAm IS NOT NULL"), Is.Zero);
        Assert.That(await ZustandAsync(welt), Is.EqualTo(nachAustausch), "das Wechseln schreibt nichts");
        Assert.That(nachAustausch, Is.Not.EqualTo(vorher), "der Austausch selbst hat den Zustand verändert (Probe misst etwas)");
    }

    [Test]
    public async Task G31_Wenn_die_Person_vor_der_Sperre_nur_entfernt_wird_dann_kommt_404_und_ohne_Eingriff_200()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var warnung = (Kuerzelaenderung.FolgenGezaehlt)await new KuerzelAendern(welt.Verbindung, welt.Uhr).LiesFolgenAsync(welt.Superadmin, "ax", "ay", default);
        var (haken, steht, weiter) = HakenVorDerSperre();
        var entfernt = await WechsleImFensterAsync(new KuerzelAendern(welt.Verbindung, welt.Uhr, haken), welt, steht, weiter, warnung.Stand,
            () => EntferneAsync(welt, "ax"));
        var (hakenOhneEingriff, stehtOhne, weiterOhne) = HakenVorDerSperre();

        var ohneEingriff = await WechsleImFensterAsync(new KuerzelAendern(welt.Verbindung, welt.Uhr, hakenOhneEingriff), welt, stehtOhne, weiterOhne,
            $"\"person-{await welt.PersonIdAsync("pk")}\"", () => Task.CompletedTask, "pk", "pq");

        Assert.That(entfernt, Is.TypeOf<Kuerzelaenderung.PersonUnbekannt>(), "nur entfernt: es gibt kein Kürzel mehr, das ausgetauscht sein könnte");
        Assert.That(ohneEingriff, Is.TypeOf<Kuerzelaenderung.Gewechselt>());
    }

    [Test]
    public async Task G36_Wenn_die_Person_vor_der_Sperre_ausgetauscht_wird_und_kein_Stand_gesendet_wurde_dann_trifft_der_Wechsel_die_Ersatzperson()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var (haken, steht, weiter) = HakenVorDerSperre();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr, haken);

        var ergebnis = await WechsleImFensterAsync(interactor, welt, steht, weiter, null, () => TauscheAusAsync(welt, "ax"));

        Assert.That(ergebnis, Is.TypeOf<Kuerzelaenderung.Gewechselt>(), "ohne Stand gilt das Kürzel im Pfad, wie heute — nur die Bindung schützt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Name FROM dbo.Person WHERE Kuerzel = N'ay'"), Is.EqualTo(Ersatz));
    }

    [Test]
    public async Task G32_Wenn_der_Vergleich_geschehen_ist_dann_haelt_die_Zeilensperre_bis_zum_Schreiben_und_kein_Fremder_ersetzt_die_Person()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var stand = $"\"person-{await welt.PersonIdAsync("pk")}\"";
        var geprueft = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Kuerzelwechselhaken(async () =>
        {
            geprueft.SetResult();
            await weiter.Task;
        });
        var wechsel = new KuerzelAendern(welt.Verbindung, welt.Uhr, haken).AendereAsync(welt.Superadmin, "pk", "pko", true, default, stand);
        await geprueft.Task.WaitAsync(TimeSpan.FromSeconds(15));

        try
        {
            await ErwarteGesperrtAsync(welt.Verbindung, "UPDATE dbo.Person SET Name = Name WHERE Kuerzel = N'pk';");
            await ErwarteGesperrtAsync(welt.Verbindung, "DELETE FROM dbo.Person WHERE Kuerzel = N'pk';");
            await ErwarteGesperrtAsync(welt.Verbindung, "UPDATE dbo.Person SET Kuerzel = N'fremd' WHERE Kuerzel = N'pk';");
        }
        finally
        {
            weiter.SetResult();
        }

        Assert.That(await wechsel, Is.TypeOf<Kuerzelaenderung.Gewechselt>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'pko' AND Name = N'Prüfagent'"), Is.EqualTo(1));
    }

    [Test]
    public async Task G33_Wenn_zwei_Wechsel_denselben_Stand_nennen_dann_gelingt_einer_und_der_zweite_findet_die_Person_nicht_mehr_statt_412()
    {
        await using var welt = await WeltMitSechsPersonenAsync();
        var stand = $"\"person-{await welt.PersonIdAsync("pk")}\"";
        var geprueft = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Kuerzelwechselhaken(async () =>
        {
            geprueft.SetResult();
            await weiter.Task;
        });
        var erster = new KuerzelAendern(welt.Verbindung, welt.Uhr, haken).AendereAsync(welt.Superadmin, "pk", "a1", true, default, stand);
        await geprueft.Task.WaitAsync(TimeSpan.FromSeconds(15));
        var zweiter = Task.Run(() => new KuerzelAendern(welt.Verbindung, welt.Uhr).AendereAsync(welt.Superadmin, "pk", "a2", true, default, stand));
        weiter.SetResult();

        Assert.That(await erster, Is.TypeOf<Kuerzelaenderung.Gewechselt>());
        Assert.That(await zweiter, Is.EqualTo(new Kuerzelaenderung.PersonUnbekannt()), "die Person ist nicht ausgetauscht, nur umbenannt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Kuerzel, IIF(AbgeloestAm IS NULL, '', '-')), ',') WITHIN GROUP (ORDER BY Id)
              FROM dbo.Kuerzelregister
             WHERE PersonId = (SELECT PersonId FROM dbo.Kuerzelregister WHERE Kuerzel = N'pk')
            """), Is.EqualTo("pk-,a1"));
    }

    private static async Task<Kuerzelwelt> WeltMitSechsPersonenAsync()
    {
        var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        try
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                     VALUES (N'ab', N'Abrechnung', 2, SYSDATETIMEOFFSET(), {welt.Superadmin.Id}),
                            (N'7', N'Sieben', 2, SYSDATETIMEOFFSET(), {welt.Superadmin.Id}),
                            (N'ax', N'Ohne Zuständigkeit', 2, SYSDATETIMEOFFSET(), {welt.Superadmin.Id});
                """);
            return welt;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    // Wie ein Austausch nur unter Umgehung der Anwendung entsteht: Registerzeile und Person entfernen, eine neue Person unter dem Kürzel anlegen.
    private static async Task TauscheAusAsync(Kuerzelwelt welt, string kuerzel)
    {
        await EntferneAsync(welt, kuerzel);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                 VALUES (N'{kuerzel}', N'{Ersatz}', 2, SYSDATETIMEOFFSET(), {welt.Superadmin.Id});
            """);
    }

    private static Task EntferneAsync(Kuerzelwelt welt, string kuerzel) =>
        Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            DELETE FROM dbo.Kuerzelregister WHERE Kuerzel = N'{kuerzel}';
            DELETE FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';
            """);

    private static (Kuerzelwechselhaken Haken, TaskCompletionSource Steht, TaskCompletionSource Weiter) HakenVorDerSperre()
    {
        var steht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Kuerzelwechselhaken(() => Task.CompletedTask, null, async () =>
        {
            steht.SetResult();
            await weiter.Task;
        });
        return (haken, steht, weiter);
    }

    // Hält den Wechsel vor seiner ersten Datenbankabfrage, führt den Eingriff aus und gibt ihn frei.
    private static async Task<Kuerzelaenderung> WechsleImFensterAsync(KuerzelAendern interactor, Kuerzelwelt welt, TaskCompletionSource steht,
        TaskCompletionSource weiter, string? stand, Func<Task> eingriff, string alt = "ax", string neu = "ay")
    {
        var wechsel = interactor.AendereAsync(welt.Superadmin, alt, neu, true, default, stand);
        await steht.Task.WaitAsync(TimeSpan.FromSeconds(15));
        try
        {
            await eingriff();
        }
        finally
        {
            weiter.SetResult();
        }

        return await wechsel;
    }

    private static async Task<string> ZustandAsync(Kuerzelwelt welt) =>
        $"{await welt.StandAsync("Person")} {await welt.StandAsync("Kuerzelregister")} {await welt.StandAsync("BenutzerEreignis")} {await welt.StandAsync("AufgabeZustaendige")}";

    private static async Task ErwarteFreieSperrenAsync(string verbindung)
    {
        foreach (var sql in new[]
        {
            "SELECT COUNT(*) FROM dbo.Person WITH (UPDLOCK, HOLDLOCK);",
            "UPDATE dbo.Person SET Name = Name WHERE Kuerzel = N'pk';",
            "UPDATE dbo.Kuerzelregister SET Kuerzel = Kuerzel WHERE Kuerzel = N'pk';"
        })
        {
            await using var probe = new SqlConnection(verbindung);
            await probe.OpenAsync();
            await using var befehl = probe.CreateCommand();
            befehl.CommandText = "SET LOCK_TIMEOUT 0;\n" + sql;
            Assert.DoesNotThrowAsync(async () => await befehl.ExecuteNonQueryAsync(), sql);
        }
    }

    private static async Task ErwarteGesperrtAsync(string verbindung, string sql)
    {
        await using var probe = new SqlConnection(verbindung);
        await probe.OpenAsync();
        await using var befehl = probe.CreateCommand();
        befehl.CommandText = "SET LOCK_TIMEOUT 0;\n" + sql;
        var fehler = Assert.ThrowsAsync<SqlException>(async () => await befehl.ExecuteNonQueryAsync(), sql);
        Assert.That(fehler!.Number, Is.EqualTo(1222), sql);
    }
}
