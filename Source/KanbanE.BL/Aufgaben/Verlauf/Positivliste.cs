using System.Globalization;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Die Zeilen der Positivliste (A00180): je Art genau die Felder, die sie nennt. Eine Art ohne Zeile liefert keine Felder. „teilaufgabe.entfernt“ mit der Kennung einer neuen Aufgabe heißt
// „teilaufgabe.ausgegliedert“ und nennt die neue Aufgabe (Kennung und Nummer) nur, wenn der Betrachter sie sieht — sonst beides null, nicht von „nicht vorhanden“ zu unterscheiden.
internal static class Positivliste
{
    public static (string Art, IReadOnlyDictionary<string, object?> Felder) Felder(Verlaufszeile zeile, Verlaufssichtart sicht, AufgeloesteVerweise verweise)
    {
        var alt = Verlaufsdarstellung.Wert.Lies(zeile.AlterWert);
        var neu = Verlaufsdarstellung.Wert.Lies(zeile.NeuerWert);
        var felder = new Dictionary<string, object?>();
        var art = zeile.Art;
        switch (zeile.Art)
        {
            case "aufgabe.angelegt":
                Angelegt(felder, zeile, sicht, neu, verweise);
                break;
            case "aufgabe.titel":
            case "aufgabe.faellig":
                felder["alt"] = zeile.AlterWert;
                felder["neu"] = zeile.NeuerWert;
                break;
            case "aufgabe.klasse":
                felder["alt"] = Klasse(alt, verweise);
                felder["neu"] = Klasse(neu, verweise);
                break;
            case "aufgabe.labels":
                felder["alt"] = alt.WurzelTexte() ?? [];
                felder["neu"] = neu.WurzelTexte() ?? [];
                break;
            case "aufgabe.beschreibung":
                felder["laenge"] = Zahl(zeile.NeuerWert);
                break;
            case "aufgabe.herkunft":
                Herkunft(felder, alt, neu, verweise);
                break;
            case "aufgabe.commits":
                felder["anzahl"] = Zahl(zeile.NeuerWert);
                break;
            case "aufgabe.signal":
                Signal(felder, alt, neu, verweise);
                break;
            case "aufgabe.zustaendige":
                Zustaendige(felder, alt, neu, verweise);
                break;
            case "aufgabe.reserviert":
                felder["instanz"] = neu.Text("instanz");
                felder["person"] = Person(neu, verweise);
                felder["abgeloest"] = alt.IstGesetzt ? new Verlaufsreservierung(alt.Text("instanz"), Person(alt, verweise)) : null;
                break;
            case "aufgabe.freigegeben":
                felder["instanz"] = alt.Text("instanz");
                felder["person"] = Person(alt, verweise);
                break;
            case "teilaufgabe.angelegt":
            case "teilaufgabe.wiederhergestellt":
                felder["text"] = neu.Text("text");
                break;
            case "teilaufgabe.text":
                felder["alt"] = alt.Text("text");
                felder["neu"] = neu.Text("text");
                break;
            case "teilaufgabe.erledigt":
            case "teilaufgabe.geoeffnet":
            case "teilaufgabe.verschoben":
                felder["text"] = neu.Kennung("teilaufgabeId") is Guid kennung ? verweise.Teilaufgaben.GetValueOrDefault(kennung) : null;
                break;
            case "teilaufgabe.entfernt":
                art = Entfernt(felder, alt, verweise);
                break;
            case "aufgabe.bewegt":
                felder["board"] = Board(zeile, verweise);
                felder["von"] = Spalte(zeile.VonSpalteId, verweise);
                felder["nach"] = Spalte(zeile.NachSpalteId, verweise);
                break;
            case "aufgabe.zugang":
                felder["board"] = Board(zeile, verweise);
                felder["nach"] = Spalte(zeile.NachSpalteId, verweise);
                break;
            case "aufgabe.board-entfernt":
                felder["board"] = Board(zeile, verweise);
                break;
        }

        return (art, felder);
    }

