---
id: R00128
status: Erledigt
datum: 2026-12-12
---

# R00128: Archivierte Boards im Reiter der Boardübersicht

## Beschreibung

Wer Boards verwaltet, findet seine archivierten Boards im Reiter „Archiviert (n)“ der Boardübersicht — über den Reiter oder die alte Adresse `#/archiv`. Jede Zeile zeigt Titel, Adresse, eigene Rolle, Karten gesamt, zuletzt benutzt, Nummernkreis und „Archiviert von … am …“; über das Zeilenmenü holt ein Administrator das Board zurück oder löscht es. Suche, Sortierung und „Mehr laden“ gelten wie im Reiter „Aktiv“. Die eigene Archivseite und die Umschalter-Zeile „Archivierte Boards (n)“ entfallen; der Rückfragetext des Archivierens nennt den neuen Rückweg „Boardübersicht → Archiviert“.

Zahlt ein auf: [Vision](R00000-vision.md) — Ziel 2 (Rechte je Board, der Administrator richtet ein) und „nicht Erlaubtes wird nicht angeboten“; Wunsch des Auftraggebers, Übersicht und Archivieren an einem Ort zu haben (Auftrag #268, PO #268 (2)).

Nicht Umfang: Entfernen des Server-Wegs `GET /api/archivierte-boards` (I0249, erst nach Abnahme dieses Slice, PO #268 (7)); Entfernen des Feldes `archivierte` aus `GET /api/boards` (bleibt Vertrag); Umbenennen von `archiv.js`; Sammelaktionen (PO #268 (6)).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)

## User Stories

Personen und Daten: `mi` Mira Imhof ist Administratorin von „Altsystem“ (`altsystem`, 3 Karten) und „Altakte“ (`altakte`); beide hat sie archiviert. `tk` Tom Kraus bearbeitet „Altsystem“. Die Boardübersicht mit Zeilenmenü aus R00124 und R00125 ist da.

### US-1

**Archivierte Boards in der Übersicht aufräumen**

Als `mi`, Administratorin mehrerer Boards, möchte ich meine archivierten Boards im Reiter „Archiviert“ der Boardübersicht sehen, zurückholen und löschen, damit ich Aktives und Archiviertes an einem Ort verwalte und nicht eine zweite Seite kennen muss.

**Szenario: Reiter öffnen**
- **Gegeben** `mi` hat „Altsystem“ und „Altakte“ archiviert
- **Wenn** sie in der Boardübersicht den Reiter „Archiviert (2)“ wählt
- **Dann** stehen beide Boards da, je mit „Archiviert von Mira Imhof (mi) am … um … Uhr“ und Kartenzahl, ohne Verweis zum Öffnen

**Szenario: Alte Adresse**
- **Gegeben** `mi` hat ein Lesezeichen auf `#/archiv`
- **Wenn** sie es öffnet
- **Dann** zeigt die Boardübersicht den Reiter „Archiviert (2)“ als gewählten Reiter

**Szenario: Zurückholen**
- **Gegeben** der Reiter „Archiviert (2)“ ist offen
- **Wenn** `mi` im Menü „Aktionen für Altsystem“ „Zurückholen“ wählt
- **Dann** ist „Altsystem“ aus dem Reiter fort, der Reiter heißt „Archiviert (1)“, „Board „Altsystem“ ist wieder da.“ erscheint mit „Board öffnen“
- **Und** im Reiter „Aktiv“ steht „Altsystem“ in der Liste

**Szenario: Löschen**
- **Gegeben** der Reiter „Archiviert (1)“ zeigt nur „Altakte“
- **Wenn** `mi` „Löschen …“ wählt und die Adresse `altakte` zur Bestätigung eintippt
- **Dann** bleibt die Übersicht offen, der Reiter heißt „Archiviert (0)“ und zeigt „Kein archiviertes Board.“

**Szenario: Zurückholen nicht bestätigt**
- **Gegeben** der Reiter „Archiviert (2)“ ist offen und der Server antwortet auf das Zurückholen mit einem Fehler
- **Wenn** `mi` „Zurückholen“ bei „Altsystem“ wählt
- **Dann** bleibt die Zeile stehen, „Das Zurückholen konnte nicht bestätigt werden. Das Board kann trotzdem bereits zurückgeholt worden sein.“ erscheint, und „Erneut versuchen“ wird angeboten

### US-2

**Kein Archiv, das ich nicht verwalte**

Als `tk`, der „Altsystem“ nur bearbeitet, möchte ich im Reiter „Archiviert“ nichts angeboten bekommen, was ich nicht darf, damit ich nicht in Ablehnungen laufe.

**Szenario: Bearbeiter**
- **Gegeben** „Altsystem“ ist archiviert, `tk` bearbeitet es
- **Wenn** `tk` den Reiter „Archiviert“ öffnet
- **Dann** heißt der Reiter „Archiviert (0)“ und zeigt „Kein archiviertes Board.“

### US-3

**Der Weg ins Archiv steht dort, wo man archiviert**

Als `mi` möchte ich beim Archivieren lesen, wo ich das Board wiederfinde, damit ich es ohne Suchen zurückholen kann.

**Szenario: Rückfragetext**
- **Gegeben** „Bau“ ist aktiv und `mi` verwaltet es
- **Wenn** sie „Board archivieren …“ in „Einrichten · Allgemein“ wählt
- **Dann** endet die Rückfrage mit „Du kannst das Board unter „Boardübersicht → Archiviert“ zurückholen.“, und der Umschalter bietet keine Zeile „Archivierte Boards (n)“ mehr, „Alle Boards“ ist seine letzte Zeile

## Funktionale Anforderungen

- Die Boardübersicht hat die Reiter „Aktiv“ (`#/boards`) und „Archiviert (n)“ (`#/archiv`); die Adresse wählt den Reiter, der gewählte trägt `aria-current`.
- Der Reiter „Archiviert“ liest seine Boards aus derselben Quelle wie „Aktiv“ (Zustand archiviert); Suche, Sortierung, „Mehr laden“, Leer-, Lade- und Fehlerzustände wie im Reiter „Aktiv“.
- n zählt alle archivierten Boards, die der Mensch verwaltet — nicht die Suchtreffer.
- Zeile im Reiter „Archiviert“: Angaben wie im Reiter „Aktiv“ plus „Archiviert von <Name> (<Kürzel>) am <Datum> um <Uhrzeit> Uhr“, kein Verweis zum Öffnen.
- Zeilenmenü „Aktionen für <Titel>“ nur für Administrator und Superadmin mit „Zurückholen“ und „Löschen …“ in dieser Folge; die Zuordnung Rolle → Aktion bleibt die eine Stelle aus R00125, mit dem Zustand als zweiter Achse.
- Die Umschalter-Zeile „Archivierte Boards (n)“ und die eigene Archivseite entfallen; der Hinweis mit „Rückgängig“ nach dem Archivieren aus „Einrichten · Allgemein“ bleibt.
- Kein neuer Server-Weg, kein neues Recht, keine Migration.

## Nicht-funktionale Anforderungen

- Sicherheit: die Seite erteilt kein Recht; jede angebotene Aktion entspricht der Antwort des Servers (Allquantor über Rolle × Aktion im Zustand archiviert); Titel und Namen nur als Text.
- Benutzerfreundlichkeit: Reiter sind Verweise (Tab/Enter, Zurück und Vorwärts im Browser); Zurückholen sendet genau einmal; nach Entfernen einer Zeile Fokus auf die nächste, sonst vorherige Zeile, sonst die Überschrift; Status höflich angesagt, Fehler als Alert (D0020 Notiz „Tastatur“).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Zurückholen und Löschen sind am Server abgenommen (R00108, R00110); hier wird geprüft, dass Reiter, Angebot und Liste stimmen.

Fertig-Kriterium (wörtlich): Gegeben `mi` verwaltet die archivierten Boards „Altsystem“ und „Altakte“, wenn sie den Reiter „Archiviert (2)“ der Boardübersicht oder die alte Adresse `#/archiv` öffnet, dann stehen beide mit „Archiviert von … am …“ und Kartenzahl da; holt sie „Altsystem“ zurück, steht es im Reiter „Aktiv“ und der Reiter heißt „Archiviert (1)“; ein Bearbeiter findet dort kein Board.

### Reiter und Liste

- [x] **Erster Test** (Browser, echtes Programm; A00132 „Erster Test“): Gegeben `mi` mit den archivierten „Altsystem“ (3 Karten) und „Altakte“, wenn sie `#/archiv` öffnet, dann ist der Reiter „Archiviert (2)“ gewählt, beide Zeilen zeigen „Archiviert von Mira Imhof (mi) am …“ und die Kartenzahl („Altsystem“: 3), keine Zeile hat einen Verweis zum Öffnen; über den Reiter „Archiviert (2)“ aus `#/boards` kommt sie zum selben Bild.
- [x] Gegeben `mi` mit 27 archivierten Boards, darunter „Altsystem“, wenn sie den Reiter „Archiviert (27)“ öffnet, dann stehen 25 Zeilen da, „Mehr laden“ hängt die übrigen 2 an, die Suche „Altsys“ zeigt nur „Altsystem“, und der Reiter heißt weiter „Archiviert (27)“ (zählt nicht die Suchtreffer). (Browser)
- [x] Gegeben `mi` hat kein archiviertes Board, wenn sie `#/archiv` öffnet, dann heißt der Reiter „Archiviert (0)“ und die Seite zeigt „Kein archiviertes Board.“. (Browser)
- [x] Gegeben `mi` öffnet den Reiter „Archiviert“ und der Server antwortet beim Laden mit einem Fehler, dann zeigt die Seite „Boards konnten nicht geladen werden.“ mit „Erneut versuchen“; läuft die Sitzung ab, öffnet sich die Anmeldeseite statt der Meldung. (Browser, verzögert antwortender Fake)
- [x] Gegeben `mi` wechselt vom Reiter „Archiviert“ zum Reiter „Aktiv“ und zurück, dann lädt jeder Reiter seine Liste ab Seite 1 neu, eine späte Antwort des verlassenen Reiters ändert die angezeigte Liste nicht, und Zurück im Browser führt zum vorigen Reiter. (Browser, verzögert antwortender Fake mit 500 ms)

### Angebot gleich Recht

- [x] Gegeben je ein Mensch jeder Rolle auf einem archivierten Board (eingeladen, bearbeiten, administrator, Superadmin ohne Recht, Superadmin mit eigenem Recht „eingeladen“), wenn für jede Aktion (Zurückholen, Löschen) Angebot und Server verglichen werden, dann gilt: angeboten ⇔ der Server nimmt an, nicht angeboten ⇒ der Server lehnt ab und das Board bleibt archiviert — abgetastet über die ganze Tabelle 5 × 2 = 10 Zellen, nicht an Beispielen. (Akzeptanz über API- und Browser-Treiber bzw. node gegen dieselbe Tabelle)
- [x] Gegeben `tk` bearbeitet das archivierte „Altsystem“, wenn er den Reiter „Archiviert“ öffnet, dann heißt er „Archiviert (0)“, es steht keine Zeile da und „Kein archiviertes Board.“ erscheint. (Browser)

### Zurückholen und Löschen

- [x] Gegeben „Archiviert (2)“, wenn `mi` „Zurückholen“ bei „Altsystem“ wählt und vor der Antwort ein zweites Mal auslöst, dann geht genau eine Anfrage an den Server, die Zeile zeigt „Wird zurückgeholt …“; nach Erfolg ist die Zeile fort, der Reiter heißt „Archiviert (1)“, „Board „Altsystem“ ist wieder da.“ erscheint mit „Board öffnen“, das `#/board/altsystem` mit 3 Karten öffnet, und im Reiter „Aktiv“ steht „Altsystem“. (Browser, verzögert antwortender Fake)
- [x] Gegeben „Altsystem“ wurde inzwischen von anderer Stelle gelöscht, wenn `mi` „Zurückholen“ wählt, dann ist die Zeile fort und „Das Board ist nicht mehr im Archiv.“ erscheint ohne „Board öffnen“; hat `mi` inzwischen das Administratorrecht verloren, wird die Liste neu geladen und „Altsystem“ steht nicht mehr im Reiter. (Browser)
- [x] Gegeben der Server bestätigt das Zurückholen nicht (Fehler oder Netzabbruch), dann bleibt die Zeile, „Das Zurückholen konnte nicht bestätigt werden. Das Board kann trotzdem bereits zurückgeholt worden sein.“ erscheint, und „Erneut versuchen“ sendet die Anfrage noch einmal. (Browser, Fake)
- [x] Gegeben „Altakte“ zwischen „Altsystem“ und „Archiv 2019“ im Reiter „Archiviert (3)“, wenn `mi` „Löschen …“ wählt und `altakte` eintippt, dann bleibt die Übersicht offen, die Zeile ist fort, „Board „Altakte“ gelöscht.“ wird angesagt, der Reiter heißt „Archiviert (2)“ und der Fokus steht auf „Archiv 2019“; „Abbrechen“ in der Rückfrage ändert nichts. (Browser)

### Alter Einstieg und Rückbau

- [x] Gegeben `mi` verwaltet 0, 1 bzw. 3 archivierte Boards, wenn sie den Umschalter öffnet, dann gibt es keine Zeile „Archivierte Boards (n)“, und „Alle Boards“ ist die letzte Zeile. (Browser)
- [x] Gegeben `mi` archiviert „Bau“ aus „Einrichten · Allgemein“, dann endet die Rückfrage mit „Du kannst das Board unter „Boardübersicht → Archiviert“ zurückholen.“; nach dem Bestätigen erscheint wie bisher „Board „Bau“ archiviert.“ mit „Rückgängig“, und „Rückgängig“ holt „Bau“ zurück. (Browser; Bestandstest vorher und nachher grün)
- [x] Gegeben die Erste-Test-Welt, wenn alle Abläufe dieser Anforderung im Browser laufen, dann ruft die Oberfläche `/api/archivierte-boards` kein einziges Mal auf (Netzprotokoll), und keine Datei der Oberfläche enthält den Pfad noch. (Browser und Quelltextprobe)

## Betroffene Verzeichnisstruktur

Seite `Source/KanbanE.Web/wwwroot/boards.js` (Reiter, Abfrage und Zeile je Zustand, Tabelle Rolle → Aktion mit Zustand, Zurückholen und Löschen aus der Zeile), `boards.css`; `archiv.js` (wird Hinweis-Baustein mit `holeZurueck`), `archiv.css`, `index.html` (Abschnitt `archiv-seite` entfällt, Rückfragetext), `anmeldung.js` (Ziel „archiv“ entfällt), `seite.js`, `board-wechsel.js` und `board-anlegen.js` (Umschalter-Zeile und `oeffneArchiv` entfallen); `Source/KanbanE.BL.Tests/Architektur/HtmlSenkenTests.cs`; reine Abbildungen als node-Tests unter `Werkzeuge/Tests/`; Browser- und Akzeptanztests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`, Treiber `Anmeldeseite.Boardarchiv.cs`.

## Technische Überlegungen

### Ablauf

1. **Route**: `#/boards` → Reiter „Aktiv“, `#/archiv` → Reiter „Archiviert“; ein Ziel „boards“ im Router.
2. **Lesen**: `GET /api/board-uebersicht?zustand=archiviert&…` (Suche, Sortierung, Seite wie Aktiv); Zähler aus `archivierte` jeder Antwort.
3. **Zeile prüfen und bauen**: zusätzlich `archiviertAm` (lesbar) und `archiviertVon.{name,kuerzel}`; ungültige Zeilen verwerfen; kein Titellink.
4. **Zeilenaktionen** aus Zustand, `rolle`, `ueberSuperadmin` (eine Tabelle, R00125 B1275).
5. **Aktion**
   - 5.1 Zurückholen: `kanbanE.archiv.holeZurueck(slug)` mit Sendesperre; 200/404 Zeile fort, 403 Liste neu, 401 Anmeldung, sonst Fehler an der Zeile.
   - 5.2 Löschen: `kanbanE.boardLoeschen.oeffne(…, beiErfolg, beiFehler, ersatzfokus)`.
6. **Ausgang**: Zeile entfernen, Zähler −1, Ansage, Fokus.
7. **Rückbau**: Umschalter-Zeile, Archivseite, Ziel „archiv“; `archiv.js` behält Hinweis und `holeZurueck`.

### Grobentwurf (Vorplanung, Bubbles B1378, B1379 und B1300–B1305 der WBS; welche es am Ende werden, entscheidet der entwickler)

- B1378 Testfall: Welt über die API → Browser-Testfälle je Kriterium
- B1379 Abfrage und Zeile je Reiter: Reiter + Seitenzustand → Abfrage; Zeile (Zustand archiviert) → DOM-Zeile
- B1300 Route `#/archiv` öffnet den Reiter „Archiviert“: Adresse → Reiter + erster Abruf → Listenzustand
- B1301 Tabelle Rolle → Aktion um den Zustand erweitern, Allquantor gegen den Server
- B1302 Zurückholen aus dem Zeilenmenü
- B1303 Löschen im Reiter „Archiviert“
- B1304 Umschalter-Zeile „Archivierte Boards (n)“ und alten Rückweg ablösen
- B1305 Archivseite auf den Hinweis-Baustein zurückbauen

Artboard: `Dokumentation/Wireframes/D0020.dc.html` — Bereiche `#archiviert`, `#archiv-menue`, `#archiv-leer`, `#zurueckholen` und die Notiz „Bestehende Aktionen“ (Texte von Zurückholen, Löschen und Fehlern aus D0007 · Archiv); `Dokumentation/Wireframes/D0007.dc.html` „Alle Boards · letzte Zeile“. Architektur: A00132 Abschnitt „Reiter „Archiviert““, A00117 Ergänzung 2026-12-12, ADR-0081 Ergänzung #278.

## Tests

Nach `test-pyramide`. Kein neuer Server-Weg; Zurückholen und Löschen sind am Interactor abgenommen.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Abfrage je Reiter, Zeilenprüfung und Archivzeile, `Zeilenaktionen` mit Zustand (node).
**Integration:** keine neue.
**E2E:** Allquantor Rolle × Aktion im Zustand archiviert über API- und Browser-Treiber; Browser für Route, Reiter, Zurückholen, Löschen, Fokus und Netzprotokoll, mindestens ein Lauf je Aktion mit verzögert antwortendem Fake; Bestandstest des Archivierens aus „Einrichten · Allgemein“ vor und nach dem Rückbau.

## Abhängigkeiten

- Abhängig von: I0247 Alle eigenen Boards auf einer Seite sehen (gruen, R00124); I0250 Boards aus der Boardübersicht verwalten und anlegen (rot, R00125 — Zeilenmenü, Tabelle Rolle → Aktion, Rückrufe von `boardLoeschen`); I0085 Board archivieren und zurückholen (gruen, R00108); I0086 Board löschen (gruen, R00110).
- Blockiert: I0249 Alte Archivliste zurückbauen.

## Offene Fragen

- Keine.

## Manuelle Vorbereitungstätigkeiten

- Keine. Angriffsmatrix nicht nötig: kein neuer Server-Weg, kein neues Recht; Zurückholen und Löschen laufen über abgenommene Wege, das Angebot wird als Allquantor gegen den Server abgenommen.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute liegen dieselben Boards auf zwei Seiten: die aktiven in der Boardübersicht, die archivierten auf einer eigenen Archivseite mit eigenem Einstieg im Umschalter. Wer aufräumt, archiviert in der Übersicht und muss zum Zurückholen oder endgültigen Löschen eine andere Seite kennen, die anders aussieht und anders bedient wird. Wenn das Archiv ein Reiter derselben Seite ist, dann gilt für beide Mengen dieselbe Zeile, dieselbe Suche und dasselbe Menü, und der Rückweg nach dem Archivieren ist ein Reiterwechsel — der Rückfragetext nennt ihn wörtlich. Weil `#/archiv` den Reiter öffnet, laufen alte Lesezeichen weiter. Weil das Angebot aus der einen Tabelle Rolle → Aktion kommt und über alle Rollen gegen den Server abgetastet wird, sieht niemand im Archiv eine Aktion, die ihm verweigert würde. Und erst wenn kein Teil der Oberfläche die alte Archivliste mehr liest, kann I0249 den alten Server-Weg entfernen.

## Missing-Docs

- Keine.

## Notizen

Schnitt nach dem architekt (#278, Variante B: ein Zeilenbau und Lesepfad in `boards.js` mit Parameter `zustand`); Varianten in ADR-0081 Ergänzung #278, hier keine neue Wahl.

- Verworfen — Archivseite als zweite Seite mit neuer Quelle (Variante A): zwei Zeilenbauer, zwei Fehler- und Fokuslogiken.
- Verworfen — beide Listen im Speicher halten (Variante C): zweite Wahrheit, Zurückgeholtes falsch einsortiert, Zähler driften.
- Verworfen — Rückbau der Archivseite als eigene Karte: ohne Rückbau gäbe es zwei Wege zur selben Liste und zwei Zeilenbauer; der Server-Weg geht trotzdem erst mit I0249.

Umfang (`/planung zaehlen I0248`): Archivierte Boards im Reiter der Boardübersicht (I0248) = 8 Bubbles: 3 Standard (~6h), 5 unklar (10–20h). Rest: 6h klar + 10–20h unklar · Richtwerte (ungemessen). Nicht enthalten: I0249 — nur bis Interaction geplant.

- Ergänzung 2026-12-13 (planer, #278): die ersten beiden Bubbles von I0248 heißen jetzt B1378 und B1379 — ihre vorherigen Kennungen hat auf main #286 unter I0252 vergeben; nur Umbenennung, Inhalt unverändert.
