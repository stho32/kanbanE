---
id: R00007
status: Neu
datum: 2026-11-28
---

# R00007: Board ansehen

## Beschreibung

Ein angemeldeter Benutzer sieht nach jeder neuen Anmeldung sofort das Board, auf dem er zuletzt war: seine Spalten in Reihenfolge, je Spalte die Zahl der Karten im Kopf und die ersten Karten in Board-Reihenfolge. Das Board hat eine feste Adresse `#/board/<slug>`, die auch das Neuladen übersteht. Über die API lesen Agenten dasselbe Board und jede Spalte seitenweise bis zur letzten Karte. Ein Board ohne Recht und ein nicht vorhandenes Board sehen gleich aus: „nicht gefunden“.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 2 (Rechte je Board, nur Sichtbares), Zielbild 7 (flüssig bei 1000 Boards und 100 000 Aufgaben), Leitplanken 3 (Oberfläche nur über die API), 6 (Rechte an einer Stelle), 8 und 12 (Abschlussspalte mit 10 000 Karten, API p95 unter 300 ms).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)

## User Stories

Als Mitarbeiter `mi`, der jeden Tag auf demselben Board weiterarbeitet,
möchte ich nach dem Anmelden sofort mein zuletzt benutztes Board mit seinen Spalten und der Zahl der Karten sehen,
damit ich nicht erst suchen muss und auf einen Blick weiß, wie viel in jeder Spalte liegt.

### US-1

**Nach der Anmeldung öffnet das zuletzt benutzte Board**

- **Gegeben** ich habe als `mi` „Entwicklung“ angelegt und geöffnet und habe mich abgemeldet
- **Wenn** ich mich in einem anderen Browser an der Adresse, die auf `#/` endet, wieder anmelde
- **Dann** endet die Adresse auf `#/board/entwicklung`, der Umschalter nennt „Entwicklung“, und ich sehe die Spalten „Zu erledigen“, „In Arbeit“ und „Erledigt“ in dieser Reihenfolge, jede mit der Zahl 0 im Kopf; nach dem Neuladen sehe ich dasselbe

### US-2

**Das zuletzt geöffnete gewinnt**

- **Gegeben** ich habe „Entwicklung“ und danach „Planung“ angelegt und zuletzt `#/board/entwicklung` geöffnet
- **Wenn** ich mich abmelde und wieder anmelde
- **Dann** öffnet sich „Entwicklung“, nicht „Planung“

### US-3

**Ohne Board kein Board**

- **Gegeben** ich bin `mi` und habe noch kein Board angelegt
- **Wenn** ich mich anmelde
- **Dann** nennt der Umschalter „Kein Board“, und die Adresse bleibt `#/`

### US-4

**Ein Client liest das Board über die API**

- **Gegeben** ein Client mit der Sitzung von `mi` und das Board „Entwicklung“
- **Wenn** er `GET /api/boards/entwicklung` sendet
- **Dann** antwortet kanbanE 200 mit den Spalten „Zu erledigen“, „In Arbeit“ und „Erledigt“ in dieser Reihenfolge, jede mit `anzahl` 0 und ohne Karten, und nur „Erledigt“ ist Abschlussspalte

### US-5

**Fremde und unbekannte Boards sehen gleich aus**

- **Gegeben** `mi` hat „Entwicklung“ angelegt, und ich bin als `jb` ohne Recht darauf angemeldet
- **Wenn** ich `#/board/entwicklung` und danach `#/board/gibtsnicht` öffne
- **Dann** lese ich in beiden Fällen „Board nicht gefunden“, die Adresse bleibt stehen, und nichts verrät mir, dass es „Entwicklung“ gibt; öffne ich `#/boards/entwicklung`, lese ich „Seite nicht gefunden“

## Funktionale Anforderungen

