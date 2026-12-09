namespace KanbanE.BL.Boardkopie;

internal static class Boardteile
{
    public static IEnumerable<Boardteil> Alle()
    {
        yield return new NichtKopiert("dbo.Board",
            "Titel, Adresse, Nummernkreis und Audit gehören der Kopie. ArchiviertAm und ArchiviertVonBenutzerId fehlen: Die Kopie ist aktiv.");
        yield return new KopierterBoardteil("dbo.Spalte", "SpaltenKopierenAsync",
            ["Name", "Position"], ["Id", "BoardId", "AngelegtAm", "AngelegtVonBenutzerId", "GeaendertAm", "GeaendertVonBenutzerId", "EntferntAm"]);
        yield return new KopierterBoardteil("dbo.BoardInfo", "KopierenAsync",
            ["Text"], ["BoardId", "Version", "GeaendertAm", "GeaendertVonBenutzerId", "GeaendertVonPersonId"]);
        yield return new KopierterBoardteil("dbo.BoardTranskriptwert", "WertKopierenAsync",
            ["Erfassen"], ["BoardId", "GesetztAm", "GesetztVonBenutzerId"]);
        yield return new NichtKopiert("dbo.BoardRecht", "Die Kopie hat nur den Kopierer als Administrator.");
        yield return new NichtKopiert("dbo.BoardNutzung", "Nutzung ist personenbezogen und beginnt beim Öffnen.");
        yield return new NichtKopiert("dbo.Platz", "Die Kopie beginnt ohne Aufgaben.");
        yield return new NichtKopiert("dbo.BoardEreignis", "Die Historie der Kopie beginnt mit ihrem eigenen Ereignis.");
        yield return new NichtKopiert("dbo.AufgabeEreignis", "Die Kopie beginnt ohne Aufgabenverlauf.");
        yield return new NichtKopiert("dbo.Spaltenwechsel", "Die Kopie beginnt ohne Spaltenwechsel.");
    }
}

internal abstract record Boardteil(string Tabelle);

internal sealed record NichtKopiert(string Tabelle, string Grund) : Boardteil(Tabelle);

internal sealed record KopierterBoardteil : Boardteil
{
    private readonly string[] _kopiert;
    private readonly string[] _ersetzt;

    public KopierterBoardteil(string tabelle, string schritt, IEnumerable<string> kopiert, IEnumerable<string> ersetzt)
        : base(tabelle)
    {
        Schritt = schritt;
        _kopiert = kopiert.ToArray();
        _ersetzt = ersetzt.ToArray();
    }

    public string Schritt { get; }
    public IEnumerable<string> KopierteSpalten() => _kopiert.Select(spalte => spalte);
    public IEnumerable<string> DeklarierteSpalten() => _kopiert.Concat(_ersetzt);
}
