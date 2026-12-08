using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// B0958 (R00098 K1–K3): Vorgabe und Board-Werte lesen und schreiben.
[TestFixture]
public sealed class TranskripterfassungRepositoryTests
{
    [Test]
    public async Task Wenn_niemand_gesetzt_hat_dann_steht_die_Vorgabe_auf_an_ohne_Setzer_und_Zeitpunkt()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var stand = await new TranskripterfassungRepository(welt.Verbindung).LiesVorgabeAsync(default);

        Assert.That(stand, Is.EqualTo(new Transkriptvorgabestand(true, null, null)));
    }

    [Test]
    public async Task Wenn_die_Vorgabe_auf_aus_gesetzt_wird_dann_stehen_Wert_Setzer_und_Zeitpunkt_zusammen_und_der_bisherige_Wert_kommt_zurueck()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new TranskripterfassungRepository(welt.Verbindung);

        var bisher = await repository.SetzeVorgabeAsync(false, welt.Sa.Id, Rechtewelt.Zehn, default);

        Assert.That(bisher, Is.True);
        Assert.That(await repository.LiesVorgabeAsync(default),
            Is.EqualTo(new Transkriptvorgabestand(false, Rechtewelt.Zehn, new Transkriptsetzer(welt.Sa.Id, "sa"))));
    }

    [Test]
    public async Task Wenn_der_gleiche_Wert_noch_einmal_gesetzt_wird_dann_aendert_sich_nichts_auch_nicht_Setzer_und_Zeitpunkt()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new TranskripterfassungRepository(welt.Verbindung);
        await repository.SetzeVorgabeAsync(false, welt.Sa.Id, Rechtewelt.Zehn, default);

        var bisher = await repository.SetzeVorgabeAsync(false, welt.Mi.Id, Rechtewelt.Zehn.AddMinutes(5), default);

        Assert.That(bisher, Is.Null);
        Assert.That(await repository.LiesVorgabeAsync(default),
            Is.EqualTo(new Transkriptvorgabestand(false, Rechtewelt.Zehn, new Transkriptsetzer(welt.Sa.Id, "sa"))));
    }

    [Test]
    public async Task Wenn_der_letzte_Setzer_zurueckstellt_dann_gewinnt_er_mit_eigenem_Zeitpunkt()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new TranskripterfassungRepository(welt.Verbindung);
        await repository.SetzeVorgabeAsync(false, welt.Sa.Id, Rechtewelt.Zehn, default);

        var bisher = await repository.SetzeVorgabeAsync(true, welt.Mi.Id, Rechtewelt.Zehn.AddMinutes(5), default);

        Assert.That(bisher, Is.False);
        Assert.That(await repository.LiesVorgabeAsync(default),
            Is.EqualTo(new Transkriptvorgabestand(true, Rechtewelt.Zehn.AddMinutes(5), new Transkriptsetzer(welt.Mi.Id, "mi"))));
    }

    [Test]
    public async Task Wenn_drei_Boards_gefragt_werden_und_eines_einen_Wert_hat_dann_kommt_nur_dieses_in_einer_Abfrage_und_bleibt_ohne_Boards_leer()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var entwicklung = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var personal = await welt.LegeBoardAnAsync(welt.Mi, "Personal");
        var marketing = await welt.LegeBoardAnAsync(welt.Mi, "Marketing");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({personal.Id}, 0, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);
        var repository = new TranskripterfassungRepository(welt.Verbindung);
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var werte = await repository.LiesBoardwerteAsync([entwicklung.Id, personal.Id, marketing.Id], default);

        Assert.That(werte, Is.EqualTo(new Dictionary<int, bool> { [personal.Id] = false }));
        Assert.That(befehle.Stand - vorher, Is.EqualTo(1), "eine Abfrage für alle Boards");
        Assert.That(await repository.LiesBoardwerteAsync([entwicklung.Id], default), Is.Empty, "Positivkontrolle: ohne Zeile ungesetzt, mit Zeile gelesen");
    }
}