- Je Benutzer wird gemerkt, wann er welches Board zuletzt angezeigt bekam. Das gilt über Sitzung, Abmelden und Browserwechsel hinweg (Auftrag: „Das zuletzt benutzte Board wird je Benutzer gemerkt“).
- Die Startadresse `#/` öffnet das zuletzt benutzte Board, das der Benutzer noch sehen darf, unter `#/board/<slug>`. Gibt es keines, nennt der Umschalter „Kein Board“ (wie R00006).
- Die Board-Sicht zeigt die Spalten in Reihenfolge ohne entfernte, je Spalte im Kopf die Zahl **aller** Karten der Spalte und darunter die Karten der ersten Seite in Board-Reihenfolge.
- Board-Reihenfolge heißt: aufsteigende Position innerhalb der Spalte. Die Position selbst verlässt die API nie; die Reihenfolge ist die Reihenfolge der gelieferten Karten, die Fortsetzung ein Cursor.
- Die API liefert Kopf, Zahl und erste Seite je Spalte in einer Antwort und jede weitere Seite einer Spalte über einen eigenen Weg mit Cursor.
- Lesen verlangt mindestens die Stufe „eingeladen“; der Superadmin sieht jedes Board. Ein Board ohne Recht und ein nicht vorhandenes Board ergeben dieselbe Antwort `404 {"fehler": "board.nicht-gefunden"}`.
- Eine unbekannte Adresse (auch `#/boards/<slug>`) bleibt in der Adresszeile stehen und zeigt „Seite nicht gefunden“. Ein Board, das 404 liefert, zeigt „Board nicht gefunden“.
- Merken ist Bedienzustand, kein Fachereignis: es erscheint nicht in der Historie und nicht im Ereignisstrom (ADR-0015 Punkt 1).

## Nicht-funktionale Anforderungen

- Leistung: Die Zahl der Zeilen, die die Datenbank je Seitenaufruf liefert, hängt nicht von der Spaltengröße ab: höchstens `limit` + 1 je Spalte. Kopf und erste Seite bei einer Abschlussspalte mit 10 000 Karten im 95. Perzentil unter 300 ms (Leitplanke 12; grobe Schranke, kein Gate).
- Nebenläufigkeit: Gleichzeitiges Merken desselben Boards durch denselben Benutzer ergibt genau eine Zeile (Upsert unter Sperre, ADR-0015 Punkt 1; gemeinsames Gelerntes „Prüfen-dann-Handeln“).
- Sicherheit: Alle Wege verlangen eine Anmeldung (401 vor 404). Die Sichtbarkeit prüft allein der Helfer von `Rechte` (ADR-0007); auch die Sammlung filtert in der Abfrage, nicht danach.
- Sicherheit: Kein neuer Weg liest einen Anfragekörper; `POST /api/boards/{slug}/benutzt` lehnt einen Körper ab, ohne ihn zu puffern (ADR-0015 Punkt 11).
- Integrität der Zahlen: Cursor und Zahlen sind Text bzw. kleine Ganzzahlen; eine Position über 2^53 kommt nie als JSON-Zahl in den Browser.
- Protokoll: Jede Lese-Antwort protokolliert Board, Seitenform und Zeilenzahl, nie einen Titel.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen sind `mi` und `jb` angemeldete Benutzer ohne Superadmin-Recht; bis I0019 legt die Testsprache beide an (R00005). `mi` hat „Entwicklung“ angelegt (R00006), `jb` hat darauf kein Recht. Karten legt bis I0094 nur die Testumgebung als Plätze an.

### Öffnen und Wiederaufnahme

- [ ] Gegeben `mi` hatte zuletzt „Entwicklung“ geöffnet und hat sich abgemeldet, wenn er sich in einem neuen Browser an `#/` neu anmeldet, dann ist die Adresse `#/board/entwicklung`, der Umschalter nennt „Entwicklung“, und die Sicht zeigt die Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“ in dieser Reihenfolge mit der Zahl 0 im Kopf jeder Spalte; nach dem Neuladen an `#/board/entwicklung` zeigt sie dasselbe. (Browser-E2E: Hot Path Anmelden → Board öffnet)
- [ ] Gegeben `mi` hat „Entwicklung“ um 10:00 und „Planung“ um 10:05 geöffnet (Uhr gestellt), wenn die zuletzt benutzten Boards gelesen werden, dann steht „Planung“ vorn; öffnet er „Entwicklung“ um 10:10 erneut, steht „Entwicklung“ vorn, und es gibt je Board genau eine gemerkte Nutzung. Öffnen 20 Anfragen gleichzeitig „Entwicklung“ für `mi`, sind alle 20 erfolgreich, und es bleibt eine Nutzung. Ohne geöffnetes Board, und für `jb` mit einer Nutzung von „Entwicklung“ ohne Recht darauf (Testumgebung), ist die Liste leer. (Integrationstest gegen `SichtbareBoardsLesen` und `BoardAlsBenutztMerken`, Zeilen gezählt)

### Spalten, Zahl und Karten in Board-Reihenfolge

