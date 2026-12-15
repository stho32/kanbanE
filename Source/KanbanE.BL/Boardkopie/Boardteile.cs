using KanbanE.BL.Aufgaben.Schluessel;

namespace KanbanE.BL.Boardkopie;

internal static class Boardteile
{
    public static IEnumerable<Boardteil> Alle()
    {
        yield return new NichtKopiert("dbo.Board",
            "Titel, Adresse, Nummernkreis und Audit gehören der Kopie. ArchiviertAm und ArchiviertVonBenutzerId fehlen: Die Kopie ist aktiv.",
            "Adresse und Nummernkreis bleiben belegt; die Zeile trägt Löschzeitpunkt und Audit.");
        yield return new KopierterBoardteil("dbo.Spalte", "SpaltenKopierenAsync", "Platzierungen behalten ihren Spaltenbezug.",
            ["Name", "Position", "WipGrenze", "Notiz", "Farbe", "Eigentuemer", "Datumstrenner"], ["Id", "BoardId", "AngelegtAm", "AngelegtVonBenutzerId", "GeaendertAm", "GeaendertVonBenutzerId", "EntferntAm"]);
        yield return new KopierterBoardteil("dbo.BoardInfo", "KopierenAsync", "Die Board-Information bleibt erhalten und ist nicht mehr lesbar.",
            ["Text"], ["BoardId", "Version", "GeaendertAm", "GeaendertVonBenutzerId", "GeaendertVonPersonId"]);
        yield return new KopierterBoardteil("dbo.BoardTranskriptwert", "WertKopierenAsync", "Die gespeicherte Vorgabe bleibt erhalten und ist unwirksam.",
            ["Erfassen"], ["BoardId", "GesetztAm", "GesetztVonBenutzerId"]);
        yield return new KopierterBoardteil("dbo.BoardKlassenwahl", "KlassenwahlKopierenAsync",
            "Die Wahl der Klassen bleibt erhalten und ist unwirksam; ohne Wahl der Vorlage hat auch die Kopie keine und folgt der Vorgabe.",
            ["Quelle"], ["BoardId", "QuelleNr", "GesetztAm", "GesetztVonBenutzerId"]);
        yield return new KopierterBoardteil("dbo.BoardKlasse", "KlassenKopierenAsync",
            "Die eigenen Klassen bleiben erhalten und sind unwirksam; die Kopie behält die Identität (KlasseId), nie den Schlüssel als Text.",
            ["KlasseId", "Bezeichnung", "Farbe", "Position"],
            ["BoardId", "Quelle", "QuelleNr", "AngelegtAm", "AngelegtVonBenutzerId", "GeaendertAm", "GeaendertVonBenutzerId"]);
        yield return new KopierterBoardteil("dbo.BoardBerichtsbasis", "BerichtsbasisKopierenAsync",
            "Die Einstellung bleibt gespeichert und ist unwirksam; sie hält keine Spalte fest, weil beim Löschen des Boards alle Spalten bleiben.",
            ["RechnenAb"], ["BoardId", "ErledigtSpalteId", "AngelegtAm", "AngelegtVonBenutzerId", "GeaendertAm", "GeaendertVonBenutzerId"]);
        yield return new KopierterBoardteil("dbo.BoardTermin", "TermineKopierenAsync", "Die Termine bleiben gespeichert und sind unwirksam; sie halten nichts fest.",
            ["Name", "Datum", "Farbe", "Linie", "Staerke"],
            ["Id", "BoardId", "Version", "AngelegtAm", "AngelegtVonBenutzerId", "GeaendertAm", "GeaendertVonBenutzerId"]);
        yield return new KopierterBoardteil("dbo.BoardFever", "FeverKopierenAsync", "Die Einstellung bleibt gespeichert und ist unwirksam; sie hält nichts fest.",
            ["Puffer", "Perzentil", "Wochentage", "GelbVon", "GelbBis", "RotVon", "RotBis", "Aufloesung", "Zieltermin"],
            ["BoardId", "AngelegtAm", "AngelegtVonBenutzerId", "GeaendertAm", "GeaendertVonBenutzerId"]);
        yield return new KopierterBoardteil("dbo.BoardAnwendung", "BindungenKopierenAsync",
            "Die Bindungen bleiben gespeichert und sind unwirksam; sie halten keine Anwendung fest, weil gelöschte Boards nicht zählen und ihre Bindungen mit dem Entfernen der Anwendung fallen.",
            ["AnwendungId"], ["BoardId", "GebundenAm", "GebundenVonBenutzerId"]);
        yield return new NichtKopiert("dbo.BoardRecht", "Die Kopie hat nur den Kopierer als Administrator.",
            "Gespeicherte Rechte verleihen keinen Zugriff auf das gelöschte Board.");
        yield return new NichtKopiert("dbo.BoardNutzung", "Nutzung ist personenbezogen und beginnt beim Öffnen.",
            "Bisherige Nutzung bleibt erhalten; das Board fällt aus der Anzeige.");
        yield return new NichtKopiert("dbo.Platz", "Die Kopie beginnt ohne Aufgaben.",
            "Die Zuordnung bleibt gespeichert, erscheint aber nicht mehr als Platz der Aufgabe.");
        yield return new NichtKopiert(SchluesselRepository.Tabelle, "Der Schlüssel ist das Versprechen eines Aufrufers gegen das Ursprungsboard; eine Kopie mit demselben Schlüssel würde eine Wiederholung auf das neue Board als Treffer werten (ADR-0100).",
            "Die Schlüsselzeile bleibt bei ihrer Karte; die Suche liest nur aktive Boards, ein gelöschtes Board trifft nie.");
        yield return new NichtKopiert("dbo.BoardEreignis", "Die Historie der Kopie beginnt mit ihrem eigenen Ereignis.",
            "Der Boardverlauf bleibt unverändert; das Löschen wird angehängt.");
        yield return new NichtKopiert("dbo.AufgabeEreignis", "Die Kopie beginnt ohne Aufgabenverlauf.",
            "Der Aufgabenverlauf bleibt unverändert; das Entfernen vom Board wird angehängt.");
        yield return new NichtKopiert("dbo.Spaltenwechsel", "Die Kopie beginnt ohne Spaltenwechsel.",
            "Vergangene Spaltenwechsel bleiben nachvollziehbar.");
    }
}

internal abstract record Boardteil(string Tabelle, string BleibtBeimLoeschenWeil);

internal sealed record NichtKopiert(string Tabelle, string Grund, string BleibtBeimLoeschenWeil)
    : Boardteil(Tabelle, BleibtBeimLoeschenWeil);

internal sealed record KopierterBoardteil : Boardteil
{
    private readonly string[] _kopiert;
    private readonly string[] _ersetzt;

    public KopierterBoardteil(
        string tabelle, string schritt, string bleibtBeimLoeschenWeil, IEnumerable<string> kopiert, IEnumerable<string> ersetzt)
        : base(tabelle, bleibtBeimLoeschenWeil)
    {
        Schritt = schritt;
        _kopiert = kopiert.ToArray();
        _ersetzt = ersetzt.ToArray();
    }

    public string Schritt { get; }
    public IEnumerable<string> KopierteSpalten() => _kopiert.Select(spalte => spalte);
    public IEnumerable<string> DeklarierteSpalten() => _kopiert.Concat(_ersetzt);
}
