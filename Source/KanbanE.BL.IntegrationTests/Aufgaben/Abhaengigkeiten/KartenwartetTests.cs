using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Boards;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// B1788 (R00166 K5, K10, Angriffsmatrix I0109 Z71–Z73, Z75, W17): „wartet auf“ an den Karten der Board-Antwort und der Kartenseiten — Zahl und höchstens drei Nummern, nur über Sichtbares,
// in einer Anweisung je Seite.
[TestFixture]
public sealed class KartenwartetTests
{
    private static async Task<Boardleseergebnis.Gefunden> LiesBoardAsync(Abhaengigkeitswelt welt, AngemeldeterBenutzer leser) =>
        (Boardleseergebnis.Gefunden)await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(leser, "entwicklung", new(null, false));

    private static Karte Karte(Boardleseergebnis.Gefunden board, Guid aufgabe) =>
        Alle(board.Sicht.Spalten).Single(karte => karte.Aufgabe == aufgabe);

    [Test]
    public async Task Wenn_ein_offener_Vorgaenger_gebraucht_wird_dann_nennt_die_Karte_Zahl_und_Nummer_und_nach_Erledigt_nichts_mehr()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var b = await welt.LegeAnAsync(welt.Lese.Entwicklung, "B", "In Arbeit");
        await welt.BrauchtAsync(a, b);
        var mi = welt.Lese.Welt.Mi;

        var offen = await LiesBoardAsync(welt, mi);
        await welt.VerschiebeAsync(b, welt.Lese.Entwicklung, "Erledigt");
        var erledigt = await LiesBoardAsync(welt, mi);

