using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// Testumgebung der Angriffsmatrix I0128 (B1846): „Gegeben <person> hat eine Aufgabe ohne Board angelegt“. Die Aufgabe entsteht über den echten Weg (AufgabeAnlegen) auf einem Board,
// auf dem die Person bearbeiten darf; danach entfernt die Testumgebung ihre Platzzeilen (der einzige Eingriff per SQL, wie AufgabenOhneAktivesBoard — bis I0098/I0129 gibt es keinen
// Weg dahin). Aufgaben nur auf gelöschten oder archivierten Boards entstehen über Rechte, Platzlagen und den Zustand des Boards.
// Welt-Regel W1 (Angriffsmatrix): `Benutzer.Id` und `Person.Id` sind nie gleich — vor dem ersten weiteren Benutzer stehen ein Mensch ohne Benutzer (`ck`) und der Agent `entw`, sodass
// `mq` eine `Benutzer.Id` trägt, die die `Person.Id` von `ex` ist, und eine andere `Person.Id`. Ein Vergleich mit der Person statt dem Benutzer bliebe sonst unsichtbar.
internal sealed class Ohneboardwelt : IAsyncDisposable
{
    public const string Spalte = "In Arbeit";
    private readonly Aufgabenlesewelt _lese;
    private readonly Dictionary<string, Board> _boards = [];

    private Ohneboardwelt(Aufgabenlesewelt lese)
    {
        _lese = lese;
    }

    public Boardwelt Welt => _lese.Welt;
    public string Verbindung => _lese.Welt.Verbindung;
    public AngemeldeterBenutzer Sa => Welt.Superadmin;
    public AngemeldeterBenutzer Mi => Welt.Mi;
    public AngemeldeterBenutzer Jb => Welt.Jb;
    public AngemeldeterBenutzer Ex { get; private set; } = null!;
    public AngemeldeterBenutzer Ke { get; private set; } = null!;
    public AngemeldeterBenutzer Dr { get; private set; } = null!;
    public AngemeldeterBenutzer Mq { get; private set; } = null!;
    public int PersonIdDesAgenten { get; private set; }
    public Board E => _lese.Entwicklung;
    public Board P => _lese.Personal;

    public IReadOnlyList<(string Name, AngemeldeterBenutzer Benutzer)> Benutzerarten =>
        [("sa", Sa), ("mi", Mi), ("jb", Jb), ("ex", Ex), ("ke", Ke), ("dr", Dr), ("mq", Mq)];

    public static async Task<Ohneboardwelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            var welt = new Ohneboardwelt(lese);
            await welt.BestuckeAsync();
            return welt;
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public async Task<Board> LegeBoardAnAsync(string titel)
    {
        var board = await Aufgabenlesewelt.LegeBoardAnAsync(Welt, titel);
        _boards[titel] = board;
        return board;
    }

    public Board Board(string titel) => _boards[titel];

    public Task GewaehreAsync(Board board, AngemeldeterBenutzer benutzer, Boardstufe stufe) => Welt.GewaehreAsync(board, benutzer, (byte)stufe);

    public Task EntziehAsync(Board board, AngemeldeterBenutzer benutzer) => Welt.EntziehAsync(board, benutzer);

    public Task LoescheBoardAsync(Board board) => Welt.LoescheBoardAsync(board);

    public Task ArchiviereBoardAsync(Board board) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {Sa.Id} WHERE Id = {board.Id};");

    // Die Aufgabe über den echten Weg: die Person muss auf dem Board bearbeiten dürfen.
    public async Task<Guid> LegeAufgabeAnAsync(AngemeldeterBenutzer anleger, Board board, string titel, params string[] zustaendige)
    {
        var anlegen = new AufgabeAnlegen(Verbindung, Welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var anfrage = new Aufgabenanfrage(titel, board.Slug, zustaendige, Boardwelt.Spalte(board, Spalte).Id);
        var ergebnis = await anlegen.AusfuehrenAsync(anleger, anfrage);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>(), $"Aufbau {titel}: {ergebnis}");
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id;
    }

    public Task LegeAuchAufAsync(Board board, Guid aufgabe) => _lese.LegeAuchAufAsync(board, Spalte, aufgabe);

    // „Gegeben <anleger> hat eine Aufgabe ohne Board angelegt“ (optional mit Zuständigen): die Werkbank gibt dem Anleger Bearbeiten, die Platzzeilen gehen danach weg.
    public async Task<Guid> LegeAufgabeOhneBoardAnAsync(AngemeldeterBenutzer anleger, string titel, params string[] zustaendige)
    {
        var werkbank = Board("Werkbank");
        await GibBearbeitenWennNochNichtAsync(werkbank, anleger);
        var aufgabe = await LegeAufgabeAnAsync(anleger, werkbank, titel, zustaendige);
        await EntferneAllePlatzzeilenAsync(aufgabe);
        return aufgabe;
    }

