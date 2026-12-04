using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;
using KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;
using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Kuerzelwechsel;

// B0618 (R00052 K1, K3, K4, K5; Angriffsmatrix I0199 A1, A2, A5, N2, N5, F2–F6, P1–P3): Akzeptanz über den Interactor.
[TestFixture]
public sealed class KuerzelAendernTests
{
    private const string UnerreichbareDatenbank = "Server=127.0.0.1,1;Database=keine;User Id=niemand;Password=keins;Connect Timeout=1;TrustServerCertificate=true";

    [Test]
    public async Task R00085_Wenn_Folgen_zu_einer_anderen_Person_gehoeren_dann_schreibt_nur_der_eigene_Stand()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var entwId = await welt.PersonIdAsync("entw");
        var pkId = await welt.PersonIdAsync("pk");
        var vorher = await StandAsync(welt);
        var superadmin = welt.Superadmin;

        var folgtEntw = await interactor.LiesFolgenAsync(superadmin, "entw", "entw2", default);
        var folgtPk = await interactor.LiesFolgenAsync(superadmin, "pk", "pko", default);
        var standEntw = ((Kuerzelaenderung.FolgenGezaehlt)folgtEntw).Stand;
        var standPk = ((Kuerzelaenderung.FolgenGezaehlt)folgtPk).Stand;
        Assert.That(standEntw, Is.EqualTo($"\"person-{entwId}\""));
        Assert.That(standPk, Is.EqualTo($"\"person-{pkId}\""));
        foreach (var stand in new[] { standEntw, "*", "W/" + standPk, $"{standPk}, {standPk}", standPk.Replace("person-", "anwendung-", StringComparison.Ordinal) })
        {
            var wechsel = await interactor.AendereAsync(superadmin, "pk", "pko", true, default, stand);
            Assert.That(wechsel, Is.TypeOf<Kuerzelaenderung.Ausgetauscht>());
        }

