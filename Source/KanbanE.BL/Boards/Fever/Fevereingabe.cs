using System.Text.Json;

namespace KanbanE.BL.Boards.Fever;

// Der Körper von `PATCH …/fever` als geschlossene Menge: eine Änderung oder die erste Abweisung (ADR-0086 Entscheidungen 3 und 5, Angriffsmatrix I0081 B, D).
// Form des Körpers (kein Objekt, leer, unbekanntes oder doppeltes Feld, an jeder Stelle) ist `anfrage.ungueltig`; ein bekanntes Feld mit falschem Typ oder Wert ist das Fehlerwort des Feldes,
// der erste Fehler in fester Reihenfolge Puffer, Perzentil, Wochentage, Zonen, Auflösung, Zieltermin. Nichts im Fehler nennt den Körper (kein Echo von Namen oder Werten).
// Alles hängt nur vom Text des Körpers ab und läuft vor jeder Abfrage und vor der Sperre.
public abstract record Fevereingabe
{
    public const string FormUngueltig = "anfrage.ungueltig";
    public const string PufferUngueltig = "fever.puffer-ungueltig";
    public const string PerzentilUngueltig = "fever.perzentil-ungueltig";
    public const string WochentageUngueltig = "fever.wochentage-ungueltig";
    public const string ZonenUngueltig = "fever.zonen-ungueltig";
    public const string AufloesungUngueltig = "fever.aufloesung-ungueltig";
    public const string ZielterminUngueltig = "fever.zieltermin-ungueltig";

    private Fevereingabe() { }

    public sealed record Aenderung(Feveraenderung Wert) : Fevereingabe;
    public sealed record Abgewiesen(string Fehlercode) : Fevereingabe;

    public static Fevereingabe Lies(JsonElement koerper)
    {
        var felder = LiesFelder(koerper);
        if (felder is null)
        {
            return new Abgewiesen(FormUngueltig);
        }

        var puffer = Lies(felder, Feverfelder.Puffer, Feverpuffer.Pruefe);
        var perzentil = Lies(felder, Feverfelder.Perzentil, Feverperzentil.Pruefe);
        var wochentage = Lies(felder, Feverfelder.Wochentage, Feverwochentage.Pruefe);
        var gelb = Lies(felder, Feverfelder.Gelb, Feverzone.Pruefe);
        var rot = Lies(felder, Feverfelder.Rot, Feverzone.Pruefe);
        var aufloesung = Lies(felder, Feverfelder.Aufloesung, Feveraufloesung.Pruefe);
        var zieltermin = Lies(felder, Feverfelder.Zieltermin, Fevertermin.Pruefe);

        (bool Ungueltig, string Code)[] pruefung =
        [
            (puffer.Ungueltig, PufferUngueltig), (perzentil.Ungueltig, PerzentilUngueltig), (wochentage.Ungueltig, WochentageUngueltig),
            (gelb.Ungueltig || rot.Ungueltig, ZonenUngueltig), (aufloesung.Ungueltig, AufloesungUngueltig), (zieltermin.Ungueltig, ZielterminUngueltig)
        ];
        foreach (var (istUngueltig, code) in pruefung)
        {
            if (istUngueltig)
            {
                return new Abgewiesen(code);
            }
        }

        return new Aenderung(new Feveraenderung(puffer.Angabe, perzentil.Angabe, wochentage.Angabe, gelb.Angabe, rot.Angabe, aufloesung.Angabe, zieltermin.Angabe));
    }

    // null heißt: die Form des Körpers ist ungültig. Gelesen wird mit einem Durchlauf, der doppelte Schlüssel an jeder Stelle sieht (TryGetProperty sähe nur einen).
    private static Dictionary<string, JsonElement>? LiesFelder(JsonElement koerper)
    {
        var istObjekt = koerper.ValueKind == JsonValueKind.Object;
        if (!istObjekt || HatDoppelteSchluessel(koerper))
        {
            return null;
        }

        var felder = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var eigenschaft in koerper.EnumerateObject())
        {
            var istBekannt = Feverfelder.Alle.Contains(eigenschaft.Name);
            if (!istBekannt)
            {
                return null;
            }

            felder[eigenschaft.Name] = eigenschaft.Value;
        }

        var nenntKeinFeld = felder.Count == 0;
        if (nenntKeinFeld)
        {
            return null;
        }

        return felder;
    }

    private static bool HatDoppelteSchluessel(JsonElement wert)
    {
        if (wert.ValueKind == JsonValueKind.Array)
        {
            return wert.EnumerateArray().Any(HatDoppelteSchluessel);
        }

        if (wert.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var namen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var eigenschaft in wert.EnumerateObject())
        {
            var istDoppelt = !namen.Add(eigenschaft.Name) || HatDoppelteSchluessel(eigenschaft.Value);
            if (istDoppelt)
            {
                return true;
            }
        }

        return false;
    }

    private static Gelesen<T> Lies<T>(Dictionary<string, JsonElement> felder, string name, Func<JsonElement, T?> pruefe) where T : struct
    {
        var istGenannt = felder.TryGetValue(name, out var wert);
        if (!istGenannt)
        {
            return new Gelesen<T>(default, false);
        }

        if (wert.ValueKind == JsonValueKind.Null)
        {
            return new Gelesen<T>(Feverangabe<T>.Zuruecksetzen, false);
        }

        var gepruefter = pruefe(wert);
        if (gepruefter is null)
        {
            return new Gelesen<T>(default, true);
        }

        return new Gelesen<T>(Feverangabe<T>.Setze(gepruefter.Value), false);
    }

    private readonly record struct Gelesen<T>(Feverangabe<T> Angabe, bool Ungueltig) where T : struct;
}
