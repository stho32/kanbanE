# ADR-0083: Anwendungen binden — Bindungstabelle je Board und Anwendung über die Id, ein Weg je Bindung, nur Administrator mit Sitzung, der Kopf der Sicht nennt Kürzel und Name, Entfernen zählt aktive und archivierte Boards

**Status**: Akzeptiert — die Fragen 1 und 2 unten gelten nach Empfehlung bis zur Antwort des PO
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #78 I0078, Lauf 78-architekt-1)
**Kontext-Anforderung**: — (WBS I0078 „Anwendungen binden“, D0008; DoD aus ADR-0066 Entscheidung 4; Vertrag aus ADR-0040 Frage 2; Planlücke PO-Suche 2026-12-01 Fund 12)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build); Bestand am Quelltext von `karte/78` (= `main`) gelesen. Vermutung, die der erste Bau-Test belegt: Binden, Entfernen der Anwendung und Duplizieren verklemmen sich in keiner Haken-Reihenfolge (Entscheidung 5).
**Ergänzt**: ADR-0040 (löst den Vertrag „409 `anwendung.gebunden`“ ein), ADR-0049 (Bindung verweist auf `Anwendung.Id`), ADR-0064 (nur Sitzung), ADR-0066 (Kopierschritt, Wächter), ADR-0071 (Board löschen), ADR-0073 (Fehlerform), ADR-0078 (Zugang und Abweisungsfolge). Parallel: ADR-0082 (Klassen des Boards, Karte #77) — gleicher Reiter, gleicher Zugangsbaustein, gleiche Weckruf-Regel.

## Kontext

Kriterium (WBS I0078): Gegeben das Register mit `kd` und `gw`, wenn ein Administrator „Entwicklung“ an `kd` bindet, dann nennt das Board `kd`; ein Board ohne Bindung ist an keine Anwendung gebunden, auch wenn nur eine registriert ist, und ein nicht registriertes Kürzel wird mit 400 abgewiesen. Eine Kopie des Boards (I0084) ist an dieselbe Anwendung gebunden. Planlücke (Kommentar des Directors): der Board-Kopf zeigt die gebundenen Anwendungen.

**Bestand** (`main`, gelesen 2026-12-12):

| Frage | Befund | Fundstelle |
|---|---|---|
| Register | `dbo.Anwendung (Id IDENTITY PK, Kuerzel BIN2 UNIQUE, Name, Repository, …)`; Lesestelle `Anwendungsauskunft`; Entfernen zählt unter `UPDLOCK, HOLDLOCK` die Herkünfte der Aufgaben und liefert 409 `anwendung.verwendet`; der Setzer einer Herkunft hält vorher den Primärschlüssel der Anwendung (I0108 E6) | `AnwendungRepository.cs:50–75, 175–200`, ADR-0040, ADR-0049 |
| Bindung | gibt es nicht; ADR-0040 hat den Vertrag festgelegt: Fremdschlüssel ohne Kaskade, 409 `anwendung.gebunden` mit Zahl der Boards, der Superadmin soll Bindungen lösen können | ADR-0040 Frage 2 |
| Vorlage | `Board.html` zeigt im Kopf neben dem Titel die Chips `kd: kanbanD`, `gw: gitreviewA`; `BoardEinrichten.html` hat den Abschnitt „Anwendungen“ mit **einer Ankreuzliste** der Register-Einträge („Register pflegt der Superadmin“) — also mehrere Anwendungen je Board, nicht eine | `Dokumentation/Auftrag/Wireframes/` |
| Artboard | D0008 führt den Reiter „Anwendungen“ nur als deaktivierten Reiter; kein Inhalt. D0007 kennt den Kopf ohne Chips | `D0008.dc.html`, `D0007.dc.html` |
| Zugang | `Boardeinstellungszugang` (Sitzung → sichtbar 404 → Stufe 403 → Sperre der Boardzeile → Recht unter der Sperre; aus dem `Spaltenzugang` von #75 verallgemeinert, ADR-0082) | ADR-0078 Entscheidung 8, ADR-0082 Entscheidung 5 |
| Kopie | `Boardteile` (Wächter): jede Boardtabelle ist `KopierterBoardteil` oder `NichtKopiert` mit `BleibtBeimLoeschenWeil` | `Boardteile.cs` |
| Boardlesen | `Boardsichtantwort.Aus(sicht, klassen, signale)`: der Host fügt die Teile zusammen | `Boardsichtantwort.cs` |

**Kräfte / Szenarien (mit Maß)**:
1. **Verweis überlebt Umbenennen** — Ändert der Superadmin `kd` in `kx` (I0201), zeigt der Kopf nach dem Neuladen `kx`, ohne dass eine Bindungszeile angefasst wird (Probe: Zeilen von `BoardAnwendung` vor und nach dem Wechsel byte-gleich).
2. **Nie gebunden an Nichts** — nach k beliebigen gleichzeitigen Binden-, Entfernen- und Kopierversuchen zeigt keine Bindungszeile auf eine entfernte Anwendung (Probe: Fremdschlüssel plus Wettlauf in beiden Haken-Reihenfolgen, 0 Verklemmungen).
3. **Kein Orakel, keine Fremdeinrichtung** — wer das Board nicht sieht, erfährt weder Bindungen noch ihr Fehlen; wer es nur sieht, bindet nicht (Probe: Angriffsmatrix).
4. **Kein Sackgassenzustand** — eine Anwendung, die nur noch an Boards hängt, die niemand mehr einrichten kann, bleibt entfernbar (Probe: Entfernen mit gelöschtem Board gelingt, mit archiviertem Board 409 mit Zahl).
5. **Eine Wahrheit im Kopf** — Boardlesen, Kopf und Reiter zeigen für dasselbe Board dieselben Anwendungen (Probe: ein Leser, Allquantor über Boards mit 0, 1, 2 Bindungen).

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Spalte `Board.AnwendungId INT NULL → Anwendung.Id` (höchstens eine) | keine neue Tabelle, eine Anweisung beim Lesen | widerspricht der Vorlage (Ankreuzliste, zwei Chips im Kopf); „Anwendungen“ im Namen der Karte; ein Board über zwei Repositories (z. B. Client und Dienst) wäre nicht abbildbar; die Spalte gehört dem Besitzer `Boards`, der Fremdschlüssel zöge `Boards` in die Hoheit des Registers |
| **B** | **Tabelle `dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId)`, `PK (BoardId, AnwendungId)`, `FK BoardId → Board`, `FK AnwendungId → Anwendung.Id` ohne Kaskade, Index `(AnwendungId, BoardId)` für das Zählen.** Gewählt | n:m wie die Vorlage; Verweis per Id (ADR-0049, Szenario 1); keine Zeile = nicht gebunden („auch wenn nur eine registriert ist“ ist damit Bauart, kein Sonderfall); die Datenbank hält Szenario 2 | eine Migration; Lesen mit Join auf das Register |
| C | Text: Spalte oder JSON mit Kürzeln | schnell gebaut | verstößt gegen ADR-0049 und die Schemaregel (B0504); Umbenennen zerreißt die Bindung; kein Fremdschlüssel (Szenario 2 nur im Code) |
| D | Bindung als Eintrag der Rechte oder Einstellungen des Boards (Schlüssel/Wert) | wiederverwendbar für I0079–I0081 | Verweis per Id nicht ausdrückbar; Wertregeln im Code statt im Schema; mischt Einstellungen mit Verweisen |

**Festlegungen zu B**: Besitzer ist das Board-Topic **`KanbanE.BL/Boards/Anwendungen`** (Bindung ist Einstellung des Boards, wie `Boards/Spalten` und `Boards/Info`); das Register bleibt Besitzer von `dbo.Anwendung` und kennt `BoardAnwendung` nur als Leser zum Zählen — dasselbe Muster wie `AufgabeHerkunft` (`ZaehleAufgabenMitHerkunft`), kein Ring (`Anwendungsregister` nutzt kein Boardtyp, nur eine SQL-Anweisung auf die Tabelle; Wächter wie für die Herkunft). Zeilen werden nie aktualisiert, nur angelegt und gelöscht. Migration: nächste freie Nummer zum Bauzeitpunkt über alle Zweige (heute nach `0038`, `karte/77` nimmt eine davor; prüfen), nur `CREATE TABLE`, **kein Rückfüllen**: bestehende Boards sind ungebunden.

### Entscheidung 2 — Wege

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | `PUT /api/boards/{slug}/anwendungen {kuerzel: [...]}` ersetzt die Menge | ein Aufruf je Formular | zwei Administratoren überschreiben einander still (verlorene Bindung); Ereignis je Änderung muss aus dem Unterschied gerechnet werden; ein unbekanntes Kürzel in der Menge lässt alles scheitern |
| **B** | **`PUT /api/boards/{slug}/anwendungen/{kuerzel}` bindet, `DELETE …/{kuerzel}` löst; je Bindung ein Weg.** Gewählt | Handlungen vertauschen sich (zwei gleichzeitige Binden verschiedener Anwendungen gehen beide durch); gleiche Handlung schreibt nichts (idempotent); ein Ereignis je Handlung; passt zur Ankreuzliste (ein Klick, ein Weg) | zwei Aufrufe für zwei Änderungen |
| C | `POST` mit Kürzel im Körper, `DELETE` je Kürzel | Kürzel im Körper statt im Pfad | Kürzel im Pfad ist schon Pfadwert-geprüft (A00130); Körper brächte unbekannte Felder und 415 ohne Gewinn |

**Gewählt B.** Antworten: `PUT` → `200 {anwendungen: [{kuerzel, name}]}` (Zustand danach, nach Kürzel); `DELETE` → `204`; beide ohne Körper (ein nicht leerer Körper → `400 anfrage.ungueltig`, wie bei `DELETE` der Spalten). Bindet `PUT` eine schon gebundene Anwendung oder löst `DELETE` eine nicht gebundene: gleicher Erfolg, nichts geschrieben, kein Ereignis, kein Weckruf.

### Entscheidung 3 — Recht, Zugang, Abweisungsfolge

Nur Sitzung, nur Administrator des Boards oder Superadmin; **kein** `.AuchMitKey()` (ADR-0064: Boardrecht ja; ein Agent braucht den Weg für seine Arbeit an Karten nicht — I0046; Schaden eines gestohlenen Keys: ein Board verlöre oder behielte eine Herkunftsanzeige). Der Superadmin löst Bindungen **anderer** Boards auf demselben Weg (er sieht jedes aktive Board, `Darf(…, Administrator)` ist für ihn wahr) — das beantwortet die offene Frage der WBS (Empfehlung PO/Director #24). Zugang: der gemeinsame `Boardeinstellungszugang` (ADR-0082; ist er beim Bau noch `Spaltenzugang`, ruft I0078 den, nicht eine Kopie). Folge:

401 → Key `403 anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board) → Pfad (`slug`; `kuerzel` nach `Anwendungskuerzel`, sonst `400 anwendung.kuerzel-ungueltig`, vor jeder Abfrage) → Board nicht sichtbar, gelöscht oder archiviert `404 board.nicht-gefunden` → sichtbar ohne Administrator `403 recht.fehlt` → nicht leerer Körper `400 anfrage.ungueltig` → Kürzel nicht im Register **`400 bindung.anwendung-unbekannt`** (Kriterium; nach dem Recht, damit kein Fremder das Register abtastet — das Register ist ohnehin für jeden lesbar, die Reihenfolge folgt dem Muster) → Erfolg. Alles nach der Sperre der Boardzeile (`UPDLOCK, ROWLOCK`), das Recht unter der Sperre noch einmal gelesen (ADR-0066 Entscheidung 3). Ein Wechsel des Kürzels zwischen Pfadprüfung und Sperre ist unschädlich: aufgelöst wird unter der Sperre der Anwendung (Entscheidung 5).

### Entscheidung 4 — Lesen und Kopf der Sicht

`GET /api/boards/{slug}` trägt neu `anwendungen: [{kuerzel, name}]` (nach Kürzel binär, leer für ein ungebundenes Board) für **jeden, der das Board sieht**, auch mit Key und als Eingeladener. Nie `repository` und nie Zuordnungen (Remotes): der Kopf braucht sie nicht, und der Repository-Text wird nirgends aufgerufen (ADR-0040). Eine Lesestelle: `Anwendungsbindungen.LiesAsync(boardId)` (eine Anweisung mit Join auf `dbo.Anwendung`; Kürzel und Name sind damit immer die aktuellen); der Host fügt sie wie Klassen und Signale in `Boardsichtantwort.Aus(…)` ein. Die Oberfläche zeigt im Kopf neben dem Titel je Anwendung einen Chip „kd: kanbanD“ als **Text** (`textContent`, X00013), nicht klickbar, nie als Link. Zeigt D0007 sie noch nicht, ist das Artboard zu ergänzen (Entscheidung 8).

### Entscheidung 5 — Entfernen einer Anwendung, Sperrfolge, Wettläufe

- **Entfernen** (`AnwendungRepository.EntferneUnterSperreAsync`, Register): nach der Registersperre und dem Lesen der Id zählt eine Anweisung unter `UPDLOCK, HOLDLOCK, FORCESEEK` die Bindungen — getrennt nach **aktivem** und **archiviertem** Board (Join auf `dbo.Board` **ohne** Sperrhinweis, RCSI; sonst Wartekreis mit dem Binder, der Board vor Anwendung nimmt). Ist eine Zahl > 0: `409 anwendung.gebunden` mit `boards` (aktive) und `archiviert`; sonst werden Bindungen **gelöschter** Boards in derselben Transaktion gelöscht (sie sind unwirksam und von niemandem lösbar, Szenario 4; wie die Zuordnungen der Remotes) und die Anwendung entfernt. Der Fremdschlüssel bleibt ohne Kaskade und ist der zweite Riegel: eine Verletzung 547 zwischen Zählen und Löschen wird zu 409 (Ausgang `Gebunden`).
- **Binden** (Board-Topic): nach der Boardsperre und der Rechteprüfung nimmt der Binder wie der Herkunftssetzer den **Primärschlüssel der Anwendung** (`UPDLOCK, HOLDLOCK, FORCESEEK`, löst Kürzel → Id und `400 bindung.anwendung-unbekannt` in einem Schritt) bis zum Commit; danach `INSERT … WHERE NOT EXISTS`. So wartet das Entfernen auf den Binder oder zählt dessen Zeile.
- **Duplizieren**: der Kopierschritt sperrt vor dem Kopieren die Anwendungen der Vorlage (`SELECT … FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK) WHERE Id IN (Bindungen der Vorlage)`) und kopiert dann in einer Anweisung. Sperrfolge für alle Schreiber: **Boardzeile → Anwendung (Primärschlüssel) → Bindungszeilen**; das Entfernen nimmt nie die Boardzeile (nur Lesen unter RCSI) — kein Wartekreis.
- **Gelöschte Anwendung nach dem Kopf-Lesen**: nicht möglich ohne Bindungen; ein Board mit Bindung hält die Anwendung (Szenario 2).
- Erster Test: Integration gegen SQL Server, zwei Haken-Reihenfolgen (Haken im Binder nach dem Auflösen; Haken im Entfernen nach dem Zählen), genau eine Handlung gewinnt, 0 verwaiste Bindungen, 0 Verklemmungen; Mutant: `UPDLOCK` am Primärschlüssel beim Binder entfernt → Probe rot.

### Entscheidung 6 — Duplizieren (DoD aus ADR-0066)

`Boardteile` bekommt den Eintrag `dbo.BoardAnwendung` → `KopierterBoardteil` (Schritt `BindungenKopierenAsync`, Besitzer `Boards/Anwendungen`, kopiert `AnwendungId`, ersetzt `BoardId`, `GebundenAm`, `GebundenVonBenutzerId`; eine mengenorientierte Anweisung, ohne Abbildung — die Identität der Anwendung ist instanzweit); `BleibtBeimLoeschenWeil`: „Die Bindung bleibt gespeichert und ist unwirksam; sie hält die Anwendung nicht fest (Entfernen löscht sie).“ Zeile im Wächter-Fixture mit zwei Bindungen; Akzeptanzzeile „Kopie trägt die Einstellung“ (Vorlage an `kd` und `gw`, Kopie an beiden; Vorlage ohne Bindung → Kopie ohne). Die Kopie schreibt `GebundenVonBenutzerId` = Kopierer. Lesbarkeit für Eingeladene: der Kopf zeigt die Chips.

### Entscheidung 7 — Ereignisse und Live

`BoardEreignis` bekommt die Arten `board.anwendung-gebunden` und `board.anwendung-geloest` (`NeuerWert`/`AlterWert {anwendungId}` per Id, ADR-0049; Kürzel steht nicht im Verlauf, damit ein Wechsel (I0201) den Verlauf nicht umschreiben muss); nach dem Commit meldet der Verteiler dieselbe Art in den Strom des Boards, Rahmen **ohne** Inhalt (`ZusatzfelderJeArt` leer). Offene Sichten laden bei dieser Meldung das Board neu (Kopf, Reiter). Ein Kürzelwechsel oder eine Namensänderung im Register weckt niemanden (Bestand: Register meldet nicht in den Strom); der Kopf zeigt sie beim nächsten Laden. Protokoll: `board.bindung gebunden|geloest boardId=… anwendungId=…` ohne Name ([X00001](../Architektur/Aspekte/X00001-logging-und-diagnose.md)).

### Entscheidung 8 — Oberfläche

Reiter **„Anwendungen“ unter „Einrichten“** (im Artboard D0008 als deaktivierter Reiter bereits eingezeichnet; Vorlage `BoardEinrichten.html`, Abschnitt „Anwendungen“): Ankreuzliste der Register-Einträge mit Kürzel (Festschrift) und Name, Hinweis „Register pflegt der Superadmin“; ein Klick sendet `PUT` bzw. `DELETE` und zeigt den Zustand der Antwort (nicht optimistisch); leeres Register → Hinweis; Fehler 403/404/400 in Worten, Zustand wird neu geladen. Quelle der Liste ist `GET /api/anwendungen` (bestehend, jeder Angemeldete), der Zustand der Haken kommt aus `anwendungen` im Boardlesen. Eingeladene und Bearbeiter erreichen den Reiter nicht (wie „Allgemein“), sehen aber den Kopf. **Artboards nötig (gestalter, vor dem Bau)**: (1) D0008 Abschnitt „Einrichten · Anwendungen“ (leer, Liste, sendet, 400/403/404, lädt, Ladefehler); (2) Chips im Kopf der Board-Sicht in D0007 (keine, eine, zwei, viele mit Umbruch, Handy 320 px, langer Name gekürzt mit voller Anzeige im `title`). Der Kopf kollidiert nicht mit dem Umschalter (Lehre #275: Hülle reserviert die Zielfläche).

## Entscheidung (Zusammenfassung)

1. **Tabelle `dbo.BoardAnwendung`** (n:m, `AnwendungId` per Id, Fremdschlüssel ohne Kaskade), Besitzer das Board-Topic `Boards/Anwendungen`; keine Migration der Daten.
2. **Ein Weg je Bindung**: `PUT|DELETE /api/boards/{slug}/anwendungen/{kuerzel}`, idempotent, ohne Körper; unbekanntes Kürzel `400 bindung.anwendung-unbekannt`.
3. **Nur Administrator oder Superadmin mit Sitzung**, kein Key; der Superadmin löst fremde Bindungen auf demselben Weg.
4. **Lesen** über `GET /api/boards/{slug}` (`anwendungen` mit Kürzel und Name, für jeden Sehenden); Chips im Kopf als Text.
5. **Entfernen der Anwendung** 409 `anwendung.gebunden` mit Zahl aktiver und archivierter Boards; Bindungen gelöschter Boards entfallen mit; Sperrfolge Board → Anwendung → Bindung.
6. **Duplizieren** kopiert die Bindungen (ein `Boardteile`-Eintrag, ein Kopierschritt, Anwendungen vorher gesperrt).
7. **Ereignisse** `board.anwendung-gebunden|-geloest` per Id, Weckruf ohne Inhalt, Sichten laden neu.
8. **Oberfläche**: Reiter „Anwendungen“ (Ankreuzliste) und Chips im Kopf; zwei Artboard-Ergänzungen vor dem Bau.

## Konsequenzen

- Positiv: Umbenennen eines Kürzels berührt keine Bindung; ein Board kann mehrere Anwendungen führen; Kopie, Kopf und Reiter lesen eine Stelle; der Vertrag aus ADR-0040 ist eingelöst.
- Kosten: eine Migration, eine Tabelle, ein Boardteil; das Register liest eine fremde Tabelle (wie bei der Herkunft) und ist deshalb im Abhängigkeitstest ausgenommen für diese eine Anweisung.
- Nicht gelöst: eine Anwendung, die nur an archivierten Boards hängt, lässt sich erst nach Zurückholen oder Löschen des Boards entfernen (Frage 2).
- Schreibweg mit Zugriffsgrenze ⇒ **Angriffsmatrix nötig** (Label `sicherheit`); sichtbare Änderung ⇒ Label `oberflaeche`.

## Pre-Mortem

*Es ist drei Monate später und die Bindung hat Ärger gemacht, weil …*
- … der Kopf auf dem Handy den Umschalter verdeckte (viele Chips). Gegenmittel: Artboard 320 px, Chips umbrechen in eine eigene Zeile, Browser-Probe 320 px (I0073).
- … Entfernen der Anwendung sich verklemmte, weil Binder und Entfernen in verschiedener Reihenfolge sperrten. Gegenmittel: feste Folge, Wettlaufprobe in beiden Haken-Reihenfolgen mit Mutant.
- … die Kopie eine Bindung auf eine gleichzeitig entfernte Anwendung trug. Gegenmittel: Anwendungen vor dem Kopieren sperren, Fremdschlüssel als zweiter Riegel.
- … ein Agent Bindungen setzte, weil `.AuchMitKey()` am Weg landete. Gegenmittel: Beschreibungsprobe der Zugangsgrenze (A00063), Abtastung der Wege mit Key.
- … jemand die Anwendung nicht mehr entfernen konnte, weil ein archiviertes Board sie hielt. Gegenmittel: die Zahl im 409 nennt „archiviert“ getrennt; Frage 2.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Mehrere Anwendungen je Board?** Empfehlung: ja (Vorlage `BoardEinrichten.html` zeigt eine Ankreuzliste, `Board.html` zwei Chips); eine Anwendung je Board würde die Spalte `Board.AnwendungId` genügen lassen und die Vorlage ändern.
2. **Halten archivierte Boards eine Anwendung fest?** Empfehlung: ja (Archiv ist rückholbar; die Zahl „archiviert“ steht im 409), gelöschte Boards nicht. Alternative: archivierte zählen nicht und ihre Bindungen entfallen beim Entfernen still — verliert beim Zurückholen die Bindung.

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- I0078 braucht Bubbles: Migration und Wertregeln (kein neuer Wert: `Anwendungskuerzel` besteht), Repository `Boards/Anwendungen` (Binden, Lösen, Lesen, Kopieren), Interactor `AnwendungBinden`/`AnwendungLoesen` über `Boardeinstellungszugang`, Anpassung `AnwendungRepository` (Zählen, 409 `Gebunden`, Löschen gelöschter Bindungen), Endpunkte und Beschreibung (`.Beschreibe`, `.Fehler`, A00121), `anwendungen` in `Boardsichtantwort`, Eintrag `Boardteile`, Ereignisarten und Weckruf, Pfadwertregel `{kuerzel}` unter `/api/boards/{slug}/anwendungen` in A00130, Reiter „Anwendungen“, Chips im Kopf, Treiber/Testfälle/Wächter. Kriterium zu ergänzen um: 409 `anwendung.gebunden` mit Zahl (steht in der Anmerkung), „Kopf zeigt Kürzel und Name“, Superadmin löst fremde Bindung.
- Braucht zusätzlich I0201 (Kürzel ändern) nur für die Probe „Kopf zeigt das neue Kürzel“, gebaut: ja.

## Quellen / Bezüge

ADR-0040, ADR-0049, ADR-0064, ADR-0066, ADR-0071, ADR-0073, ADR-0078, ADR-0082 (Karte #77); A00089, A00113, A00127, A00130; `Dokumentation/Auftrag/Wireframes/Board.html`, `BoardEinrichten.html`; Lehre #275 (Kopfzeile).

## Nachtrag 2026-12-13 (Nachzug nach Merge von #78, R00132)

- Zeile „Zugang“ der Bestandstabelle nennt den heutigen `Boardeinstellungszugang` (ADR-0082 Entscheidung 5); der `Spaltenzugang` war der Stand vor #77.
- Gebaut ist zusätzlich ein **Stand der Anwendung** (Nacharbeit #78): das Register (nur Sitzung, nie Key) nennt je Anwendung `stand` = `"anwendung-<id>"` (gleiche Form wie beim Kürzelwechsel); `PUT|DELETE /api/boards/{slug}/anwendungen/{kuerzel}` nehmen optional `If-Match`. Weicht der Stand unter der Sperre der Anwendungszeile ab (Kürzel getauscht oder Anwendung ersetzt), folgt `409 anwendung.ausgetauscht`, nichts geschrieben, kein Ereignis. Ohne Kopf bleibt der Weg unverändert (Agenten-Aufrufe). Abweichung zum Kürzelwechsel, der bei `If-Match` `412` nutzt, ist bewusst offen: einheitlich `412` wäre eine Zeile im Endpunkt.
