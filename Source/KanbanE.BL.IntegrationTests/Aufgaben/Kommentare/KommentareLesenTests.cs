using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Kommentare;

// B0575 (R00049 K3; Angriffsmatrix I0105 K5, B1, L1, L2, L5, L6) gegen SQL Server: Seiten rückwärts, Cursor als Schranke innerhalb der
// Aufgabe, feste Abfragenzahl, heutiges Kürzel per Primärschlüssel.
[TestFixture]
public sealed class KommentareLesenTests
{
    [Test]
    public async Task K3_L1_Wenn_120_Kommentare_mit_Limit_50_gelesen_werden_dann_kommen_71_bis_120_dann_21_bis_70_dann_1_bis_20_ohne_Cursor()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await GibKommentareAsync(welt, welt.Login, 120);

        var erste = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, null));
        var zweite = Seite(await LiesAsync(welt, welt.Jb, welt.Login, 50, erste.Frueher));
        var dritte = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, zweite.Frueher));

        Assert.That(Texte(erste), Is.EqualTo(Nummern(71, 50)));
        Assert.That(Texte(zweite), Is.EqualTo(Nummern(21, 50)));
        Assert.That(Texte(dritte), Is.EqualTo(Nummern(1, 20)));
        Assert.That(new[] { erste.Anzahl, zweite.Anzahl, dritte.Anzahl }, Is.All.EqualTo(120));
        Assert.That(erste.Frueher, Is.Not.Null);
        Assert.That(dritte.Frueher, Is.Null);
        Assert.That(erste.Kommentare[0].Person, Is.EqualTo(new Kommentarperson("mi", "Mira Imhof")));
    }

    [Test]
    public async Task L1_Wenn_genau_so_viele_Kommentare_wie_das_Limit_da_sind_dann_kein_Cursor_und_mit_einem_mehr_der_Cursor_auf_dem_aeltesten_gezeigten()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await GibKommentareAsync(welt, welt.Login, 50);

        var genau = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, null));
        await GibKommentareAsync(welt, welt.Login, 1);
        var einMehr = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, null));

        Assert.That(Texte(genau), Is.EqualTo(Nummern(1, 50)));
        Assert.That(genau.Frueher, Is.Null, "50 von 50: nichts davor");
        Assert.That(Texte(einMehr), Is.EqualTo(Nummern(2, 50)));
        Assert.That(einMehr.Frueher, Is.Not.Null, "51 bei Limit 50: K1 liegt davor");
        var davor = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, einMehr.Frueher));
        Assert.That(Texte(davor), Is.EqualTo(Nummern(1, 1)));
        Assert.That(davor.Frueher, Is.Null);
    }

    [Test]
    public async Task L1_Wenn_keine_Kommentare_da_sind_oder_zwei_den_gleichen_Zeitpunkt_haben_dann_leer_bzw_in_Eingangsreihenfolge()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();

        var leer = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, null));
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, welt.Login, "b zuerst"));
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Superadmin, welt.Login, "a danach"));
        var zwei = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 1, null));

        Assert.That(leer.Anzahl, Is.Zero);
        Assert.That(leer.Kommentare.Kommentaranzahl, Is.Zero);
        Assert.That(leer.Frueher, Is.Null);
        Assert.That(Texte(zwei), Is.EqualTo(new[] { "a danach" }));
        var davor = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 1, zwei.Frueher));
        Assert.That(Texte(davor), Is.EqualTo(new[] { "b zuerst" }), "gleicher Zeitpunkt: Eingangsreihenfolge über die Id");
    }

    [Test]
    public async Task B1_Wenn_mi_eine_unsichtbare_oder_unbekannte_Aufgabe_liest_dann_ist_es_dieselbe_Antwort_mit_derselben_Abfragenzahl()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await GibKommentareAsync(welt, welt.Gehalt, 3);

        var unsichtbar = await LiesAsync(welt, welt.Mi, welt.Gehalt, 1, null);
        var unbekannt = await LiesAsync(welt, welt.Mi, Guid.NewGuid(), 1, null);

        Assert.That(unsichtbar, Is.TypeOf<Kommentarleseergebnis.KommentareOhneSichtbareAufgabe>());
        Assert.That(unbekannt, Is.TypeOf<Kommentarleseergebnis.KommentareOhneSichtbareAufgabe>());
        Assert.That(((Kommentarleseergebnis.KommentareOhneSichtbareAufgabe)unsichtbar).Lesemass, Is.EqualTo(((Kommentarleseergebnis.KommentareOhneSichtbareAufgabe)unbekannt).Lesemass));
        Assert.That(Seite(await LiesAsync(welt, welt.Superadmin, welt.Gehalt, 50, null)).Anzahl, Is.EqualTo(3), "Positivkontrolle: sichtbar für sa");
        Assert.That(await LiesAsync(welt, welt.Superadmin, Guid.NewGuid(), 50, null), Is.TypeOf<Kommentarleseergebnis.KommentareOhneSichtbareAufgabe>());
    }

    [Test]
    public async Task L2_Wenn_der_Cursor_von_einer_fremden_Aufgabe_kommt_oder_nie_da_war_dann_kommen_nur_Kommentare_der_Aufgabe_im_Pfad()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await GibKommentareAsync(welt, welt.Login, 3);
        var fremd = Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Superadmin, welt.Gehalt, "Marke-T3-105"));

        var mitFremdemCursor = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, fremd.Id));
        var mitNieDagewesenem = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, fremd.Id + 1000));
        var vorDemAeltesten = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, 1));

        Assert.That(Texte(mitFremdemCursor), Is.EqualTo(Nummern(1, 3)));
        Assert.That(Texte(mitNieDagewesenem), Is.EqualTo(Texte(mitFremdemCursor)), "kein Orakel über einen fremden Kommentar");
        Assert.That(Texte(vorDemAeltesten), Is.Empty);
        Assert.That(vorDemAeltesten.Frueher, Is.Null);
    }

    [Test]
    public async Task L5_Wenn_eine_Seite_1_50_oder_120_Kommentare_von_vielen_Personen_hat_dann_ist_die_Zahl_der_Abfragen_gleich()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await GibKommentareAsync(welt, welt.Login, 1);
        var eine = Mass(await LiesAsync(welt, welt.Mi, welt.Login, 50, null));
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Superadmin, welt.Login, "sa"));
        await GibKommentareAsync(welt, welt.Login, 119);

        var viele = Mass(await LiesAsync(welt, welt.Jb, welt.Login, 200, null));

        Assert.That(viele.Abfragen, Is.EqualTo(eine.Abfragen));
    }

    [Test]
    public async Task L6_Wenn_der_Name_der_Person_sich_aendert_dann_nennt_die_Seite_den_heutigen_ueber_den_Primaerschluessel()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, welt.Login, "Erster"));

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Person SET Name = N'Mira X' WHERE Id = {welt.Mi.EigenePersonId};");

        var seite = Seite(await LiesAsync(welt, welt.Mi, welt.Login, 50, null));
        Assert.That(seite.Kommentare[0].Person, Is.EqualTo(new Kommentarperson("mi", "Mira X")));
    }

    private static Task<Kommentarleseergebnis> LiesAsync(Kommentarwelt welt, KanbanE.BL.Benutzer.AngemeldeterBenutzer benutzer, Guid aufgabe,
        int limit, long? frueher) =>
        new KommentareLesen(welt.Verbindung).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), new Kommentarseitenwahl(limit, frueher));

    private static Kommentarseite Seite(Kommentarleseergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Kommentarleseergebnis.KommentarseiteGelesen>());
        return ((Kommentarleseergebnis.KommentarseiteGelesen)ergebnis).Seite;
    }

    private static KanbanE.BL.Benutzer.Verzeichnis.Lesemass Mass(Kommentarleseergebnis ergebnis) =>
        ((Kommentarleseergebnis.KommentarseiteGelesen)ergebnis).Lesemass;

    private static string[] Texte(Kommentarseite seite)
    {
        var texte = new List<string>();
        foreach (var kommentar in seite.Kommentare)
        {
            texte.Add(kommentar.Text);
        }

        return texte.ToArray();
    }

    private static string[] Nummern(int ab, int anzahl) => Enumerable.Range(ab, anzahl).Select(nummer => $"K{nummer}").ToArray();

    // Viele Kommentare stellt die Testumgebung in einem Zug her; Texte K<laufende Nummer> ab der nächsten freien.
    private static async Task GibKommentareAsync(Kommentarwelt welt, Guid aufgabe, int anzahl)
    {
        var schon = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeKommentar WHERE AufgabeId = '{aufgabe}';");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
                 SELECT '{aufgabe}', CONCAT(N'K', {schon} + z.n), SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM (SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) z
                  CROSS JOIN dbo.Benutzer b
                  WHERE b.Id = {welt.Mi.Id}
                  ORDER BY z.n;
            """);
    }
}
