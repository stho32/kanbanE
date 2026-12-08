---
id: R00104
status: Erledigt
datum: 2026-12-08
---

# R00104: Board umbenennen

## Beschreibung

Ein Administrator eines Boards gibt dem Board einen neuen Titel. Der Titel ist der Anzeigename in Kopfzeile, Seitentitel, Umschalter und Listen; die Adresse (Slug) bleibt, wie sie beim Anlegen entstand, und mit ihr die Kennung des eigenen Nummernkreises: Lesezeichen auf `#/board/entwicklung`, offene Ströme und Bezeichnungen wie `entwicklung#12` in Commits und Gesprächen bleiben gültig. Wer das Board gerade offen hat, sieht den neuen Titel ohne Neuladen.

Zahlt ein auf: [Vision](R00000-vision.md) — F33 des Auftrags (Board umbenennen, Adresse bleibt), Leitplanke 12 (ein Strom je Board), Leitplanke 3 (Oberfläche nach Artboard).

Nicht Umfang (ADR-0065): die Adresse ändern (Slug bleibt; ein späterer Wunsch ist eine eigene Karte); ein eindeutiger Titel; Umbenennen mit API-Key; Live-Aktualisierung von Listen anderer Seiten (Umschalter-Liste und Suche anderer Seiten, „weitere Boards“ im Aufgabenfenster, Nummernkreisliste) — sie zeigen den neuen Titel beim nächsten Laden.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

## User Stories

Personen auf dem Board `entwicklung` „Entwicklung“ mit den Aufgaben `entwicklung#1` bis `entwicklung#12`: `mi` Mira Imhof (Administratorin), `tk` Tom Kraus (bearbeiten), `jb` Jonas Bauer (eingeladen), `ab` Anna Berg (kein Recht auf „Entwicklung“), dazu der Superadmin ohne eigenes Recht auf dem Board. Die Seite heißt „Einrichten · Allgemein“ (Gestalt: Artboard D0008).

### US-1

**Neuer Name, gleiche Adresse**

Als `mi`, Administratorin von „Entwicklung“, deren Team jetzt „Bau“ heißt, möchte ich das Board in „Bau“ umbenennen, damit Kopfzeile und Umschalter den Namen zeigen, den alle benutzen — ohne dass ein Lesezeichen oder eine Nummer `entwicklung#12` ungültig wird.

**Szenario: Umbenennen**
- **Gegeben** „Entwicklung“ mit den Aufgaben `entwicklung#1` bis `entwicklung#12`
- **Wenn** `mi` es in „Bau“ umbenennt
- **Dann** heißt es „Bau“, `#/board/entwicklung` öffnet es, `entwicklung#12` ist unter dieser Nummer zu finden, und die nächste neue Aufgabe heißt `entwicklung#13`

**Szenario: Nichts geändert**
- **Gegeben** das Board heißt „Bau“
- **Wenn** `mi` „ Bau “ (mit Leerzeichen am Rand) speichert
- **Dann** bleibt alles, wie es war, und die Historie bekommt keinen Eintrag

### US-2

**Auf der Seite „Allgemein“**

Als `mi` möchte ich den Titel dort ändern, wo ich das Board einrichte, und dabei sehen, dass Adresse und Nummern bleiben, damit ich nicht fürchten muss, Verweise zu brechen.

**Szenario: Speichern**
- **Gegeben** `mi` öffnet „Einrichten · Allgemein“ von „Entwicklung“
- **Wenn** sie „Bau“ eingibt und speichert
- **Dann** zeigen Seite und Kopfzeile „Bau“, und der Hinweis nennt die Adresse `entwicklung` und die Nummern `entwicklung#12`

**Szenario: Ungültiger Titel**
- **Gegeben** dieselbe Seite
- **Wenn** `mi` „🚀“ speichert
- **Dann** steht am Feld derselbe Text wie beim Anlegen eines Boards („Aus diesem Titel entsteht keine Adresse …“), ihre Eingabe bleibt, und das Board heißt weiter „Entwicklung“

### US-3

**Nur wer das Board einrichtet**

Als `mi` möchte ich, dass nur Administratoren des Boards (und der Superadmin) den Titel ändern, damit ein Bearbeiter das Board nicht versehentlich umbenennt.

