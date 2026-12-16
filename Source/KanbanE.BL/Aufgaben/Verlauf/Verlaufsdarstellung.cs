using System.Globalization;
using System.Text.Json;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Die feste Positivliste je Art (ADR-0121 Festlegung 3, A00180 Notizen), rein, ohne Datenbank und Uhr: aus einer gelesenen Zeile, ihrer Einordnung und den aufgelösten Verweisen entsteht der Eintrag
// mit den Grundfeldern und genau den Feldern seiner Art — nie ein Rohwert. Eine Art ohne Zeile erscheint nur mit den Grundfeldern; nie hinaus: Idempotenzschlüssel, Beschreibungstext,
// Hashes, Kennungen von Teilaufgaben, Quelle einer Ausgliederung, Kennungen von Boards und Spalten ohne Sicht.
public static class Verlaufsdarstellung
{
    public const string ArtBewegtAnonym = "aufgabe.bewegt-anonym";
    public const string ArtAusgegliedertTeilaufgabe = "teilaufgabe.ausgegliedert";

    // Welche Verweise die Zeilen brauchen; was keinen Verweis trägt (Texte, Zahlen), steht nicht darin.
    public static Verweisbedarf SammleBedarf(IEnumerable<Verlaufszeile> zeilen)
    {
        var bedarf = new Bedarfssammler();
        foreach (var zeile in zeilen)
        {
            bedarf.Nimm(zeile);
        }

        return bedarf.Ergebnis();
    }

    public static Aufgabenverlaufseintrag Bilde(Verlaufszeile zeile, AufgeloesteVerweise verweise)
    {
        var sicht = Verlaufssicht.Beurteile(zeile);
        var (wer, ueber) = Handelnde(zeile, verweise);
        var nachgetragen = zeile.Nachgetragen ? zeile.GeschriebenAm : (DateTimeOffset?)null;
        if (sicht == Verlaufssichtart.Anonym)
        {
            return new Aufgabenverlaufseintrag(ArtBewegtAnonym, zeile.Zeitpunkt, nachgetragen, wer, ueber, new Dictionary<string, object?>());
        }

        var (art, felder) = Positivliste.Felder(zeile, sicht, verweise);
        return new Aufgabenverlaufseintrag(art, zeile.Zeitpunkt, nachgetragen, wer, ueber, felder);
    }

    // Die Person der Handlung steht in PersonId; fehlt sie (Zeile vor dem Handelnden), ist es die Person des Benutzers. „Über“ nennt die Person des Benutzers, wenn ein Agent mit dessen Key handelte.
    private static (Verlaufsperson Wer, Verlaufsperson? Ueber) Handelnde(Verlaufszeile zeile, AufgeloesteVerweise verweise)
    {
        var halter = verweise.Benutzer[zeile.BenutzerId];
        if (zeile.PersonId is not int personId)
        {
            return (halter.Person, null);
        }

        var handelnde = verweise.Personen[personId];
        var stehtEinMenschDazwischen = personId != halter.PersonId;
        return (handelnde, stehtEinMenschDazwischen ? halter.Person : null);
    }

    private sealed class Bedarfssammler
    {
        private readonly HashSet<int> _personen = [];
        private readonly HashSet<int> _benutzer = [];
        private readonly HashSet<int> _boards = [];
        private readonly HashSet<int> _spalten = [];
        private readonly HashSet<int> _klassen = [];
        private readonly HashSet<int> _signale = [];
        private readonly HashSet<int> _anwendungen = [];
        private readonly HashSet<string> _kuerzel = [];
        private readonly HashSet<Guid> _teilaufgaben = [];
        private readonly HashSet<Guid> _neueAufgaben = [];

        public void Nimm(Verlaufszeile zeile)
        {
            _benutzer.Add(zeile.BenutzerId);
            if (zeile.PersonId is int handelnde)
            {
                _personen.Add(handelnde);
            }

            var sicht = Verlaufssicht.Beurteile(zeile);
            var zeigtOrt = sicht == Verlaufssichtart.Voll && zeile.BoardId is not null;
            if (zeigtOrt)
            {
                _boards.Add(zeile.BoardId!.Value);
                AddWennGesetzt(_spalten, zeile.VonSpalteId);
                AddWennGesetzt(_spalten, zeile.NachSpalteId);
            }

            if (sicht != Verlaufssichtart.Anonym)
            {
                NimmWerte(zeile, zeigtOrt);
            }
        }

