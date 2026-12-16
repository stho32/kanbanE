using System.Globalization;
using System.Text.Json;

namespace KanbanE.BL.Ereignisse;

/// <summary>
/// Der Rahmen einer Meldung im Ereignisstrom: ein Weckruf mit Kennungen, nie ein Inhalt (Angriffsmatrix I0070 R1–R3).
/// Die Felderliste je Art steht an genau einer Stelle; aus ihr entsteht auch die Beschreibung des Wegs.
/// </summary>
public static class Strommeldung
{
    private const string Aufgabe = "aufgabe";
    private const string Spalte = "spalte";
    private const string VonSpalte = "vonSpalte";
    private const string Zahl = "zahl";
    private static readonly string[] Grundfelder = ["id", "art", "board", "zeit"];

    // Zusätzliche Felder je Art, in der Reihenfolge des Rahmens; die Arten ohne Eintrag tragen nur die Grundfelder.
    private static readonly Dictionary<string, string[]> ZusatzfelderJeArt = new()
    {
        ["aufgabe.bewegt"] = [Aufgabe, Spalte, VonSpalte],
        ["aufgabe.umgeordnet"] = [Aufgabe, Spalte, VonSpalte],
        ["aufgabe.angelegt"] = [Aufgabe, Spalte],
        ["aufgabe.geaendert"] = [Aufgabe],
        ["aufgaben.geaendert"] = [Zahl],
        ["aufgaben.angelegt"] = [Zahl],
        ["aufgabe.kommentiert"] = [Aufgabe],
        ["aufgabe.fortschritt"] = [Aufgabe],
        ["info.geaendert"] = [],
        ["board.angelegt"] = [],
        ["board.umbenannt"] = [],
        [EreignisRepository.BoardArchiviert] = [],
        [EreignisRepository.BoardGeloescht] = [],
        [EreignisRepository.BoardPlatzEntfernt] = [],
        ["board.dupliziert"] = [],
        [EreignisRepository.SpalteAngelegt] = [Spalte],
        [EreignisRepository.SpalteUmbenannt] = [Spalte],
        [EreignisRepository.SpalteGeordnet] = [Spalte],
        [EreignisRepository.SpalteEntfernt] = [Spalte],
        [EreignisRepository.SpalteEingestellt] = [Spalte],
        [EreignisRepository.KlassenQuelleGesetzt] = [],
        [EreignisRepository.KlasseAngelegt] = [],
        [EreignisRepository.KlasseGeaendert] = [],
        [EreignisRepository.KlasseEntfernt] = [],
        [EreignisRepository.BerichtsbasisGeaendert] = [],
        [EreignisRepository.TerminGesetzt] = [],
        [EreignisRepository.TerminGeaendert] = [],
        [EreignisRepository.TerminEntfernt] = [],
        [EreignisRepository.FeverGeaendert] = [],
        [EreignisRepository.AnwendungGebunden] = [],
        [EreignisRepository.AnwendungGeloest] = [],
        [EreignisRepository.TranskripteGeaendert] = [],
        ["recht.gewaehrt"] = [],
        ["recht.geaendert"] = [],
        ["recht.entzogen"] = []
    };

    /// <summary>Alle Schlüssel, die der Rahmen der Art höchstens trägt; <c>null</c>, wenn die Art nicht im Strom vorkommt.</summary>
    public static IReadOnlyList<string>? Felder(string art) =>
        ZusatzfelderJeArt.TryGetValue(art, out var zusatz) ? [.. Grundfelder, .. zusatz] : null;

    internal static IEnumerable<string> Arten => ZusatzfelderJeArt.Keys;

    public static string Beschreibung()
    {
        var mitKennungen = ZusatzfelderJeArt.Where(eintrag => eintrag.Value.Length > 0)
            .Select(eintrag => $"{eintrag.Key}: {string.Join(", ", eintrag.Value)}");
        var ohneZusatz = ZusatzfelderJeArt.Where(eintrag => eintrag.Value.Length == 0).Select(eintrag => eintrag.Key);
        return "Liest Weckrufe für ein sichtbares Board als Ereignisstrom (text/event-stream); jede Meldung nennt Art, Nummer und Zeit, "
            + $"dazu je Art nur Kennungen ({string.Join("; ", mitKennungen)}), nie Titel oder andere Inhalte; fehlt ein Wert, fällt das Feld weg. "
            + $"Ohne Zusatzfelder: {string.Join(", ", ohneZusatz)}.";
    }

    public static string? Bilde(GeschriebenesEreignis ereignis, string slug)
    {
        if (!ZusatzfelderJeArt.TryGetValue(ereignis.Art, out var zusatz))
        {
            return null;
        }

        var daten = new Dictionary<string, object>
        {
            ["id"] = ereignis.Nr, ["art"] = ereignis.Art, ["board"] = slug, ["zeit"] = ereignis.Schreibzeit
        };
        foreach (var feld in zusatz)
        {
            var wert = WertVon(feld, ereignis);
            if (wert is not null)
            {
                daten[feld] = wert;
            }
        }

        var json = JsonSerializer.Serialize(daten);
        return string.Create(CultureInfo.InvariantCulture, $"id: {ereignis.Nr}\nevent: {ereignis.Art}\ndata: {json}\n\n");
    }

    private static object? WertVon(string feld, GeschriebenesEreignis ereignis) => feld switch
    {
        Aufgabe => ereignis.AufgabeId is { } kennung && kennung != Guid.Empty ? kennung.ToString("D") : null,
        Spalte => Spaltenzahl(ereignis.SpalteId),
        VonSpalte => Spaltenzahl(ereignis.VonSpalteId),
        Zahl => ereignis.Zahl,
        _ => null
    };

    private static object? Spaltenzahl(int? spalte) => spalte is > 0 ? spalte.Value : null;
}