**Szenario: Bearbeiter**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** er es umbenennen will
- **Dann** wird er abgewiesen (403 `recht.fehlt`), und das Board heißt weiter „Entwicklung“

**Szenario: Fremdes Board**
- **Gegeben** `ab` hat kein Recht auf „Entwicklung“
- **Wenn** sie es umbenennen will
- **Dann** erhält sie dieselbe Antwort wie für ein Board, das es nicht gibt (404)

**Szenario: Programm mit Key**
- **Gegeben** ein Programm arbeitet mit dem API-Key von `mi`
- **Wenn** es das Board umbenennen will
- **Dann** wird es abgewiesen (403 `anmeldung.sitzung-erforderlich`)

### US-4

**Nachvollziehbar, auch wenn zwei gleichzeitig umbenennen**

Als `mi` möchte ich in der Historie sehen, wer das Board wann von welchem in welchen Titel umbenannt hat, damit ein Namenswechsel nachvollziehbar bleibt, auch wenn ein zweiter Administrator im selben Moment umbenennt.

**Szenario: Zwei gleichzeitig**
- **Gegeben** `mi` und der Superadmin benennen „Entwicklung“ im selben Moment um, `mi` in „A“, der Superadmin in „B“, und `mi` ist zuerst dran
- **Wenn** beide speichern
- **Dann** heißt das Board „B“, und die Historie nennt „Entwicklung“ → „A“ und „A“ → „B“

### US-5

**Seite für jeden lesbar und bedienbar**

Als `mi`, die an einem schmalen Bildschirm und mit der Tastatur arbeitet, möchte ich die Seite „Allgemein“ ohne Maus und ohne waagerechtes Scrollen bedienen, damit das Umbenennen überall gelingt.

**Szenario: Tastatur bei 320 px**
- **Gegeben** ein Fenster von 320 px Breite
- **Wenn** `mi` die Seite nur per Tastatur öffnet, den Titel ändert und speichert
- **Dann** gelingt das ohne waagerechtes Scrollen, und der Fokus steht danach im Feld

### US-6

**Andere sehen den neuen Namen sofort**

Als `tk`, der „Entwicklung“ gerade offen hat, möchte ich den neuen Titel sehen, ohne neu zu laden, und als `mi` möchte ich meinen Entwurf nicht verlieren, wenn ein anderer Administrator gleichzeitig umbenennt.

**Szenario: Offene Boardsicht**
- **Gegeben** `tk` hat die Boardsicht von „Entwicklung“ offen, der Fokus liegt auf der Karte `entwicklung#12`
- **Wenn** `mi` das Board in „Bau“ umbenennt
- **Dann** zeigen bei `tk` Kopfzeile, Seitentitel und Umschalter „Bau“ ohne Neuladen, der Fokus liegt weiter auf `entwicklung#12`, und eine höfliche Ansage nennt den neuen Titel

**Szenario: Entwurf bleibt**
- **Gegeben** der Superadmin hat auf „Allgemein“ „Bau neu“ eingegeben, aber nicht gespeichert
- **Wenn** `mi` das Board in „Test“ umbenennt
- **Dann** bleibt „Bau neu“ im Feld stehen, und ein Hinweis sagt, dass der Titel inzwischen „Test“ heißt

## Funktionale Anforderungen
- Umbenennbar ist nur der Titel; Slug, Kennung des eigenen Nummernkreises und die Nummern der Aufgaben ändern sich nie.
- Für den neuen Titel gilt dieselbe Regel wie beim Anlegen (getrimmt, 1–100 Codepunkte, eine Zeile ohne Steuerzeichen, mindestens ein Buchstabe a–z, ä, ö, ü, ß oder eine Ziffer); die daraus ableitbare Adresse wird nicht benutzt.
- Titel sind nicht eindeutig: zwei Boards dürfen „Bau“ heißen.
- Umbenennen dürfen der Administrator des Boards und der Superadmin, nur mit Sitzung; das Recht wird vor dem Körper geprüft.
- Ein Titel, der nach dem Trimmen gleich dem bisherigen ist (ordinal), ändert nichts: kein Ereignis, kein Weckruf, Änderungszeitpunkt bleibt. Nur Groß-/Kleinschreibung zu ändern ist eine Änderung.
- Jede Umbenennung ist ein Ereignis `board.umbenannt` mit altem und neuem Titel, Handelndem und Zeit; bei gleichzeitigen Umbenennungen gewinnt die zuletzt ausgeführte, und die Historie bildet eine lückenlose Kette.
- Nach der Umbenennung bekommen die offenen Ströme des Boards einen Weckruf `board.umbenannt` ohne Titel; die offene Boardsicht lädt nur den Titel nach.

