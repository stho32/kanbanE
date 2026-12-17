using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

// B0594 (R00050 K5; Angriffsmatrix I0110 W2): die Board-Antwort nennt je Karte die Schlüssel ihrer Signale in der Reihenfolge der
// Leseantwort (eingerichtete in Anlegereihenfolge, entfernte danach binär), nie „Fällig“, mit gleicher Abfragezahl bei 1 und 50 Karten.
[TestFixture]
public sealed class KartensignaleTests
{
    [Test]
    public async Task Wenn_Karten_eingerichtete_und_entfernte_Signale_tragen_dann_nennt_die_Board_Antwort_ihre_Schluessel_in_der_Reihenfolge_der_Leseantwort()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var mit = Guid.NewGuid();
        var ohne = Guid.NewGuid();
        await welt.PlatziereAsync(board, "Zu erledigen", 10, mit);
        await welt.PlatziereAsync(board, "Zu erledigen", 20, ohne);
        await RichteEinAsync(welt.Verbindung, "zeta", "wartet", "fragen");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Signal (Schluessel) VALUES ('b-weg'), ('alt');");
        await TrageAsync(welt.Verbindung, mit, "fragen", "alt", "zeta", "b-weg", "wartet");

        var sicht = Gefunden(await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false)));
        var seite = await new KartenSeiteLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", $"{Boardwelt.Spalte(board, "Zu erledigen").Id}",
            new(null, false), new("1", false));

        Assert.That(Signale(sicht.Sicht), Is.EqualTo(new[] { "zeta,wartet,fragen,alt,b-weg", "" }));
        var ersteSeite = ((Kartenseitenergebnis.Gefunden)seite).Seite;
        Assert.That(Signale(ersteSeite), Is.EqualTo(new[] { "zeta,wartet,fragen,alt,b-weg" }), "auch die Kartenseiten nennen die Signale");
    }

    [Test]
    public async Task W2_Wenn_das_Board_1_oder_50_Karten_mit_je_3_Signalen_zeigt_dann_kostet_die_Board_Antwort_dieselben_zwei_Abfragen_Karten_und_wartet_auf()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var klein = await welt.MiLegtAnAsync("Klein");
        await RichteEinAsync(welt.Verbindung, "fragen", "wartet", "drei");
        var viele = await welt.PlatziereVieleAsync(board, "Zu erledigen", 50);
        var eine = Guid.NewGuid();
        await welt.PlatziereAsync(klein, "Zu erledigen", 10, eine);
        foreach (var aufgabe in viele.Append(eine))
        {
            await TrageAsync(welt.Verbindung, aufgabe, "fragen", "wartet", "drei");
        }

        var gross = Gefunden(await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false)));
        var einzeln = Gefunden(await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "klein", new(null, false)));

        Assert.That(Signale(gross.Sicht).Where(signale => signale == "fragen,wartet,drei").Count(), Is.EqualTo(50));
        Assert.That(Signale(einzeln.Sicht), Is.EqualTo(new[] { "fragen,wartet,drei" }));
        Assert.That((gross.Abfragen, einzeln.Abfragen), Is.EqualTo((2L, 2L)), "die Signale kommen mit derselben Abfrage wie die Karten, nicht je Karte; die zweite Anweisung ist „wartet auf“ (I0109, B1788)");
    }

    private static async Task RichteEinAsync(string verbindung, params string[] schluessel)
    {
        foreach (var eintrag in schluessel)
        {
            await Datenbank.FuehreAusAsync(verbindung, $"""
                INSERT INTO dbo.Signal (Schluessel)
                     VALUES ('{eintrag}');

                INSERT INTO dbo.Signaleinrichtung (SignalId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
                     SELECT SCOPE_IDENTITY(), N'{eintrag} bezeichnet', 'violet', SYSDATETIMEOFFSET(), MIN(b.Id)
                       FROM dbo.Benutzer b;
                """);
        }
    }

    private static async Task TrageAsync(string verbindung, Guid aufgabe, params string[] schluessel)
    {
        foreach (var eintrag in schluessel)
        {
            await Datenbank.FuehreAusAsync(verbindung, $"""
                INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
                     SELECT '{aufgabe}', Id
                       FROM dbo.Signal
                      WHERE Schluessel = '{eintrag}';
                """);
        }
    }

    private static Boardleseergebnis.Gefunden Gefunden(Boardleseergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Boardleseergebnis.Gefunden>());
        return (Boardleseergebnis.Gefunden)ergebnis;
    }

    private static string[] Signale(Boardsicht sicht)
    {
        var signale = new List<string>();
        foreach (var spalte in sicht.Spalten)
        {
            signale.AddRange(Signale(spalte.Seite));
        }

        return signale.ToArray();
    }

    private static string[] Signale(Kartenseite seite)
    {
        var signale = new List<string>();
        foreach (var karte in seite.Karten)
        {
            signale.Add(string.Join(",", Schluessel(karte.Signale)));
        }

        return signale.ToArray();
    }

    private static List<string> Schluessel(Kartensignale signale)
    {
        var schluessel = new List<string>();
        foreach (var eintrag in signale)
        {
            schluessel.Add(eintrag);
        }

        return schluessel;
    }
}