    public async Task EntferneAllePlatzzeilenAsync(Guid aufgabe)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
        var plaetze = await Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
        Assert.That(plaetze, Is.Zero, "Vorbedingung: die Aufgabe liegt auf gar keinem Board");
    }

    public async Task GibBearbeitenWennNochNichtAsync(Board board, AngemeldeterBenutzer benutzer)
    {
        var hat = await Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND BenutzerId = {benutzer.Id};");
        if (hat == 0)
        {
            await GewaehreAsync(board, benutzer, Boardstufe.Bearbeiten);
        }
    }

    public async Task<(string Kreis, int? Nummer)> NummerAsync(Guid aufgabe)
    {
        var zeile = (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(n.Kennung, '|', a.Nummer)
              FROM dbo.Aufgabe a
              JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
             WHERE a.Id = '{aufgabe}';
            """);
        if (zeile is null)
        {
            return ("", null);
        }

        var teile = zeile.Split('|');
        return (teile[0], int.Parse(teile[1]));
    }

    private async Task BestuckeAsync()
    {
        // W1: Mensch ohne Benutzer, dann der Agent; die nächsten Benutzer tragen Ids, die zu keiner eigenen Person passen.
        await Datenbank.FuehreAusAsync(Verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'ck', N'Ck', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'entw', N'Entw', 2, SYSDATETIMEOFFSET());
            """);
        await LegeBenutzerAnAsync("ke");
        await LegeBenutzerAnAsync("ex");
        await LegeBenutzerAnAsync("dr");
        await LegeBenutzerAnAsync("mq");
        Ke = await BenutzerAsync("ke");
        Ex = await BenutzerAsync("ex");
        Dr = await BenutzerAsync("dr");
        Mq = await BenutzerAsync("mq");
        PersonIdDesAgenten = (int)(await Datenbank.LiesWertAsync(Verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'entw';"))!;
        Assert.That(Ex.EigenePersonId, Is.EqualTo(Mq.Id), "Falle der Welt-Regel W1: die Person von ex trägt die Benutzer.Id von mq — ein Vergleich über die Person ließe ex die Aufgabe von mq sehen");

        await LegeBoardAnAsync("Werkbank");
        await Welt.GewaehreAsync(E, Jb, (byte)Boardstufe.Bearbeiten);
        await Welt.GewaehreAsync(E, Ex, (byte)Boardstufe.Bearbeiten);
        await Welt.GewaehreAsync(E, Ke, (byte)Boardstufe.Eingeladen);
        await Welt.GewaehreAsync(P, Dr, (byte)Boardstufe.Administrator);
    }

    private Task LegeBenutzerAnAsync(string kuerzel) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'{kuerzel}', N'{kuerzel}', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET()
               FROM dbo.Person p
              WHERE p.Kuerzel = N'{kuerzel}';
        """);

    private async Task<AngemeldeterBenutzer> BenutzerAsync(string kuerzel)
    {
        var zeile = (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(b.Id, '|', p.Id)
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE b.Anmeldename = '{kuerzel}';
            """))!;
        var teile = zeile.Split('|');
        var benutzer = new AngemeldeterBenutzer(int.Parse(teile[0]), kuerzel, kuerzel, false, Sitzungswert.IdHashVon("sitzung"), false, int.Parse(teile[1]), Zugangsart.Sitzung);
        Assert.That(benutzer.Id, Is.Not.EqualTo(benutzer.EigenePersonId), $"Welt-Regel W1: {kuerzel} trägt eine Benutzer.Id, die nicht seine Person.Id ist");
        return benutzer;
    }

    public static Dictionary<string, Abfragewert> Werte(params (string Name, string Wert)[] paare)
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal);
        foreach (var (name, wert) in paare)
        {
            werte[name] = new Abfragewert(wert, false);
        }

        return werte;
    }

    public Task<Aufgabenseitenergebnis> LiesAsync(AngemeldeterBenutzer benutzer, params (string Name, string Wert)[] paare) =>
        new AufgabenSeiteLesen(Verbindung).AusfuehrenAsync(benutzer, Werte(paare));

    public async Task<Aufgabenseite> SeiteAsync(AngemeldeterBenutzer benutzer, params (string Name, string Wert)[] paare)
    {
        var ergebnis = await LiesAsync(benutzer, paare);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenseitenergebnis.Gelesen>(), "Ergebnis " + ergebnis);
        return ((Aufgabenseitenergebnis.Gelesen)ergebnis).Seite;
    }

    public async Task<Aufgabenseitenergebnis.Gelesen> GelesenAsync(AngemeldeterBenutzer benutzer, params (string Name, string Wert)[] paare)
    {
        var ergebnis = await LiesAsync(benutzer, paare);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenseitenergebnis.Gelesen>(), "Ergebnis " + ergebnis);
        return (Aufgabenseitenergebnis.Gelesen)ergebnis;
    }

    // Alle Seiten nacheinander mit dem Cursor; jede Aufgabe genau einmal, und `weiter` ist genau dann gesetzt, wenn die folgende Seite nicht leer ist.
    public async Task<IReadOnlyList<Aufgabenlistenelement>> AlleAsync(AngemeldeterBenutzer benutzer, int limit, params (string Name, string Wert)[] filter)
    {
        var alle = new List<Aufgabenlistenelement>();
        string? nach = null;
        for (var seitennummer = 0; seitennummer < 5000; seitennummer++)
        {
            var paare = filter.Append(("limit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToList();
            if (nach is not null)
            {
                paare.Add(("nach", nach));
            }

            var seite = await SeiteAsync(benutzer, [.. paare]);
            Assert.That(seite.Aufgaben.Count, Is.LessThanOrEqualTo(limit));
            Assert.That(seitennummer == 0 || seite.Aufgaben.Count > 0, Is.True, "weiter zeigt nie auf eine leere Seite");
            alle.AddRange(seite.Aufgaben);
            if (seite.Weiter is null)
            {
                break;
            }

            nach = seite.Weiter.AlsText();
        }

        Assert.That(alle.Select(element => element.Karte.Aufgabe), Is.Unique, "keine Aufgabe doppelt");
        return alle;
    }

    public async Task<int?> GesamtAsync(AngemeldeterBenutzer benutzer, params (string Name, string Wert)[] filter)
    {
        var seite = await SeiteAsync(benutzer, [.. filter, ("gesamt", "ja")]);
        return seite.Gesamt;
    }

    public ValueTask DisposeAsync() => _lese.DisposeAsync();
}
