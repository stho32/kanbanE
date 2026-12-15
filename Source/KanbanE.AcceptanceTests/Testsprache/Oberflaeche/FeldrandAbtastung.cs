using KanbanE.AcceptanceTests.Testsprache.Anwendungsregister;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

internal static class FeldrandAbtastung
{
    private const string Board = AufgabeLesen.Brett;
    private const string Benutzer = "/#/benutzer";
    private const string Anwendungen = "/#/instanz/anwendungen";
    private const string GitRemotes = "/#/instanz/git-remotes";
    private const string GitRemoteAnlegen = "Git-Remote anlegen";
    private const string GitRemoteAendern = "Git-Remote ändern";
    private const string RemoteZuordnungen = "Anwendung: Remote-Zuordnungen";

    public static IReadOnlyDictionary<string, string[]> Quelldateien() => new Dictionary<string, string[]>
    {
        ["index.html"] = ["Anmeldung", "Einrichtung: Superadmin", "Einrichtung: Ablageordner", "Passwortpflicht", "Neue Aufgabe", "Personen", "Boardtitel", "Board duplizieren", GitRemoteAnlegen, GitRemoteAendern],
        ["anwendung-remotes.js"] = [RemoteZuordnungen],
        ["aufgabe-felder.js"] = ["Aufgabenfenster: Titel auf schwarzer Klasse", "Aufgabenfenster: Titel auf weißer Klasse", "Aufgabenfenster: Felder"],
        ["aufgabe-beschreibung.js"] = ["Aufgabenfenster: Beschreibung"],
        ["aufgabe-herkunft.js"] = ["Aufgabenfenster: Herkunft"],
        ["aufgabe-zustaendige.js"] = ["Aufgabenfenster: Zuständige"],
        ["aufgabe-kommentare.js"] = ["Aufgabenfenster: Kommentare"],
        ["aufgabe-teilaufgaben.js"] = ["Aufgabenfenster: Teilaufgaben", "Aufgabenfenster: Teilaufgabe bearbeiten"],
        ["board-klassen.js"] = ["Boardklassen"], // Farbwahl als Radio-Gruppe im Formular; die Ansicht öffnet das Formular der eigenen Liste.
        ["board-berichte.js"] = ["Boardberichte"], // Datumsfeld und Spaltenwahl der Berichtsbasis.
        ["board-anwendungen.js"] = ["Boardanwendungen"], // Nur Kreuzkästchen je registrierter Anwendung, kein Textfeld: die Ansicht misst den Fokusring der Kästchen.
        ["board-termine.js"] = ["Boardtermine"], // Name und Datum im Formular; Farbe, Linie und Stärke sind Radio-Gruppen; die Ansicht öffnet das Formular zum Anlegen.
        ["board-fever.js"] = ["Boardfever"], // Zahlenfelder, Auswahlen und Zieltermin der Fever-Einstellungen.
        ["spalten-einstellungen.js"] = ["Spalteneinstellungen"], // Zahl, Einzeiler, Auswahl der ersten Spalte; Farbe und Trenner sind Radio-Gruppe und Schalter.
        ["board-rechte.js"] = ["Boardrechte"], // Radio-Gruppe; die Ansicht misst zusätzlich Suche und Rechteauswahl.
        ["signale.js"] = ["Signal anlegen"] // Radio-Gruppe; der Dialog enthält außerdem die Textfelder aus index.html.
    };

