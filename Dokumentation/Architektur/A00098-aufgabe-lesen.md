---
id: A00098
name: Aufgabe lesen
code: KanbanE.BL/Aufgaben/Lesen
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Lesen/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00015
  - A00088
  - A00100
  - A00179
domaene: []
---

# Aufgabe lesen

## Verantwortung

Der Baustein liefert einer berechtigten Person das ganze Bild einer Aufgabe in einer Antwort.

## Schnittstellen

- eingehend: `AufgabeLesen.AusfuehrenAsync(AngemeldeterBenutzer, guid, ct)` → `Gelesen(Aufgabenbild) | NichtGefunden` aus `GET /api/aufgaben/{guid}` (dünner Adapter in `KanbanE.Web/Aufgaben/`, `400 aufgabe.ungueltig` für eine Nicht-GUID schon an der Tür)
- Soll (I0035, ADR-0097): zweite Eingabe `Kreis` und `Nummer` aus `GET /api/aufgaben/{kreis}/{nummer}` (Kreis wie die Anzeige ihn nennt, Nummer Ziffern ohne führende Null); die GUID kommt im selben Lauf aus `UX_Aufgabe_Nummer`, Antwort ist dasselbe Aufgabenbild; unbekannt, falscher Kreis und nicht sichtbar antworten gleich (`404 aufgabe.nicht-gefunden`), Wirkung `aufgabe`, `.AuchMitKey()`
- ausgehend: Lese-Repository im Topic über [A00005 Datenzugriff](A00005-datenzugriff.md): `Aufgabe`, `AufgabeBeschreibung`, `AufgabeLabel`, `AufgabeZustaendige`, `Klasse`, `Platz` mit Spalte und Board; ein Lauf mit fester Zahl von Abfragen, unabhängig von der Zahl der Boards und Labels
- ausgehend: Sichtbarkeit über [A00015 Rechte](A00015-rechte.md) — sichtbar, wenn der Benutzer mindestens ein Board der Aufgabe sieht oder Superadmin ist; die Antwort nennt nur sichtbare Boards
- Soll (I0106): `zustaendige: [{kuerzel, name, stillgelegt}]` — `stillgelegt` (Wahrheitswert) kommt mit I0106 dazu, damit das Fenster eine stillgelegte Zuständige als solche zeigt und weiter entfernbar macht; additiv, bestehende Leser ignorieren es; kein weiterer Personenwert (Art, Anmeldung) in dieser Antwort
- Soll (ADR-0067, Fortschritt): `fortschritt: null | {prozent, kurzstatus, gesetztAm, von: {kuerzel, name}}` — ein `LEFT JOIN` auf `dbo.AufgabeFortschritt` ([A00114](A00114-aufgabe-fortschritt.md)); additiv, die Version der Aufgabe ändert sich durch den Fortschritt nie
- Soll (ADR-0092, Commit-Verweise): `commits: [{anwendung, hash}]` nach `Nr` (Aufnahmereihenfolge) mit dem heutigen Kürzel über `JOIN dbo.Anwendung` ([A00147](A00147-aufgabe-commit-verweise.md)); eine Abfrage mit fester Zahl, eigener Lesewert `Commiteintrag(Kuerzel, Hash)` ohne Abhängigkeit zur Schreibkomponente; additiv
- Soll (ADR-0099, Reservierung): `reservierung: null | {person: {kuerzel, name}, instanz, beginn, laeuftAb}` — ein `LEFT JOIN` auf `dbo.AufgabeReservierung` im Kopf-Lesen, ohne zusätzlichen Datenbankaufruf; eine abgelaufene Zeile (24 h) ergibt `null`, byte-gleich zu nie reserviert; `AufgabeLesen` bekommt dafür `TimeProvider`; additiv, die Version ändert sich durch die Reservierung nie ([A00154](A00154-aufgabe-reservierung.md))
- Soll (ADR-0120, Abhängigkeiten): `abhaengigkeiten: {braucht: [{aufgabe, kreis, nummer, titel, wartet}], gebrauchtVon: […], verwandt: […]}` — nur Gegenstücke, die der Leser sehen darf (Ausgabe sonst byte-gleich zu einer Welt ohne die Kante); eine Anweisung über `Abhaengigkeitensicht` ([A00179](A00179-aufgabe-abhaengigkeiten.md)), `wartet` abgeleitet aus Platzstand und Erledigt-Spalte; additiv, die Version ändert sich durch Abhängigkeiten nie
- ausgehend: `ansichten` als Rechenregel im Interactor (immer `inhalt`, `zeiten`, `details`, `verlauf`; `kosten`, `commits`, `laeufe` erst mit ihren Daten und ihren Karten; ab ADR-0092 nimmt `Ansichtenliste.Rechne` einen Befund `{hatKosten, hatCommits, hatLaeufe}`, Reihenfolge Inhalt, Zeiten, Details, Kosten, Commits, Läufe, Verlauf; das Menü zeigt höchstens diese Liste und nur Namen mit angemeldetem Modul, B0547)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00015 Rechte](A00015-rechte.md), [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md) (Identität `Klasse`), [A00052 Personen](A00052-personen.md)

