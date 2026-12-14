using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// Testwelt der Angriffsmatrix I0035: je ein Board für jede Art (E „Entwicklung“ gehört mi, P „Personal“ und G „Gemeinsam“ dem Superadmin, AR archiviert, GL gelöscht) und die
// Aufgaben der Matrix: aE, aP, aEP (auf zwei Boards), aG, aAR, aGL, aEAR (E und archiviertes Board), aV (verwaist). Benutzerarten: SA, AD (mi, Administrator auf E),
// EI (eingeladen auf E), KE (ohne Recht), FR (jb, eingeladen auf P und G).
internal sealed class Aufgabenlistenwelt : IAsyncDisposable
{
    private const string Spalte = "In Arbeit";
    private readonly Aufgabenlesewelt _lese;

    private Aufgabenlistenwelt(Aufgabenlesewelt lese, AngemeldeterBenutzer ei, AngemeldeterBenutzer ke)
    {
        _lese = lese;
        Ei = ei;
        Ke = ke;
    }

    public string Verbindung => _lese.Welt.Verbindung;
    public AngemeldeterBenutzer Sa => _lese.Welt.Superadmin;
    public AngemeldeterBenutzer Ad => _lese.Welt.Mi;
    public AngemeldeterBenutzer Fr => _lese.Welt.Jb;
    public AngemeldeterBenutzer Ei { get; }
    public AngemeldeterBenutzer Ke { get; }
    public Board E => _lese.Entwicklung;
    public Board P => _lese.Personal;
    public Board G { get; private set; } = null!;
    public Board Ar { get; private set; } = null!;
    public Board Gl { get; private set; } = null!;
    public Guid AE { get; private set; }
    public Guid AP { get; private set; }
    public Guid AEP { get; private set; }
    public Guid AG { get; private set; }
    public Guid AAR { get; private set; }
    public Guid AGL { get; private set; }
    public Guid AEAR { get; private set; }
    public Guid AV { get; private set; }

    public IReadOnlyList<(string Name, AngemeldeterBenutzer Benutzer)> Benutzerarten => [("SA", Sa), ("AD", Ad), ("EI", Ei), ("KE", Ke), ("FR", Fr)];

    public IReadOnlyList<Guid> AlleAufgaben => [AE, AP, AEP, AG, AAR, AGL, AEAR, AV];

    public static async Task<Aufgabenlistenwelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            var verbindung = lese.Welt.Verbindung;
            await Datenbank.FuehreAusAsync(verbindung, """
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                     VALUES (N'ei', N'Ei', 1, SYSDATETIMEOFFSET()),
                            (N'ke', N'Ke', 1, SYSDATETIMEOFFSET());

                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET()
                       FROM dbo.Person p
                      WHERE p.Kuerzel IN (N'ei', N'ke');
                """);
            var welt = new Aufgabenlistenwelt(lese, await BenutzerAsync(verbindung, "ei"), await BenutzerAsync(verbindung, "ke"));
            await welt.BestuckeAsync();
            return welt;
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    private async Task BestuckeAsync()
    {
        G = await Aufgabenlesewelt.LegeBoardAnAsync(_lese.Welt, "Gemeinsam");
        Ar = await Aufgabenlesewelt.LegeBoardAnAsync(_lese.Welt, "Archiv");
        Gl = await Aufgabenlesewelt.LegeBoardAnAsync(_lese.Welt, "Geloescht");
        await _lese.Welt.GewaehreAsync(E, Ei, (byte)KanbanE.BL.Boards.Rechte.Boardstufe.Eingeladen);
        await _lese.Welt.GewaehreAsync(P, Fr, (byte)KanbanE.BL.Boards.Rechte.Boardstufe.Eingeladen);
        await _lese.Welt.GewaehreAsync(G, Fr, (byte)KanbanE.BL.Boards.Rechte.Boardstufe.Eingeladen);
        AE = await _lese.LegeAnAsync(E, "aE", Spalte);
        AP = await _lese.LegeAnAsync(P, "aP", Spalte);
        AEP = await _lese.LegeAnAsync(E, "aEP", Spalte);
        await _lese.LegeAuchAufAsync(P, Spalte, AEP);
        AG = await _lese.LegeAnAsync(G, "aG", Spalte);
        AAR = await _lese.LegeAnAsync(Ar, "aAR", Spalte);
        AGL = await _lese.LegeAnAsync(Gl, "aGL", Spalte);
        AEAR = await _lese.LegeAnAsync(E, "aEAR", Spalte);
        await _lese.LegeAuchAufAsync(Ar, Spalte, AEAR);
        AV = await _lese.LegeOhnePlatzAnAsync("aV");
        await Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {Sa.Id} WHERE Id = {Ar.Id};");
        await Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {Gl.Id};");
    }

    public Task<IReadOnlyList<Guid>> PlatziereVieleAufEAsync(int anzahl) => _lese.Welt.PlatziereVieleAsync(E, "In Arbeit", anzahl);

    public Task<Guid> LegeAnAsync(Board board, string titel) => _lese.LegeAnAsync(board, titel, Spalte);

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

    // Alle Seiten nacheinander; keine Aufgabe darf doppelt kommen.
    public async Task<IReadOnlyList<Aufgabenlistenelement>> AlleAsync(AngemeldeterBenutzer benutzer, int limit, params (string Name, string Wert)[] filter)
    {
        var alle = new List<Aufgabenlistenelement>();
        string? nach = null;
        for (var seitennummer = 0; seitennummer < 1000; seitennummer++)
        {
            var paare = filter.Append(("limit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToList();
            if (nach is not null)
            {
                paare.Add(("nach", nach));
            }

            var seite = await SeiteAsync(benutzer, [.. paare]);
            alle.AddRange(seite.Aufgaben);
            Assert.That(seite.Aufgaben.Count, Is.LessThanOrEqualTo(limit));
            if (seite.Weiter is null)
            {
                break;
            }

            nach = seite.Weiter.AlsText();
        }

        Assert.That(alle.Select(element => element.Karte.Aufgabe), Is.Unique, "keine Aufgabe doppelt");
        return alle;
    }

    public static string Signatur(Aufgabenseite seite) =>
        string.Join(";", seite.Aufgaben.Select(element => element.Karte.Aufgabe + "@" + string.Join(",", element.Boards.Select(board => board.Slug + "/" + board.SpalteId)))) + "|" + seite.Weiter?.AlsText();

    public string Titel(Aufgabenlistenelement element) => element.Karte.Titel;

    private static async Task<AngemeldeterBenutzer> BenutzerAsync(string verbindung, string kuerzel)
    {
        var zeile = (string)(await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT CONCAT(b.Id, '|', p.Id)
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE b.Anmeldename = '{kuerzel}';
            """))!;
        var teile = zeile.Split('|');
        return new AngemeldeterBenutzer(int.Parse(teile[0]), kuerzel, kuerzel, false, Sitzungswert.IdHashVon("sitzung"), false, int.Parse(teile[1]), Zugangsart.Sitzung);
    }

    public ValueTask DisposeAsync() => _lese.DisposeAsync();
}
