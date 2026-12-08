using System.Text;
using KanbanE.BL.Aufgaben.Fortschritt;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Fortschritt;

[TestFixture]
public sealed class FortschrittSchreibenTests
{
    [Test]
    public async Task Wenn_nur_der_Autor_einer_sonst_gleichen_Meldung_wechselt_dann_bleiben_Zeit_Autor_Stand_und_Historie()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "Zu erledigen");
        var kennung = new Aufgabenkennung(id);
        var verbindung = welt.Welt.Verbindung;
        var verteiler = new Fortschrittsverteiler();
        var uhr = welt.Welt.Uhr;
        var gesetztAm = uhr.Jetzt;
        var fortschritt = new AufgabeFortschrittAendern(verbindung, uhr, verteiler);
        var vorher = await LiesAufgabenstandAsync(verbindung, id);

        var gesetzt = (Fortschrittsergebnis.Gesetzt)await fortschritt.SetzeAsync(welt.Welt.Mi, kennung, Meldung(40), default);
        uhr.Jetzt = gesetztAm.AddMinutes(5);
        var wiederholt = (Fortschrittsergebnis.Unveraendert)await fortschritt.SetzeAsync(welt.Welt.Superadmin, kennung, Meldung(40), default);
        Assert.That(wiederholt.Bild, Is.EqualTo(gesetzt.Bild));
        Assert.That(gesetzt.Bild.GesetztAm, Is.EqualTo(gesetztAm));
        Assert.That(gesetzt.Bild.Von, Is.EqualTo(new Fortschrittsbild.Person("mi", "Mira Imhof")));
        var vonBenutzer = await Datenbank.LiesWertAsync(verbindung, "SELECT GesetztVonBenutzerId FROM dbo.AufgabeFortschritt;");
        Assert.That(vonBenutzer, Is.EqualTo(welt.Welt.Mi.Id));
        var entfernt = await fortschritt.EntferneAsync(welt.Welt.Mi, kennung, default);
        var nochmals = await fortschritt.EntferneAsync(welt.Welt.Mi, kennung, default);
        Assert.That(entfernt, Is.TypeOf<Fortschrittsergebnis.Geloescht>());
        Assert.That(nochmals, Is.EqualTo(new Fortschrittsergebnis.Unveraendert(null)));
        Assert.That(verteiler.Gesendete, Has.Count.EqualTo(2));
        Assert.That(await LiesAufgabenstandAsync(verbindung, id), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_zwei_erste_Schreiber_ueberlappen_dann_wartet_der_zweite_und_ersetzt_den_Stand()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "Zu erledigen");
        await welt.LegeAuchAufAsync(welt.Personal, "In Arbeit", id);
        var kennung = new Aufgabenkennung(id);
        var verbindung = welt.Welt.Verbindung;
        var verteiler = new Fortschrittsverteiler();
        var vorInsert = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = new AufgabeFortschrittAendern(verbindung, welt.Welt.Uhr, verteiler, async ct =>
        {
            vorInsert.SetResult();
            await weiter.Task.WaitAsync(ct);
        }, null);
        var zweiter = new AufgabeFortschrittAendern(verbindung, welt.Welt.Uhr, verteiler);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var ersteSchreibung = erster.SetzeAsync(welt.Welt.Mi, kennung, Meldung(40), frist.Token);
        Task<Fortschrittsergebnis>? zweiteSchreibung = null;
        try
        {
            await vorInsert.Task.WaitAsync(frist.Token);
            zweiteSchreibung = zweiter.SetzeAsync(welt.Welt.Superadmin, kennung, Meldung(75), frist.Token);
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(verbindung, zweiteSchreibung), Is.True,
                "der zweite Schreiber wartet auf den gesperrten fehlenden Schlüssel");
            Assert.That(verteiler.Gesendete, Is.Empty);
        }
        finally
        {
            weiter.TrySetResult();
            await ersteSchreibung;
            if (zweiteSchreibung is not null) await zweiteSchreibung;
        }

        Assert.That(((Fortschrittsergebnis.Gesetzt)await ersteSchreibung).Bild.Prozent, Is.EqualTo(40));
        Assert.That(((Fortschrittsergebnis.Gesetzt)await zweiteSchreibung!).Bild.Prozent, Is.EqualTo(75));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeFortschritt;"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM dbo.AufgabeFortschritt WHERE Prozent = 75;"), Is.EqualTo(1));
        Assert.That(verteiler.Gesendete.Select(meldung => meldung.BoardId),
            Is.EquivalentTo(new[] { welt.Entwicklung.Id, welt.Personal.Id, welt.Entwicklung.Id, welt.Personal.Id }));
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_der_Schreibung_abbricht_dann_bleiben_Tabelle_und_Strom_unveraendert()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit");
        var verbindung = welt.Welt.Verbindung;
        var verteiler = new Fortschrittsverteiler(verbindung);
        var kennung = new Aufgabenkennung(id);
        var mitAbbruch = new AufgabeFortschrittAendern(verbindung, welt.Welt.Uhr, verteiler, null,
            _ => throw new InvalidOperationException("Probe vor Commit"));

        Assert.That(Assert.ThrowsAsync<InvalidOperationException>(
            () => mitAbbruch.SetzeAsync(welt.Welt.Mi, kennung, Meldung(1), default))!.Message, Is.EqualTo("Probe vor Commit"));
        Assert.That(verteiler.Gesendete, Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeFortschritt;"), Is.Zero);

        var regulaer = new AufgabeFortschrittAendern(verbindung, welt.Welt.Uhr, verteiler);
        var ergebnis = await regulaer.SetzeAsync(welt.Welt.Mi, kennung, Meldung(2), default);
        Assert.That(ergebnis, Is.TypeOf<Fortschrittsergebnis.Gesetzt>());
        Assert.That(verteiler.Gesendete, Has.Count.EqualTo(1));
    }

    private static Fortschrittsanfrage Meldung(int prozent) =>
        Fortschrittspruefung.Lies(Encoding.UTF8.GetBytes($"{{\"prozent\":{prozent}}}")).Anfrage!;

    private static Task<object?> LiesAufgabenstandAsync(string verbindung, Guid id) =>
        Datenbank.LiesWertAsync(verbindung, $"""
            SELECT CONCAT(a.Version, '|', a.GeaendertAm, '|',
                   (
                       SELECT COUNT(*)
                         FROM dbo.AufgabeEreignis e
                        WHERE e.AufgabeId = a.Id
                   ))
              FROM dbo.Aufgabe a
             WHERE a.Id = '{id:D}';
            """);

    private sealed class Fortschrittsverteiler(string? verbindung = null) : IEreignisverteiler
    {
        public System.Collections.Concurrent.ConcurrentQueue<GeschriebenesEreignis> Gesendete { get; } = new();

        public async Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            if (verbindung is not null)
            {
                var bestaetigt = await Datenbank.ZaehleAsync(verbindung, """
                    SELECT COUNT(*)
                      FROM dbo.AufgabeFortschritt WITH (READPAST, READCOMMITTEDLOCK);
                    """);
                Assert.That(bestaetigt, Is.EqualTo(1), "erst nach dem Commit");
            }

            Gesendete.Enqueue(ereignis);
        }
    }
}