## Entscheidungen

- [ADR-0048: Aufgabenfenster](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Entscheidungen 2, 8)
- [ADR-0054: Zyklenfreiheit in allen Topics](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md) — Akzeptiert, 2026-12-03 (Entscheidung 1B: eigener Lesewert `Herkunftseintrag`, keine Abhängigkeit zu `Aufgabenherkunft`)
- [ADR-0092: Commit-Verweise hinterlegen](../ADRs/0092-commit-verweise-hinterlegen-eigene-tabelle-je-aufgabe-mit-anwendungs-id-und-hash-ein-sammelweg-alles-oder-nichts-praefix-gilt-als-doppelt-ohne-versionssprung-mit-historienzeile-und-meldung.md) — Akzeptiert, 2026-12-13 (Festlegung 9: `commits` und `ansichten`)

## Offene Fragen

- Aufgabe ohne Board: wer sieht sie? Entscheidet die Karte, die sie anlegt (I0098) bzw. die Aufgabenliste (I0128); bis dahin gibt es keine.
- Entschieden mit I0128 (ADR-0123, Nachtrag 2026-12-16): „ohne Board“ heißt „auf keinem nicht gelöschten Board“; sehen und bearbeiten dürfen Anleger und Superadmin, alle anderen 404. `SichtbarePlaetze.IstVerwaist` und `PlatzRepository.LiesVerwaisteAufgabe` folgen der Regel beim Bau (A00151).

## Notizen / Quellen

Form der Antwort: ADR-0048, Festlegung 2. Nicht sichtbar und unbekannt antworten byte-gleich `404 aufgabe.nicht-gefunden`; `Cache-Control: no-store`. Zeitpunkte mit Versatz zur UTC (Leitplanke 5), Fälligkeit als Datum `JJJJ-MM-TT`.

Erster Test (Integration gegen SQL Server, Uhr gestellt): Aufgabe #1 auf „Entwicklung“ (`mi` bearbeiten) und „Personal“ (`mi` ohne Recht) mit Beschreibung, Klasse `bug`, Labels `ui`, `team:web` → `Gelesen` mit genau einem Board „Entwicklung“, Version 1, `ansichten` in der Reihenfolge inhalt, zeiten, details, verlauf; `jb` ohne Recht und eine unbekannte GUID → `NichtGefunden`; Superadmin → beide Boards; Zähler der Abfragen gleich für 1 und 20 Boards. Ersetzte Provider: keine (Uhr nur für die Testdaten).

Herkunft der Aufgabe: eigener Lesewert `Herkunftseintrag(Kuerzel, Verweis)` mit dem heutigen Kürzel der Anwendung; die geprüfte Eingabe `Aufgabenherkunftsangabe` gehört der Schreibkomponente `Aufgabenherkunft`, die von hier liest, nie umgekehrt (ADR-0054, R6).

Betrieb: keine Konfiguration; Fehlerpfad Datenbank → 500 mit Protokollzeile ohne Titel und Text (Aufgabe-Id, Ergebnis).
