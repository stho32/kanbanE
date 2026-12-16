---
id: A00100
name: Aufgabenfenster der Oberfläche
code: wwwroot/aufgabe-fenster.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/aufgabe-fenster.js
verwandt:
  - A00030
  - A00033
  - A00083
  - A00084
  - A00098
  - A00099
  - A00103
  - A00104
  - A00181
domaene: []
---

# Aufgabenfenster der Oberfläche

## Verantwortung

Das Fenster stellt eine Aufgabe als bearbeitbaren Dialog über dem Board dar.

## Schnittstellen

- eingehend: Adresse `#/board/<slug>/aufgabe/<guid>` aus dem Router der [Board-Sicht](A00030-board-sicht-der-oberflaeche.md) (`oeffne(slug, guid)`, `schliesse()`); Klick unter der Zugschwelle oder Enter auf einer Karte
- eingehend: `kanbanE.aufgabenfenster.ansicht({name, zeige})` und `abschnitt({name, reihenfolge, zeige})` — Ansichten (I0100, I0113 [A00181](A00181-verlauf-ansicht-der-oberflaeche.md) …) und Abschnitte von „Inhalt“ (Felder I0101, Beschreibung I0102/I0103, Teilaufgaben I0104, Kommentare I0105, Herkunft I0108, Signale I0110) melden sich beim Rahmen an
- ausgehend (I0106, Soll): Abschnitt „Zuständige“ (Ort „daten“, eigenes Modul `aufgabe-zustaendige.js`, ersetzt die schreibgeschützte Liste des Rahmens): `PUT`/`DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}` ([A00099](A00099-aufgabe-aendern.md)); die Auswahl bindet das vorhandene Bauteil `kanbanE.personenAuswahl.binde` (I0193, `personen-auswahl.js`, `personen-auswahlsuche.js`) und damit `GET /api/personen-suche` ([A00052](A00052-personen.md)) — kein zweiter Suchweg, nie die Personenliste
- ausgehend: `GET /api/aufgaben/{guid}` ([A00098](A00098-aufgabe-lesen.md)), `PATCH /api/aufgaben/{guid}` ([A00099](A00099-aufgabe-aendern.md)), `POST /api/boards/{slug}/bewegen` für die Spalte ([A00055](A00055-karte-bewegen.md))
- ausgehend (geplant, ADR-0056): `POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern` ([A00104](A00104-teilaufgabe-ausgliedern.md)) aus dem Zeilenmenü der Teilaufgabe; Hinweis mit Verweis auf die neue Aufgabe, im Kopf der neuen Aufgabe „Ausgegliedert aus #…“
- ausgehend: `Strom.beiEreignis("aufgabe.geaendert", …)` an [A00084](A00084-strom-anschluss-der-oberflaeche.md) — liest bei der eigenen Aufgabe nach, überschreibt nie einen Entwurf
- ausgehend: Renderer-Ausgabe nur über die eine Senke ([A00083](A00083-markdown-renderer.md), [X00013](Aspekte/X00013-darstellung-fremden-textes.md)); jeder andere fremde Text als `textContent`

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md) (Eltern), [A00030 Board-Sicht](A00030-board-sicht-der-oberflaeche.md), [A00034 Tastenregister](A00034-tastenregister.md) (Esc, Strg+Enter im Ort „Fenster“), [A00083 Markdown-Renderer](A00083-markdown-renderer.md), [A00084 Strom-Anschluss](A00084-strom-anschluss-der-oberflaeche.md)

## Entscheidungen

- [ADR-0048: Aufgabenfenster](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Entscheidungen 1, 4, 6, 7; Festlegungen 1, 8, 9)
- [ADR-0055: Teilaufgaben entfernen](../ADRs/0055-teilaufgaben-entfernen-als-mengenoperation-in-einer-transaktion-wiederherstellen-aus-der-historie-ausblenden-erledigter-als-betrachterzustand.md) — Vorgeschlagen, 2026-12-05 (Entscheidung 1: Ausblenden erledigter Teilaufgaben als Betrachterzustand im Browser; Baustein [A00103](A00103-teilaufgaben-entfernen.md))

## Offene Fragen

- Gestaltung (zwei Spalten ab mittlerer Breite, Vollbild darunter, Ansichten als Reiter mit Zahl, Zustände je Feld) kommt mit dem Artboard D0011 des gestalter; bis dahin gilt Material 3 „Dialog“ bzw. „Full-screen dialog“ und der Auftrag-Wireframe `Dokumentation/Auftrag/Wireframes/Aufgabe.html`.