    public static IEnumerable<Feldansicht> AlsSuperadmin()
    {
        yield return new("Passwort ändern", "/#/konto/passwort", "#passwort-bisheriges");
        yield return new("Personen", Benutzer, "#personen-suchfeld");
        yield return new("Person anlegen", Benutzer, "#personen-kuerzel", "#personen-neu");
        yield return new("Person mit Anmeldung anlegen", Benutzer, "#personen-passwort", "#personen-neu", "label:has([name=art][value=mit])");
        yield return new("Personenkürzel ändern", Benutzer, "#kuerzel-neu", "#personen-zeilen button[data-kuerzel=mi][data-aktion=kuerzel]");
        yield return new("Eigene API-Keys", "/#/konto/keys", "#keys-name", "#keys-neu");
        yield return new("Boardrechte", $"{Board}/rechte", "#rechte-suche");
        yield return new("Boardtitel", $"{Board}/allgemein", "#allgemein-titel");
        yield return new("Boardklassen", $"{Board}/klassen", "#bk-bezeichnung", "label.bk-quellenwahl:has(input[value=eigene])", "#bk-quelle-senden", "#bk-anlegen");
        yield return new("Boardberichte", $"{Board}/berichte", "#bb-datum", "#bb-spalte");
        yield return new("Boardanwendungen", $"{Board}/anwendungen", "#ba-liste input[type=checkbox]") { NurWahlfelder = true };
        yield return new("Boardtermine", $"{Board}/termine", "#bt-name", "#bt-anlegen");
        yield return new("Spalteneinstellungen", $"{Board}/spalten", "#spalten-liste > li:first-child input[id$=-wipGrenze]", "#spalten-liste > li:first-child input[id$=-notiz]");
        yield return new("Boardfever", $"{Board}/berichte", "#bf-puffer", "#bf-perzentil", "#bf-gelb-von", "#bf-zieltermin");
        yield return new("Benutzer anlegen", Benutzer, "#personen-anmeldename", "#personen-neu", "label:has([name=art][value=mit])");
        yield return new("Passwort neu setzen", Benutzer, "#benutzer-neues-passwort", "#personen-zeilen button[data-kuerzel=mi][data-aktion=passwort]");
        yield return new("Ablageordner", "/#/instanz/ablage", "#ablageordner-neuer-pfad", "#ablageordner-aendern-oeffnen");
        yield return new("Klasse anlegen", "/#/instanz/klassen", "#klasse-farbe", "#klasse-neu", "label:has(#klasse-eigen)");
        yield return new("Signale: schmale Navigation", "/#/instanz/signale", "#signale-bereich") { NurSchmal = true };
        yield return new("Signal anlegen", "/#/instanz/signale", "#signal-bezeichnung", "#signal-neu");
        yield return new("Anwendung anlegen", Anwendungen, "#anwendung-kuerzel", "#anwendung-neu");
        yield return new("Anwendungskürzel ändern", Anwendungen, "#kuerzel-neu", "button[aria-label='Kürzel ändern · kanbanD']");
        yield return new(GitRemoteAnlegen, GitRemotes, "#git-remote-kuerzel", "#git-remote-neu");
        yield return new(GitRemoteAendern, GitRemotes, "#git-remote-name",
            $"#git-remote-zeilen > li[data-kuerzel='{Remotepflege.Gitnas.Kuerzel}'] button[aria-label$=' ändern']");
        yield return new(RemoteZuordnungen, Anwendungen, "#anwendung-remotes-dialog [data-feld=pfad]",
            "#anwendung-zeilen > li[data-kuerzel=kd] button[aria-label^='Remotes · ']", "#anwendung-remotes-hinzu");
        yield return new("Board anlegen", Board, "#board-titel", "#board-umschalter", "#board-neu");
        yield return new("Board duplizieren", Board, "#board-kopie-titel", "#board-umschalter", "#board-duplizieren");
        yield return new("Info-Bereich", Board, "#info-feld", "#info-knopf", "#info-bearbeiten");
    }

    public static IEnumerable<Feldansicht> AlsMitarbeiterin(Guid aufgabe, Guid zweiteAufgabe)
    {
        var fenster = AufgabeLesen.Fensteradresse(aufgabe);
        yield return new("Board-Umschalter", Board, "#board-suche", "#board-umschalter");
        yield return new("Neue Aufgabe", Board, "#aufgabe-titel", "#aufgabe-neu-knopf");
        yield return Titelansicht("schwarzer Klasse", fenster);
        yield return Titelansicht("weißer Klasse", AufgabeLesen.Fensteradresse(zweiteAufgabe));
        yield return new("Aufgabenfenster: Felder", fenster, "#aufgabe-felder-faelligfeld", "#aufgabe-felder-labelswahl", "#aufgabe-felder-faelligwahl");
        yield return new("Aufgabenfenster: Beschreibung", fenster, "#aufgabe-beschreibung-feld", "button[aria-label='Beschreibung bearbeiten']");
        yield return new("Aufgabenfenster: Herkunft", fenster, "#aufgabe-herkunft-auswahl", "button:has-text('Herkunft hinzufügen')");
        yield return new("Aufgabenfenster: Zuständige", fenster, "#zst-feld");
        yield return new("Aufgabenfenster: Kommentare", fenster, "#aufgabe-kommentare-feld");
        yield return new("Aufgabenfenster: Teilaufgaben", fenster, "#aufgabe-teilaufgaben-eingabe");
        yield return new("Aufgabenfenster: Teilaufgabe bearbeiten", fenster, ".teilaufgaben-editor input", ".teilaufgaben-stift");
    }

    private static Feldansicht Titelansicht(string klassengrund, string fenster) =>
        new($"Aufgabenfenster: Titel auf {klassengrund}", fenster, "#aufgabe-felder-titelfeld", "button[aria-label='Titel bearbeiten']");
}
