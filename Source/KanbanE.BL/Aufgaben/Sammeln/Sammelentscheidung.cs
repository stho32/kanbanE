using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Je Eintrag in Anfragereihenfolge dieselbe Entscheidung wie am Einzelweg (A00099): Sichtbarkeit (404), Recht (403), Stand (409), Klasse (klasse.unbekannt), dann was sich ändert.
// Der erste Fehler beendet den Aufruf und trägt den gesendeten Index; die reinen Regeln werden unverändert gerufen, nichts ist kopiert (ADR-0098 Entscheidung 2).
// Die Klasse löst `aufloesen` auf, und nur für einen Schlüssel, der nicht schon der gespeicherte ist; gleiche Schlüssel über gleiche Boards fragen nur einmal.
internal static class Sammelentscheidung
{
    public static async Task<Sammelentscheidungsergebnis> EntscheideAsync(AngemeldeterBenutzer benutzer, IReadOnlyList<Sammeleintrag> eintraege,
        IReadOnlyDictionary<Guid, GesperrterAufgabenstand> staende, IReadOnlyDictionary<Guid, Labelliste> labels, IReadOnlyDictionary<Guid, SichtbarePlaetze> plaetze,
        Klassenaufloesung aufloesen)
    {
        var entschieden = new List<Eintragsentscheidung>(eintraege.Count);
        var bekannteKlassen = new Dictionary<(string Schluessel, string Boards), int?>();
        var keineLabels = new Labelliste([]);
        foreach (var eintrag in eintraege)
        {
            var stand = staende.GetValueOrDefault(eintrag.Aufgabe);
            var sichtbar = plaetze[eintrag.Aufgabe];
            var ausgang = Aenderungsentscheidung.Entscheide(benutzer, stand, sichtbar, eintrag.Anfrage.Version);
            if (ausgang is Schreibausgang abgewiesen)
            {
                return new Sammelentscheidungsergebnis.Abgewiesen(Fehler(abgewiesen, eintrag.Index));
            }

            var klasse = await BestimmeKlassenzielAsync(stand!, sichtbar, eintrag.Anfrage.Klasse, bekannteKlassen, aufloesen);
            if (klasse is { IstUnbekannt: true })
            {
                return new Sammelentscheidungsergebnis.Abgewiesen(new Sammelaenderungsergebnis.KlasseUnbekannt(eintrag.Index));
            }

            var aenderungen = Feldvergleich.Vergleiche(stand!, labels.GetValueOrDefault(eintrag.Aufgabe) ?? keineLabels, eintrag.Geprueft, klasse?.Ziel);
            entschieden.Add(new Eintragsentscheidung(eintrag, stand!, aenderungen.SindLeer ? null : aenderungen));
        }

        return new Sammelentscheidungsergebnis.Entschieden(entschieden);
    }

    private static Sammelaenderungsergebnis Fehler(Schreibausgang ausgang, int eintrag) => ausgang switch
    {
        Schreibausgang.NichtGefunden => new Sammelaenderungsergebnis.EintragNichtGefunden(eintrag),
        Schreibausgang.OhneBearbeitungsrecht => new Sammelaenderungsergebnis.EintragOhneRecht(eintrag),
        Schreibausgang.Veraltet => new Sammelaenderungsergebnis.EintragVeraltet(eintrag),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Entscheiden eines Eintrags.")
    };

    // Ein unverändert mitgeschickter Schlüssel wird nicht geprüft (ADR-0048 Festlegung 3): binär gleich dem Schlüssel der gespeicherten Identität.
    private static async Task<Klassenpruefung?> BestimmeKlassenzielAsync(GesperrterAufgabenstand stand, SichtbarePlaetze plaetze, Feldwert? klasse,
        Dictionary<(string Schluessel, string Boards), int?> bekannte, Klassenaufloesung aufloesen)
    {
        if (klasse is null)
        {
            return null;
        }

        if (klasse.Wert is not string schluessel)
        {
            return new Klassenpruefung(new Klassenziel(null), false);
        }

        var bleibtGleich = string.Equals(schluessel, stand.Klassenschluessel, StringComparison.Ordinal);
        if (bleibtGleich)
        {
            return new Klassenpruefung(new Klassenziel(stand.KlasseId), false);
        }

        var boards = Enumerable.Range(0, plaetze.Platzanzahl).Select(stelle => plaetze[stelle].BoardId).ToArray();
        var schluesselDerBoards = (schluessel, string.Join(',', boards));
        if (!bekannte.TryGetValue(schluesselDerBoards, out var klasseId))
        {
            klasseId = await aufloesen(schluessel, boards);
            bekannte[schluesselDerBoards] = klasseId;
        }

        return new Klassenpruefung(new Klassenziel(klasseId), klasseId is null);
    }

    private sealed record Klassenpruefung(Klassenziel Ziel, bool IstUnbekannt);
}
