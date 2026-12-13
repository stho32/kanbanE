---
id: R00125
status: Erledigt
datum: 2026-12-12
---

# R00125: Boards aus der Boardübersicht verwalten und anlegen

## Beschreibung

Wer ein Board verwaltet, kann es aus seiner Zeile in der Boardübersicht öffnen, einrichten, duplizieren, archivieren (mit „Rückgängig“) und löschen, und von der Seite aus ein neues Board anlegen. Angeboten wird je Zeile nur, was der Server für die eigene Rolle annimmt: Bearbeiter und Eingeladene sehen nur den Titellink. Alle Aktionen laufen über die bestehenden Dialoge und Server-Wege; es entsteht kein neues Recht und kein neuer Weg.

Zahlt ein auf: [Vision](R00000-vision.md) — Ziel 2 (Rechte je Board, der Administrator richtet ein) und „nicht Erlaubtes wird nicht angeboten“; Wunsch des Auftraggebers, an der Übersicht auch zu archivieren (Auftrag #268).

Nicht Umfang: Reiter „Archiviert“ mit „Zurückholen“ und „Löschen …“ (I0248); geänderter Rückfragetext des Archivierens mit dem Rückweg „Boardübersicht → Archiviert“ (I0248, Zielstand nach dem Archiv-Slice); Umbenennen in der Zeile (PO #268 (8): „Einrichten“ öffnet „Allgemein“); Sammelaktionen (PO #268 (6)).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)

## User Stories

Personen und Daten: `mi` Mira Imhof ist Administratorin von „Altsystem“ (`altsystem`) und Bearbeiterin von „Bau“ (`bau`); `tk` Tom Kraus bearbeitet „Altsystem“; `jb` Jonas Bauer ist auf „Altsystem“ eingeladen; der Superadmin hat auf „Altsystem“ kein eigenes Recht. Die Boardübersicht aus R00124 ist da.

### US-1

**Mein Board aus der Übersicht verwalten**

Als `mi`, Administratorin mehrerer Boards, möchte ich ein Board direkt aus seiner Zeile einrichten, duplizieren, archivieren oder löschen, damit ich beim Aufräumen nicht jedes Board erst öffnen muss.

**Szenario: Archivieren und Rückgängig**
- **Gegeben** „Altsystem“ steht aktiv in der Übersicht, der Reiter heißt „Archiviert (0)“
- **Wenn** `mi` im Menü „Aktionen für Altsystem“ „Archivieren …“ wählt und die Rückfrage bestätigt
- **Dann** bleibt die Übersicht offen, „Altsystem“ ist aus der Liste fort, der Reiter heißt „Archiviert (1)“, und „Board „Altsystem“ archiviert.“ erscheint mit „Rückgängig“
- **Und** nach „Rückgängig“ steht „Altsystem“ wieder in der Liste, der Reiter heißt „Archiviert (0)“

**Szenario: Einrichten**
- **Gegeben** „Altsystem“ in der Übersicht
- **Wenn** `mi` „Einrichten“ wählt
- **Dann** öffnet sich „Einrichten · Allgemein“ von „Altsystem“, wo sie den Titel ändern kann

**Szenario: Löschen**
- **Gegeben** „Altsystem“ in der Übersicht
- **Wenn** `mi` „Löschen …“ wählt und die Adresse `altsystem` zur Bestätigung eintippt
- **Dann** bleibt die Übersicht offen, „Altsystem“ ist fort, und der Fokus steht auf der nächsten Zeile

### US-2

**Nur angeboten, was ich darf**

Als `tk`, der „Altsystem“ nur bearbeitet, möchte ich in der Übersicht keine Aktion angeboten bekommen, die mir der Server verweigert, damit ich nicht in Fehlermeldungen laufe.

**Szenario: Bearbeiter ohne Menü**
- **Gegeben** `tk` öffnet die Boardübersicht
- **Wenn** er die Zeile „Altsystem“ ansieht
- **Dann** gibt es dort nur den Titellink, kein Menü „Aktionen für Altsystem“

**Szenario: Recht verloren, während die Liste offen ist**
- **Gegeben** `mi` hat die Übersicht offen, und ein anderer Administrator stuft sie auf „Altsystem“ zur Bearbeiterin herab
- **Wenn** `mi` „Archivieren …“ bestätigt
- **Dann** lehnt der Server ab, die Liste wird neu geladen, und „Altsystem“ steht ohne Menü da

### US-3

**Ein neues Board von der Übersicht aus anlegen**

Als `mi` möchte ich von der Boardübersicht aus ein neues Board anlegen, damit ich nach dem Aufräumen gleich neu beginnen kann.

**Szenario: Anlegen**
- **Gegeben** `mi` in der Boardübersicht
- **Wenn** sie „Neues Board“ wählt und „Planung 2027“ anlegt
- **Dann** öffnet sich das neue Board unter der Adresse `planung-2027`

**Szenario: Adresse belegt**
- **Gegeben** es gibt schon ein Board mit der Adresse `altsystem`
- **Wenn** `mi` über „Neues Board“ den Titel „Altsystem“ anlegen will
- **Dann** nennt die Meldung die belegte Adresse wie beim Anlegen im Umschalter, und es entsteht kein Board

## Funktionale Anforderungen

- Je Zeile ein Menü „Aktionen für <Titel>“ nur für Administrator und Superadmin: Öffnen, Einrichten, Duplizieren …, Archivieren …, Löschen … in dieser Folge; Bearbeiter und Eingeladene nur Titellink, kein leeres Menü.
- Die Zuordnung Rolle → Aktion steht an einer Stelle der Seite; der Server entscheidet bei jedem Aufruf.
- Duplizieren, Archivieren und Löschen öffnen die bestehenden Dialoge; nach Erfolg bleibt die Übersicht offen und die Liste stimmt.
- „Einrichten“ öffnet „Einrichten · Allgemein“ des Boards.
- „Neues Board“ öffnet dasselbe Formular wie im Umschalter; nach dem Anlegen öffnet sich das Board.
- Lehnt der Server eine Aktion wegen fehlenden Rechts oder fehlenden Boards ab, wird die Liste neu geladen.

## Nicht-funktionale Anforderungen

- Sicherheit: die Seite erteilt kein Recht; jede angebotene Aktion entspricht der Antwort des Servers (Allquantor über Rolle × Aktion).
- Benutzerfreundlichkeit: Menü mit Tastatur bedienbar (Enter/Leertaste, Pfeile, Pos1/Ende, Escape, Tab), bei 360 px unter den Zeilendaten; Dialoge geben den Fokus an den Zeilenknopf zurück; nach Entfernen einer Zeile Fokus auf die nächste, sonst vorherige Zeile, sonst die Überschrift (D0020 Notiz „Tastatur“).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Die Rechte sind am Server bereits abgenommen (R00105, R00108, R00110, I0083); hier wird geprüft, dass das Angebot der Seite ihnen entspricht und die Seite nach jeder Aktion stimmt.

Fertig-Kriterium (wörtlich): Gegeben `mi` verwaltet „Altsystem“ und bearbeitet „Bau“, `tk` bearbeitet „Altsystem“, wenn `mi` in der Boardübersicht „Altsystem“ über sein Zeilenmenü archiviert und mit „Rückgängig“ zurückholt und danach über „Neues Board“ das Board „Planung 2027“ anlegt, dann steht „Altsystem“ wieder in der Liste, „Planung 2027“ ist angelegt und geöffnet, und keiner Rolle wird in einer Zeile eine Aktion angeboten, die der Server ablehnt — `tk` und `mi` bei „Bau“ sehen nur den Titellink (abgetastet über alle Rollen und Aktionen).

### Angebot gleich Recht

- [x] **Erster Test** (Browser, echtes Programm; A00132 „Erster Test“): Gegeben `mi` als Administratorin von „Altsystem“ und Bearbeiterin von „Bau“, wenn sie die Übersicht öffnet, dann trägt „Altsystem“ das Menü mit Öffnen, Einrichten, Duplizieren …, Archivieren …, Löschen …, und „Bau“ hat nur den Titellink.
- [x] Gegeben je ein Mensch jeder Rolle auf „Altsystem“ (eingeladen, bearbeiten, administrator, Superadmin ohne Recht, Superadmin mit eigenem Recht „eingeladen“), wenn für jede Aktion (Titel ändern, Duplizieren, Archivieren, Löschen) Angebot und Server verglichen werden, dann gilt: angeboten ⇔ der Server nimmt an, nicht angeboten ⇒ der Server lehnt mit fehlendem Recht ab — abgetastet über die ganze Tabelle Rolle × Aktion (5 × 4 = 20 Zellen), nicht an Beispielen. (Akzeptanz über API- und Browser-Treiber bzw. node gegen dieselbe Tabelle)
- [x] Gegeben `jb` (eingeladen) und `tk` (bearbeiten), wenn sie „Altsystem“ duplizieren wollen, dann gibt es kein Angebot und der Server antwortet 403; `mi` und der Superadmin bekommen das Angebot und eine Kopie (201). (Akzeptanz, Probe aus PO #268 (9))

### Aktionen aus der Zeile

- [x] Gegeben „Altsystem“ in der Übersicht, wenn `mi` das Menü mit der Tastatur öffnet, dann steht der Fokus auf „Öffnen“, Pfeile und Pos1/Ende wandern, Escape schließt zum Menüknopf; „Öffnen“ öffnet das Board, „Einrichten“ öffnet „Einrichten · Allgemein“ von „Altsystem“. (Browser)
- [x] Gegeben „Altsystem“ aktiv und „Archiviert (0)“, wenn `mi` es aus der Zeile archiviert, dann bleibt die Übersicht offen, die Zeile ist fort, der Reiter heißt „Archiviert (1)“ und der Hinweis „Board „Altsystem“ archiviert.“ bietet „Rückgängig“; danach steht „Altsystem“ wieder in der Liste und der Reiter heißt „Archiviert (0)“; „Abbrechen“ in der Rückfrage ändert nichts. (Browser, auch mit verzögert antwortendem Fake)
- [x] Gegeben „Altsystem“ zwischen „Bau“ und „Planung“, wenn `mi` es aus der Zeile löscht (Adresse eingetippt), dann bleibt die Übersicht offen, die Zeile ist fort und der Fokus steht auf „Planung“; wenn sie es dupliziert, dann zeigt der bestehende Dialog den Verweis auf die Kopie, und beim Schließen steht der Fokus wieder am Menüknopf von „Altsystem“. (Browser)
- [x] Gegeben `mi` hat die Übersicht offen und verliert danach ihr Administratorrecht auf „Altsystem“, wenn sie „Archivieren …“ bestätigt, dann wird die Liste neu geladen und „Altsystem“ steht ohne Menü da; ist das Board inzwischen gelöscht, dann ist die Zeile fort und „Das Board ist nicht mehr verfügbar. Die Liste wurde aktualisiert.“ erscheint ohne Titel. (Browser)

### Neues Board

- [x] Gegeben `mi` in der Übersicht (auch leer), wenn sie „Neues Board“ wählt, dann steht der Fokus im Titel; „Abbrechen“ schließt mit Fokus auf „Neues Board“; „Planung 2027“ anlegen öffnet das Board unter `planung-2027`; der Titel „Altsystem“ meldet die belegte Adresse wie im Umschalter, und es entsteht kein Board. (Browser)
- [x] Gegeben das Anlegen im Umschalter, wenn das Formular herausgelöst ist, dann verhält es sich unverändert: Anlegen öffnet das Board, Feldfehler und belegte Adresse wie vorher, „Abbrechen“ setzt den Fokus zurück — derselbe Regressionstest ist vor und nach dem Herauslösen grün. (Browser)

## Betroffene Verzeichnisstruktur

Seite `Source/KanbanE.Web/wwwroot/boards.js` (Tabelle Rolle → Aktion, Zeilenmenü, Rückrufe der Aktionen) und `boards.css`; Formular als eigener Baustein neben `board-anlegen.js`; Rückruf bei Erfolg in `archiv-dialog.js`; reine Abbildungen als node-Tests unter `Werkzeuge/Tests/`; Browser- und Akzeptanztests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`.

## Technische Überlegungen

### Ablauf

1. **Zeile bauen** (R00124) und je Zeile `Zeilenaktionen` aus `rolle` und `ueberSuperadmin`; leer → kein Menüknopf.
2. **Menü öffnen** über `kanbanE.menue.oeffne({anker, name: "Aktionen für <Titel>", eintraege})` (A00123).
3. **Aktion ausführen**
   - 3.1 Öffnen/Einrichten: Verweis `#/board/<slug>` bzw. `#/board/<slug>/allgemein`.
   - 3.2 Archivieren: `kanbanE.archivDialog.oeffne(slug, titel, zeilenknopf)` mit neuem Rückruf bei Erfolg; heute springt der Erfolg über `archiv.zeigeArchiviert` nach `#/` (`archiv.js` Zeile 227) — Board-Sicht und „Allgemein“ behalten dieses Verhalten.
   - 3.3 Duplizieren: `kanbanE.boardDuplizieren.oeffne(slug, titel, ausloeserId)` — eindeutige Knopf-ID je Zeile.
   - 3.4 Löschen: `kanbanE.boardLoeschen.oeffne(slug, titel, zeilenknopf, beiErfolg, beiFehler, ersatzfokus)`; heute leitet der Erfolg über `archiv.zeigeGeloescht` nach `#/` — auf der Übersicht bleiben.
4. **Ausgang**: Erfolg → Zeile entfernen bzw. zurücksetzen, Reiterzahl, Fokus; 403/404 → Liste neu laden (Meldung bei 404); 401 → Anmeldung.
5. **Neues Board**: Formular-Baustein (aus `board-anlegen.js` herausgelöst, Regressionstest zuerst), nach 201 `#/board/<slug>`.

### Grobentwurf (Vorplanung, Bubbles B1274–B1281 der WBS; welche es am Ende werden, entscheidet der entwickler)

- B1274 Testfall: Welt über die API → Browser-Testfälle je Kriterium
- B1275 Tabelle Rolle → Aktion mit Allquantor gegen den Server
- B1276 Zeilenmenü mit Öffnen und Einrichten
- B1277 Archivieren mit „Rückgängig“ aus der Zeile
- B1278 Duplizieren und Löschen aus der Zeile
- B1279 Verlorenen Zugriff nach einer Aktion abbilden
- B1280 Anlegeformular aus dem Umschalter herauslösen
- B1281 „Neues Board“ auf der Seite

Artboard: `Dokumentation/Wireframes/D0020.dc.html` — für diesen Slice `#menue`, `#archiv-erfolg`, `#zugriff-verloren`, `#neu` und die Notiz („Tastatur“, „Bestehende Aktionen“, „Zugriff“, Tabelle „Rollen × Aktionen“, Spalte „Aktiv“). Wortlaute bindend nach PO #268 (8).

**Wichtige Einstiegsstellen:** `boards.js` (aus R00124); Bausteine `menue.js`, `archiv-dialog.js`, `board-duplizieren.js`, `board-loeschen.js`, `board-anlegen.js`.

- `Zeilenaktionen` (pure Abbildung) — `rolle`, `ueberSuperadmin` → geordnete Liste der Aktionen; einzige Stelle der Tabelle
- Formular-Baustein „Board anlegen“ — Titel → `POST /api/boards` → angelegtes Board oder Feldfehler; Nutzer: Popover und Seite

### Änderungen an bestehenden Klassen

- `archiv-dialog.js`: optionaler Rückruf bei Erfolg.
- `board-anlegen.js`: nutzt den herausgelösten Formular-Baustein.
- `board-duplizieren.js`, `board-loeschen.js`: unverändert genutzt (Rückrufe bestehen bzw. Fokus über die Knopf-ID).

## Tests

Nach `test-pyramide`. Kein neuer Server-Weg; die Rechte jeder Aktion sind am Interactor abgenommen.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** `Zeilenaktionen` (node).
**Integration:** keine neue.
**E2E:** Allquantor Rolle × Aktion über API- und Browser-Treiber; Browser für Menü, Aktionen, Fokus und „Neues Board“, mindestens ein Lauf je Aktion mit verzögert antwortendem Fake; Regressionstest des Popovers vor dem Herauslösen.

## Abhängigkeiten

- Abhängig von: I0247 Alle eigenen Boards auf einer Seite sehen (rot, R00124); I0049 Board anlegen (gruen, R00006); I0083 Board umbenennen (gruen); I0084 Board duplizieren (gruen); I0085 Board archivieren und zurückholen (gruen, R00108); I0086 Board löschen (gruen, R00110).
- Blockiert: I0248 Archivierte Boards im Reiter der Boardübersicht (Zeilenmenü).

## Offene Fragen

- Keine.

## Manuelle Vorbereitungstätigkeiten

- Keine. Angriffsmatrix nicht nötig: kein neuer Server-Weg, kein neues Recht; die Tabelle Rolle → Aktion wird als Allquantor gegen den Server abgenommen.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Auftraggeber verband die Übersicht ausdrücklich mit dem Archivieren: wer viele Boards aufräumt, will es dort tun, wo er sie sieht, nicht Board für Board über „Einrichten · Allgemein“. Wenn jede Zeile die bestehenden Aktionen anbietet, dann wird aus der Liste (R00124) ein Arbeitsort: Altes archivieren, mit „Rückgängig“ korrigieren, Vorlagen duplizieren und Neues anlegen, ohne die Seite zu verlassen. Weil das Angebot aus einer einzigen Tabelle kommt, die über alle Rollen gegen den Server abgetastet wird, sieht niemand eine Aktion, die ihm verweigert würde — die Regel „nicht Erlaubtes wird nicht angeboten“ bleibt prüfbar statt behauptet. Der Hebel ist die Wiederverwendung der Dialoge und Wege, nicht ein neuer Weg: Rechte, Rückfragen und Wortlaute sind schon abgenommen, neu ist nur, dass die Seite nach jeder Aktion stimmt.

## Missing-Docs

- Keine.

## Notizen

Schnitt nach dem architekt (#277, A00132 „Umsetzung in zwei Features“); Varianten in ADR-0081, hier keine neue Wahl.

- Verworfen — sichtbare Schaltflächen je Zeile statt Menü: PO #268 (8) hat das Zeilenmenü entschieden.
- Verworfen — Duplizieren für jede Rolle („Sehen genügt“, ADR-0081 E5 alt): PO #84 (1), #268 (9).
- Verworfen — „Neues Board“ als eigene Karte: hinge an derselben Seite und denselben Fokusregeln; mit 8 Bubbles noch innerhalb der Faustregel.

Umfang (`/planung zaehlen I0250`): Boards aus der Boardübersicht verwalten und anlegen (I0250) = 8 Bubbles: 3 Standard (~6h), 5 unklar (10–20h). Rest: 6h klar + 10–20h unklar · Richtwerte (ungemessen). Nicht enthalten: I0248, I0249 — nur bis Interaction geplant.
