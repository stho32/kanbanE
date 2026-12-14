using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1253 (ADR-0082 Entscheidung 3; Angriffsmatrix I0077 E1–E4): die beiden Leser an der Aufgabe — die Klassenprüfung beim Ändern und die wählbaren Klassen beim Lesen — nehmen
// die wirksamen Klassen der Boards, die der Leser an der Aufgabe sieht, und nie die Vorgabe oder ein fremdes Board.
[TestFixture]
public sealed class WaehlbareKlassenTests
{
    private static readonly Klasse Defekt = Bug with { Bezeichnung = "Defekt" };
    private static readonly Klasse Geheim = new("geheim", "Geheim", "purple");

    [Test]
    public async Task Wenn_das_Board_eigene_Klassen_hat_dann_sind_nur_sie_waehlbar_und_die_Klasse_der_Aufgabe_traegt_ihre_Bezeichnung_und_Farbe()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.WaehleDirektAsync(board.Id, Klassenquelle.Eigene, Klassenwelt.Risiko, Defekt);
        var aufgabe = await LegeAufgabeAsync(welt, board, "bug");

        var felder = await LiesFelderAsync(welt, aufgabe);

        Assert.That((Klasse[])[.. felder.Waehlbar], Is.EqualTo(new[] { Klassenwelt.Risiko, Defekt }), "nur die eigenen, nicht die Vorgabe");
        Assert.That(felder.Klasse, Is.EqualTo(new Aufgabenklasse("bug", "Defekt", "red")), "die Bezeichnung des Boards, nicht die der Vorgabe");
    }

    [Test]
    public async Task Wenn_die_Aufgabe_eine_Klasse_hat_die_das_Board_nicht_fuehrt_dann_steht_der_Schluessel_als_Text_ohne_Farbe_und_bleibt_in_der_Datenbank()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.WaehleDirektAsync(board.Id, Klassenquelle.Eigene, Feature);
        var aufgabe = await LegeAufgabeAsync(welt, board, "risiko");

        var felder = await LiesFelderAsync(welt, aufgabe);

        Assert.That(felder.Klasse, Is.EqualTo(new Aufgabenklasse("risiko", null, null)), "Text ohne Farbe (D0008 #klassen-aufgabe)");
        Assert.That((Klasse[])[.. felder.Waehlbar], Is.EqualTo(new[] { Feature }), "die fremde Klasse wird dadurch nicht wählbar");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Aufgabe a JOIN dbo.Klasse k ON k.Id = a.KlasseId WHERE a.Id = '{aufgabe}' AND k.Schluessel = N'risiko';"),
            Is.EqualTo(1), "der Schlüssel bleibt an der Karte");
    }

    [Test]
    public async Task Wenn_das_Board_keine_Klassen_hat_dann_ist_nichts_waehlbar_und_die_Klasse_der_Karte_bleibt_Text_ohne_Farbe()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.WaehleDirektAsync(board.Id, Klassenquelle.Keine);
        var aufgabe = await LegeAufgabeAsync(welt, board, "bug");

        var felder = await LiesFelderAsync(welt, aufgabe);

        Assert.That(felder.Waehlbar.Anzahl, Is.Zero);
        Assert.That(felder.Klasse, Is.EqualTo(new Aufgabenklasse("bug", null, null)));
    }

    [Test]
    public async Task Wenn_die_Aufgabe_auf_zwei_sichtbaren_Boards_liegt_dann_sind_die_Klassen_beider_waehlbar_und_beim_gleichen_Schluessel_gewinnt_das_erste_Board()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var a = await welt.BoardAsync("Alpha");
        var b = await welt.BoardAsync("Beta");
        await welt.WaehleDirektAsync(a.Id, Klassenquelle.Eigene, Defekt);
        await welt.WaehleDirektAsync(b.Id, Klassenquelle.Eigene, Bug with { Bezeichnung = "Fehler im Betrieb", Farbe = "teal" }, Klassenwelt.Risiko);
        var aufgabe = await LegeAufgabeAsync(welt, a, "bug");
        await welt.Welt.PlatziereAsync(b, "Zu erledigen", 2048, aufgabe);

        var felder = await LiesFelderAsync(welt, aufgabe);

        Assert.That((Klasse[])[.. felder.Waehlbar], Is.EqualTo(new[] { Defekt, Klassenwelt.Risiko }), "je Schlüssel einmal, das erste Board (nach Titel) zuerst");
        Assert.That(felder.Klasse, Is.EqualTo(new Aufgabenklasse("bug", "Defekt", "red")));
    }

    [Test]
    public async Task Wenn_die_Aufgabe_auch_auf_einem_Board_liegt_das_der_Leser_nicht_sieht_dann_gehen_dessen_Klassen_weder_in_die_Liste_noch_in_die_Pruefung()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var sichtbar = await welt.BoardAsync("Entwicklung");
        var verborgen = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Personal");
        await welt.WaehleDirektAsync(sichtbar.Id, Klassenquelle.Eigene, Feature);
        await welt.WaehleDirektAsync(verborgen.Id, Klassenquelle.Eigene, Geheim);
        var aufgabe = await LegeAufgabeAsync(welt, sichtbar, "geheim");
        await welt.Welt.PlatziereAsync(verborgen, "Zu erledigen", 2048, aufgabe);

        var felder = await LiesFelderAsync(welt, aufgabe);
        var geprueft = await PruefeAsync(welt, "geheim", sichtbar.Id);

        Assert.That((Klasse[])[.. felder.Waehlbar], Is.EqualTo(new[] { Feature }), "das verborgene Board verrät seine Klassen nicht (E2)");
        Assert.That(felder.Klasse, Is.EqualTo(new Aufgabenklasse("geheim", null, null)), "auch nicht über Bezeichnung und Farbe der Karte");
        Assert.That(geprueft, Is.Null, "und die Prüfung kennt den Schlüssel dort nicht");
    }

    [Test]
    public async Task Wenn_die_Aufgabe_keinen_Platz_hat_dann_gilt_fuer_den_Superadmin_die_Vorgabe()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var aufgabe = Guid.NewGuid();
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ('{aufgabe}', N'Ohne Platz', SYSDATETIMEOFFSET(), {welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);

        var bild = Aufgabenlesewelt.Gelesen(await new AufgabeLesen(welt.Verbindung, TimeProvider.System).AusfuehrenAsync(welt.Welt.Superadmin, aufgabe.ToString()));

        Assert.That((Klasse[])[.. bild.Felder.Waehlbar], Is.EqualTo(new[] { Bug, Feature }));
    }

    [Test]
    public async Task Wenn_die_Klassenpruefung_fragt_dann_antwortet_sie_nach_der_Quelle_des_Boards()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var folgt = await welt.BoardAsync("Folgt");
        var eigene = await welt.BoardAsync("Eigene");
        var keine = await welt.BoardAsync("Keine");
        await welt.WaehleDirektAsync(eigene.Id, Klassenquelle.Eigene, Klassenwelt.Risiko);
        await welt.WaehleDirektAsync(keine.Id, Klassenquelle.Keine);

        var schluessel = new[] { "bug", "feature", "risiko" };
        var antworten = new List<string>();
        foreach (var board in new[] { folgt, eigene, keine })
        {
            foreach (var wort in schluessel)
            {
                antworten.Add($"{board.Slug}/{wort}={await PruefeAsync(welt, wort, board.Id) is not null}");
            }
        }

        Assert.That(antworten, Is.EqualTo(new[]
        {
            "folgt/bug=True", "folgt/feature=True", "folgt/risiko=False",
            "eigene/bug=False", "eigene/feature=False", "eigene/risiko=True",
            "keine/bug=False", "keine/feature=False", "keine/risiko=False"
        }));
    }

    private static async Task<Guid> LegeAufgabeAsync(Klassenwelt welt, Board board, string klasse)
    {
        var aufgabe = Guid.NewGuid();
        await welt.Welt.PlatziereAsync(board, "Zu erledigen", 1024, aufgabe);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = N'{klasse}')
                INSERT INTO dbo.Klasse (Schluessel) VALUES (N'{klasse}');

            UPDATE dbo.Aufgabe
               SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = N'{klasse}')
             WHERE Id = '{aufgabe}';
            """);
        return aufgabe;
    }

    private static async Task<Aufgabenfelder> LiesFelderAsync(Klassenwelt welt, Guid aufgabe) =>
        Aufgabenlesewelt.Gelesen(await new AufgabeLesen(welt.Verbindung, TimeProvider.System).AusfuehrenAsync(welt.Mi, aufgabe.ToString())).Felder;

    private static Task<int?> PruefeAsync(Klassenwelt welt, string schluessel, params int[] boards) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(tx =>
            new KlassenwahlRepository().KlasseFuerBoardsAsync(tx, schluessel, boards, default), default));
}