## Nicht-funktionale Anforderungen
- Sicherheit: Körper höchstens 2 KiB (2048 Byte), größer → 413 vor dem Puffern; der Titel erscheint nirgends im Strom und nirgends im Protokoll; der Titel wird in der Oberfläche nur als Text gesetzt; Schreiben mit Cookie unterliegt der Herkunftsprüfung.
- Lesen bleibt ungestört: wer während einer Umbenennung liest, bekommt den alten oder den neuen Titel, ohne zu warten.
- Benutzerfreundlichkeit: Seite vollständig per Tastatur, 320 bis 1280 px, Meldungen angesagt.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für den Kriteriumssatz im Browser und Browser-Eigenes (Strom, Fokus, Tastatur, Darstellung als Text). Hot Path ist das Umbenennen nicht.

### Board über die API umbenennen (F0048)

- [x] Gegeben Board `entwicklung` mit Titel „Entwicklung“, wenn ein Administrator es in „Bau“ umbenennt, dann heißt es „Bau“, die Adresse `#/board/entwicklung` und die Bezeichnungen `entwicklung#12` bleiben gültig. (Akzeptanztest über den API-Treiber; Kriteriumssatz von I0083)
- [x] Gegeben „Entwicklung“ mit den Aufgaben `entwicklung#1` bis `entwicklung#12`, wenn `mi` es in „Bau“ umbenennt, dann nennt das Lesen des Boards Slug `entwicklung`, die Kennung des eigenen Nummernkreises ist `entwicklung`, `entwicklung#12` ist unter dieser Nummer lesbar, und die nächste neue Aufgabe heißt `entwicklung#13` (12 vergebene + 1); Umschalterliste und Suche nennen „Bau“ unter `entwicklung`. (Akzeptanztest über den API-Treiber)
- [x] Gegeben „Entwicklung“, wenn umbenannt wird, dann gilt diese Rechte-Matrix: `mi` (Administratorin) → 200; Superadmin ohne Recht auf dem Board → 200; `tk` (bearbeiten) und `jb` (eingeladen) → 403 `recht.fehlt`; `ab` (kein Recht) → 404 `board.nicht-gefunden` mit demselben Rumpf wie ein unbekannter Slug; ohne Sitzung → 401 `anmeldung.erforderlich`; API-Key von `mi`, auch mit Cookie daneben → 403 `anmeldung.sitzung-erforderlich`; in jedem abgewiesenen Fall heißt das Board weiter „Entwicklung“. (Akzeptanztest über den API-Treiber, alle Zeilen)
- [x] Gegeben `tk` (bearbeiten) bzw. `ab` (kein Recht), wenn sie einen Körper von 3 KiB, einen leeren Titel oder kein JSON senden, dann bekommt `tk` 403 und `ab` 404 — nie 413, 415 oder 400 (Recht vor Körper). (Akzeptanztest über den API-Treiber)
- [x] Gegeben die Sitzung von `mi`, wenn der neue Titel „ “ (nur Leerzeichen), 101 Codepunkte, „🚀“ oder „Bau⏎neu“ (mit Zeilenumbruch) ist, dann 400 `board.titel-leer`, `board.titel-zu-lang`, `board.titel-ohne-adresse` bzw. `board.titel-ungueltig`, und der Titel bleibt; 100 Codepunkte → 200; „ Bau “ wird als „Bau“ gespeichert. (Test des Interactors; Akzeptanztest für die Abbildung auf die Codes)
- [x] Gegeben die Sitzung von `mi`, wenn sie einen Körper von 2049 Byte (2 KiB + 1) mit `Content-Length` bzw. chunked sendet, dann je 413 `anfrage.zu-gross`, und der Titel bleibt; ein gültiger Körper von genau 2048 Byte (mit Leerraum aufgefüllt) → 200; ein Titel „a“ + 99 × „🚀“ (100 Codepunkte) als `\uXXXX`-Paare kodiert ist 12 + 1 + 99 × 12 = 1201 Byte lang und wird angenommen; anderer Inhaltstyp → 415 `anfrage.kein-json`; `{}` und `{"titel":5}` → 400 `anfrage.ungueltig`. (Akzeptanztest über den API-Treiber)
- [x] Gegeben das Board heißt „Bau“, wenn `mi` „Bau“ oder „ Bau “ sendet, dann 200 `{slug: "entwicklung", titel: "Bau"}`, kein neues Ereignis, kein Weckruf, der Änderungszeitpunkt bleibt; „bau“ ist eine Änderung mit Ereignis. (Test des Interactors mit aufzeichnendem Verteiler)
- [x] Gegeben „Entwicklung“, wenn `mi` es in „Bau“ umbenennt, dann steht in der Historie des Boards genau ein Ereignis `board.umbenannt` mit altem Titel „Entwicklung“, neuem Titel „Bau“, `mi` als Handelnder und der Zeit der Uhr; ein Titel mit `"`, `\`, `</script>` und U+2028 steht dort unverändert. (Integrationstest gegen SQL Server)
- [x] Gegeben `mi` benennt in „A“ um und hält die Sperre (Haken zwischen Sperre und Schreiben), wenn der Superadmin gleichzeitig „B“ speichert, dann wartet er, danach heißt das Board „B“, und die Historie nennt „Entwicklung“ → „A“ und „A“ → „B“; ein Leser während der gehaltenen Sperre bekommt „Entwicklung“ ohne zu warten; ein zwischen Aufruf und Sperre entzogenes Recht führt zu 403, ein gelöschtes Board zu 404. (Integrationstest gegen SQL Server, deterministisch über den Haken, nicht über Threads mit Barrier)
- [x] Gegeben `tk` hat den Strom von „Entwicklung“ offen und `jb` den Strom eines anderen Boards, wenn `mi` „Entwicklung“ umbenennt, dann bekommt `tk` nach dem Speichern genau eine Meldung `board.umbenannt` mit genau den Feldern `id`, `art`, `board`, `zeit` und ohne Titel; `jb` bekommt keine. (Integrationstest gegen das echte Programm; Feldliste als Test ohne Datenbank)
- [x] Gegeben alle Arten der Strommeldung, wenn der Architekturtest „Weckruf ohne Titel“ läuft, dann trägt keine Art ein Feld mit Titel oder Inhalt des Boards; Mutant „`board.umbenannt` mit `titel`“ → rot. (Architekturtest)
- [x] Gegeben die Quelltexte, wenn der Architekturtest „kein UPDATE auf Slug“ läuft, dann setzt keine Anweisung die Spalte `Slug` von `dbo.Board`, und `dbo.Board` wird nur im `BoardRepository` geschrieben; Mutant „`Slug` im `UPDATE` des Titels“ → rot. (Architekturtest)
- [x] Gegeben „Personal“ und „Bau“ bestehen, wenn `mi` „Personal“ in „Bau“ umbenennt, dann 200, beide Boards heißen „Bau“, ihre Adressen bleiben verschieden. (Akzeptanztest über den API-Treiber)
- [x] Gegeben `mi` benennt mit dem Titel „Markenwort-7Q“ um bzw. wird abgewiesen, wenn das Protokoll gelesen wird, dann steht dort `board.umbenannt` bzw. `board.umbenennen-abgewiesen` mit Board-Kennung und Grund, aber nirgends „Markenwort-7Q“. (Integrationstest mit Protokolldatei)

### Board auf der Seite „Allgemein“ umbenennen (F0049)

- [x] Gegeben `mi` öffnet „Einrichten · Allgemein“ von „Entwicklung“, wenn sie „Bau“ speichert, dann zeigen Feld und Kopfzeile „Bau“, und der Hinweis nennt Adresse `entwicklung` und Nummern `entwicklung#12`; unveränderter Titel meldet „unverändert“ ohne Fehler; Doppelklick auf Speichern sendet einmal; Neuladen führt zur selben Seite. (Browser-Test, Wortlaut nach Artboard D0008)
- [x] Gegeben die Seite „Allgemein“, wenn `mi` einen leeren Titel, 101 Zeichen oder „🚀“ speichert, dann steht am Feld je derselbe Text wie beim Anlegen eines Boards, und ihre Eingabe bleibt; jeder weitere Fehlercode des Wegs (403, 404, 413, 415, 5xx) und ein Netzfehler zeigen je ihre Meldung, die Eingabe bleibt, 5xx und Netz mit „Erneut versuchen“; bei verzögerter Antwort zeigt die Seite „lädt“. (Browser-Test mit verzögertem Fake; abgetastet über alle Fehlercodes der API-Beschreibung des Wegs)
- [x] Gegeben `mi` und der Superadmin, wenn sie „Einrichten“ öffnen, dann führt „Allgemein“ zur Seite; für `tk` und `jb` fehlt der Eintrag, und die direkte Adresse der Seite zeigt die Meldung zu 403 `recht.fehlt` ohne Feld. (Browser-Test)
- [x] Gegeben `tk` hat die Boardsicht von „Entwicklung“ offen, Fokus auf `entwicklung#12`, wenn `mi` das Board in „Bau“ umbenennt, dann zeigen bei `tk` Kopfzeile, Seitentitel und Umschalter „Bau“ ohne Neuladen, die Karten werden nicht neu gezeichnet, der Fokus bleibt auf `entwicklung#12`, eine höfliche Ansage nennt „Bau“; eine dritte Sitzung auf einem anderen Board bleibt unverändert. (Browser-Test, drei Kontexte — Kriteriumssatz im Browser)
- [x] Gegeben zwei Umbenennungen rasch nacheinander („A“, dann „B“) und die Antwort zum Nachladen von „A“ kommt zuletzt, wenn die Boardsicht nachlädt, dann zeigt sie „B“; ein Fehlschlag des Nachladens lässt den alten Titel stehen, ohne Fehler in der Konsole. (Test des Moduls mit verzögertem Fake)
- [x] Gegeben der Superadmin hat auf „Allgemein“ den Entwurf „Bau neu“ ungespeichert im Feld, wenn `mi` das Board in „Test“ umbenennt, dann bleibt „Bau neu“ stehen, und der Hinweis „Der Titel wurde inzwischen in „Test“ geändert.“ ist sichtbar und wird angesagt; ohne Entwurf zeigt das Feld „Test“; das eigene Speichern löst keinen Hinweis aus; speichert er danach, gilt „Bau neu“. (Test des Moduls mit verzögertem Fake; Wortlaut nach Artboard)
- [x] Gegeben ein Board mit dem Titel `<img src=x onerror="window.__x=1">`, wenn Seite „Allgemein“, Kopfzeile, Seitentitel, Umschalter und Ansage ihn zeigen, dann erscheint er überall als Text, und `window.__x` bleibt undefiniert. (Browser-Test)
- [x] Gegeben ein Fenster von 320 px, wenn `mi` die Seite „Allgemein“ nur per Tastatur öffnet, den Titel ändert und speichert, dann gelingt das ohne waagerechtes Scrollen, Meldungen werden angesagt, und der Fokus steht danach im Feld, nie auf `BODY`. (Browser-Test)