- [ ] Gegeben in „Zu erledigen“ liegen die Karten A an Position 30, B an 10 und C an 20, die anderen Spalten sind leer, wenn `mi` das Board liest, dann nennen die Köpfe 3, 0 und 0, „Zu erledigen“ liefert B, C, A ohne Fortsetzung, nur „Erledigt“ ist Abschlussspalte, und keine Antwort enthält eine Position. Mit 2 Karten je Spalte liefert „Zu erledigen“ B, C und einen Cursor, der Kopf bleibt 3, und die Folgeseite liefert A ohne Fortsetzung. (Integrationstest gegen `BoardAnsehen` und `KartenSeiteLesen`)
- [ ] Gegeben „Erledigt“ hat 10 000 Karten, wenn `mi` das Board und danach alle Folgeseiten mit je 50 Karten liest, dann nennt der Kopf 10 000, es sind 1 + 199 = 200 Seiten, jede Karte kommt genau einmal, die letzte Seite hat keinen Cursor, und kein Aufruf lässt die Datenbank mehr als 51 Zeilen liefern. Wird nach der ersten Seite eine Karte aus der Spalte genommen, kommt keine doppelt, und die Folge bricht nicht ab. (Integrationstest gegen SQL Server mit Zeilenzähler; Messbestand der Spalte aus ADR-0015)
- [ ] Gegeben `mi`, wenn ein Client Karten je Spalte 0, 200, 201 oder −1, eine Seitengröße der Folgeseite 0, 1, 200 oder 201 und eine Seitengröße der Board-Liste 0, 1, 100 oder 101 anfragt, dann gelten 0 (nur Köpfe mit Zahl), 200, 1, 200, 1 und 100, und die übrigen sind 400 `{fehler}`; ein leerer, ein nicht lesbarer Cursor und ein Cursor aus „In Arbeit“ für „Erledigt“ sind 400 `{fehler}`, eine Spalte eines anderen Boards ist 404. (Unit für die Regel; Akzeptanztest über den API-Treiber)

### Nur Sichtbares

- [ ] Gegeben `jb` ohne Recht auf „Entwicklung“, wenn er `entwicklung`, `gibtsnicht` und `Ungültig!` liest, eine Spalte davon liest oder `entwicklung` als benutzt meldet, dann ist jede Antwort 404 mit Byte für Byte demselben Rumpf `{"fehler": "board.nicht-gefunden"}`, und für `jb` entsteht keine Nutzung; der Superadmin liest „Entwicklung“ mit 200; ohne Sitzung ist die Antwort für `entwicklung` und `gibtsnicht` 401 `{"fehler": "anmeldung.erforderlich"}`. (Akzeptanztest über den API-Treiber, Zeilen gezählt)
- [ ] Gegeben `mi`, wenn ein Client `entwicklung` als benutzt meldet und dabei einen Körper mit `Content-Length: 1` sendet, dann ist die Antwort 413 `{"fehler": "anfrage.zu-gross"}` und es entsteht keine Nutzung; ein chunked gesendeter Körper von 1 MiB wird abgewiesen oder bleibt ungelesen, ohne dass der Speicher des Prozesses um 1 MiB wächst; ohne Körper ist die Antwort 204. (Akzeptanztest über den API-Treiber)

### Fehler sichtbar

- [ ] Gegeben `mi` ist angemeldet, wenn er `#/board/gibtsnicht` und, mit `jb` angemeldet, `#/board/entwicklung` öffnet, dann zeigt die Seite in beiden Fällen „Board nicht gefunden“; öffnet er `#/boards/entwicklung` oder `#/irgendwo`, zeigt sie „Seite nicht gefunden“. In allen vier Fällen bleibt die Adresse unverändert, der Umschalter bleibt bedienbar, und nach dem Neuladen an derselben Adresse zeigt sie dieselbe Meldung. (Browser-E2E: Fehlerpfad durch die Oberfläche)
- [ ] Gegeben das Lesen von „Entwicklung“ antwortet verzögert mit 500, wenn `mi` `#/board/entwicklung` öffnet, dann sieht er „Das Board konnte nicht geladen werden.“ mit „Erneut versuchen“, die Adresse bleibt; antwortet das Lesen danach mit 200, zeigt „Erneut versuchen“ das Board. Antwortet das Merken mit 500 oder gar nicht, bleibt das Board angezeigt, und es erscheint keine Meldung. (Browser-E2E mit verzögert antwortendem Server)
- [ ] Gegeben `mi` hat kein Board, wenn er sich an `#/` anmeldet, dann nennt der Umschalter „Kein Board“, die Adresse bleibt `#/`, und es wird nichts als benutzt gemeldet. (Test gegen das Modul der Oberfläche mit Fake-API; die Sammlung leer ist im zweiten Kriterium belegt)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009, ADR-0013 und ADR-0015:

