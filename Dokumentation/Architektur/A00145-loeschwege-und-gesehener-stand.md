---
id: A00145
name: Löschwege und gesehener Stand
code: Source/KanbanE.Web
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Aktiv
herkunft: code
quellen:
  - Source/KanbanE.Web/Boards/Termineendpunkt.cs
  - Source/KanbanE.Web/Boards/Boardklassenendpunkt.cs
  - Source/KanbanE.Web/Boards/Loeschendpunkt.cs
  - Source/KanbanE.Web/Boards/Spaltenendpunkt.cs
  - Source/KanbanE.Web/Aufgaben/Teilaufgabenendpunkt.cs
  - Source/KanbanE.Web/wwwroot/board-termine.js
  - Source/KanbanE.Web/wwwroot/board-loeschen.js
verwandt:
  - A00003
  - A00015
  - A00024
  - A00031
domaene: []
blackbox: "Querschnittssicht über bestehende Wege, keine eigene Laufzeitkomponente; die Wege selbst stehen in ihren Bausteinen."
---

# Löschwege und gesehener Stand

## Verantwortung

Die Sicht hält fest, welcher Weg der API etwas entfernt, ob er den Stand verlangt, den der Mensch vor der Rückfrage gesehen hat, und ob die Oberfläche ihn sendet. Maßstab (Karte #291, Muster aus #79): eine Rückfrage, die einen inzwischen geänderten Gegenstand zeigt, löscht ihn nicht. Bestand `main` 0f32f666, nur gelesen, kein Build.

Muster der Hausantwort (aus #79 und den Boardklassen): der gesehene Stand reist in der Adresse (`?version=n` bei Terminen und Teilaufgaben, `?bezeichnung=…&farbe=…` bei Boardklassen) oder im Körper (`erwartet`); eine Abweichung ergibt 409 `….veraltet` bzw. `klasse.geaendert`, die Oberfläche zeigt den Hinweis und liest nach, die Rückfrage schließt bei Weckruf oder fragt mit dem neuen Stand erneut.

## Schnittstellen

Alle 20 Wege, die Gegenstände entfernen (`MapDelete` und Lösch-POSTs/PUTs; die Zählung 20 meint 19 `MapDelete` mit dem Archivierungs-PUT und den zwei Lösch-POST/PUT, ein Weg je Zeile). „Stand“: P = Pflicht, O = optional (fehlt er, gewinnt der letzte), – = fehlt. „Rückfrage“: Rückfrage der Oberfläche sendet den Stand (S), Rückfrage ohne Stand (R), keine Rückfrage (K). „Weckruf“: schließt die offene Rückfrage bei Änderung durch eine zweite Sitzung. „Test 2 Sitzungen“: Datei:Zeile unter `Source/KanbanE.AcceptanceTests/Testfaelle/`, IT = `KanbanE.BL.IntegrationTests`.

| Nr | Weg | Gegenstand | änderbar | Stand | Rückfrage | Weckruf | Test 2 Sitzungen | Urteil |
|---|---|---|---|---|---|---|---|---|
| 1 | `DELETE /api/boards/{slug}/termine/{id}` | Termin | ja | P `?version` (409 `termin.veraltet`) | S | ja | `Boards/BoardterminImBrowserTests.cs:68`, `Boards/BoardterminApiTests.cs:19`, IT `Boards/Termine/TermineWettlaufTests.cs` | gedeckt |
| 2 | `DELETE /api/aufgaben/{guid}/teilaufgaben/{id}` | Teilaufgabe | ja | O `?version` (409 `teilaufgabe.veraltet`) | K, Rückgängig | – | `Aufgaben/TeilaufgabenEntfernenImBrowserTests.cs:643`, `:469` | gedeckt (Rückgängig) |
| 3 | `POST …/teilaufgaben/entfernen` (bis 100) | Teilaufgaben | ja | O je Eintrag, alles oder nichts | K, Rückgängig | – | wie 2 | gedeckt (Rückgängig) |
| 4 | `DELETE /api/boards/{slug}/klassen/{schluessel}` | Boardklasse | ja (Bezeichnung, Farbe) | O `?bezeichnung&farbe` (409 `klasse.geaendert`) | S | nein, Hinweis nach 409 | `Boards/BoardklassenImBrowserTests.cs:236`, `Boards/BoardklassenApiTests.cs:59` | gedeckt |
| 5 | `PUT /api/boards/{slug}/klassenquelle` (löscht eigene Liste) | Klassenliste des Boards | ja | O `erwartet` (die gesehenen Schlüssel) | S | nein, erneute Frage | `Boards/BoardklassenImBrowserTests.cs:150`, `Boards/BoardklassenApiTests.cs:51` | gedeckt |
| 6 | `DELETE /api/boards/{slug}` | Board samt Spalten, Rechten, Klassen, Terminen, Einstellungen (Aufgaben und Nummern bleiben) | ja (Titel, Karten, Struktur) | – | R: Tippbestätigung der Adresse, Folgen (`karten`, `nurHier`) nur beim Öffnen gelesen | nein | keiner (`Boards/BoardLoeschenImBrowserTests.cs:21,28` nur Fehler und Lesesichten) | Lücke → Karte #293 (sicherheit) |
| 7 | `DELETE /api/boards/{slug}/spalten/{id}` | Spalte (weich) | ja (Name, Stelle) | – | R (nennt Namen, Kartenzahl) | nein | keiner; Karten schützt der Server unter Sperre (409 mit `karten`) | Ausnahme: Server prüft Leere unter Sperre, weich gelöscht, Verlust null |
| 8 | `DELETE /api/anwendungen/{kuerzel}` | Anwendung samt Zuordnungen zu Remotes | ja (Name, Remotes, Kürzel; altes Kürzel bleibt vergeben) | – | R | kein Strom | keiner (`Anwendungsregister/ZuordnungenBrowserTests.cs:78,155` prüfen Zuordnen, nicht Entfernen); Aufgaben mit Herkunft schützt der Server (409) | Lücke → Karte #294 (sicherheit, nach #78) |
| 9 | `DELETE /api/git-remotes/{kuerzel}` | Remote (Kürzel, Name, Basis) | ja, Kürzel wiederverwendbar (`ZuordnungenBrowserTests.cs:155`) | – | R (nennt Kürzel) | kein Strom | keiner (`Anwendungsregister/GitRemotesBrowserTests.cs:192` nur Ändern); zugeordneten Remote schützt der Server | Lücke → Karte #295 (sicherheit) |
| 10 | `DELETE /api/klassen/{schluessel}` (Instanzvorgabe) | Vorgabeeintrag Klasse | ja (Bezeichnung, Farbe) | – | R (nennt Bezeichnung) | kein Strom | keiner | Lücke → Karte #296 |
| 11 | `DELETE /api/signale/{schluessel}` (Instanzvorgabe) | Signaleinrichtung | ja | – | R | kein Strom | keiner | Lücke → Karte #296 |
| 12 | `DELETE /api/aufgaben/{guid}/fortschritt` | Fortschrittswert und Meldung der Aufgabe | ja (PUT) | – | K (Editor „Entfernen“) | Lesung | keiner | Ausnahme: „letzter gewinnt“ ist die Absicht des Editors; der Wert steht **nicht** in der Historie und nicht im Verlauf (ADR-0067 Frage 3: keine Historienzeile; berichtigt 2026-12-16, Karte #113) |
| 13 | `DELETE /api/boards/{slug}/rechte/{kuerzel}` | Recht einer Person (Stufe) | ja (PUT setzt Stufe) | – | nur Selbstentzug R, sonst K | Strom | keiner | Ausnahme: Entzug gilt der Person, wiedervergebbar, Server schützt letzten Administrator (409 `recht.letzter-administrator`) |
| 14 | `DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}` | Zuordnung | nein (Menge) | – (idempotent) | K | – | – | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |
| 15 | `DELETE /api/aufgaben/{guid}/herkunft/{element}` | Zuordnung | nein | – (idempotent) | K, Rückgängig | – | – | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |
| 16 | `DELETE /api/aufgaben/{guid}/signale/{schluessel}` | Zuordnung | nein | – (idempotent) | K | – | – | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |
| 17 | `PUT/DELETE /api/boards/{slug}/archivierung` | Zustand archiviert | nein (Schalter, wiederholbar) | – | K | Strom | – | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |
| 18 | `DELETE /api/benutzer/{kuerzel}` | Benutzer (still gelegt, Zeile bleibt) | ja, Kürzel nie wieder frei | – (409 `benutzer.geloescht` bei Wiederholung) | R (nennt Name) | – | `Benutzerverwaltung/BenutzerLoeschenBrowserTests.cs:211` | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |
| 19 | `DELETE /api/wer/keys/{id}` | eigener API-Key (Widerruf) | nein | – | R | – | – | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |
| 20 | `DELETE /api/sitzung` | eigene Sitzung | nein | – | K | – | – | Ausnahme: Menge, Schalter oder eigene Sache, idempotent bzw. Ziel eindeutig |

Nicht aufgeführt, weil sie ersetzen statt entfernen: `PUT /api/anwendungen/{kuerzel}/remotes` (trägt `basis` als gesehenen Stand), `PATCH` an Aufgaben (Feld leeren).

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md) (Eltern), [A00015 Rechte](A00015-rechte.md), [A00024 Boards](A00024-boards.md), [A00031 Aufgaben](A00031-aufgaben.md)

## Entscheidungen

Stand nach PO-Entscheidung (Karte #291, `AI-Team/po-entscheidungen.md`, Block „#291 Löschwege“). Keine ADR; die Regel steht hier.

**Regel für künftige Löschwege**: Jeder `DELETE` (und jeder Lösch-POST/PUT) eines änderbaren Gegenstands mit eigenem Inhalt trägt den gesehenen Stand (Adresse, `If-Match` oder Körper nach dem Muster oben); Abweichung ergibt 409, der Gegenstand besteht. Die Oberfläche sendet ihn immer, für Agenten ist er optional (fehlt er, gewinnt der letzte; Agenten löschen idempotent), wie bei Termin, Teilaufgabe und Boardklasse. Ausnahme nur für Mengen, Schalter, eigene Sachen und weich Gelöschtes ohne Verlust, und nur mit einer Zeile in der Tabelle oben (Spalte Urteil mit Grund).

Urteile: gedeckt Wege 1–5; Ausnahme Wege 7, 12, 13 und 14–20 (Grund je Zeile); Lücken Weg 6 (#293), 8 (#294), 9 (#295), 10 und 11 (#296).

## Bewertung der Lücken

| Rang | Weg | Schwere | Datenverlust | Szenario |
|---|---|---|---|---|
| 1 | 6 Board löschen | hoch | ja, Board nicht wiederholbar; Aufgaben bleiben, `nurHier`-Aufgaben liegen danach auf keinem Board | Rückfrage zeigt „0 Karten“, eine zweite Sitzung legt 40 Karten an, die Bestätigung löscht trotzdem; auch umbenanntes Board |
| 2 | 8 Anwendung | mittel | ja, Zuordnungen zu Remotes (Pfade, Klonquelle) | zweite Sitzung ordnet neu zu, die alte Rückfrage löscht die neue Zuordnung mit |
| 3 | 9 Remote | mittel | ja, kleiner Eintrag; falsches Ziel möglich | Remote `a` wird zu `c` umbenannt, ein neuer Remote bekommt `a` (Kürzel wird frei), die alte Rückfrage entfernt den neuen |
| 4 | 10, 11 Klasse, Signal (Vorgabe) | niedrig | ja, Bezeichnung und Farbe; Aufgaben bleiben | zweite Sitzung ändert die Farbe, die alte Rückfrage löscht den geänderten Eintrag |
| 5 | 7 Spalte | niedrig | nein, nur leere Spalten, weich gelöscht | zweite Sitzung benennt um, die alte Rückfrage entfernt die leere Spalte unter neuem Namen |
| 6 | 12 Fortschritt, 13 Rechte | niedrig | Fortschritt: ja, nirgends nachlesbar (keine Historienzeile, ADR-0067; nicht im Verlauf der Aufgabe, ADR-0121 Frage 5); Rechte: nein, aber Sicherheitswirkung | Lücke → Karte #293 (sicherheit) |

## Empfehlungen

Vor der PO-Entscheidung; maßgeblich ist der Abschnitt „Entscheidungen“.

(a) nachrüsten, nach dem Muster der Boardklassen (Stand optional in der Adresse, Oberfläche sendet ihn, 409 mit Hinweis):

- **6 Board löschen**: gesehene Folgen `?karten=n&nurHier=m` (Pflicht für die Oberfläche, für Agenten optional), Abweichung ergibt 409 `board.loeschfolgen-veraendert`; der Dialog liest die Folgen nach und verlangt die Bestätigung erneut. Der Titel gehört nicht in den Stand (Tippbestätigung der Adresse bleibt).
- **8 Anwendung**, **9 Remote**: gesehener Stand als ETag der Anwendung bzw. des Remotes (der Kürzelwechsel der Anwendung bindet seine Bestätigung schon per `If-Match` an einen ETag, `Anwendungskuerzelendpunkt.cs`), Abweichung 412 oder 409; für den Remote zusätzlich Auflösung per Id (Vorgabe „nie per Kürzel verweisen“) statt Kürzel.
- **10, 11 Klasse, Signal**: `?bezeichnung&farbe` wie Weg 4 (`Klassenerwartung` wiederverwenden).

(b) Ausnahme, Frage an den product-owner mit Empfehlung:

- Wege 14–20: Gegenstand ohne eigenen Zustand (Menge, Schalter, Widerruf) oder Ziel eindeutig (Kürzel nie wieder frei) und wiederholbar: Ausnahme, kein Stand.
- **7 Spalte** (Empfehlung Ausnahme): der Server prüft die Leere unter Sperre; die einzige Differenz ist der Name, Verlust null.
- **12 Fortschritt** (Empfehlung Ausnahme): keine Rückfrage; der Verlauf hält den Wert **nicht** (ADR-0067, PO #267 (3) und #113 Frage 5: Fortschritt und Kurzstatus schreiben keine Historienzeile); „letzter gewinnt“ ist die Absicht des Editors, der Datenverlust ist gewollt und klein (ein Wert samt Meldung, im Editor sichtbar vor dem Entfernen).
- **13 Rechte entziehen** (Empfehlung Ausnahme): ohne Rückfrage, der Entzug gilt der Person, nicht der Stufe; wiedervergebbar, im Verlauf nachlesbar.

## Offene Fragen

Keine; beide Fragen sind vom PO entschieden (Ausnahmen Wege 7, 12, 13: ja; Stand für Agenten: optional).

## Notizen / Quellen

**Ist**: Bestandsaufnahme `main` 0f32f666: 19 `MapDelete`-Aufrufe plus `POST …/teilaufgaben/entfernen` und `PUT …/klassen/quelle`; die Oberfläche sendet den Stand bei Termin (`board-termine.js:447`), Boardklasse (`board-klassen.js:687`), Quelle (`board-klassen.js:437`) und Teilaufgabe (`aufgabe-teilaufgaben.js:1678`), sonst nirgends. **Soll**: Wege 6, 8–11 nach Muster. **Erster Test je Befundkarte**: zwei Sitzungen, Rückfrage offen, zweite Sitzung ändert (oder legt Karten an), alte Bestätigung ergibt 409 und der Gegenstand besteht.