## Betroffene Verzeichnisstruktur
Server: Topic `Source/KanbanE.BL/Boards/Umbenennen/` (Interactor), `Source/KanbanE.BL/Boards/BoardRepository.cs`, `Source/KanbanE.BL/Ereignisse/EreignisRepository.cs`, `Strommeldung`; Adapter `Source/KanbanE.Web/Boards/Boardtitelendpunkt.cs`; Architekturtests in `Source/KanbanE.BL.Tests/Architektur/`. Browser: `Source/KanbanE.Web/wwwroot/board-allgemein.js`/`.css` (neu), `strom.js`, `board-sicht.js`, `index.html` (Navigation „Einrichten“). Akzeptanztests in `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`.

## Technische Überlegungen

### Ablauf
1. **Umbenennen** (eine Transaktion)
   - 1.1 Board per Slug sperren (`UPDLOCK, ROWLOCK`); nicht sichtbar oder gelöscht → `BoardUnbekannt`; Stufe unter Administrator und kein Superadmin → `KeinRecht`.
   - 1.2 Titel prüfen (`Boardtitelpruefung.Pruefe`), Alttitel unter der Sperre lesen, ordinal vergleichen → `Unveraendert` ohne Schreiben.
   - 1.3 `TitelSetzenAsync`, Ereignis `board.umbenannt` anhängen, Commit.
   - 1.4 Nach dem Commit Weckruf `board.umbenannt` an den Strom des Boards.
