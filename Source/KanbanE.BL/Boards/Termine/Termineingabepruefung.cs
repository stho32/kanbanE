using System.Globalization;
using System.Text;
using KanbanE.BL.Farben;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Boards.Termine;

// Die eine Regel für die Werte eines Termins (ADR-0084 Entscheidung 1, Angriffsmatrix I0079 D1–D14), geprüft in fester Folge Name → Datum → Farbe → Linie → Stärke (die Version
// folgt als Letztes beim Ändern). Der Name ist ein Einzeiler nach ADR-0052 (NFC, getrimmt, 1–100 Codepunkte); das Datum ein Kalendertag in strengem `yyyy-MM-dd` ohne Kultur und
// ohne Zone; Farbe, Linie und Stärke sind feste Wörter, genau (ordinal) verglichen und nie umgeschrieben.
public static class Termineingabepruefung
{
    internal const int HoechsteNamenslaenge = 100;
    internal static readonly DateOnly FruehestesDatum = new(2000, 1, 1);
    internal static readonly DateOnly SpaetestesDatum = new(2100, 12, 31);
    private static readonly string[] Linien = ["durchgezogen", "gestrichelt", "gepunktet"];
    private static readonly string[] Staerken = ["duenn", "mittel", "dick"];

    public static Termineingabeergebnis Pruefe(string? name, string? datum, string? farbe, string? linie, string? staerke)
    {
        if (name is null || datum is null || farbe is null || linie is null || staerke is null)
        {
            return new Termineingabeergebnis.Fehlt();
        }

        var namensfehler = PruefeName(name, out var speicherform);
        if (namensfehler is not null)
        {
            return new Termineingabeergebnis.Abgewiesen(namensfehler);
        }

        var istDatumUngueltig = !IstGueltigesDatum(datum);
        if (istDatumUngueltig)
        {
            return new Termineingabeergebnis.Abgewiesen("termin.datum-ungueltig");
        }

        if (!Farbpalette.Enthaelt(farbe))
        {
            return new Termineingabeergebnis.Abgewiesen("termin.farbe-ungueltig");
        }

        if (!Linien.Contains(linie, StringComparer.Ordinal))
        {
            return new Termineingabeergebnis.Abgewiesen("termin.linie-ungueltig");
        }

        if (!Staerken.Contains(staerke, StringComparer.Ordinal))
        {
            return new Termineingabeergebnis.Abgewiesen("termin.staerke-ungueltig");
        }

        return new Termineingabeergebnis.Gueltig(new Termineingabe(speicherform!, datum, farbe, linie, staerke));
    }

    // null heißt gültig; der Zähler ist eine ganze Zahl ab 1 und läuft nie über die int-Grenze.
    public static string? PruefeVersion(long version)
    {
        var istImBereich = version is >= 1 and <= int.MaxValue;
        return istImBereich ? null : "termin.version-ungueltig";
    }

    // Die Gleichheit der Namen je Board: NFC, getrimmt, ohne Beachtung der Groß-/Kleinschreibung, immer in C# (nie über die Kollation der Datenbank) — „ß“ und „SS“ bleiben verschieden.
    public static bool SindNamenGleich(string links, string rechts) =>
        string.Equals(Vergleichsform(links), Vergleichsform(rechts), StringComparison.OrdinalIgnoreCase);

    private static string Vergleichsform(string name) => name.Normalize(NormalizationForm.FormC).Trim();

    // „leer“ und „ungültig“ sind verschiedene Wörter: ohne sichtbares Zeichen (nur Leerzeichen und Formatzeichen) ist der Name leer; Steuer-, Richtungs- und Füllzeichen
    // (U+3164, U+2800 …) sind in jedem einzeiligen Feld ungültig (R00081 K3, Pflichtfeldprobe der Beschreibung).
    private static string? PruefeName(string roh, out string? speicherform)
    {
        speicherform = null;
        var hatNichtsSichtbares = roh.EnumerateRunes().All(Zeichenklasse.IstLeerraumOderFormat);
        if (hatNichtsSichtbares)
        {
            return "termin.name-leer";
        }

        speicherform = Einzeiler.Pruefe(roh);
        var hatNichtzeichen = roh.EnumerateRunes().Any(IstNichtzeichen);
        if (speicherform is null || hatNichtzeichen)
        {
            return "termin.name-ungueltig";
        }

        var istZuLang = Einzeiler.IstLaenger(speicherform, HoechsteNamenslaenge);
        return istZuLang ? "termin.name-zu-lang" : null;
    }

    // Unicode-Nichtzeichen (U+FDD0–U+FDEF und U+xFFFE/U+xFFFF) gehören in keinen Namen (Angriffsmatrix I0079 D4), auch wenn der Einzeiler sie durchlässt.
    private static bool IstNichtzeichen(Rune zeichen) => zeichen.Value is >= 0xFDD0 and <= 0xFDEF || (zeichen.Value & 0xFFFE) == 0xFFFE;

    private static bool IstGueltigesDatum(string datum)
    {
        var hatFesteLaenge = datum.Length == 10;
        if (!hatFesteLaenge)
        {
            return false;
        }

        var hatNurAsciiZiffernUndStriche = datum[4] == '-' && datum[7] == '-' && IstZiffern(datum, 0, 4)
            && IstZiffern(datum, 5, 2) && IstZiffern(datum, 8, 2);
        if (!hatNurAsciiZiffernUndStriche)
        {
            return false;
        }

        var istKalendertag = DateOnly.TryParseExact(datum, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tag);
        return istKalendertag && tag >= FruehestesDatum && tag <= SpaetestesDatum;
    }

    private static bool IstZiffern(string text, int ab, int anzahl) => text.AsSpan(ab, anzahl).IndexOfAnyExceptInRange('0', '9') < 0;
}
