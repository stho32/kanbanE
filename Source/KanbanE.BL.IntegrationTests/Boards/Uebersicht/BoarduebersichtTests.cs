using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Uebersicht;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Uebersicht;

[TestFixture]
public sealed class BoarduebersichtTests
{
    [Test]
    public async Task K1_A3_Nur_die_eigenen_40_bestimmen_Folge_und_Fortsetzung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        var erwartet = new[] { 3, 2, 7 }.Concat(Enumerable.Range(1, 40).Except([3, 2, 7])).Select(Slug).ToArray();
        foreach (int? groesse in new int?[] { null, 1, 7, 20, 25, 50 })
        {
            var schritt = groesse ?? 25;
            for (var seite = 1; seite <= (39 / schritt) + 2; seite++)
            {
                var teil = await LiesAsync(welt, welt.Mi, seite: seite, groesse: groesse);
                Assert.That(teil.Boards.Select(b => b.Slug), Is.EqualTo(erwartet.Skip((seite - 1) * schritt).Take(schritt)));
                Assert.That(teil.Weiter, Is.EqualTo(seite * schritt < 40));
                Assert.That(teil.Archivierte, Is.EqualTo(1));
            }
        }
        var ende = await LiesAsync(welt, welt.Mi, seite: int.MaxValue, groesse: 50);
        Assert.That(ende.Boards, Is.Empty);
        Assert.That(ende.Weiter, Is.False);
    }

    [Test]
    public async Task A1_Titel_Adresse_und_eigene_Kennung_aller_960_bleiben_verborgen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        foreach (var zustand in new[] { "aktiv", "archiviert" })
        {
            var suchtexte = Enumerable.Range(41, 960).SelectMany(n => new[] { Slug(n), $"Geheim-7Q-{n:00000}" });
            foreach (var text in suchtexte.Concat(["GEH", "HEIM-7Q", "Gehaltsrunde", "weg-", "fremdarchiv", "Zzz"]))
            {
                var seite = await LiesAsync(welt, welt.Mi, zustand, q: text);
                Assert.That(seite.Boards, Is.Empty, text);
                Assert.That(seite.Weiter, Is.False);
                Assert.That(seite.Archivierte, Is.EqualTo(1));
            }
        }
    }

    [Test]
    public async Task K2_K3_G6_Alle_Felder_je_Rolle_und_Zustand()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        await Uebersichtsbestand.KartenAsync(welt, "altsystem", 3);
        await Uebersichtsbestand.KartenAsync(welt, Slug(3), 12);
        var sa = welt.Superadmin;
        await PruefeKartenzahlenAsync(welt);
        await PruefeAlleFelderAsync(welt, sa, 1000, 2);
        await PruefeAlleFelderAsync(welt, welt.Mi, 40, 1);
        await PruefeAlleFelderAsync(welt, welt.Jb, 1, 0);
        await PruefeAlleFelderAsync(welt, sa with { IstSuperadmin = false }, 0, 0);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            UPDATE dbo.BoardRecht SET Stufe = 2 WHERE BenutzerId = {welt.Jb.Id};
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 SELECT Id, {sa.Id}, 1, SYSDATETIMEOFFSET() FROM dbo.Board WHERE Slug IN ('board-00003', 'altsystem');
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 SELECT Id, {sa.Id}, 3, SYSDATETIMEOFFSET() FROM dbo.Board WHERE Slug IN ('board-00007', 'fremdarchiv');
            """);
        await PruefeAlleFelderAsync(welt, welt.Jb, 1, 0);
        await PruefeAlleFelderAsync(welt, sa, 1000, 2);
    }

    private static async Task PruefeKartenzahlenAsync(Boardwelt welt)
    {
        var archiv = new ArchivierteBoardsLesen(welt.Verbindung);
        var liste = await archiv.AusfuehrenAsync(welt.Mi, new("1", false), new("25", false), default);
        ArchiviertesBoard[] bestand = [.. liste!];
        var altsystem = (await LiesAsync(welt, welt.Mi, "archiviert")).Boards.Single();
        var leer = (await LiesAsync(welt, welt.Mi, q: Slug(1))).Boards.Single();

        Assert.That(altsystem.Slug, Is.EqualTo("altsystem"));
        Assert.That(altsystem.Karten, Is.EqualTo(3));
        Assert.That(bestand.Single().Slug, Is.EqualTo(altsystem.Slug));
        Assert.That(bestand.Single().Karten, Is.EqualTo(altsystem.Karten));
        Assert.That(leer.Karten, Is.Zero);
    }

    private static async Task PruefeAlleFelderAsync(Boardwelt welt, AngemeldeterBenutzer wer, int aktiv, int archiv)
    {
        foreach (var (zustand, anzahl) in new[] { ("aktiv", aktiv), ("archiviert", archiv) })
        {
            var erwartet = await Uebersichtsbestand.OrakelAsync(welt, wer, zustand);
            Assert.That(erwartet, Has.Count.EqualTo(anzahl));
            for (var nr = 1; nr <= 1 + anzahl / 50; nr++)
            {
                var seite = await LiesAsync(welt, wer, zustand, "titel", nr, 50);
                Assert.That(seite.Archivierte, Is.EqualTo(archiv));
                Assert.That(seite.Weiter, Is.EqualTo(nr * 50 < anzahl));
                Assert.That(seite.Boards, Is.EqualTo(erwartet.Skip((nr - 1) * 50).Take(50)), wer.Kuerzel + zustand);
            }
        }
    }

    [Test]
    public async Task A7_B3_G8_Wechsel_und_Entzug_wirken_sofort_auch_auf_Seite_zwei()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        var mi = welt.Mi;
        async Task Archiv(int anzahl)
        {
            var seite = await LiesAsync(welt, mi, "archiviert");
            Assert.That(seite.Archivierte, Is.EqualTo(anzahl));
            Assert.That(seite.Boards, Has.Count.EqualTo(anzahl));
        }
        await Archiv(1);
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET ArchiviertAm = NULL, ArchiviertVonBenutzerId = NULL WHERE Slug = 'altsystem';");
        await Archiv(0);
        Assert.That((await LiesAsync(welt, mi, q: "altsystem")).Boards.Single().ArchiviertAm, Is.Null);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {mi.Id} WHERE Slug = 'altsystem';");
        await Archiv(1);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.BoardRecht SET Stufe = 2 WHERE BenutzerId = {mi.Id} AND Stufe = 3;");
        await Archiv(0);
        Assert.That((await LiesAsync(welt, mi)).Boards.First().Rolle, Is.EqualTo("bearbeiten"));
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.BoardRecht SET Stufe = 3 WHERE BenutzerId = {mi.Id};");
        await Archiv(1);
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug = 'altsystem';");
        await Archiv(0);
        Assert.That((await LiesAsync(welt, mi, seite: 2)).Boards, Has.Count.EqualTo(15));
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BenutzerId = {mi.Id};");
        Assert.That((await LiesAsync(welt, mi, seite: 2)).Boards, Is.Empty);
        Assert.That((await LiesAsync(welt, mi)).Boards, Is.Empty);
    }

    [Test]
    public async Task G1_G2_G3_Fremde_Nutzung_aendert_weder_Folge_noch_Zeile()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        var erste = await LiesAsync(welt, welt.Mi);
        Assert.That(erste.Boards.First().ZuletztBenutztAm, Is.EqualTo(new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero)));
        Assert.That(erste.Boards.Skip(1).Select(b => b.ZuletztBenutztAm), Is.All.Null);
        for (var n = 0; n < 20; n++)
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.BoardNutzung SET ZuletztAm = DATEADD(MINUTE, CHECKSUM(NEWID()) % 10000, ZuletztAm) WHERE BenutzerId = {welt.Jb.Id};");
            Assert.That((await LiesAsync(welt, welt.Mi)).Boards, Is.EqualTo(erste.Boards));
        }
    }

    [Test]
    public async Task A8_A9_Geteilter_Kreis_und_geteilte_Aufgabe_enthuellen_keine_fremden_Plaetze()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        await Uebersichtsbestand.KartenAsync(welt, "altsystem", 3);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', 'PROJ', 0);
            UPDATE dbo.Board SET StandardNummernkreisId = SCOPE_IDENTITY() WHERE Slug IN ('board-00001', 'board-00041');
            """);
        var vorher = await LiesAsync(welt, welt.Mi, q: Slug(1));
        Assert.That(vorher.Boards.Single().Kennung, Is.EqualTo("PROJ"));
        Assert.That(vorher.Boards.Single().Karten, Is.Zero);
        await Uebersichtsbestand.KartenAsync(welt, Slug(41), 10);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT TOP (1) s.BoardId, s.Id, 999, p.AufgabeId
                   FROM dbo.Platz p
                   JOIN dbo.Board b ON b.Id = p.BoardId
             CROSS JOIN dbo.Spalte s
                  WHERE b.Slug = 'altsystem' AND s.BoardId <> b.Id;
            """);
        Assert.That((await LiesAsync(welt, welt.Mi, q: Slug(1))).Boards, Is.EqualTo(vorher.Boards));
        Assert.That((await LiesAsync(welt, welt.Mi, "archiviert")).Boards.Single().Karten, Is.EqualTo(3));
    }

    [Test]
    public async Task K4_A12_A13_Suche_wie_im_Umschalter_auch_bei_Sonderzeichen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt);
        await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET Titel = 'Al a%b _ [a-z] \\' WHERE Slug = 'board-00004';");
        var auswahl = new KanbanE.BL.Boards.Ansicht.SichtbareBoardsLesen(welt.Verbindung);
        foreach (var text in new[] { "al", "Bau", "ENTW", "entwicklung", "%", "_", "[", "[a-z]", "\\", "a%b" })
        {
            var fehlt = new Abfragewert(null, false);
            var liste = (KanbanE.BL.Boards.Ansicht.Boardauswahlergebnis.Gefunden)await auswahl.AusfuehrenAsync(welt.Mi, fehlt, fehlt, fehlt, new(text, false));
            var seite = await LiesAsync(welt, welt.Mi, q: text);
            Assert.That(seite.Boards, Is.Not.Empty);
            Assert.That(seite.Boards.Select(b => b.Slug), Is.EqualTo(Enumerable.Range(0, liste.Auswahl.Boardanzahl).Select(index => liste.Auswahl[index].Slug)));
        }
        Assert.That((await LiesAsync(welt, welt.Mi, "archiviert", q: "ÄLT")).Boards.Single().Slug, Is.EqualTo("altsystem"));
    }
    [Test]
    public async Task E13_Ungueltige_Form_und_Key_lesen_nichts()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var lesen = new BoardUebersichtLesen(welt.Verbindung);
        var fehlt = new Abfragewert(null, false);
        var key = welt.Mi with { Zugang = Zugangsart.Key };
        Assert.That(await lesen.AusfuehrenAsync(key, fehlt, fehlt, fehlt, fehlt, fehlt, default), Is.TypeOf<Boarduebersichtergebnis.SitzungErforderlich>());
        string[][] varianten = [["geloescht", "Aktiv"], ["karten", "Titel"], ["0", "02", "2147483648"], ["0", "51", "1000000", "025"], ["\n", new string('a', 101)]];
        for (var feld = 0; feld < varianten.Length; feld++)
        {
            foreach (var wert in varianten[feld].Select(v => new Abfragewert(v, false)).Append(new(null, true)))
            {
                var f = Enumerable.Repeat(fehlt, 5).ToArray();
                f[feld] = wert;
                Assert.That(await lesen.AusfuehrenAsync(welt.Mi, f[0], f[1], f[2], f[3], f[4], default), Is.TypeOf<Boarduebersichtergebnis.FalscheLeseform>());
            }
        }
        Assert.That(zaehler.Stand, Is.Zero);
        await LiesAsync(welt, welt.Mi);
        Assert.That(zaehler.Stand, Is.EqualTo(1));
    }
    private static string Slug(int nr) => $"board-{nr:00000}";

    private static async Task<Boarduebersichtergebnis.Gefunden> LiesAsync(Boardwelt welt, AngemeldeterBenutzer wer,
        string? zustand = null, string? sortierung = null, int? seite = null, int? groesse = null, string? q = null)
    {
        var lesen = new BoardUebersichtLesen(welt.Verbindung);
        var antwort = await lesen.AusfuehrenAsync(wer, new(zustand, false), new(sortierung, false),
            new(seite?.ToString(), false), new(groesse?.ToString(), false), new(q, false), default);
        Assert.That(antwort, Is.TypeOf<Boarduebersichtergebnis.Gefunden>());
        return (Boarduebersichtergebnis.Gefunden)antwort;
    }
}