2. **Weg**: Sitzung (Vorgabe, kein Key) → Recht über den Interactor vor dem Körper → Typ, Größe, Form → Interactor → `200 {slug, titel}`.
3. **Oberfläche**: Seite „Allgemein“ liest das Board, speichert per `PUT`; Boardsicht und Seite „Allgemein“ lauschen auf `board.umbenannt` und lesen den Titel nach.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Route `PUT /api/boards/{slug}/titel` neben `…/info` und `…/rechte`; Zuhörer im Strom (`strom.js`); Navigation „Einrichten“ in `index.html`. Keine Migration.

**Vorplanung** (Bubbles B1016–B1027 der WBS; welche es am Ende werden, entscheidet der entwickler). Reihenfolge: F0048 B1022 (rot) → B1016 → B1017 → B1018 → B1019 → B1020 → B1021 → B1022 (grün); F0049 B1025 (parallel zu F0048 ab B1018, ohne Artboard) → nach Artboard B1027 (rot) → B1024 → B1023 → B1026 → B1027 (grün).

| Bubble | Eingabe → Ausgabe |
|---|---|
| B1016 Boardzeile sperren, Titel setzen | `BoardId` (+ Titel, Benutzer, Zeit) ↔ Alttitel unter Sperre bzw. geschriebene Zeile |
| B1017 Ereignis anhängen | Board + alter/neuer Titel + Handelnder + Zeit → Zeile `BoardEreignis` |
| B1018 Weckruf ohne Titel | Art → Felder des Rahmens |
| B1019 `BoardUmbenennen` | Benutzer + Slug + Rohtitel → `Umbenennergebnis` |
| B1020 Endpunkt | HTTP → Interactor → JSON bzw. Fehlercode |
| B1021 Architekturtest „kein UPDATE auf Slug“ | Quelltexte → Befundliste |
| B1022 Testfall „Board umbenennen“ | Testsprache → Befund |
| B1023 Seite „Allgemein“ | Route → Feld; Speichern → Meldung |
| B1024 Eintrag „Allgemein“ | Recht am Board → Navigation |
| B1025 Titel nachladen | Strom-Ereignis → Kopfzeile, Seitentitel, Umschalter |
| B1026 Entwurf schützen | Strom-Ereignis + Zustand des Felds → Feld bzw. Hinweis |
| B1027 Testfall live in zweiter Sitzung | drei Browserkontexte → Befund |

