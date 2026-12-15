using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schluessel;

// Gemeinsame Hilfen der Schlüssel-Tests (R00146, I0039): Anfrage mit Schlüssel, Bestandszähler über alles, was ein Anlegen schreibt, und der Zugriff auf Ergebnisse.
internal static class SchluesselWelt
{
    public static AufgabeAnlegen Anlegen(Boardwelt welt) =>
        new(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), Guid.NewGuid);

    public static Aufgabenanfrage Anfrage(string titel, string? schluessel, string board = "entwicklung", string[]? zustaendige = null, int? spalte = null) =>
        new(titel, board, zustaendige ?? ["mi"], spalte, Schluessel: schluessel);

    public static AngelegteAufgabe Angelegt(Aufgabenanlageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe;
    }

    public static Aufgabenanlageergebnis.SchluesselGetroffen Getroffen(Aufgabenanlageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.SchluesselGetroffen>());
        return (Aufgabenanlageergebnis.SchluesselGetroffen)ergebnis;
    }

    // Aufgabe, Zuständige, Platz, Aufgabenereignis, Spaltenwechsel, Nummernzähler, Schlüssel, Boardereignis.
    public static async Task<long[]> BestandAsync(Boardwelt welt)
    {
        string[] abfragen =
        [
            "SELECT COUNT_BIG(*) FROM dbo.Aufgabe", "SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige", "SELECT COUNT_BIG(*) FROM dbo.Platz",
            "SELECT COUNT_BIG(*) FROM dbo.AufgabeEreignis", "SELECT COUNT_BIG(*) FROM dbo.Spaltenwechsel",
            "SELECT CAST(ISNULL(SUM(Letzte), 0) AS BIGINT) FROM dbo.Nummernkreis", "SELECT COUNT_BIG(*) FROM dbo.AufgabeSchluessel"
        ];
        var bestand = new long[abfragen.Length];
        for (var index = 0; index < abfragen.Length; index++)
        {
            bestand[index] = (long)(await Datenbank.LiesWertAsync(welt.Verbindung, abfragen[index]))!;
        }

        return bestand;
    }

    // Jedes Feld jeder Karte und jedes Platzes (Titel, Version, Änderungszeit, Spalte, Position): ein Treffer ändert keine Zeile.
    public static async Task<string?> PruefsummeAsync(Boardwelt welt) =>
        await ZeileAsync(welt, """
            SELECT CONCAT((SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.Aufgabe), '|', (SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.Platz), '|',
                          (SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.AufgabeZustaendige));
            """);

    public static async Task<string?> ZeileAsync(Boardwelt welt, string sql) => (string?)await Datenbank.LiesWertAsync(welt.Verbindung, sql);
}