- Topic `Boards`: `Source/KanbanE.BL/Boards/Ansicht/` mit `BoardAnsehen`, `KartenSeiteLesen`, `SichtbareBoardsLesen`, Leseform und Cursor und dem Lese-Repository (A00028); `Source/KanbanE.BL/Boards/Nutzung/` mit `BoardAlsBenutztMerken` und dem Repository für `BoardNutzung` (A00029).
- Migration: `Source/KanbanE.BL/Migrationen/NNNN_board_ansehen.sql` für `Platz` und `BoardNutzung`, nächste freie Nummer beim Bau (nach der Migration aus I0049).
- Host: `Source/KanbanE.Web/Boards/` mit den Wegen `GET /api/boards`, `GET /api/boards/{slug}`, `GET /api/boards/{slug}/spalten/{id}/karten`, `POST /api/boards/{slug}/benutzt`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/` mit Adressrouter und Board-Sicht (A00030).
- Tests: `Source/KanbanE.BL.Tests/Boards/` (Leseform, Cursor), `Source/KanbanE.BL.IntegrationTests/Boards/` (Repositories, Interactors, Migration) und `Source/KanbanE.AcceptanceTests/` (Testfälle „Board ansehen“, Testumgebung mit Plätzen).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0091–B0100). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Start** `#/` (B0099): `GET /api/boards?sortierung=zuletzt&proSeite=1` → `SichtbareBoardsLesen` (B0097) → erstes Board öffnen oder „Kein Board“
2. **Board lesen** `GET /api/boards/{slug}?kartenProSpalte=50` (B0098) → `BoardAnsehen.Ausfuehren(benutzer, slug, rohwerte)` (B0096)
   - 2.1 Leseform prüfen (B0092): außerhalb der Spanne → `Ungueltig` → 400
   - 2.2 Sichtbarkeit über `Rechte` (A00015): nicht sichtbar oder nicht vorhanden → `NichtGefunden` → 404 `board.nicht-gefunden`
   - 2.3 Spalten mit `COUNT` und erster Seite per `CROSS APPLY TOP (limit + 1)` (B0093)
3. **Folgeseite** `GET /api/boards/{slug}/spalten/{id}/karten?nach=<cursor>&limit=50` → `KartenSeiteLesen` (B0096): Cursor prüfen (B0092), Sichtbarkeit, Keyset `Position > nach` (B0094); fremde Spalte → 404, fremder oder defekter Cursor → 400
4. **Merken** `POST /api/boards/{slug}/benutzt` (B0098, Körpergrenze 0) → `BoardAlsBenutztMerken` (B0097) → Upsert unter `UPDLOCK, SERIALIZABLE` (B0095) → 204; nicht sichtbar → 404, nichts geschrieben
5. **Sicht** (B0099): Spaltenköpfe mit Zahl, Karten der ersten Seite in gelieferter Reihenfolge; nach dem ersten erfolgreichen Zeichnen einmal Merken, dessen Fehler die Sicht nicht ändert; 404 → „Board nicht gefunden“, 5xx → Meldung mit „Erneut versuchen“, unbekannte Adresse → „Seite nicht gefunden“
6. **Akzeptanztest** (B0100): Testsprache „Board ansehen“, Plätze über die Testumgebung, derselbe Testfall gegen API- und Browser-Treiber, wo beide den Ablauf bieten (Leitplanke 10)

Antwort von `GET /api/boards/{slug}` nach ADR-0015 Punkt 3: `{slug, titel, recht, spalten: [{id, name, abschluss, anzahl, karten: [{aufgabe}], weiter}]}`; I0094 ergänzt die Felder der Karten, ohne Weg, Cursor oder Tabelle zu ändern.