        Assert.That(await StandAsync(welt), Is.EqualTo(vorher));
        var bestaetigt = await interactor.AendereAsync(superadmin, "pk", "pko", true, default, standPk);
        Assert.That(bestaetigt, Is.EqualTo(new Kuerzelaenderung.Gewechselt("pko", "Prüfagent", pkId, null)));
        Assert.That(await welt.PersonIdAsync("pko"), Is.EqualTo(pkId));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Kuerzelregister WHERE AbgeloestAm IS NOT NULL"), Is.EqualTo(1));
    }

    [Test]
    public async Task K1_Wenn_der_Superadmin_pk_in_pko_aendert_und_bestaetigt_dann_heisst_Pruefagent_pko_und_pk_ist_unbekannt()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await welt.GegebenDasRechenbeispielAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var pk = await welt.PersonIdAsync("pk");

        var folgen = await interactor.LiesFolgenAsync(welt.Superadmin, "pk", "pko", default);
        var gewechselt = await interactor.AendereAsync(welt.Superadmin, "pk", "pko", true, default);
        var nochmal = await interactor.AendereAsync(welt.Superadmin, "pk", "pq", true, default);

        Assert.That(folgen, Is.EqualTo(new Kuerzelaenderung.FolgenGezaehlt(new Kuerzelfolgen(2, 2, 1, Personenart.Agent, false), $"\"person-{pk}\"")));
        Assert.That(gewechselt, Is.EqualTo(new Kuerzelaenderung.Gewechselt("pko", "Prüfagent", pk, null)));
        Assert.That(nochmal, Is.EqualTo(new Kuerzelaenderung.PersonUnbekannt()), "ein abgelöstes Kürzel löst nie auf");
        Assert.That(await welt.PersonIdAsync("pko"), Is.EqualTo(pk));
    }

    [Test]
    public async Task K3_Wenn_der_Wechsel_nicht_bestaetigt_ist_dann_bleibt_pk_ohne_Ereignis_und_ohne_abgeloestes_Kuerzel()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var vorher = await StandAsync(welt);

        var ergebnis = await interactor.AendereAsync(welt.Superadmin, "pk", "pko", false, default);
        var mensch = await interactor.AendereAsync(welt.Superadmin, "jb", "jbx", false, default);

        Assert.That(ergebnis, Is.EqualTo(new Kuerzelaenderung.Unbestaetigt()));
        Assert.That(mensch, Is.EqualTo(new Kuerzelaenderung.Unbestaetigt()));
        Assert.That(await StandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task K4_Wenn_das_neue_Kuerzel_vergeben_ungueltig_oder_unveraendert_ist_dann_wird_abgewiesen_ohne_zu_zaehlen_oder_zu_schreiben()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        await interactor.AendereAsync(welt.Superadmin, "pk", "pko", true, default);
        var vorher = await StandAsync(welt);

        var faelle = new Dictionary<string, Kuerzelaenderung>
        {
            ["entw→pk"] = await interactor.AendereAsync(welt.Superadmin, "entw", "pk", true, default),
            ["entw→mi"] = await interactor.AendereAsync(welt.Superadmin, "entw", "mi", true, default),
            ["pko→pk"] = await interactor.AendereAsync(welt.Superadmin, "pko", "pk", true, default),
            ["Folgen entw→pk"] = await interactor.LiesFolgenAsync(welt.Superadmin, "entw", "pk", default),
            ["pko→PKO"] = await interactor.AendereAsync(welt.Superadmin, "pko", "PKO", true, default),
            ["Folgen pko→pko "] = await interactor.LiesFolgenAsync(welt.Superadmin, "pko", "pko ", default),
            ["pko→pko"] = await interactor.AendereAsync(welt.Superadmin, "pko", "pko", true, default),
            ["zz→x1"] = await interactor.AendereAsync(welt.Superadmin, "zz", "x1", true, default),
            ["zz→X-1"] = await interactor.AendereAsync(welt.Superadmin, "zz", "X-1", true, default)
        };

        Assert.That(faelle, Is.EqualTo(new Dictionary<string, Kuerzelaenderung>
        {
            ["entw→pk"] = new Kuerzelaenderung.NeuesVergeben(), ["entw→mi"] = new Kuerzelaenderung.NeuesVergeben(), ["pko→pk"] = new Kuerzelaenderung.NeuesVergeben(),
            ["Folgen entw→pk"] = new Kuerzelaenderung.NeuesVergeben(), ["pko→PKO"] = new Kuerzelaenderung.NeuesUngueltig(),
            ["Folgen pko→pko "] = new Kuerzelaenderung.NeuesUngueltig(), ["pko→pko"] = new Kuerzelaenderung.NeuesGleichAltes(),
            ["zz→x1"] = new Kuerzelaenderung.PersonUnbekannt(), ["zz→X-1"] = new Kuerzelaenderung.PersonUnbekannt()
        }));
        Assert.That(await StandAsync(welt), Is.EqualTo(vorher));
    }

    // Ohne Recht und mit formfalschem Pfadkürzel fragt der Interactor die Datenbank nie: eine unerreichbare Datenbank würde sonst werfen.
    [Test]
    public async Task K5_Wenn_mi_oder_ein_Key_des_Superadmin_fragt_dann_kein_Recht_vor_jeder_Abfrage_und_formfalsche_Pfade_sind_unbekannt()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var ohneDatenbank = new KuerzelAendern(UnerreichbareDatenbank, welt.Uhr);
        var key = welt.Superadmin with { Zugang = Zugangsart.Key };
        var ergebnisse = new List<Kuerzelaenderung>();

        foreach (var ziel in new[] { "entw", "mi", "sa", "zz", "PK", "pk " })
        {
            foreach (var aufrufer in new[] { welt.Mi, key })
            {
                ergebnisse.Add(await ohneDatenbank.LiesFolgenAsync(aufrufer, ziel, "x1", default));
                ergebnisse.Add(await ohneDatenbank.AendereAsync(aufrufer, ziel, "x1", true, default));
            }
        }

        var formfalsch = new List<Kuerzelaenderung>();
        foreach (var ziel in new[] { "PK", "pk ", " pk", "ｐｋ", "pk\t", "pkopkopko", "" })
        {
            formfalsch.Add(await ohneDatenbank.AendereAsync(welt.Superadmin, ziel, "x1", true, default));
        }

        Assert.That(ergebnisse, Is.All.EqualTo(new Kuerzelaenderung.OhneKuerzelrecht()));
        Assert.That(formfalsch, Is.All.EqualTo(new Kuerzelaenderung.PersonUnbekannt()));
        var mitDatenbank = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        Assert.That(await mitDatenbank.LiesFolgenAsync(welt.Superadmin, "entw", "x1", default), Is.TypeOf<Kuerzelaenderung.FolgenGezaehlt>(),
            "Positivkontrolle: der Superadmin mit Sitzung");
    }

    [Test]
    public async Task F5_Wenn_zwei_Personen_gleichzeitig_auf_dasselbe_neue_Kuerzel_wechseln_dann_gelingt_genau_einer_zwanzigmal()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await LegeAgentenAnAsync(welt, 20, "a", "b");

        for (var runde = 0; runde < 20; runde++)
        {
            var (haltend, zweiter) = (runde % 2 == 0) switch
            {
                true => ($"a{runde}", $"b{runde}"),
                false => ($"b{runde}", $"a{runde}")
            };
            var (erster, folgender) = await WettlaufAsync(welt, haltend, $"n{runde}",
                () => new KuerzelAendern(welt.Verbindung, welt.Uhr).AendereAsync(welt.Superadmin, zweiter, $"n{runde}", true, default));

            Assert.That(erster, Is.TypeOf<Kuerzelaenderung.Gewechselt>(), $"Runde {runde}");
            Assert.That(folgender, Is.EqualTo(new Kuerzelaenderung.NeuesVergeben()), $"Runde {runde}");
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel LIKE N'n%'"), Is.EqualTo(20));
        var ohneKonflikt = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        Assert.That(await ohneKonflikt.AendereAsync(welt.Superadmin, "b0", "frei0", true, default), Is.TypeOf<Kuerzelaenderung.Gewechselt>(),
            "Positivkontrolle ohne Haken");
    }

    [Test]
    public async Task F4_Wenn_ein_Wechsel_gegen_ein_gleichzeitiges_Anlegen_mit_demselben_Kuerzel_laeuft_dann_gelingt_genau_eines_zwanzigmal()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await LegeAgentenAnAsync(welt, 20, "c");
        var anlegen = new PersonAnlegen(welt.Verbindung, welt.Uhr);

        for (var runde = 0; runde < 20; runde++)
        {
            var neu = $"m{runde}";
            var (wechsel, anlage) = await WettlaufAsync(welt, $"c{runde}", neu,
                () => anlegen.AnlegenAsync(welt.Mi.Id, new Personenrohangaben(neu, "Gleichzeitig", "agent"), default));

            Assert.That(wechsel, Is.TypeOf<Kuerzelaenderung.Gewechselt>(), $"Runde {runde}");
            Assert.That(anlage, Is.EqualTo(new Personenanlage.KuerzelVergeben()), $"Runde {runde}");
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel LIKE N'm%' AND Name = N'Gleichzeitig'"),
            Is.Zero);
    }

    [Test]
    public async Task F6_Wenn_dieselbe_Person_gleichzeitig_zweimal_wechselt_dann_gelingt_einer_und_der_andere_findet_sie_nicht_mehr()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();

        var (erster, zweiter) = await WettlaufAsync(welt, "pk", "a1",
            () => new KuerzelAendern(welt.Verbindung, welt.Uhr).AendereAsync(welt.Superadmin, "pk", "a2", true, default));

        Assert.That(erster, Is.TypeOf<Kuerzelaenderung.Gewechselt>());
        Assert.That(zweiter, Is.EqualTo(new Kuerzelaenderung.PersonUnbekannt()));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Kuerzel, IIF(AbgeloestAm IS NULL, '', '-')), ',') WITHIN GROUP (ORDER BY Id)
              FROM dbo.Kuerzelregister
             WHERE PersonId = (SELECT PersonId FROM dbo.Kuerzelregister WHERE Kuerzel = N'pk')
            """), Is.EqualTo("pk-,a1"), "a2 bleibt frei");
    }

    // Review-Befund (Sollte): das Zählen der Folgen ist nur lesend und hält keine Sperre auf dbo.Person; ein Anlegen wartet nicht darauf.
    [Test]
    public async Task Wenn_die_Folgen_gezaehlt_werden_und_die_Zaehlung_haengt_dann_wartet_ein_paralleles_Anlegen_nicht()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var gezaehlt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Kuerzelwechselhaken(() => Task.CompletedTask, async () =>
        {
            gezaehlt.SetResult();
            await weiter.Task;
        });
        var zaehlung = new KuerzelAendern(welt.Verbindung, welt.Uhr, haken).LiesFolgenAsync(welt.Superadmin, "pk", "pko", default);
        await gezaehlt.Task;

        var anlegen = new PersonAnlegen(welt.Verbindung, welt.Uhr).AnlegenAsync(welt.Superadmin.Id, new Personenrohangaben("pq", "Neue Person", "agent"), default);
        var erstes = await Task.WhenAny(anlegen, Task.Delay(TimeSpan.FromSeconds(5)));
        weiter.SetResult();

        Assert.That(erstes, Is.SameAs(anlegen), "das Anlegen wartet nicht auf die hängende Zählung");
        Assert.That(await anlegen, Is.TypeOf<Personenanlage.PersonAngelegt>());
        Assert.That(await zaehlung, Is.TypeOf<Kuerzelaenderung.FolgenGezaehlt>());
    }

    // Der erste Wechsel hält nach Prüfung und Sperre; der zweite Aufruf startet, dann schreibt der erste.
    private static async Task<(Kuerzelaenderung Erster, T Zweiter)> WettlaufAsync<T>(Kuerzelwelt welt, string alt, string neu, Func<Task<T>> zweiterAufruf)
    {
        var geprueft = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Kuerzelwechselhaken(async () =>
        {
            geprueft.SetResult();
            await weiter.Task;
        });
        var erster = new KuerzelAendern(welt.Verbindung, welt.Uhr, haken).AendereAsync(welt.Superadmin, alt, neu, true, default);
        await geprueft.Task;
        var zweiter = Task.Run(zweiterAufruf);
        weiter.SetResult();
        return (await erster, await zweiter);
    }

    private static Task LegeAgentenAnAsync(Kuerzelwelt welt, int anzahl, params string[] praefixe)
    {
        var werte = praefixe.SelectMany(praefix => Enumerable.Range(0, anzahl).Select(nummer => $"(N'{praefix}{nummer}', N'Agent', 2, SYSDATETIMEOFFSET())"));
        return Datenbank.FuehreAusAsync(welt.Verbindung, $"INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES {string.Join(", ", werte)};");
    }

    private static async Task<string> StandAsync(Kuerzelwelt welt) =>
        $"{await welt.StandAsync("Person")} {await welt.StandAsync("Kuerzelregister")} {await welt.StandAsync("BenutzerEreignis")}";
}