        Assert.That(Karte(offen, a).Wartet!.Anzahl, Is.EqualTo(1));
        Assert.That(Karte(offen, a).Wartet!.Erste, Is.EqualTo(new long[] { 2 }), "B ist die zweite angelegte Aufgabe des Kreises");
        Assert.That(Karte(offen, b).Wartet, Is.Null, "wer nichts braucht, wartet nicht");
        Assert.That(Karte(erledigt, a).Wartet, Is.Null, "in der Erledigt-Spalte wartet die Karte nicht mehr");
    }

    [Test]
    public async Task Wenn_mehr_als_drei_Vorgaenger_offen_sind_dann_nennt_die_Karte_die_Zahl_und_die_drei_kleinsten_Nummern_aufsteigend()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var vorgaenger = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            vorgaenger.Add(await welt.LegeAnAsync(welt.Lese.Entwicklung, $"V{i}", "In Arbeit"));
        }

        foreach (var v in vorgaenger.AsEnumerable().Reverse())
        {
            await welt.BrauchtAsync(a, v);
        }

        var wartet = Karte(await LiesBoardAsync(welt, welt.Lese.Welt.Mi), a).Wartet!;

        Assert.That(wartet.Anzahl, Is.EqualTo(5));
        Assert.That(wartet.Erste, Is.EqualTo(new long[] { 2, 3, 4 }), "höchstens drei, aufsteigend, ohne Titel");
    }

    [Test]
    public async Task Wenn_Vorgaenger_dem_Leser_unsichtbar_sind_dann_zaehlen_sie_weder_in_der_Zahl_noch_unter_den_Nummern()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var sichtbar = await welt.LegeAnAsync(welt.Lese.Entwicklung, "Sichtbar", "In Arbeit");
        var nurGeheim = await welt.LegeAnAsync(welt.Lese.Entwicklung, "Nur geheime Vorgänger", "In Arbeit");
        for (var i = 0; i < 3; i++)
        {
            var geheim = await welt.LegeAnAsync(welt.Lese.Personal, $"GEHEIM-P{i}", "In Arbeit");
            await welt.BrauchtAsync(a, geheim);
            await welt.BrauchtAsync(nurGeheim, geheim);
        }

        await welt.BrauchtAsync(a, sichtbar);

        var fuerMi = await LiesBoardAsync(welt, welt.Lese.Welt.Mi);
        var fuerSuperadmin = await LiesBoardAsync(welt, welt.Lese.Welt.Superadmin);

        Assert.That(Karte(fuerMi, a).Wartet!.Anzahl, Is.EqualTo(1), "nicht 4: die drei geheimen Vorgänger zählen nicht");
        Assert.That(Karte(fuerMi, a).Wartet!.Erste, Is.EqualTo(new long[] { 2 }));
        Assert.That(Karte(fuerMi, nurGeheim).Wartet, Is.Null, "ohne offenen sichtbaren Vorgänger kein Zeichen");
        Assert.That(Karte(fuerSuperadmin, a).Wartet!.Anzahl, Is.EqualTo(4), "Positivkontrolle: wer Personal sieht, zählt alle");
        Assert.That(Karte(fuerSuperadmin, nurGeheim).Wartet!.Anzahl, Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_der_Vorgaenger_nur_auf_einem_unsichtbaren_Board_offen_ist_dann_wartet_die_Karte_ohne_ein_weiteres_Byte()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var b = await welt.LegeAnAsync(welt.Lese.Entwicklung, "B", "Erledigt");
        await welt.BrauchtAsync(a, b);
        var mi = welt.Lese.Welt.Mi;

        var erledigtUeberall = Karte(await LiesBoardAsync(welt, mi), a).Wartet;
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "In Arbeit", b);
        var aufPersonalOffen = Karte(await LiesBoardAsync(welt, mi), a).Wartet;

        Assert.That(erledigtUeberall, Is.Null);
        Assert.That(aufPersonalOffen!.Anzahl, Is.EqualTo(1), "Bit 3: offen auf einem Board, das mi nicht sieht (PO #109 (1))");
        Assert.That(aufPersonalOffen.Erste, Is.EqualTo(new long[] { 2 }), "nichts über das andere Board: nur die Nummer des Vorgängers");
    }

    [TestCase(3)]
    [TestCase(51)]
    public async Task Wenn_das_Board_wenige_oder_51_Karten_mit_Vorgaengern_zeigt_dann_kostet_die_Board_Antwort_dieselben_zwei_Abfragen(int karten)
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var aufgaben = await welt.LegeAufgabenAnAsync(karten);
        var vorgaenger = await welt.LegeAufgabenAnAsync(1, welt.Lese.Entwicklung, "In Arbeit");
        foreach (var aufgabe in aufgaben)
        {
            await welt.BrauchtAsync(aufgabe, vorgaenger[0]);
        }

        var board = await LiesBoardAsync(welt, welt.Lese.Welt.Mi);

        Assert.That(Alle(board.Sicht.Spalten).Count(karte => karte.Wartet is not null), Is.GreaterThanOrEqualTo(Math.Min(karten, 50)), "Positivkontrolle: die Karten wurden bewertet");
        Assert.That(board.Abfragen, Is.EqualTo(2), "eine Abfrage für das Board, eine für „wartet auf“ der Seite — unabhängig von der Zahl der Karten");
    }

    [Test]
    public async Task Wenn_eine_Kartenseite_gelesen_wird_dann_tragen_auch_ihre_Karten_den_Hinweis()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var b = await welt.LegeAnAsync(welt.Lese.Entwicklung, "B", "In Arbeit");
        await welt.BrauchtAsync(a, b);

        var seite = (Kartenseitenergebnis.Gefunden)await new KartenSeiteLesen(welt.Verbindung).AusfuehrenAsync(welt.Lese.Welt.Mi, "entwicklung",
            $"{Boardwelt.Spalte(welt.Lese.Entwicklung, "Zu erledigen").Id}", new(null, false), new("10", false));

        Assert.That(Alle(seite.Seite.Karten).Single().Wartet!.Anzahl, Is.EqualTo(1));
    }

    // Die Sammlungen der Ansicht sind keine LINQ-Quellen (nur foreach), der Test flacht sie hier ab.
    private static List<Karte> Alle(Spaltensichten spalten)
    {
        var karten = new List<Karte>();
        foreach (var spalte in spalten)
        {
            karten.AddRange(Alle(spalte.Seite.Karten));
        }

        return karten;
    }

    private static List<Karte> Alle(Karten karten)
    {
        var alle = new List<Karte>();
        foreach (var karte in karten)
        {
            alle.Add(karte);
        }

        return alle;
    }
}
