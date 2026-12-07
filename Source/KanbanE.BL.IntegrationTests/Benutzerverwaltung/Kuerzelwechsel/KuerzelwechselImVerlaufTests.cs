using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Verlauf;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;
using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Kuerzelwechsel;

// B0624 (R00052 K6, Angriffsmatrix I0199 H2): der Verlauf nennt alt → neu je Ereignis aus dem Register, keine Zahl, richtige Paarung
// auch bei zwei Wechseln im selben Augenblick (die Uhr der Testwelt steht).
[TestFixture]
public sealed class KuerzelwechselImVerlaufTests
{
    [Test]
    public async Task Wenn_jb_zweimal_im_selben_Augenblick_wechselt_dann_nennt_der_Verlauf_jb_jbx_und_jbx_jbz_durch_sa_ohne_Zahl()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var interactor = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        await interactor.AendereAsync(welt.Superadmin, "jb", "jbx", true, default);
        await interactor.AendereAsync(welt.Superadmin, "jbx", "jbz", true, default);
        var verlauf = new BenutzerVerlaufLesen(new BenutzerverlaufRepository(welt.Verbindung));

        var ergebnis = await verlauf.LiesAsync(welt.Superadmin, "jbz", new Abfragewert(null, false));
        var alt = await verlauf.LiesAsync(welt.Superadmin, "jb", new Abfragewert(null, false));

        var eintraege = ((Verlaufsergebnis.VerlaufGeliefert)ergebnis).Eintraege;
        var wechsel = new List<string>();
        foreach (var eintrag in eintraege)
        {
            if (eintrag.Kuerzel is not null)
            {
                wechsel.Add($"{eintrag.Art}|{eintrag.Kuerzel.Alt}→{eintrag.Kuerzel.Neu}|{eintrag.Durch?.Kuerzel}|{eintrag.Zusatz.Zahlenanzahl}|{eintrag.Zeitpunkt:O}");
            }
        }

        var zeit = welt.Uhr.Jetzt.ToString("O");
        Assert.That(wechsel, Is.EqualTo(new[]
        {
            $"benutzer.kuerzel-geaendert|jbx→jbz|sa|0|{zeit}", $"benutzer.kuerzel-geaendert|jb→jbx|sa|0|{zeit}"
        }));
        Assert.That(alt, Is.TypeOf<Verlaufsergebnis.Unbekannt>(), "das abgelöste Kürzel löst den Verlauf nicht auf");
    }
}