## Notizen / Quellen

Rahmen: `<dialog>` mit `showModal()`, Kopf mit Nummer und Titel, Kopfmenü (zuerst „Link kopieren“), Ansichtsmenü aus `ansichten` der Leseantwort, Lade-, Nicht-gefunden- und Fehlerzustand mit „Erneut versuchen“; 401 → Anmeldeseite mit gemerkter Adresse. Eine laufende Lesung gehört zur Kennung der Adresse (spätere Antwort einer früheren Aufgabe zeichnet nichts). Entwurf je Feld: Esc verwirft, abgewiesene Eingabe bleibt mit Meldung, 409 → nachlesen; ist das eigene Feld seit Beginn des Entwurfs unverändert, ohne Rückfrage erneut senden, sonst „Meine Fassung speichern“ (ADR-0048, Entscheidung 4).

Erster Test (Browser, verzögert antwortender Fake): Klick auf Karte #1 → genau ein `GET /api/aufgaben/<guid>`, Adresse `#/board/entwicklung/aufgabe/<guid>`, Fokus im Fenster, das Board wird nicht neu gelesen; Esc → Adresse `#/board/entwicklung`, Fokus auf der Karte; Neuladen auf der Fensteradresse → Board und Fenster; 404 → „Aufgabe nicht gefunden“ im Fenster; zwei schnelle Öffnungen #1, #2 mit später Antwort von #1 → das Fenster zeigt #2. Ersetzte Provider: `fetch`, `EventSource`.

Betrieb: keine Konfiguration; Fehlerpfad 5xx und Netz → Meldung im Fenster, Entwurf bleibt.

**Zuständige im Fenster (I0106, Soll)**: Das Bauteil der Personenwahl ist heute ein Kommafeld (Kürzelstück am Cursor, [A00033](A00033-neue-aufgabe-dialog.md)); im Fenster wählt jede Wahl **eine** Person und sendet sofort `PUT` — kein Entwurf, kein Version-Feld (Elementweg, wiederholbar), Chips mit „entfernen“ senden `DELETE`. Das Bauteil bekommt dafür einen Modus „einzeln“ (`beiWahl(person)` statt Eintrag ins Feld; Feld leert sich nach der Wahl); die Änderung am Bauteil ist Teil von I0106 und darf den Dialog „Neue Aufgabe“ nicht ändern (dessen Browsertests bleiben grün). Antwort `200` ersetzt die Chips aus `zustaendige` der Leseantwort und ruft `boardsicht.aktualisiereSpalte` je Spalte der Aufgabe auf dem eigenen Board auf; andere Sichten folgen über `aufgabe.geaendert` ([A00084](A00084-strom-anschluss-der-oberflaeche.md), `beiAufgabenaenderung` der Board-Sicht liest die Karte neu). Fehler: `zustaendige.unbekannt` und `zustaendige.stillgelegt` als Meldung am Feld (Wortlaut wie I0193), 403 → Rechtehinweis wie die übrigen Abschnitte, 404 → „Aufgabe nicht gefunden“, 5xx/Netz → Meldung, die Chips bleiben im alten Stand. Ohne `darfBearbeiten` der Leseantwort fehlen Feld und „entfernen“; die Liste bleibt lesbar. Ein Treffer, der schon Zuständige ist, bleibt wählbar (Antwort `Unveraendert`, harmlos) — ob die Liste ihn als „schon zuständig“ kennzeichnet, ist Sache des Artboards D0011. Die Auswahlliste liegt im Dialog selbst (nicht in einem Popover außerhalb von `showModal()`); der Fokus kehrt nach Wahl und nach „entfernen“ an eine sichtbare Stelle zurück (Feld bzw. Nachbar-Chip).

Erster Test (Browser, verzögert antwortender Fake für Suche und `PUT`): Fenster von #1 (`mi` zuständig, 300 Personen) → „ent“ tippen → höchstens 20 Treffer, nie 300 Zeilen im DOM → „Entwickler“ wählen → genau ein `PUT …/zustaendige/entw`, Chip erscheint, die Karte im Board trägt `mi` und `entw` ohne Neuladen; „entfernen“ an `entw` → `DELETE`, Chip und Kartenzuständige weg; späte Suchantwort zu „e“ nach „ent“ ändert nichts (Kontrollpaar aus I0193); eine stillgelegte Person erscheint nicht in der Liste; als `eingeladen` fehlen Feld und „entfernen“.