Artboard: `Dokumentation/Wireframes/D0007.dc.html` (Dialog D0007 Board). Heute zeigt es unter der Kopfzeile nur die markierte Lücke „Nicht Teil dieses Artboards“; der gestalter zeichnet die Board-Sicht vor dem Bau (Zeichenauftrag im Bericht der Karte #50). Für diesen Slice gelten dann die Board-Sicht mit Spaltenköpfen und Zahl, die Zustände lädt, leere Spalten, Karten der ersten Seite, „Board nicht gefunden“, „Seite nicht gefunden“ und Ladefehler, sowie der Umschalter aus R00006, der das geöffnete Board nennt. Ausgangspunkt ist `Dokumentation/Auftrag/Wireframes/Board.html`.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Migration `NNNN_board_ansehen.sql`; die vier Wege in `KanbanE.Web/Boards/`; der Adressrouter in `index.html` bzw. `seite.js`.

- `Leseform` (DTO, immutable): Karten je Spalte, Limit, Seite, Seitengröße — geprüft.
- `Kartencursor` (DTO, immutable): Spalte und Position; Text nach außen.
- `Leseformpruefung` (Operation, pur): Rohwerte → `Leseform` oder `LeseformUngueltig` mit Grund; Cursor kodieren und lesen.
- `Boardsicht` (DTO, immutable): Slug, Titel, Recht, Spalten mit Id, Name, Abschluss, Anzahl und `Kartenseite`.
- `Kartenseite` (DTO, immutable): Anzahl, Karten, Fortsetzung.
- `Boardleserepository` (Operation, Ressourcenzugriff): `Boardsicht Lies(int boardId, Leseform form)`, `Kartenseite LiesSeite(int boardId, int spalteId, Kartencursor? nach, int limit)`
- `Boardnutzungsrepository` (Operation, Ressourcenzugriff): `void Merke(SqlTransaktion tx, int benutzerId, int boardId, DateTimeOffset zeitpunkt)`, `Boardauswahl ZuletztBenutzte(AngemeldeterBenutzer benutzer, Leseform form)`
- `BoardAnsehen`, `KartenSeiteLesen`, `SichtbareBoardsLesen`, `BoardAlsBenutztMerken` (Integration, Interactors der Interaction): je `Ausfuehren(…)` mit Ergebnis `Gefunden | NichtGefunden | Ungueltig` bzw. `Gemerkt | NichtGefunden`.

### Änderungen an bestehenden Klassen

- `Rechte` (Topic `Boards/Rechte/`, aus I0049): Sichtbarkeitshelfer für ein Board und als Filter der Sammlung (A00015).
- `index.html` / `seite.js`: Adressrouter für `#/`, `#/board/<slug>`, unbekannte Adressen; der Umschalter aus I0049 nennt das geöffnete Board.
- Browser-Test zu I0014 (`AnmeldenUndAbmeldenImBrowserTests`): die Konstante `#/boards/entwicklung` wird `#/board/entwicklung` (ADR-0015 Punkt 10).
- Testsprache und Treiber (B0090): Plätze und Nutzungen über die Testumgebung, Board lesen über API und Browser.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Leseform und Cursor sind pure Logik. Reihenfolge, Zahl, Seitenfolge, Sichtbarkeit und Merken laufen gegen die Interactors auf einer echten Test-Datenbank. Antwortform, Grenzen, 404-Rümpfe, Anmeldung und Körpergrenze laufen über den API-Treiber gegen das echte Programm. Der Browser kommt für den Hot Path (Anmelden → Board öffnet, Neuladen) und für die Fehlerpfade der Sicht zum Einsatz.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Leseformpruefung`: Spannen 0/200/201/−1, 0/1/200/201, 0/1/100/101, Vorgaben, Cursor-Rundlauf mit Position über 2^53, leerer und defekter Cursor.

**Integration:** Migration (Schlüssel, Eindeutigkeit), Lese-Repository mit Plätzen A/B/C und 10 000 Plätzen samt Zeilenzähler, Nutzung mit gestellter Uhr und 20 gleichzeitigen Aufrufen, Interactors mit Sichtbarkeit und Superadmin.
**E2E:** Der API-Treiber prüft Antwortform, Grenzen, 404-Rümpfe Byte für Byte, 401 und 413. Der Browser-Treiber prüft die Wiederaufnahme nach neuer Anmeldung und Neuladen, die Meldungen „Board nicht gefunden“ und „Seite nicht gefunden“ mit stehender Adresse und den Ladefehler mit verzögertem Server.

## Abhängigkeiten

- Abhängig von: R00006 Board anlegen (I0049, rot, im Bau auf `karte/49`) mit `Board`, `Spalte`, `BoardRecht`, Umschalter und `AngemeldeterBenutzer` mit `Id`; R00005 Anmelden und abmelden (I0014) mit Anmeldepflicht und Rückkehr zur zuletzt geöffneten Adresse; ADR-0007, ADR-0013, ADR-0015, A00015, A00024, A00028–A00030.
- Blockiert: I0058 Kontextmenü des Spaltenkopfs, I0060 Spalte zusammenklappen, I0073 Board auf dem Handy, I0075 Spalten anlegen, umbenennen, ordnen und entfernen, I0079–I0081 Termine und Einstellungen, I0094 Aufgabe im Dialog anlegen, I0161 Hauptnavigation und Seitenkürzel (alle `Braucht` I0050); mittelbar I0061 Große Spalte abschnittsweise laden.

## Offene Fragen

- Keine blockierenden. Vorläufig gelten die Empfehlungen (planer, Karte #50; WBS „Offene Fragen“):
  - `Platz` entsteht mit diesem Slice, ohne Schreibweg und ohne Fremdschlüssel auf `Aufgabe`; Plätze legt bis I0094 nur die Testumgebung an. Die User Story prüft deshalb nur leere Spalten; die Reihenfolge der Karten tragen die Kriterien.
  - Ein Cursor aus einer anderen Spalte ist 400 wie ein defekter; der Cursor trägt dafür die Spalte mit (Bestätigung durch den architekt).
  - Bis I0094 zeichnet die Sicht eine Karte als Platzhalter mit gekürzter Kennung (Frage an den product-owner mit dem Artboard).
  - Der Wortlaut „Das Board konnte nicht geladen werden.“ ist Vorschlag; „Board nicht gefunden“ und „Seite nicht gefunden“ stehen in ADR-0015 und A00030.
  - Nachladen beim Blättern, Obergrenze der Karten im DOM und die Browser-Messung mit 10 000 Karten gehören I0061.
  - „Zuletzt benutztes Board“ und „Board-Reihenfolge“ fehlen im Domänenwissen (Frage an den fachspezialist).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Nach R00006 hat `mi` ein Board, verliert es aber mit jedem Neuladen und jeder Anmeldung aus dem Blick, weil die Oberfläche kein aktuelles Board kennt und die Sitzung bei jeder Anmeldung neu beginnt. Merkt kanbanE je Benutzer das zuletzt angezeigte Board in der Datenbank, öffnet `#/` nach jeder Anmeldung und in jedem Browser wieder „Entwicklung“, und eine Adresse `#/board/entwicklung` übersteht das Neuladen. Weil die Zahl im Kopf gezählt und die Karten seitenweise über einen Cursor geliefert werden, hängt die Last nicht an der Spaltengröße: eine Abschlussspalte mit 10 000 Karten öffnet so schnell wie eine leere. Derselbe Leseweg ist das Fundament jeder Karten-Interaction; wer ihn später nachrüstet, muss Aufgabe anlegen, Bewegen und Live-Nachladen umziehen. Die gleiche 404 für Unsichtbares und Unbekanntes verrät niemandem die Boards anderer.

## Missing-Docs

- Wie Kestrel in .NET 10 auf einen chunked gesendeten Körper reagiert, wenn `MaxRequestBodySize = 0` gesetzt ist und der Körper nie gelesen wird (413 oder stilles Verwerfen); ADR-0015 lässt beides zu.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0015):
- Karten und `Platz` erst mit I0094: verworfen, weil das Fertig-Kriterium „je Spalte die Karten in Board-Reihenfolge“ verlangt und Index, Seitenfolge und Zeilenzähler sonst erst mit der ersten echten Karte geprüft würden.
- Nachladen beim Blättern und Messung im Browser mit 10 000 Karten hier: verworfen, weil die WBS dafür I0061 führt und die Oberfläche hier nur die erste Seite braucht.
- Nur die Oberfläche, die API für Agenten später: verworfen, weil die Oberfläche nur über die API spricht (Leitplanke 3) und beide denselben Weg teilen.

**Außerhalb dieses Slices:** Liste und Suche im Umschalter (I0051), Nachladen beim Blättern (I0061), Karteninhalt und erster Schreiber von `Platz` (I0094), Rechte vergeben und entziehen (I0087), 403 für Keys beim Merken (I0028), Live-Nachladen nach Ereignissen (I0070, I0071), Handy-Sicht (I0073), Kürzel `b` (I0161).

**Umfang:** I0050: 10 Bubbles — 5 Standardmuster (2h), 5 unklar (2–4h): 20–30h, ungemessen (die bestätigten Ist-Zeiten aus R00002 und R00003 liegen mit 0,01–0,27 h unter der Untergrenze von 0,4 h je Bubble und sind kein Beleg; Richtwerte wie R00006).