- `BoardUmbenennen` (Interactor, Integration) — `AusfuehrenAsync(benutzer, slug, rohtitel, ct)` → `Umbenennergebnis`.
- `Umbenennergebnis` (geschlossene Wertfamilie) — `Umbenannt(slug, titel)`, `Unveraendert(slug, titel)`, `TitelAbgewiesen(grund)`, `BoardUnbekannt`, `KeinRecht`.
- `BoardRepository.SperreTitelAsync` / `TitelSetzenAsync` (Operation/Ressourcenzugriff).
- `EreignisRepository.BoardUmbenanntAnhaengenAsync` (Operation/Ressourcenzugriff).
- `Boardtitelendpunkt` (dünner Adapter) — Sitzung, Recht über den Interactor, Körper begrenzt lesen (`Jsonanfrage.LiesBegrenztAsync`), Antwort.

Quellen: [ADR-0065](../Dokumentation/ADRs/0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md), [A00112](../Dokumentation/Architektur/A00112-board-umbenennen.md), [A00024](../Dokumentation/Architektur/A00024-boards.md), [A00026](../Dokumentation/Architektur/A00026-ereignisse.md).

### Änderungen an bestehenden Klassen
- `BoardRepository`: Sperre und Titel setzen (einzige Schreibstelle der Spalte `Titel`).
- `EreignisRepository`: neue Art; R4-Liste der Ereignis-Schreibstellen um `Boards/Umbenennen/BoardUmbenennen.cs`.
- `Strommeldung`: Art `board.umbenannt` ohne Zusatzfelder.
- `strom.js`, `board-sicht.js`: Zuhörer und Nachladen des Titels; `board-anlegen.js`: Texte der Titel-Abweisungen gemeinsam nutzbar.
- `index.html`: Eintrag „Allgemein“ in der Navigation „Einrichten“.

