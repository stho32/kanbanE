using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ausgliedern;

// Testwelt der Angriffsmatrix I0229 (R00088): T1 „Login reparieren“ (Klasse bug, Labels „ui“ und „Team Web“, Marken an Zuständigen, Signal, Herkunft, Fälligkeit,
// Beschreibung) liegt auf „Entwicklung“, „Personal“ (mi unsichtbar), „Betrieb“ (mi nur eingeladen) und „Archiv“ (danach gelöscht); „Vertrieb“ (mi bearbeitet) und „Leer“
// tragen T1 nicht. T2 „Zweite“ liegt nur auf „Entwicklung“, T3 „Gehalt prüfen“ nur auf „Personal“. Die nächste Nummer auf „Entwicklung“ ist entwicklung#3.
internal sealed class Ausgliederungswelt : IAsyncDisposable
{
    public const string BeschreibungsMarke = "Marke-Besch-234";

    private Ausgliederungswelt(Teilaufgabenwelt welt, Board betrieb, Board archiv, Board vertrieb, Board leer)
    {
        Welt = welt;
        Betrieb = betrieb;
        Archiv = archiv;
        Vertrieb = vertrieb;
        Leer = leer;
    }

    public Teilaufgabenwelt Welt { get; }

    public Board Betrieb { get; }

    public Board Archiv { get; }

    public Board Vertrieb { get; }

    public Board Leer { get; }

    public Guid T1 => Welt.Login;

    public Guid T2 => Welt.Zweite;

    public Guid T3 => Welt.Gehalt;

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public AngemeldeterBenutzer Jb => Welt.Jb;

    public AngemeldeterBenutzer Sa => Welt.Superadmin;

    public Board Entwicklung => Welt.Lese.Entwicklung;

    public Board Personal => Welt.Lese.Personal;

    public string Verbindung => Welt.Verbindung;

    public static async Task<Ausgliederungswelt> AnlegenAsync()
    {
        var welt = await Teilaufgabenwelt.AnlegenAsync();
        try
        {
            var betrieb = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Betrieb");
            var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
            var vertrieb = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Vertrieb");
            var leer = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Leer");
            await welt.Lese.Welt.GewaehreAsync(betrieb, welt.Mi, 1);
            await welt.Lese.Welt.GewaehreAsync(vertrieb, welt.Mi, 2);
            await welt.Lese.Welt.GewaehreAsync(leer, welt.Mi, 2);
            await welt.Lese.LegeAuchAufAsync(betrieb, "Zu erledigen", welt.Login);
            await welt.Lese.LegeAuchAufAsync(archiv, "Zu erledigen", welt.Login);
            await welt.Lese.Welt.LoescheBoardAsync(archiv);
            return new Ausgliederungswelt(welt, betrieb, archiv, vertrieb, leer);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    // T1 mit Klasse, Labels und allem, was nicht übernommen werden darf; danach die Teilaufgaben A, B, C.
    public async Task<(Guid A, Guid B, Guid C)> GibT1KlasseLabelsUndMarkenAsync()
    {
        await new KlassenvorgabePflegen(new KlassenRepository(Verbindung), Welt.Lese.Welt.Uhr, Logger.None).AnlegenAsync(Sa, "bug", "Fehler", "red");
        var geaendert = await new AufgabeAendern(Verbindung, Welt.Lese.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(Mi, new Aufgabenkennung(T1),
            new Aenderungsanfrage(BeschreibungsMarke, 1, null, new Feldwert("bug"), ["ui", "Team Web"], new Feldwert("2026-12-24")));
        Assert.That(geaendert, Is.TypeOf<Aenderungsergebnis.AufgabeGeaendert>());
        await Welt.Lese.GibZustaendigeAsync(T1, 2);
        var anwendung = await Welt.Lese.RegistriereAsync("herk", "Herkunft");
        await Welt.Lese.GibHerkunftAsync(T1, anwendung, "Marke-Herk-234");
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Signal (Schluessel) VALUES ('marke-sig');
            INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId) SELECT '{T1}', Id FROM dbo.Signal WHERE Schluessel = 'marke-sig';
            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
                 SELECT '{T1}', N'Marke-Komm-234', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), b.Id, b.PersonId FROM dbo.Benutzer b WHERE b.Id = {Mi.Id};
            """);
        return await GibTeilaufgabenAsync(T1, "A", "B", "C");
    }

    public async Task<(Guid A, Guid B, Guid C)> GibTeilaufgabenAsync(Guid aufgabe, string a, string b, string c) =>
        (await Welt.LegeAnUndLiesAsync(Mi, aufgabe, a), await Welt.LegeAnUndLiesAsync(Mi, aufgabe, b), await Welt.LegeAnUndLiesAsync(Mi, aufgabe, c));

    public TeilaufgabeAusgliedern Ausgliedern(IEreignisverteiler? verteiler = null, Func<Guid>? kennung = null, Ausgliederungshaken? haken = null,
        Teilaufgabenhaken? teilaufgabenhaken = null) =>
        new(Verbindung, Welt.Lese.Welt.Uhr, verteiler ?? Welt.Verteiler, kennung ?? Guid.NewGuid, haken ?? Ausgliederungshaken.Keine,
            teilaufgabenhaken ?? Teilaufgabenhaken.Keine);

    public Task<Ausgliederungsergebnis> AusgliedernAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, Guid teilaufgabe, string board, int version, int? spalte = null,
        TeilaufgabeAusgliedern? interactor = null) =>
        (interactor ?? Ausgliedern()).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), new Teilaufgabenkennung(teilaufgabe), new Ausgliederungsanfrage(board, version, spalte));

    public static AngelegteAufgabe Ausgegliedert(Ausgliederungsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>());
        return ((Ausgliederungsergebnis.Ausgegliedert)ergebnis).Aufgabe;
    }

    // Alles, was bei einer Abweisung unverändert bleiben muss (Angriffsmatrix I0229, Zeilen unter dem Kontrollpaar): alle Teilaufgaben, Aufgaben samt Stand, Plätze,
    // Rückverweise, Ereignisse aller Aufgaben, der Zähler jedes Nummernkreises.
    public async Task<string> BestandAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT CONCAT(
                       (SELECT STRING_AGG(CAST(CONCAT(t.AufgabeId, N'|', t.Id, N'|', t.Position, N'|', t.Text, N'|', t.Erledigt, N'|', t.Version) AS NVARCHAR(MAX)), N'~')
                               WITHIN GROUP (ORDER BY t.Id) FROM dbo.AufgabeTeilaufgabe t), N'#',
                       (SELECT STRING_AGG(CAST(CONCAT(a.Id, N'|', a.Version, N'|', FORMAT(a.GeaendertAm, 'O'), N'|', a.NummernkreisId, N'|', a.Nummer) AS NVARCHAR(MAX)), N'~')
                               WITHIN GROUP (ORDER BY a.Id) FROM dbo.Aufgabe a), N'#',
                       (SELECT STRING_AGG(CAST(CONCAT(p.BoardId, N'|', p.SpalteId, N'|', p.Position, N'|', p.AufgabeId) AS NVARCHAR(MAX)), N'~')
                               WITHIN GROUP (ORDER BY p.AufgabeId, p.BoardId) FROM dbo.Platz p), N'#',
                       (SELECT COUNT(*) FROM dbo.AufgabeAusgliederung), N'#',
                       (SELECT COUNT(*) FROM dbo.AufgabeEreignis), N'#',
                       (SELECT COUNT(*) FROM dbo.Spaltenwechsel), N'#',
                       (SELECT STRING_AGG(CAST(CONCAT(k.Id, N'|', k.Letzte) AS NVARCHAR(MAX)), N'~') WITHIN GROUP (ORDER BY k.Id) FROM dbo.Nummernkreis k));
            """))!;

