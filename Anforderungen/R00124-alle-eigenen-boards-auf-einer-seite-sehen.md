---
id: R00124
status: Erledigt
datum: 2026-12-12
---

# R00124: Alle eigenen Boards auf einer Seite sehen

## Beschreibung

Ein angemeldeter Mensch öffnet über „Alle Boards“ im Umschalter die Boardübersicht und sieht seine aktiven Boards als Liste: je Board Titel, Adresse, eigene Rolle, Karten gesamt, zuletzt benutzt und Nummernkreis, 25 auf einmal mit „Mehr laden“, sortiert nach letzter Nutzung oder Titel und durchsuchbar. Der Reiter „Archiviert (n)“ führt bis I0248 zur bestehenden Archivseite. Die Seite liest nur; Aktionen je Zeile und „Neues Board“ kommen mit I0250 (R00125).

Zahlt ein auf: [Vision](R00000-vision.md) — viele Boards überblicken (Zielbild bis zum Portfolio, Leitplanke 12: 1000 Boards) und „nur Sichtbares, überall“; Wunsch des Auftraggebers nach einer Übersicht über alle Boards (Auftrag #268).

Nicht Umfang: Zeilenmenü und Aktionen, „Neues Board“ auf der Seite (I0250); Reiter „Archiviert“ als Teil der Seite und Wegfall von „Archivierte Boards (n)“ im Umschalter (I0248); Einstieg über „Mehr“ und `g b` (I0161); Rollenfilter, Sortierung nach Kartenzahl, Sammelaktionen (PO #268 (5), (6)).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md)

„Boardübersicht“ und „eigene Rolle (auf einem Board)“ fehlen im Glossar (offen seit R00122, fachspezialist). „Eigene Rolle“ ist die eigene Stufe auf dem Board, angezeigt als „Administrator“, „Bearbeiter“, „Eingeladen“ oder „über Superadmin“.

## User Stories

Personen und Daten: `mi` Mira Imhof sieht 27 aktive Boards, darunter „Altsystem“ (`altsystem`, Administratorin, 3 Karten, davon 1 archiviert, Nummernkreis `alt`, zuletzt benutzt 08.12.2026 09:14), „Bau“ (`bau`, Bearbeiterin, 17 Karten, zuletzt benutzt 11.12.2026 08:42) und „Planung“ (`planung`, eingeladen, nie geöffnet); sie verwaltet ein archiviertes Board. `tk` Tom Kraus hat „Geheim“, das `mi` nicht sieht. `ab` Anna Berg sieht kein Board.

### US-1

**Meine Boards mit dem, was ich über sie wissen muss**

Als `mi`, die viele Boards in verschiedenen Rollen nutzt, möchte ich alle meine aktiven Boards auf einer Seite mit Rolle, Kartenzahl, letzter Nutzung und Nummernkreis sehen, damit ich erkenne, welche ich verwalte und welche veraltet sind.

**Szenario: Übersicht über den Umschalter öffnen**
- **Gegeben** `mi` mit ihren 27 aktiven Boards
- **Wenn** sie im Umschalter „Alle Boards“ wählt
- **Dann** steht die Boardübersicht mit 25 Boards da, „25 Boards angezeigt“ und „Mehr laden“
- **Und** die Zeile „Altsystem“ zeigt „Adresse: altsystem“, „Administrator“, Karten gesamt 3, zuletzt benutzt „08.12.2026, 09:14“ und Nummernkreis „alt“; „Planung“ zeigt „Nie benutzt“

**Szenario: Nur Sichtbares**
- **Gegeben** „Geheim“ von `tk`
- **Wenn** `mi` alle Seiten durchblättert und nach „Geheim“ sucht
- **Dann** erscheint „Geheim“ nie, und die Suche meldet „Keine Boards für „Geheim“ gefunden.“

### US-2

**Ein Board finden**

Als `mi` möchte ich die Liste durchsuchen, nach letzter Nutzung oder Titel ordnen und weitere Boards nachladen, damit ich auch bei vielen Boards schnell das richtige finde.

**Szenario: Suchen**
- **Gegeben** die 27 Boards von `mi`
- **Wenn** sie „Alt“ sucht
- **Dann** steht nur „Altsystem“ da, mit „Reihenfolge: beste Treffer zuerst“
- **Und** „Suche leeren“ zeigt wieder die ersten 25 in der gewählten Reihenfolge

**Szenario: Nachladen**
- **Gegeben** die ersten 25 Boards stehen da
- **Wenn** `mi` „Mehr laden“ wählt
- **Dann** stehen 27 Boards da (25 + 2), „Mehr laden“ ist fort, und der Fokus steht auf dem ersten neuen Board

### US-3

**Leere Liste, Fehler und abgelaufene Sitzung**

Als `ab`, die neu ist, oder als `mi` bei einer Störung möchte ich verstehen, warum keine Liste da ist, und es erneut versuchen können, damit ich nicht vor einer leeren Seite rate.

**Szenario: Kein Board**
- **Gegeben** `ab` sieht kein Board
- **Wenn** sie die Boardübersicht öffnet
- **Dann** steht „Kein Board gefunden.“ mit „Lege ein neues Board an, um loszulegen.“

**Szenario: Laden schlägt fehl**
- **Gegeben** der Server antwortet beim Nachladen der zweiten Seite mit einem Fehler
- **Wenn** `mi` „Mehr laden“ wählt
- **Dann** bleiben die 25 Boards stehen, „Boards konnten nicht geladen werden.“ erscheint mit „Erneut versuchen“
- **Und** „Erneut versuchen“ lädt dieselbe zweite Seite

## Funktionale Anforderungen

- Adresse `#/boards`; Einstieg „Alle Boards“ als letzte Zeile des Umschalters, immer vorhanden; „Archivierte Boards (n)“ bleibt bis I0248 davor.
- Je Board eine Zeile mit Titel als Verweis aufs Board, Adresse, eigener Rolle, Karten gesamt, zuletzt benutzt bzw. „Nie benutzt“ und Nummernkreis.
- 25 Boards je Abruf, „Mehr laden“ nur, wenn es weitere gibt; keine Gesamtzahl.
- Sortierung „Zuletzt benutzt“ (Vorgabe) oder „Titel“; mit Suchtext gilt die Trefferfolge des Umschalters.
- Reiter „Aktiv“ (aktuell) und „Archiviert (n)“; n zählt die archivierten Boards, die der Mensch verwaltet; der Reiter öffnet bis I0248 die bestehende Archivseite.
- Die Seite liest nur über `GET /api/board-uebersicht`; sie ändert nichts, auch nicht die letzte Nutzung.

## Nicht-funktionale Anforderungen

- Sicherheit: Titel, Adressen, Namen und Nummernkreise nur als Text; ein Verweis nur nach der Slug-Prüfung.
- Benutzerfreundlichkeit: Fokus beim Einstieg auf der Überschrift; Reiter sind Verweise mit Markierung des aktuellen; Ladezustände höflich angesagt, Fehler als Meldung; 360 px ohne fehlende Angabe; hell und dunkel (Artboard D0020).
- Performance: ein Abruf je Seite; die Antwortzeit des Wegs ist in R00122 gemessen.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Die Logik des Lesens (Sichtbarkeit, Rolle, Zählung, Sortierung) ist in R00122 am Interactor abgenommen; hier wird die Seite als Adapter geprüft — reine Abbildungen ohne Server (node), Verhalten im Browser (Fokus, Ansage, DOM-Sicherheit, Zustände).

Fertig-Kriterium (wörtlich): Gegeben `mi` sieht 27 aktive Boards — darunter „Altsystem“ als Administratorin (3 Karten, Nummernkreis `alt`), „Bau“ als Bearbeiterin und „Planung“, das sie nie geöffnet hat — und verwaltet ein archiviertes Board, wenn sie über „Alle Boards“ im Umschalter die Boardübersicht öffnet, dann stehen 25 ihrer Boards je mit Adresse, eigener Rolle, Karten gesamt, zuletzt benutzt (bei „Planung“ „Nie benutzt“) und Nummernkreis da, „Mehr laden“ hängt die übrigen 2 an, die Suche „Alt“ zeigt nur „Altsystem“, der Reiter heißt „Archiviert (1)“ und führt zur bestehenden Archivseite, und kein Board, das sie nicht sieht, erscheint.

### Liste und Zeile

- [x] **Erster Test** (Browser, echtes Programm): Gegeben `mi` mit 27 aktiven Boards, wenn sie „Alle Boards“ im Umschalter wählt, dann steht die Boardübersicht mit 25 Boards und „25 Boards angezeigt“ da, der Fokus auf „Boardübersicht“; nach „Mehr laden“ stehen 27 da (25 + 2), und der Fokus steht auf dem ersten neuen Board.
- [x] Gegeben „Altsystem“ mit 2 aktiven und 1 archivierten Karte, wenn `mi` die Übersicht öffnet, dann zeigt seine Zeile Karten gesamt 3 (2 + 1) und „Die Kartenzahl umfasst auch archivierte Karten.“ steht über der Liste. (Browser)
- [x] Gegeben je ein Board, auf dem der Mensch Administrator, Bearbeiter, eingeladen und Superadmin ohne eigenes Recht ist, und eines, das er nie geöffnet hat, wenn er die Übersicht öffnet, dann trägt jede Zeile die passende Rolle („Administrator“, „Bearbeiter“, „Eingeladen“, „über Superadmin“) und bei letzter Nutzung Datum mit Uhrzeit bzw. „Nie benutzt“ — abgetastet über alle Rollen. (node)
- [x] Gegeben ein Board mit dem Titel `<img src=x onerror=alert(1)>`, wenn `mi` die Übersicht öffnet, dann steht der Titel als Text in der Zeile und nichts wird ausgeführt. (Browser)
- [x] Gegeben „Geheim“ von `tk`, wenn `mi` alle Seiten durchblättert und nach „Geheim“ sucht, dann erscheint es nie, und die Suche meldet „Keine Boards für „Geheim“ gefunden.“ mit „Suche leeren“. (Browser)

### Finden

- [x] Gegeben „Bau“ zuletzt benutzt am 11.12., „Altsystem“ am 08.12. und „Planung“ nie, wenn `mi` nach „Zuletzt benutzt“ ordnet, dann steht „Bau“ vor „Altsystem“ und „Planung“ hinter allen benutzten; nach „Titel“ steht „Altsystem“ vor „Bau“ vor „Planung“; jeder Wechsel beginnt wieder bei den ersten 25. (Browser)
- [x] Gegeben die 27 Boards von `mi`, wenn sie „Alt“ sucht, dann steht nur „Altsystem“ da mit „Reihenfolge: beste Treffer zuerst“, und eine spätere Antwort auf einen früheren Suchtext ersetzt das Ergebnis nicht. (Browser, verzögert antwortender Fake)

### Zustände und Einstieg

- [x] Gegeben `ab` sieht kein Board, wenn sie die Übersicht öffnet, dann steht „Kein Board gefunden.“ mit „Lege ein neues Board an, um loszulegen.“; gegeben der Server antwortet beim Nachladen mit einem Fehler, dann bleiben die 25 Boards stehen, „Boards konnten nicht geladen werden.“ erscheint mit „Erneut versuchen“, und das lädt dieselbe Seite; gegeben die Sitzung ist abgelaufen, dann erscheint die Anmeldung statt einer Fehlermeldung. (Browser, verzögert antwortender Fake)
- [x] Gegeben `mi` verwaltet ein archiviertes Board, wenn sie die Übersicht öffnet, dann heißt der zweite Reiter „Archiviert (1)“ und öffnet die bestehende Archivseite; für `tk` ohne verwaltetes archiviertes Board heißt er „Archiviert (0)“. (Browser)
- [x] Gegeben der Umschalter mit Boards, mit einer Suche ohne Treffer und bei null archivierten Boards, wenn `mi` ihn öffnet, dann ist „Alle Boards“ jedes Mal die letzte Zeile, mit Pfeiltasten erreichbar, und öffnet die Übersicht; bei archivierten Boards steht „Archivierte Boards (n)“ direkt davor. (Browser)

## Betroffene Verzeichnisstruktur

Seite in `Source/KanbanE.Web/wwwroot/boards.js` und `boards.css` mit Abschnitt in `index.html` (A00132); Umschalter in `board-wechsel.js`; reine Abbildungen als node-Tests unter `Werkzeuge/Tests/`; Browser-Tests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`.

## Technische Überlegungen

### Ablauf

1. **Einstieg**: Router in `seite.js` erkennt `#/boards` (wie `archiv.istRoute`), zeigt den Abschnitt, Fokus auf die Überschrift.
2. **Abfrage bilden** aus Suchtext, Sortierung, Seite (`proSeite=25`, ohne `sortierung` bei Suchtext).
3. **Abrufen** `GET /api/board-uebersicht` → `{boards, weiter, archivierte}`.
   - 3.1 401 → Anmeldeseite; 5xx/Netz → Fehlerzustand mit „Erneut versuchen“ für dieselbe Seite.
   - 3.2 Überholte Antworten verwerfen (Zähler der Anfrage wie im Umschalter).
4. **Zeichnen**: je Zeile bauen, anhängen bzw. ersetzen; Reiterzahl aus `archivierte`; Ansage.

### Grobentwurf (Vorplanung, Bubbles B1268–B1273 der WBS; welche es am Ende werden, entscheidet der entwickler)

- B1268 Testfall: Welt über die API → Browser-Testfälle je Kriterium
- B1269 Route und Reiter: Adresse → Seite und erster Abruf
- B1270 Zeile: `Boarduebersichtszeile` → DOM-Zeile (pur)
- B1271 Abfrage: Seitenzustand → Abfrage (pur)
- B1272 Laden und Zustände: Abfrage → Antwort/Fehler → Listenzustand
- B1273 „Alle Boards“: Optionen des Umschalters → plus feste letzte Zeile → `#/boards`

Artboard: `Dokumentation/Wireframes/D0020.dc.html` — für diesen Slice `#aktiv`, `#suche`, `#laedt`, `#nachladen`, `#leer`, `#keine-treffer`, `#fehler`, `#sitzung` und die Notiz (ohne Zeilenmenü und „Neues Board“); `Dokumentation/Wireframes/D0007.dc.html` Zeile „Alle Boards“. Wortlaute bindend nach PO #268 (8).

**Wichtige Einstiegsstellen:** Router `seite.js`; Umschalter `bindeBoardwechsel` (`board-wechsel.js`); `index.html` (neuer Abschnitt, Skript).

- `kanbanE.boards` (Integration) — Seite: `istRoute()`, `zeige()`, `verwirf()`, `beendeSitzung()` wie `kanbanE.archiv`
- Zeilenbau und Abfragebildung als pure Funktionen, für node-Tests exportiert wie in `spalten-menue.js`

### Änderungen an bestehenden Klassen

- `board-wechsel.js`: feste letzte Option „Alle Boards“ (auch ohne Treffer).
- `seite.js`: Sichtbarkeit des neuen Abschnitts.
- `archiv.js` bleibt unberührt.

## Tests

Nach `test-pyramide`. Interactor und Server-Weg sind in R00122 abgenommen; hier keine neue Server-Logik.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Zeilenbau (Rolle, Datum, „Nie benutzt“, Slug-Prüfung) und Abfragebildung (node).
**Integration:** keine neue.
**E2E:** Browser gegen das echte Programm für Einstieg, Nachladen mit Fokus, DOM-Sicherheit, Zustände; begründet durch Browser-Eigenes (Fokus, Ansage, DOM) und den Weg „Board finden“. Mindestens ein Test mit verzögert antwortendem Fake für Nachladen und Suche.

## Abhängigkeiten

- Abhängig von: I0246 Boardübersicht über die API lesen (gruen, R00122); I0051 Board wechseln (gruen, R00013) — Umschalter.
- Blockiert: I0250 Boards aus der Boardübersicht verwalten und anlegen (R00125); I0248 Archivierte Boards im Reiter der Boardübersicht.

## Offene Fragen

- Glossar „Boardübersicht“, „eigene Rolle“: Auftrag an den fachspezialisten (seit R00122); hält nichts auf.

## Manuelle Vorbereitungstätigkeiten

- Keine. Angriffsmatrix nicht nötig: die Seite liest nur über den geprüften Weg aus I0246.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Frage des Auftraggebers nach einer Übersicht über alle Boards: heute erreicht man Boards nur über den Umschalter, der Titel und Adresse zeigt, aber weder Rolle noch Kartenzahl noch letzte Nutzung. Wenn eine Seite den seit I0246 vorhandenen Lese-Weg Zeile für Zeile darstellt, dann sieht der Mensch auf einen Blick, welche Boards er verwaltet (Rolle), welche brachliegen (zuletzt benutzt, Karten gesamt) und wie sie sich unterscheiden (Adresse, Nummernkreis) — das ist die Grundlage für jede Aufräumentscheidung. Der Schnitt „erst lesen“ liefert diesen Nutzen ohne neues Schreibrisiko und legt Zeile, Liste und Zustände fest, auf die die Aktionen in I0250 unmittelbar aufsetzen. Der Hebel ist die Seite und nicht ein breiterer Umschalter, weil eine Verwaltungsliste Platz für sechs Angaben je Zeile, Sortierung und Nachladen braucht, die ein Auswahlfeld nicht trägt.

## Missing-Docs

- Keine.

## Notizen

Schnitt nach dem architekt (#277, A00132 „Umsetzung in zwei Features“, ADR-0081 Ergänzung 2026-12-12); Varianten der Seite in ADR-0081, hier keine neue Wahl.

- Verworfen — Seite mit Aktionen in einer Karte (PO #268 (7) als erste Wahl): etwa 14 Bubbles, über der Faustregel 8; der Rückfall der PO-Entscheidung („2 vorn, 3 unmittelbar danach“) gilt.
- Verworfen — Reiter „Archiviert“ schon hier als Teil der Seite: das ist I0248 und zöge den Rückbau von `archiv.js` vor.
- Entschieden (planer): die Seite ohne „Neues Board“ und ohne Zeilenmenü; Leerzustand nennt trotzdem „Lege ein neues Board an, um loszulegen.“ (Wortlaut PO #268 (8)), angelegt wird bis I0250 über den Umschalter.

Umfang (`/planung zaehlen I0247`): Alle eigenen Boards auf einer Seite sehen (I0247) = 6 Bubbles: 4 Standard (~8h), 2 unklar (4–8h). Rest: 8h klar + 4–8h unklar · Richtwerte (ungemessen). Nicht enthalten: I0248, I0249 — nur bis Interaction geplant.
