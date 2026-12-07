using KanbanE.BL.Abfragen;
using KanbanE.BL.IntegrationTests.Personen.Verzeichnis;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.IntegrationTests.Personen.Zustand;

// B0644 (R00054, Angriffsmatrix I0134 L1, L3): die Liste nennt den Zustand jeder Person, die Suche nur aktive — der Filter steht vor TOP.
[TestFixture]
public sealed class PersonenzustandVerzeichnisTests
{
    [Test]
    public async Task Wenn_fuenf_von_45_Personen_stillgelegt_sind_dann_nennt_die_Liste_ihren_Zustand_und_Reihenfolge_und_Zaehlung_bleiben()
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        var verzeichnis = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);
        var vorher = await LiesAlleAsync(verzeichnis);

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            UPDATE dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel IN (N'entw', N'p3', N'p17', N'p40', N'plan');
            """);
        var nachher = await LiesAlleAsync(verzeichnis);

        Assert.That(vorher.Zeilen.Select(zeile => zeile.Zustand).Distinct(), Is.EqualTo(new[] { Personenzustand.Aktiv }), "Positivkontrolle: vorher ist niemand stillgelegt");
        Assert.That(nachher.Zeilen.Select(zeile => zeile.Kuerzel), Is.EqualTo(vorher.Zeilen.Select(zeile => zeile.Kuerzel)), "Stillgelegte bleiben an ihrem Platz nach Name");
        Assert.That(nachher.Gesamt, Is.EqualTo(45));
        Assert.That(nachher.Zeilen.Where(zeile => zeile.Zustand == Personenzustand.Stillgelegt).Select(zeile => zeile.Kuerzel).Order(),
            Is.EqualTo(new[] { "entw", "p17", "p3", "p40", "plan" }));
        Assert.That(nachher.Zeilen.Single(zeile => zeile.Kuerzel == "entw"), Is.EqualTo(new Personenzeile("entw", "Entwickler", Personenart.Agent, false, Personenzustand.Stillgelegt)));
        Assert.That(nachher.Abfragen, Is.LessThanOrEqualTo(2), "die Lesefrage bleibt bei höchstens zwei Abfragen");
    }

    [Test]
    public async Task Wenn_der_Benutzer_einer_Person_geloescht_ist_dann_fuehrt_die_Liste_sie_als_stillgelegt_mit_Benutzer()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("tk", "Tom Klein", Personenbestand.Mensch, "tk")]);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            UPDATE dbo.Benutzer
               SET GeloeschtAm = SYSDATETIMEOFFSET()
             WHERE Anmeldename = N'tk';

            UPDATE dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel = N'tk';
            """);

        var liste = await LiesAlleAsync(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));

        Assert.That(liste.Zeilen.Single(zeile => zeile.Kuerzel == "tk"), Is.EqualTo(new Personenzeile("tk", "Tom Klein", Personenart.Mensch, true, Personenzustand.Stillgelegt)));
        Assert.That(liste.Zeilen.Single(zeile => zeile.Kuerzel == "mi").Zustand, Is.EqualTo(Personenzustand.Aktiv));
    }

    [Test]
    public async Task Wenn_25_Personen_zu_ent_passen_und_5_stillgelegt_sind_dann_findet_die_Suche_20_ohne_Stillgelegte_und_mehr_ist_falsch()
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        await Personenbestand.LegeAnAsync(datenbank, Personenbestand.Nummeriert("Entscheider", "es", 24, Personenbestand.Agent));
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));
        var vorher = await SucheEntAsync(suche);

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            UPDATE dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel IN (N'entw', N'es1', N'es2', N'es3', N'es4');
            """);
        var nachher = await SucheEntAsync(suche);

        Assert.That((vorher.Treffer.Trefferanzahl, vorher.Mehr), Is.EqualTo((20, true)), "Positivkontrolle: 25 passen, 20 werden genannt, es gibt mehr");
        Assert.That(nachher.Treffer.Trefferanzahl, Is.EqualTo(20), "25 − 5 = 20");
        Assert.That(nachher.Mehr, Is.False);
        Assert.That(Kuerzel(nachher), Does.Not.Contain("entw").And.Not.Contain("es1").And.Not.Contain("es4"));
        Assert.That(Kuerzel(nachher), Does.Contain("es5").And.Contain("es24"), "die Aktiven sind alle da");
    }

    [Test]
    public async Task Wenn_eine_stillgelegte_Person_zurueckgeholt_wird_dann_findet_die_Suche_sie_wieder()
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "UPDATE dbo.Person SET StillgelegtAm = SYSDATETIMEOFFSET() WHERE Kuerzel = N'entw';");
        var still = await SucheEntAsync(suche);

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "UPDATE dbo.Person SET StillgelegtAm = NULL WHERE Kuerzel = N'entw';");
        var zurueck = await SucheEntAsync(suche);

        Assert.That(Kuerzel(still), Is.Empty);
        Assert.That(Kuerzel(zurueck), Is.EqualTo(new[] { "entw" }));
    }

    private static async Task<Personensuchergebnis.Gesucht> SucheEntAsync(Personensuche suche) =>
        (Personensuchergebnis.Gesucht)await suche.SucheAsync(Abfragewert.Aus(["ent"]), default);

    private static string[] Kuerzel(Personensuchergebnis.Gesucht ergebnis)
    {
        var kuerzel = new List<string>();
        foreach (var treffer in ergebnis.Treffer)
        {
            kuerzel.Add(treffer.Kuerzel);
        }

        return kuerzel.ToArray();
    }

    private static async Task<Liste> LiesAlleAsync(PersonenverzeichnisRepository verzeichnis)
    {
        var seite = await verzeichnis.LiesSeiteAsync(new Personenlistenform("", null, 1, 100), default);
        var zeilen = new List<Personenzeile>();
        foreach (var zeile in seite)
        {
            zeilen.Add(zeile);
        }

        return new Liste(zeilen, seite.Gesamt, seite.Lesezaehlung.Abfragen);
    }

    private sealed record Liste(IReadOnlyList<Personenzeile> Zeilen, int Gesamt, long Abfragen);
}