## Tests
Nach Skill `test-pyramide`; jeder neue Test war einmal rot (vorher-Stand oder Mutant).

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Felderliste der Strommeldung; Architekturtests „Weckruf ohne Titel“ und „kein UPDATE auf Slug“.

**Integration:** Interactor in-process gegen SQL Server (Uhr gestellt, aufzeichnender Verteiler, Haken für die Gleichzeitigkeit); Repository-Operationen; Protokoll mit Protokolldatei; Modultests für Nachladen und Entwurfsschutz mit verzögertem Fake.

**E2E:** Kriteriumssatz im Browser (drei Kontexte, live), Seite „Allgemein“ (Meldungen, Tastatur, 320 px, Titel als Text), Navigation.

## Abhängigkeiten
- Abhängig von: I0049 (Boards anlegen, grün), I0087 (Rechte, grün), Ereignisstrom (I0070) — alles auf `main`.
- Vor dem Bau von F0049: Artboard D0008 „Einrichten · Allgemein“ (gestalter, Freigabe product-owner).
- Unabhängig von `karte/31` (ADR-0064): der Weg bleibt bei der Vorgabe „nur Sitzung“; nach dem Zusammenführen deckt die Abtastung der Zugangsgrenze ihn ohne Änderung ab.

## Offene Fragen
- keine an den Betreiber; die vier Fragen aus ADR-0065 liegen beim product-owner, bis zur Antwort gilt die Empfehlung (Adresse nicht änderbar, gleiche Titelregel wie beim Anlegen, gleicher Titel in zwei Boards erlaubt, kein Key).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute trägt ein Board für immer den Titel, mit dem es angelegt wurde; benennt sich ein Team um, bleibt nur ein neues Board, und damit wären Adresse, Nummern und Historie verloren. Wenn der Titel allein änderbar ist und der Slug als Adresse und Kennung des Nummernkreises fest bleibt, dann zeigt kanbanE den neuen Namen, während jedes Lesezeichen, jeder Strom und jede Nummer `entwicklung#12` in Commits weiter auf dasselbe Board zeigt. Weil die Umbenennung ein Ereignis ist und die offenen Sichten nur den Titel nachladen, sieht jeder den neuen Namen sofort, und in der Historie bleibt nachvollziehbar, wer das Board wann wie genannt hat.

## Missing-Docs
- keine

## Notizen
- **Bestand geprüft** (Stand `karte/83` 1f983a68): Texte der Titel-Abweisungen stehen in `board-anlegen.js` `titelFehler`, Fehlercodes in `Boardendpunkt.cs`; `Strommeldung.ZusatzfelderJeArt` kennt `board.umbenannt` noch nicht; die Navigation „Einrichten“ (`index.html`) hat keinen Eintrag „Allgemein“; READ_COMMITTED_SNAPSHOT ist gesetzt (`Datenbankeinstellung.cs`), daher liest ein Leser während der Sperre ohne Warten.
- **Optionen** (Entscheidung im ADR-0065): Adresse mitändern mit Alias (verworfen: Kennung des Kreises ist per Trigger fest, zwei Namen je Board), Slug nur für den Superadmin mit Warnung (verworfen: der Slug ist kein Verweis, die Warnung erreicht die Nutzer außerhalb nicht), Version/409 statt „letzter Schreiber gewinnt“ (verworfen: seltener Fall, Entwurfsschutz der Seite genügt).
- **Härtung** (keine Karte): kein Schreibtakt wie beim Info-Text; Slug als Nebenzeile, wenn eine Liste zwei Boards mit gleichem Titel zeigt (Gestalter entscheidet am Artboard).
