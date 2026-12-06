using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

internal static class FeldrandAbtastung
{
    private const string Board = AufgabeLesen.Brett;
    private const string Benutzer = "/#/instanz/benutzer";

    public static IReadOnlyDictionary<string, string[]> Quelldateien() => new Dictionary<string, string[]>
    {
        ["index.html"] = ["Anmeldung", "Einrichtung: Superadmin", "Einrichtung: Ablageordner", "Passwortpflicht", "Neue Aufgabe", "Personen"],
        ["aufgabe-felder.js"] = ["Aufgabenfenster: Titel auf schwarzer Klasse", "Aufgabenfenster: Titel auf weißer Klasse", "Aufgabenfenster: Felder"],
        ["aufgabe-beschreibung.js"] = ["Aufgabenfenster: Beschreibung"],
        ["aufgabe-herkunft.js"] = ["Aufgabenfenster: Herkunft"],
        ["aufgabe-kommentare.js"] = ["Aufgabenfenster: Kommentare"],
        ["aufgabe-teilaufgaben.js"] = ["Aufgabenfenster: Teilaufgaben", "Aufgabenfenster: Teilaufgabe bearbeiten"],
        ["board-rechte.js"] = ["Boardrechte"], // Radio-Gruppe; die Ansicht misst zusätzlich Suche und Rechteauswahl.
        ["signale.js"] = ["Signal anlegen"] // Radio-Gruppe; der Dialog enthält außerdem die Textfelder aus index.html.
    };

    public static IEnumerable<Feldansicht> AlsSuperadmin()
    {
        yield return new("Passwort ändern", "/#/konto/passwort", "#passwort-bisheriges");
        yield return new("Personen", "/#/personen", "#personen-suchfeld");
        yield return new("Person anlegen", "/#/personen", "#personen-kuerzel", "#personen-neu");
        yield return new("Person mit Anmeldung anlegen", "/#/personen", "#personen-passwort", "#personen-neu", "label:has([name=art][value=mit])");
        yield return new("Personenkürzel ändern", "/#/personen", "#kuerzel-neu", "#personen-zeilen button[data-kuerzel=mi][data-aktion=kuerzel]");
        yield return new("Eigene API-Keys", "/#/konto/keys", "#keys-name", "#keys-neu");
        yield return new("Boardrechte", $"{Board}/rechte", "#rechte-suche");
        yield return new("Benutzer", Benutzer, "#benutzer-suchfeld");
        yield return new("Benutzer anlegen", Benutzer, "#benutzer-anmeldename", "#benutzer-neu");
        yield return new("Passwort neu setzen", Benutzer, "#benutzer-neues-passwort", "[data-kuerzel=mi] button[data-aktion=passwort]");
        yield return new("Benutzerkürzel ändern", Benutzer, "#kuerzel-neu", "[data-kuerzel=mi] button[data-aktion=kuerzel]");
        yield return new("Ablageordner", "/#/instanz/ablage", "#ablageordner-neuer-pfad", "#ablageordner-aendern-oeffnen");
        yield return new("Klasse anlegen", "/#/instanz/klassen", "#klasse-farbe", "#klasse-neu", "label:has(#klasse-eigen)");
        yield return new("Signale: schmale Navigation", "/#/instanz/signale", "#signale-bereich") { NurSchmal = true };
        yield return new("Signal anlegen", "/#/instanz/signale", "#signal-bezeichnung", "#signal-neu");
        yield return new("Anwendung anlegen", "/#/instanz/anwendungen", "#anwendung-kuerzel", "#anwendung-neu");
        yield return new("Anwendungskürzel ändern", "/#/instanz/anwendungen", "#kuerzel-neu", "button[aria-label='Kürzel ändern · kanbanD']");
        yield return new("Board anlegen", Board, "#board-titel", "#board-umschalter", "#board-neu");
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
        yield return new("Aufgabenfenster: Kommentare", fenster, "#aufgabe-kommentare-feld");
        yield return new("Aufgabenfenster: Teilaufgaben", fenster, "#aufgabe-teilaufgaben-eingabe");
        yield return new("Aufgabenfenster: Teilaufgabe bearbeiten", fenster, ".teilaufgaben-editor input", ".teilaufgaben-stift");
    }

    private static Feldansicht Titelansicht(string klassengrund, string fenster) =>
        new($"Aufgabenfenster: Titel auf {klassengrund}", fenster, "#aufgabe-felder-titelfeld", "button[aria-label='Titel bearbeiten']");
}