    public async Task<string[]> HistorieAllerAsync(Guid aufgabe)
    {
        var text = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(CONCAT(Art, '|', ISNULL(AlterWert, N'-'), '|', ISNULL(NeuerWert, N'-')) AS NVARCHAR(MAX)), '~') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}';
            """);
        if (text is not string zeilen)
        {
            return [];
        }

        return zeilen.Split('~');
    }

    public Task<int> AnzahlAufgabenAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;");

    public async Task<long> NaechsteNummerAsync() =>
        (long)(await Datenbank.LiesWertAsync(Verbindung, "SELECT Letzte + 1 FROM dbo.Nummernkreis WHERE Kennung = N'entwicklung';"))!;

    public async Task<string> FelderDerAufgabeAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(a.Titel, N'|', ISNULL(b.Text, N'-'), N'|', ISNULL(CAST(k.Schluessel AS NVARCHAR(100)) COLLATE DATABASE_DEFAULT, N'-'), N'|', a.Version, N'|',
                          ISNULL((SELECT STRING_AGG(l.Label, N',') WITHIN GROUP (ORDER BY l.Position) FROM dbo.AufgabeLabel l WHERE l.AufgabeId = a.Id), N'-'), N'|',
                          (SELECT COUNT(*) FROM dbo.AufgabeZustaendige z WHERE z.AufgabeId = a.Id), N'|',
                          (SELECT COUNT(*) FROM dbo.AufgabeSignal s WHERE s.AufgabeId = a.Id), N'|',
                          (SELECT COUNT(*) FROM dbo.AufgabeHerkunft h WHERE h.AufgabeId = a.Id), N'|',
                          (SELECT COUNT(*) FROM dbo.AufgabeKommentar c WHERE c.AufgabeId = a.Id), N'|',
                          ISNULL(CONVERT(NVARCHAR(10), a.Faellig, 23), N'-'))
              FROM dbo.Aufgabe a
              LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
              LEFT JOIN dbo.Klasse k ON k.Id = a.KlasseId
             WHERE a.Id = '{aufgabe}';
            """))!;

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
