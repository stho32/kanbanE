using KanbanE.BL.Boards.Termine;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Personen;
using KanbanE.BL.Signale;

namespace KanbanE.BL.Tests.Wege;

// Die eine Tabelle der Pfadwertregeln (A00130, R00119): Regeln × Kandidaten im Einheitstest, Zeilen je Pfadparameter im Routentest der
// Akzeptanztests. Die Datei ist in beide Testprojekte eingebunden (<Compile Link>), damit es nur eine Quelle gibt.
internal sealed record Pfadwertregel(string Name, Func<string, bool> NimmtAn, string GueltigerWert);

// Eine Zeile je Stelle im Weg: der Wegteil bis einschließlich `{parameter}` (ohne Einschränkung wie `:int`) und die Regel, die den Wert prüft.
internal sealed record Pfadparameterzeile(string Wegteil, string Regelname);

internal static class Pfadwertregeln
{
    public static readonly string[] Kandidaten = [".", "..", "...", "%2e", ".a", "a.", "a.b"];

    // Dieselben Formen in Großschreibung: die Regeln mit Großbuchstaben (Präfix, Zielkürzel) nähmen sonst nur an, was die Kleinschreibung der
    // ersten Kandidaten schon abweist, und ein gelockerter Präfix mit Punkt bliebe unbemerkt (Mutationsprobe B1224).
    public static readonly string[] GrossKandidaten = ["A.", ".A", "A.B"];

    private const string GueltigeGuid = "5b2f1c9e-8d3a-4f6b-9a1e-2c7d4e8f0a13";

    public static readonly IReadOnlyList<Pfadwertregel> Alle =
    [
        new("Board-Slug", wert => Boardslug.KannEinSlugSein(wert), "entwicklung"),
        new("Personenkürzel", wert => Kuerzelregel.IstGueltig(wert), "mi"),
        new("Zielkürzel (Benutzer)", wert => Zielkuerzel.Aus(wert) is not null, "MI"),
        new("Anwendungskürzel", wert => Anwendungskuerzel.Pruefe(wert) is null, "kd"),
        new("Remotekürzel", wert => Remotekuerzel.Pruefe(wert) is null, "gh"),
        new("Nummernkreis-Präfix", wert => Nummernkreispraefix.IstGueltig(wert), "KE"),
        new("Signalschlüssel", wert => Signalschluessel.Pruefe(wert) is null, "fertig"),
        new("Klassenschlüssel", wert => Klassenschluessel.Pruefe(wert) is null, "fehler"),
        new("Herkunftselement", wert => Aufgabenherkunftspruefung.Pruefe(wert) is not null, "kd:4711"),
        // Eine Kennungsregel für alle Guid-Wege: jede Lesart im Projekt (Aufgabe, Teilaufgabe, API-Key) muss gleich urteilen.
        new("Guid-Id", NimmtEineGuidAn, GueltigeGuid),
        new("Zahl-Id", wert => Spaltennummer.Lies(wert) is not null, "1"),
        new("Termin-Id", wert => Terminnummer.Lies(wert) is not null, "1"),
        // Die Adresse einer Aufgabe über ihren Nummernkreis (ADR-0097 Entscheidung 4): Kreis und Nummer prüft eine Regel (`Nummernadresse`), hier je Stelle mit dem
        // gültigen Wert der anderen, damit nur die geprüfte Stelle entscheidet.
        new("Aufgabenkreis", wert => Nummernadresse.Aus(wert, "1") is not null, "entwicklung"),
        new("Aufgabennummer", wert => Nummernadresse.Aus("entwicklung", wert) is not null, "1")
    ];

    public static readonly IReadOnlyList<Pfadparameterzeile> Zeilen =
    [
        new("/api/boards/{slug}", "Board-Slug"),
        new("/api/boards/{slug}/spalten/{id}", "Zahl-Id"),
        new("/api/boards/{slug}/rechte/{kuerzel}", "Personenkürzel"),
        new("/api/boards/{slug}/klassen/{schluessel}", "Klassenschlüssel"),
        new("/api/boards/{slug}/termine/{id}", "Termin-Id"),
        new("/api/boards/{slug}/anwendungen/{kuerzel}", "Anwendungskürzel"),
        new("/api/aufgaben/{guid}", "Guid-Id"),
        new("/api/aufgaben/{kreis}", "Aufgabenkreis"),
        new("/api/aufgaben/{kreis}/{nummer}", "Aufgabennummer"),
        new("/api/aufgaben/{guid}/herkunft/{element}", "Herkunftselement"),
        new("/api/aufgaben/{guid}/signale/{schluessel}", "Signalschlüssel"),
        new("/api/aufgaben/{guid}/zustaendige/{kuerzel}", "Personenkürzel"),
        new("/api/aufgaben/{guid}/teilaufgaben/{id}", "Guid-Id"),
        // Abhängigkeitsendpunkt: beide Seiten lesen `Aufgabenkennung.Aus` (nur Guid, keine Nummer), also dieselbe Guid-Regel.
        new("/api/aufgaben/{guid}/braucht/{vorgaenger}", "Guid-Id"),
        new("/api/aufgaben/{guid}/verwandt/{andere}", "Guid-Id"),
        new("/api/personen/{kuerzel}", "Personenkürzel"),
        new("/api/benutzer/{kuerzel}", "Zielkürzel (Benutzer)"),
        new("/api/anwendungen/{kuerzel}", "Anwendungskürzel"),
        new("/api/git-remotes/{kuerzel}", "Remotekürzel"),
        new("/api/nummernkreise/{praefix}", "Nummernkreis-Präfix"),
        new("/api/signale/{schluessel}", "Signalschlüssel"),
        new("/api/klassen/{schluessel}", "Klassenschlüssel"),
        new("/api/wer/keys/{id}", "Guid-Id")
    ];

    public static Pfadwertregel Regel(string name) => Alle.Single(regel => regel.Name == name);

    private static bool NimmtEineGuidAn(string wert)
    {
        var lesarten = new[]
        {
            Aufgabenkennung.Aus(wert) is not null,
            Teilaufgabenkennung.Aus(wert) is not null,
            Guid.TryParseExact(wert, "D", out _)
        };
        return lesarten.All(nimmtAn => nimmtAn);
    }
}
