using System.Globalization;
using KanbanE.BL.Boards.Termine;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Termine;

// B1308 (ADR-0084 Entscheidung 4; Angriffsmatrix I0079 E1–E7, J6): die eine Lesestelle der Termine eines Boards — Folge, Form, Sicht, eine Anweisung.
// Setzt die Kultur des Prozesses (Probe „Kultur ändert nichts“): darum ohne Parallellauf.
[TestFixture]
[NonParallelizable]
public sealed class BoardtermineLesenTests
{
    [Test]
    public async Task Wenn_ein_Board_keine_Termine_hat_dann_ist_die_Liste_leer_und_nie_null()
    {
        await using var welt = await Termine.WeltAsync();

        var liste = await welt.Lesen.LiesAsync(welt.Board.Id);

        Assert.That(liste.Anzahl, Is.Zero);
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, "entwicklung"), Is.Not.Null.And.Property(nameof(Terminliste.Anzahl)).Zero);
    }

    [Test]
    public async Task Wenn_Termine_gelesen_werden_dann_gilt_die_Folge_Datum_Name_binaer_Id_und_jeder_Eintrag_traegt_die_sieben_Felder()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("Jahresende", "2026-12-31", "blue", "gepunktet", "mittel");
        await welt.FuegeEinAsync("Abnahme", "2026-12-15", "green", "durchgezogen", "duenn");
        await welt.FuegeEinAsync("ä", "2027-01-01", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("a", "2027-01-01", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("B", "2027-01-01", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("A", "2027-01-01", "red", "gestrichelt", "dick");

        var liste = (await welt.Lesen.LiesAsync(welt.Board.Id)).ToArray();

        Assert.That(liste.Select(termin => termin.Name), Is.EqualTo(new[] { "Abnahme", "Release", "Jahresende", "A", "B", "a", "ä" }), "Datum, dann Name binär (Groß vor Klein, Umlaut hinten)");
        Assert.That(liste[1], Is.EqualTo(new Termin(await welt.IdVonAsync("Release"), "Release", "2026-12-15", "red", "gestrichelt", "dick", 1)));
    }

    [Test]
    public async Task Wenn_zwei_Termine_an_Datum_und_Name_gleich_sind_dann_entscheidet_die_Id_und_zwei_Laeufe_liefern_dieselbe_Folge()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("release ", "2026-12-15", "red", "gestrichelt", "dick");

        var ersterLauf = (await welt.Lesen.LiesAsync(welt.Board.Id)).Select(termin => termin.Id).ToArray();
        var zweiterLauf = (await welt.Lesen.LiesAsync(welt.Board.Id)).Select(termin => termin.Id).ToArray();

        Assert.That(ersterLauf, Is.EqualTo(zweiterLauf));
        Assert.That(ersterLauf.Length, Is.EqualTo(2));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(20)]
    public async Task Wenn_ein_Board_n_Termine_hat_dann_liest_die_Lesestelle_in_genau_einer_Anweisung(int anzahl)
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuelleAsync(anzahl);
        using var zaehler = new Abfragezaehler(welt.Verbindung);
        var vorher = zaehler.Messe();

        var liste = await welt.Lesen.LiesAsync(welt.Board.Id);

        Assert.That(liste.Anzahl, Is.EqualTo(anzahl));
        Assert.That(Abfragezaehler.Unterschied(vorher, zaehler.Messe())[Abfragezaehler.Boardtermine], Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Server_eine_andere_Kultur_hat_dann_bleibt_das_gelesene_Datum_derselbe_Kalendertag()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");
        var vorher = CultureInfo.CurrentCulture;
        try
        {
            foreach (var kultur in new[] { "ar-SA", "th-TH", "fa-IR" })
            {
                CultureInfo.CurrentCulture = new CultureInfo(kultur);

                var liste = await welt.Lesen.LiesAsync(welt.Board.Id);

                Assert.That(liste.Single().Datum, Is.EqualTo("2026-12-15"), kultur);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    [Test]
    public async Task Wenn_jemand_das_Board_sieht_dann_liest_er_die_Termine_wer_es_nicht_sieht_bekommt_dieselbe_Antwort_wie_bei_einem_unbekannten_Board()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 1);
        var geheim = await welt.Welt.MiLegtAnAsync("Geheim");
        await welt.FuegeEinAsync("Geheimtermin", "2026-12-15", "red", "gestrichelt", "dick", geheim.Id);
        var altprojekt = await welt.Welt.MiLegtAnAsync("Altprojekt");
        await welt.FuegeEinAsync("Altlast", "2026-12-15", "red", "gestrichelt", "dick", altprojekt.Id);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {welt.Mi.Id} WHERE Id = {altprojekt.Id};");
        var weg = await welt.Welt.MiLegtAnAsync("Weg");
        await welt.FuegeEinAsync("Weg-Termin", "2026-12-15", "red", "gestrichelt", "dick", weg.Id);
        await welt.Welt.LoescheBoardAsync(weg);

        Assert.That((await welt.Lesen.LiesFuerAsync(welt.Mi, "entwicklung"))!.Single().Name, Is.EqualTo("Release"));
        Assert.That((await welt.Lesen.LiesFuerAsync(welt.Welt.Jb, "entwicklung"))!.Single().Name, Is.EqualTo("Release"), "ein Eingeladener liest");
        Assert.That((await welt.Lesen.LiesFuerAsync(welt.Welt.Superadmin, "geheim"))!.Single().Name, Is.EqualTo("Geheimtermin"), "der Superadmin sieht jedes aktive Board");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Welt.Jb, "geheim"), Is.Null, "kein Recht");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, "altprojekt"), Is.Null, "archiviert: auch für Administratorin");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Welt.Superadmin, "altprojekt"), Is.Null, "archiviert: auch für den Superadmin");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, "weg"), Is.Null, "gelöscht");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, "gibt-es-nicht"), Is.Null);
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, ".."), Is.Null);
    }

    [Test]
    public async Task Wenn_ein_Board_geloescht_und_danach_ein_neues_angelegt_wird_dann_erbt_das_neue_keine_Termine()
    {
        await using var welt = await Termine.WeltAsync();
        var alt = await welt.Welt.MiLegtAnAsync("Weg");
        await welt.FuegeEinAsync("Weg-Termin", "2026-12-15", "red", "gestrichelt", "dick", alt.Id);
        await welt.Welt.LoescheBoardAsync(alt);

        var neu = await welt.Welt.MiLegtAnAsync("Weg neu");

        Assert.That((await welt.Lesen.LiesAsync(neu.Id)).Anzahl, Is.Zero);
        Assert.That(neu.Id, Is.Not.EqualTo(alt.Id));
    }
}