    private static void Angelegt(Dictionary<string, object?> felder, Verlaufszeile zeile, Verlaufssichtart sicht, Verlaufsdarstellung.Wert neu, AufgeloesteVerweise verweise)
    {
        felder["titel"] = neu.Text("titel");
        var zustaendige = new List<Verlaufsperson>();
        zustaendige.AddRange(neu.Ganzzahlen("zustaendigeIds").Where(verweise.Personen.ContainsKey).Select(id => verweise.Personen[id]));
        zustaendige.AddRange(neu.Texte("zustaendige").Select(kuerzel => verweise.Kuerzel.GetValueOrDefault(kuerzel, new Verlaufsperson(kuerzel, kuerzel, false))));
        felder["zustaendige"] = zustaendige;
        var zeigtOrt = sicht == Verlaufssichtart.Voll && zeile.BoardId is not null;
        if (zeigtOrt)
        {
            felder["board"] = Board(zeile, verweise);
            felder["spalte"] = neu.Ganzzahl("spalteId") is int spalteId ? Spalte(spalteId, verweise) : null;
        }
    }

    private static string Entfernt(Dictionary<string, object?> felder, Verlaufsdarstellung.Wert alt, AufgeloesteVerweise verweise)
    {
        felder["text"] = alt.Text("text");
        if (alt.Kennung("neueAufgabeId") is not Guid neueAufgabe)
        {
            return "teilaufgabe.entfernt";
        }

        var nummer = verweise.NeueAufgaben.GetValueOrDefault(neueAufgabe);
        var istSichtbar = nummer is not null;
        felder["neueAufgabeId"] = istSichtbar ? neueAufgabe.ToString("D") : null;
        felder["neueAufgabeNummer"] = nummer;
        return Verlaufsdarstellung.ArtAusgegliedertTeilaufgabe;
    }

    private static void Herkunft(Dictionary<string, object?> felder, Verlaufsdarstellung.Wert alt, Verlaufsdarstellung.Wert neu, AufgeloesteVerweise verweise)
    {
        var gesetzt = neu.IstGesetzt;
        var wert = gesetzt ? neu : alt;
        felder["gesetzt"] = gesetzt;
        felder["anwendung"] = wert.Ganzzahl("anwendungId") is int id ? verweise.Anwendungen.GetValueOrDefault(id) : null;
        felder["verweis"] = wert.Text("verweis");
    }

    private static void Signal(Dictionary<string, object?> felder, Verlaufsdarstellung.Wert alt, Verlaufsdarstellung.Wert neu, AufgeloesteVerweise verweise)
    {
        var gesetzt = neu.IstGesetzt;
        var wert = gesetzt ? neu : alt;
        felder["gesetzt"] = gesetzt;
        Verlaufssignal? signal = null;
        if (wert.Ganzzahl("signalId") is int id && verweise.Signale.TryGetValue(id, out var gefunden))
        {
            signal = new Verlaufssignal(gefunden.Schluessel, gefunden.Bezeichnung);
        }

        felder["signal"] = signal;
    }

    private static void Zustaendige(Dictionary<string, object?> felder, Verlaufsdarstellung.Wert alt, Verlaufsdarstellung.Wert neu, AufgeloesteVerweise verweise)
    {
        var gesetzt = neu.IstGesetzt;
        felder["gesetzt"] = gesetzt;
        felder["person"] = Person(gesetzt ? neu : alt, verweise);
    }

    private static Verlaufsperson? Person(Verlaufsdarstellung.Wert wert, AufgeloesteVerweise verweise) =>
        wert.Ganzzahl("personId") is int id ? verweise.Personen.GetValueOrDefault(id) : null;

    private static Verlaufsklasse? Klasse(Verlaufsdarstellung.Wert wert, AufgeloesteVerweise verweise) =>
        wert.Ganzzahl("klasseId") is int id && verweise.Klassen.TryGetValue(id, out var schluessel) ? new Verlaufsklasse(schluessel) : null;

    private static Verlaufsboard? Board(Verlaufszeile zeile, AufgeloesteVerweise verweise)
    {
        var gefunden = zeile.BoardId is int id && verweise.Boards.TryGetValue(id, out var board);
        return gefunden && zeile.BoardId is int boardId ? new Verlaufsboard(verweise.Boards[boardId].Slug, verweise.Boards[boardId].Titel) : null;
    }

    private static Verlaufsspalte? Spalte(int? id, AufgeloesteVerweise verweise)
    {
        if (id is not int spalteId)
        {
            return null;
        }

        return new Verlaufsspalte(spalteId, verweise.Spalten.GetValueOrDefault(spalteId));
    }

    private static int Zahl(string? text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl) ? zahl : 0;
}