        private void NimmWerte(Verlaufszeile zeile, bool zeigtOrt)
        {
            var alt = Wert.Lies(zeile.AlterWert);
            var neu = Wert.Lies(zeile.NeuerWert);
            switch (zeile.Art)
            {
                case "aufgabe.angelegt":
                    foreach (var id in neu.Ganzzahlen("zustaendigeIds"))
                    {
                        _personen.Add(id);
                    }

                    foreach (var kuerzel in neu.Texte("zustaendige"))
                    {
                        _kuerzel.Add(kuerzel);
                    }

                    if (zeigtOrt)
                    {
                        AddWennGesetzt(_spalten, neu.Ganzzahl("spalteId"));
                    }

                    break;
                case "aufgabe.klasse":
                    AddWennGesetzt(_klassen, alt.Ganzzahl("klasseId"));
                    AddWennGesetzt(_klassen, neu.Ganzzahl("klasseId"));
                    break;
                case "aufgabe.herkunft":
                    AddWennGesetzt(_anwendungen, alt.Ganzzahl("anwendungId"));
                    AddWennGesetzt(_anwendungen, neu.Ganzzahl("anwendungId"));
                    break;
                case "aufgabe.signal":
                    AddWennGesetzt(_signale, alt.Ganzzahl("signalId"));
                    AddWennGesetzt(_signale, neu.Ganzzahl("signalId"));
                    break;
                case "aufgabe.zustaendige":
                    AddWennGesetzt(_personen, alt.Ganzzahl("personId"));
                    AddWennGesetzt(_personen, neu.Ganzzahl("personId"));
                    break;
                case "aufgabe.reserviert":
                case "aufgabe.freigegeben":
                    AddWennGesetzt(_personen, alt.Ganzzahl("personId"));
                    AddWennGesetzt(_personen, neu.Ganzzahl("personId"));
                    break;
                case "teilaufgabe.erledigt":
                case "teilaufgabe.geoeffnet":
                case "teilaufgabe.verschoben":
                    AddWennGesetzt(_teilaufgaben, neu.Kennung("teilaufgabeId"));
                    break;
                case "teilaufgabe.entfernt":
                    AddWennGesetzt(_neueAufgaben, alt.Kennung("neueAufgabeId"));
                    break;
            }
        }

        public Verweisbedarf Ergebnis() => new(_personen, _benutzer, _boards, _spalten, _klassen, _signale, _anwendungen, _kuerzel, _teilaufgaben, _neueAufgaben);

        private static void AddWennGesetzt(HashSet<int> menge, int? wert)
        {
            if (wert is int zahl)
            {
                menge.Add(zahl);
            }
        }

        private static void AddWennGesetzt(HashSet<Guid> menge, Guid? wert)
        {
            if (wert is Guid kennung)
            {
                menge.Add(kennung);
            }
        }
    }

    // Ein gelesener JSON-Wert eines Ereignisses, nachsichtig: was nicht lesbar ist, fehlt (nie eine Ausnahme).
    internal sealed class Wert
    {
        private readonly JsonElement? _wurzel;

        private Wert(JsonElement? wurzel) => _wurzel = wurzel;

        public static Wert Lies(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return new Wert(null);
            }

            try
            {
                using var dokument = JsonDocument.Parse(text);
                return new Wert(dokument.RootElement.Clone());
            }
            catch (JsonException)
            {
                return new Wert(null);
            }
        }

        public bool IstGesetzt => _wurzel is not null;

        public int? Ganzzahl(string name)
        {
            var element = Eigenschaft(name);
            return element is { ValueKind: JsonValueKind.Number } zahl && zahl.TryGetInt32(out var wert) ? wert : null;
        }

        public string? Text(string name)
        {
            var element = Eigenschaft(name);
            return element is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;
        }

        public Guid? Kennung(string name)
        {
            var text = Text(name);
            return text is not null && Guid.TryParse(text, out var kennung) ? kennung : null;
        }

        public IReadOnlyList<int> Ganzzahlen(string name) =>
            Liste(name).Where(element => element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out _)).Select(element => element.GetInt32()).ToList();

        public IReadOnlyList<string> Texte(string name) =>
            Liste(name).Where(element => element.ValueKind == JsonValueKind.String).Select(element => element.GetString()!).ToList();

        // Die Wurzel selbst als Liste von Text (Labels: ["a","b"]).
        public IReadOnlyList<string>? WurzelTexte()
        {
            if (_wurzel is not { ValueKind: JsonValueKind.Array } liste)
            {
                return null;
            }

            return liste.EnumerateArray().Where(element => element.ValueKind == JsonValueKind.String).Select(element => element.GetString()!).ToList();
        }

        private IEnumerable<JsonElement> Liste(string name)
        {
            var element = Eigenschaft(name);
            return element is { ValueKind: JsonValueKind.Array } liste ? liste.EnumerateArray() : [];
        }

        private JsonElement? Eigenschaft(string name)
        {
            if (_wurzel is not { ValueKind: JsonValueKind.Object } objekt)
            {
                return null;
            }

            return objekt.TryGetProperty(name, out var element) ? element : null;
        }
    }

}
