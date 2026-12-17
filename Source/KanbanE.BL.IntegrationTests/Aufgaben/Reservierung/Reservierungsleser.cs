using KanbanE.BL.Reservierungen;
using System.Data;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// Die Lesewege der Reservierungen (R00165): Liste, Boardsicht und Kartenseiten mit der gestellten Uhr der Welt, dazu ein Bulk-Aufbau für große Bestände.
internal sealed class Reservierungsleser(Reservierungswelt welt)
{
    public Task<Boardreservierungsergebnis> ListeAsync(AngemeldeterBenutzer benutzer, string slug = "entwicklung", string? nach = null, string? limit = null) =>
        new BoardReservierungenLesen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(benutzer, slug, new Abfragewert(nach, false), new Abfragewert(limit, false));

    public async Task<Boardreservierungsergebnis.Gefunden> GefundeneListeAsync(AngemeldeterBenutzer benutzer, string slug = "entwicklung", string? nach = null, string? limit = null)
    {
        var ergebnis = await ListeAsync(benutzer, slug, nach, limit);
        Assert.That(ergebnis, Is.TypeOf<Boardreservierungsergebnis.Gefunden>());
        return (Boardreservierungsergebnis.Gefunden)ergebnis;
    }

    public async Task<Boardleseergebnis.Gefunden> BoardAsync(AngemeldeterBenutzer benutzer, string slug = "entwicklung", string kartenProSpalte = "50")
    {
        var ergebnis = await new BoardAnsehen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(benutzer, slug, new Abfragewert(kartenProSpalte, false));
        Assert.That(ergebnis, Is.TypeOf<Boardleseergebnis.Gefunden>());
        return (Boardleseergebnis.Gefunden)ergebnis;
    }

    // Die Karten der ersten Seiten aller Spalten einer Boardsicht.
    public static List<Karte> KartenDerSicht(Boardleseergebnis.Gefunden sicht)
    {
        var karten = new List<Karte>();
        foreach (var spalte in sicht.Sicht.Spalten)
        {
            foreach (var karte in spalte.Seite.Karten)
            {
                karten.Add(karte);
            }

        }

        return karten;
    }

    // Alle Karten des Boards über die erste Seite jeder Spalte und alle folgenden Kartenseiten, je Aufgabe die Karte.
    public async Task<Dictionary<Guid, Karte>> AlleKartenAsync(AngemeldeterBenutzer benutzer, string slug = "entwicklung", int seitengroesse = 2)
    {
        var karten = new Dictionary<Guid, Karte>();
        var sicht = await BoardAsync(benutzer, slug, seitengroesse.ToString());
        foreach (var spalte in sicht.Sicht.Spalten)
        {
            foreach (var karte in spalte.Seite.Karten)
            {
                karten[karte.Aufgabe] = karte;
            }

            var weiter = spalte.Seite.Weiter;
            while (weiter is not null)
            {
                var seite = await new KartenSeiteLesen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(benutzer, slug, spalte.Id.ToString(),
                    new Abfragewert(weiter.AlsText(), false), new Abfragewert(seitengroesse.ToString(), false));
                var gefunden = (Kartenseitenergebnis.Gefunden)seite;
                foreach (var karte in gefunden.Seite.Karten)
                {
                    karten[karte.Aufgabe] = karte;
                }

                weiter = gefunden.Seite.Weiter;
            }
        }

        return karten;
    }

    // Legt für jede Aufgabe eine lebende oder abgelaufene Reservierung an (BulkCopy): Beginn je Aufgabe, Person und Benutzer des Halters.
    public async Task LegeReservierungenAnAsync(AngemeldeterBenutzer halter, string instanz, IEnumerable<(Guid Aufgabe, DateTimeOffset Beginn)> zeilen)
    {
        using var tabelle = new DataTable();
        tabelle.Columns.Add("AufgabeId", typeof(Guid));
        tabelle.Columns.Add("BenutzerId", typeof(int));
        tabelle.Columns.Add("PersonId", typeof(int));
        tabelle.Columns.Add("Instanz", typeof(string));
        tabelle.Columns.Add("Beginn", typeof(DateTimeOffset));
        foreach (var (aufgabe, beginn) in zeilen)
        {
            tabelle.Rows.Add(aufgabe, halter.Id, halter.HandelndePersonIdPflicht, instanz, beginn);
        }

        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        using var kopie = new SqlBulkCopy(verbindung) { DestinationTableName = "dbo.AufgabeReservierung" };
        foreach (DataColumn spalte in tabelle.Columns)
        {
            kopie.ColumnMappings.Add(spalte.ColumnName, spalte.ColumnName);
        }

        await kopie.WriteToServerAsync(tabelle);
    }
}
