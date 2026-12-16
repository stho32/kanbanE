---
id: A00159
name: Schnelleingabe
code: KanbanE.BL/Aufgaben/Schnelleingabe
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Schnelleingabe/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00033
  - A00052
  - A00088
  - A00089
  - A00099
  - A00133
  - A00160
  - A00182
domaene: []
---

# Schnelleingabe

## Verantwortung

Der Baustein deutet den Rohtext einer Anlage (`@kürzel`, `class:`, `label:`, `due:`, `<anwendung>:<verweis>`) in Resttitel und Felder und löst deren Bezüge auf, ohne etwas zu schreiben; es gibt genau eine Fassung dieser Regel, auf dem Server.

## Schnittstellen

- eingehend: `SchnelleingabeVorschau.AusfuehrenAsync(AngemeldeterBenutzer, Vorschauanfrage{Text, Board}, ct)` → `Vorschau(Bild) | OhneBoard | OhneSichtbaresBoard | OhneBearbeitungsrecht | ZuLang` aus `POST /api/aufgaben/schnelleingabe` (nur Sitzung, Wirkung `BoardBearbeiten`, Körper 16 KiB; Recht vor Wert, 404/403 byte-gleich zur Anlage; Fehler der Anlage stehen im Bild, nicht im Status)
- eingehend (Soll): `AufgabeAnlegen` ([A00031](A00031-aufgaben.md)) ruft bei `schnelleingabe: true` dieselbe `Schnelleingabezerlegung` und `Schnelleingabeaufloesung` in seiner Transaktion; `AufgabeAnlegen` nimmt dazu die strukturierten Felder `klasse`, `labels`, `faellig`, `herkunft` (ADR-0104 Entscheidung 2)
- eingehend (später, [A00182](A00182-aufgaben-gesammelt-anlegen.md), I0096): Liste aus `POST /api/aufgaben/mehrere` — Zerlegung je Zeile, Auflösung **einmal** über alle Zeilen (`Schnelleingabenachschlag.LiesAsync` nimmt dafür eine Liste von Zerlegungen; höchstens drei Abfragen je Aufruf); die Zerlegung des eingefügten Textes in Zeilen steht nur in der Oberfläche
- rein: `Schnelleingabezerlegung.Zerlege(rohtext) → Zerlegung{Resttitel, Woerter}` (Scanner, linear, kein Regex mit Rückverfolgung; Rückstrich-Escape, `label:"…"`), `Faelligkeitswort.Lies(wort, heute) → DateOnly?`
- ausgehend: Auflösung über die Auskünfte der Topics: `PersonenRepository.LoeseKuerzelAufAsync` ([A00052](A00052-personen.md), unbekannt und stillgelegt getrennt), `KlassenAuskunft.KlasseFuerBoardsAsync` ([A00088](A00088-klassen-vorgabe.md), [A00133](A00133-boardklassen.md); nur die Klassen des Anlageboards), `Anwendungsauskunft` ([A00089](A00089-anwendungsregister.md), Kürzel → Id als Mengenabfrage); nie deren Tabellen; höchstens vier Abfragen je Aufruf, unabhängig von der Wörterzahl
- ausgehend: Zeit über den Provider `Kalendertag` (lokale Zone des Servers; I0141 legt die Tageszone der Berichte fest und ersetzt sie dort)
- ausgehend (Schreiben, nur über den Anlegeweg): `Aufgabenanlegeschritt` erweitert um `Aufgabenfelder{KlasseId?, Labels, Faellig?, Herkunft[]}` und je Feld die Historienzeile des Änderungsweges (Stand 1)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern, einziger Schreiber), [A00052 Personen](A00052-personen.md), [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md), [A00133 Boardklassen](A00133-boardklassen.md), [A00089 Anwendungsregister](A00089-anwendungsregister.md), [A00101 Fremdtext](A00101-fremdtext.md) (Einzeiler, Titelregel)

## Entscheidungen

- [ADR-0104: Schnelleingabe mit Kürzeln](../ADRs/0104-schnelleingabe-mit-kuerzeln-eine-regel-auf-dem-server-vorschau-als-trockenlauf-desselben-interactors-flag-und-strukturierte-felder-an-der-api-unbekanntes-bleibt-text-folgezeilen-je-feld.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Zeitzone von `due:morgen` bis I0141: Server-Zone, vom product-owner bestätigt (PO #95 (1)).
- Beschreibung im Dialog: eigener Knoten I0256 (Karte #304), vom product-owner bestätigt (PO #95). Körpergrenze dort zu entscheiden; Vorschlag 256 KiB nur für den Weg mit Beschreibung, Bestandsweg bleibt bei 16 KiB (ADR-0104, Körpergrenze).

## Notizen / Quellen

Warum ein eigener Baustein und kein Teil von `AufgabeAnlegen`: die Zerlegung ist rein und ohne Infrastruktur prüfbar, die Vorschau braucht sie ohne Schreibweg, und #96 ruft sie je Zeile; ein verbindendes „und“ in `AufgabeAnlegen` entstünde sonst. Datenhoheit: der Baustein besitzt nichts und schreibt nichts.

Erster Test (Einheit, ohne Infrastruktur): `Zerlege("Login reparieren @jb class:bug label:ui due:morgen kd:I0007")` → Resttitel „Login reparieren“, Wörter in dieser Reihenfolge als Person, Klasse, Label, Datumswort, Herkunft; `"Mail an hans@firma.de Fehler:Login \@jb"` → Resttitel unverändert bis auf den entfernten Rückstrich, keine Wörter. Integration gegen SQL Server (Uhr fest, Verteiler ersetzt): `AufgabeAnlegen` mit Flag und diesem Titel → Aufgabe „Login reparieren“, eine Zuständigkeit `jb`, Klasse `bug`, Label `ui`, Fälligkeit = heute + 1, Herkunft `kd:I0007`, Stand 1, vier Feldzeilen; die Vorschau liefert dieselben Felder (Differenztest). Zähler am Abfrageort: ≤ 4 Abfragen bei 1, 10, 30 Wörtern.

Betrieb: keine Konfiguration, keine Migration; Fehlerpfad: Tür und Recht als 4xx, Einzeilerfehler und Zahlgrenzen als `fehler` der Vorschau bzw. 400 der Anlage, Datenbankfehler 500 mit Zeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); Protokollzeile `schnelleingabe.vorschau` nennt nur Zahlen ([X00001](Aspekte/X00001-logging-und-diagnose.md)).
