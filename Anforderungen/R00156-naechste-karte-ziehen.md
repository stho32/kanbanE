---
id: R00156
status: Neu
datum: 2026-12-15
---

# R00156: Nächste Karte ziehen — ein Aufruf reserviert die oberste freie Karte einer Spalte, macht den Aufrufer zuständig und legt sie oben in die Folgespalte

## Beschreibung

Eine Agenten-Instanz ruft `POST /api/boards/{slug}/ziehen` mit der Spalte, aus der sie Arbeit nimmt (`von`), und optional der Zielspalte (`nach`). In einem Zug bekommt sie die oberste Karte dieser Spalte, die nicht fremd reserviert ist: die Karte ist danach für ihre Instanz-Kennung 24 Stunden reserviert, die handelnde Person ist zuständig, und die Karte liegt zuoberst in der Folgespalte. Rufen zwei Instanzen gleichzeitig, bekommt jede Karte genau eine; ist nichts frei, antwortet der Weg 204 ohne Körper (Auftrag „Reservierungen und Ziehen“, „Factory-Instanz“).

Diese Anforderung deckt Karte #38 (I0038) ab. Nicht Teil: WIP-Grenze der Zielspalte für Agenten (I0044, 409) und Entnahme aus Menschen-Spalten (I0045, 403) — beide setzen an der Stelle `Zusatzregeln(agent)` vor der Auswahl an, die diese Anforderung leer anlegt; die Anzeige des Schlosses (I0074); eine Antwort, *warum* nichts frei ist (PO #38 (d), Härtung, keine Karte).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Kanban für Menschen und Agenten, gleichberechtigt, jede Änderung sofort in allen Sichten), Zielbild 2 (Agenten mit den Rechten ihres Benutzers), Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer), 7 (jede schreibende Aktion eine Transaktion) und 11 (nie Eingaben im Protokoll).

### Domänenbezug
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md), [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md), [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md), [entfernte Spalte](../Dokumentation/Domaenenwissen/D00058-entfernt-spalte.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) („Ziehen“ reserviert eine Karte 24 Stunden für die Instanzkennung), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

Gegeben für alle Stories: die eingerichtete Instanz mit Superadmin `sa`. `st` („Stefan Tanner“) und `tk` („Tina Kurz“) sind Menschen mit `bearbeiten` auf „Entwicklung“ (`entwicklung`), `mi` („Mira Imhof“) ebenso, `jb` („Jonas Bauer“) ist auf „Entwicklung“ eingeladen. `st` hat den Key „factory“ und die Agenten-Personen `entw` und `reviewer`, `tk` den Key „nacht“ und die Agenten-Person `rev`. „Entwicklung“ hat die Spalten „Bereit“, „In Arbeit“ und „Fertig“ in dieser Reihenfolge; in „Bereit“ liegen von oben `entwicklung#1` „Login reparieren“, `entwicklung#2` „Export prüfen“, `entwicklung#3` „Suche beschleunigen“, in „In Arbeit“ liegt `entwicklung#4` „Menü aufräumen“. Das Board „Personal“ sieht keiner von ihnen. Die Uhr steht auf 2026-12-15T08:00:00Z. Alles Gegebene entsteht über die API.

### US-1

**Die nächste Karte in einem Aufruf ziehen**

Als Rolle `entw` der Factory von `st` möchte ich mit einem Aufruf die oberste freie Karte aus „Bereit“ bekommen, reserviert für meine Instanz, mir zugeordnet und schon in „In Arbeit“, damit ich ohne eigene Suche und ohne Zwischenzustand mit der Arbeit beginnen kann.

**Szenario: Ziehen**
- **Gegeben** keine Karte in „Bereit“ ist reserviert
- **Wenn** `entw` mit „factory“ und `X-KanbanE-Instanz: lauf-7` von „Bereit“ zieht
- **Dann** antwortet die API 200 und nennt `entwicklung#1`, von „Bereit“ nach „In Arbeit“, die Reservierung mit Person `entw`, Instanz `lauf-7`, Beginn 2026-12-15T08:00:00Z und Ablauf 2026-12-16T08:00:00Z
- **Und** `entwicklung#1` liegt zuoberst in „In Arbeit“ über `entwicklung#4`, `entw` ist zuständig, und der Verlauf der Aufgabe hat je einen Eintrag „reserviert“, „zuständig“ und den Spaltenwechsel „Bereit“ → „In Arbeit“

**Szenario: Mit Zielspalte**
- **Gegeben** keine Karte in „Bereit“ ist reserviert
- **Wenn** `entw` mit `lauf-7` von „Bereit“ nach „Fertig“ zieht
- **Dann** liegt `entwicklung#1` zuoberst in „Fertig“

**Szenario: Aus der letzten Spalte ohne Ziel**
- **Gegeben** in „Fertig“ liegt eine freie Karte
- **Wenn** `entw` mit `lauf-7` von „Fertig“ ohne `nach` zieht
- **Dann** antwortet die API 400 `spalte.keine-folge`, und nichts ändert sich

### US-2

**Zwei Instanzen ziehen nie dieselbe Karte**

Als Factory von `st` und Factory von `tk` möchten wir gleichzeitig aus „Bereit“ ziehen können, damit wir parallel arbeiten, ohne je dieselbe Karte zu bearbeiten.

**Szenario: Eine freie Karte, zwei Instanzen**
- **Gegeben** in „Bereit“ liegt nur `entwicklung#1`, nicht reserviert
- **Wenn** `entw` mit `lauf-7` und `rev` mit „nacht“ und `lauf-8` gleichzeitig von „Bereit“ ziehen
- **Dann** bekommt genau einer 200 mit `entwicklung#1`, der andere 204 ohne Körper
- **Und** der Verlauf hat genau einen Eintrag „reserviert“, und für den Verlierer ist nichts geändert

**Szenario: Fremd reserviert, abgelaufen, eigen**
- **Gegeben** `entwicklung#1` ist seit einer Stunde von `tk` mit `lauf-8` reserviert
- **Wenn** `entw` mit `lauf-7` von „Bereit“ zieht
- **Dann** bekommt er `entwicklung#2`
- **Und** ist die Reservierung von `entwicklung#1` seit genau 24 Stunden alt, bekommt er `entwicklung#1`, und der Verlaufseintrag „reserviert“ nennt den abgelaufenen Halter `rev` mit `lauf-8`; hält er sie selbst mit `lauf-7`, bekommt er `entwicklung#1` ohne weiteren Eintrag „reserviert“

**Szenario: Nichts frei**
- **Gegeben** alle drei Karten in „Bereit“ sind von `tk` mit `lauf-8` reserviert
- **Wenn** `entw` mit `lauf-7` von „Bereit“ zieht
- **Dann** antwortet die API 204 ohne Körper, keine Karte hat sich bewegt, und offene Sichten bekommen keine Meldung

### US-3

**Ziehen nur mit Recht und Kennung**

Als `mi` möchte ich, dass nur wer auf dem Board bearbeiten darf, Karten zieht, und dass ein Zug ohne Instanz-Kennung abgewiesen wird, damit Eingeladene nichts sperren, Unsichtbares unsichtbar bleibt und jedes Schloss einer Instanz gehört.

**Szenario: Eingeladen, unsichtbar, ohne Kennung**
- **Gegeben** keine Karte in „Bereit“ ist reserviert
- **Wenn** `jb` von „Bereit“ zieht, `entw` vom Board „Personal“ zieht — beide mit und ohne Instanz-Kopf — und `entw` ohne Instanz-Kopf auf „Entwicklung“ zieht
- **Dann** bekommt `jb` 403 `recht.fehlt`, der Zug auf „Personal“ 404 `board.nicht-gefunden` mit derselben Antwort wie für ein Board, das es nicht gibt, und der Zug ohne Kopf 400 `instanz.fehlt`
- **Und** in keinem Fall ist danach eine Karte reserviert oder bewegt

## Funktionale Anforderungen
- Ein Zug ist ein Aufruf und eine Transaktion: Reservierung, Zuständigkeit und Platz entstehen gemeinsam oder gar nicht.
- „Oberste“ heißt: kleinster Platz in der Spalte, so wie der Mensch die Karten geordnet hat; Klasse, Signal und Label geben keinen Vorrang (PO #38 (a)).
- „Frei“ heißt: keine Reservierung, eine abgelaufene oder die eigene (derselbe Benutzer **und** dieselbe Instanz-Kennung) (PO #38 (b)); über Besitz entscheidet allein der Versuch aus R00145, keine zweite Regel.
- Ohne `nach` ist das Ziel die nächste nicht entfernte Spalte rechts von `von`; aus der letzten Spalte ohne `nach` ist es 400 `spalte.keine-folge`; `nach` gleich `von`, unbekannte oder entfernte Spalten sind 400 `spalte.ungueltig` (PO #38 (c)).
- Die handelnde Person wird den Zuständigen hinzugefügt, wenn sie es noch nicht ist; vorhandene Zuständige bleiben (PO #38 (2)). Eine Karte mit 20 Zuständigen ohne den Aufrufer ist unziehbar und wird übersprungen, ohne dass der Zug sie sperrt oder reserviert.
- Nichts frei — leere Spalte, alles fremd reserviert, Rennen verloren — ist dieselbe Antwort: 204 ohne Körper (PO #38 (1)).
- Die Reihenfolge der Abweisungen ist 401 → 415 → 413 → Form des Körpers → Form des Instanz-Kopfes → 404 → 403 → Kopf fehlt → Spalten → Zusatzregeln des Agenten → Auswahl.
- Sicht und Recht werden erst nach der Sperre des Boards in der Transaktion des Zuges gelesen; wer zwischen Anfrage und Zug sein Recht verliert oder dessen Board gelöscht oder archiviert wird, bekommt 403 bzw. 404 (ADR-0110 Festlegung 2, Angriffsmatrix B12).
- Das Recht `bearbeiten` gilt für das Board des Slugs; `bearbeiten` auf einem anderen Board derselben Aufgabe genügt nicht (Angriffsmatrix H4).

## Nicht-funktionale Anforderungen
- Wettlauf: zwei oder mehr Instanzen, die gleichzeitig ziehen, bekommen nie dieselbe Karte, nie 500; vor dem Merge zeigt eine Lastprobe mit 4 Sitzungen auf 3 Boards mit gegenläufiger Kartenfolge 0 Verklemmungen (1205).
- Keine Verklemmung mit den Sammelwegen: ein Zug wartet nie auf eine Aufgabenzeile, während er schon eine hält — die erste Aufgabensperre eines Zuges wartet, jede weitere gibt sofort auf, und die belegte Karte wird wie eine fremd reservierte übersprungen (ADR-0110 Festlegung 11).
- Performance: die Zahl der Datenbankaufrufe je Zug hängt weder von der Zahl der Karten in der Spalte noch von der Zahl reservierter noch von der Zahl unziehbarer Karten (20 Zuständige ohne den Aufrufer) ab, nur von der Zahl im selben Aufruf verlorener Rennen (dazu zählen eine zwischen Vorfilter und Sperre unziehbar gewordene Karte und eine belegte weitere Karte); auf übersprungene Karten nimmt der Zug keine Aufgabensperre (Zähler, keine Wanduhr; Angriffsmatrix G1).
- Sicherheit: Körper höchstens 16 KiB vor dem Puffern (darüber 413); Sichtbarkeit vor Recht vor „Kennung fehlt“; die Kennung gibt keine Rechte; Spaltennamen höchstens 200 Codepunkte, Kennung höchstens 64 Zeichen.
- Protokoll: weder Instanz-Kennung noch Spaltenname stehen im Wortlaut im Protokoll, nur Ids und Längen (Leitplanke 11).
- Beschreibung: die Kurzform der Endpunktliste bleibt ≤ 24 576 Byte, die Vollform ≤ 49 152 Byte; beide werden nicht angehoben.

## Akzeptanzkriterien

### Ziehen
- [x] Gegeben keine Karte in „Bereit“ ist reserviert, wenn `entw` mit „factory“ und `lauf-7` von „Bereit“ zieht, dann antwortet die API 200 mit `entwicklung#1`, von „Bereit“, nach „In Arbeit“ und der Reservierung `entw`/`lauf-7` mit Ablauf = Beginn + 24 h (Rechnung: 2026-12-15T08:00:00Z → 2026-12-16T08:00:00Z); `entwicklung#1` liegt zuoberst in „In Arbeit“ über `entwicklung#4`, `entw` ist zuständig, ihr Stand ist um 1 gestiegen, und der Verlauf hat genau je einen Eintrag „reserviert“, „zuständig“ und „Bereit“ → „In Arbeit“.
- [x] Gegeben `entw` hat `entwicklung#1` gezogen, wenn `rev` mit „nacht“ und `lauf-8` danach von „Bereit“ zieht, dann bekommt er `entwicklung#2`.
- [ ] Gegeben keine Karte in „Bereit“ ist reserviert, wenn `entw` mit `lauf-7` von „Bereit“ nach „Fertig“ zieht, dann liegt `entwicklung#1` zuoberst in „Fertig“; zieht er ohne `nach` aus „Fertig“, dann 400 `spalte.keine-folge`; mit `nach` „Bereit“, einer unbekannten oder einer entfernten Spalte 400 `spalte.ungueltig`; ist „In Arbeit“ entfernt, landet die Karte ohne `nach` in „Fertig“.
- [ ] Gegeben `entw` ist schon zuständig für `entwicklung#1` (neben `mi`), wenn er sie zieht, dann bleiben genau `entw` und `mi` zuständig, und der Verlauf hat keinen Eintrag „zuständig“; hat `entwicklung#1` 20 Zuständige ohne `entw`, dann bekommt er `entwicklung#2`, und `entwicklung#1` ist nicht reserviert.

### Wettlauf und Freiheit
- [x] Gegeben in „Bereit“ liegt nur `entwicklung#1`, wenn `entw` mit `lauf-7` und `rev` mit `lauf-8` gleichzeitig von „Bereit“ ziehen, dann bekommt genau einer 200 mit `entwicklung#1` und der andere 204 ohne Körper, keiner 500; der Verlauf hat genau einen Eintrag „reserviert“; liegen dort zwei freie Karten, bekommen beide 200 mit verschiedenen Karten.
- [ ] Gegeben `entwicklung#1` ist seit 23 Stunden, 59 Minuten und 59 Sekunden von `rev` mit `lauf-8` reserviert, wenn `entw` mit `lauf-7` zieht, dann bekommt er `entwicklung#2`; ist sie seit genau 24 Stunden reserviert, bekommt er `entwicklung#1`, und der Eintrag „reserviert“ nennt den abgelaufenen Halter `rev` mit `lauf-8`; hält `st` sie mit `lauf-7` selbst, bekommt `reviewer` mit „factory“ und `lauf-7` `entwicklung#1` mit neuem Beginn und ohne weiteren Eintrag „reserviert“; hält ein Agent von `tk` sie mit derselben Kennung `lauf-7`, bekommt `entw` `entwicklung#2`.
- [x] Gegeben „Bereit“ ist leer oder alle Karten darin sind fremd und lebend reserviert, wenn `entw` mit `lauf-7` zieht, dann antwortet die API 204 ohne Körper, keine Karte ist bewegt oder reserviert, und ein offener Ereignisstrom bekommt keine Meldung; nach einem gezogenen Zug bekommt ein Strom auf „Entwicklung“ genau eine Meldung „bewegt“ und genau eine „geändert“; liegt die Karte zusätzlich auf einem zweiten Board, das `entw` sieht, bekommt ein Strom dort genau eine „geändert“ und keine „bewegt“.
- [ ] Gegeben in „Bereit“ liegen vorn 0, 10 oder 100 Karten mit je 20 Zuständigen ohne `entw` und dahinter 1, 10 oder 100 Karten ohne Zuständige, wenn `entw` mit `lauf-7` zieht, dann bekommt er die erste Karte ohne Zuständige (Rechnung: 100 unziehbare und 1 Karte → die Karte an Position 101), die unziehbaren sind weder reserviert noch bewegt, die Zahl der Datenbankaufrufe des Zuges ist in allen neun Kombinationen gleich, und auf keine übersprungene Karte wurde eine Aufgabensperre genommen; prüft der Zug die Zuständigen erst nach der Aufgabensperre je Karte (Mutant M9 der Angriffsmatrix), schlägt die Prüfung fehl.
- [ ] Gegeben in „Bereit“ liegen von oben die Karten A, B und C, B hat die kleinere Id als A; `entw` mit `lauf-7` verliert das Rennen um A und hält deren Aufgabenzeile, und ein Sammelaufruf über `PATCH /api/aufgaben` mit A und B hält B und wartet auf A, wenn der Zug B als nächste Karte will, dann überspringt er B sofort und bekommt C (ohne C 204), der Sammelaufruf endet danach mit 200, und keiner bekommt eine Verklemmung oder 500; hält stattdessen nur ein `bewegen` die erste Karte kurz, wartet der Zug und bekommt sie (Test B8 der Angriffsmatrix mit Haken, Mutant „`NOWAIT` weg“ rot; fahrbar, sobald #36 auf `main` ist).

### Rechte, Form und Grenzen
- [ ] Gegeben keine Karte ist reserviert, wenn `jb` mit und ohne Instanz-Kopf zieht, dann 403 `recht.fehlt`; zieht `entw` mit und ohne Kopf auf „Personal“, dann 404 `board.nicht-gefunden`, Körper und Köpfe (ohne `date`) gleich wie für ein Board, das es nicht gibt; zieht `entw` ohne Kopf, dann 400 `instanz.fehlt`; zieht `sa` ohne Recht auf „Entwicklung“ mit `lauf-1`, dann 200; in keinem abgewiesenen Fall ist danach etwas reserviert oder bewegt.
- [x] Gegeben `mi` zieht von „Bereit“, wenn zwischen Anfrage und Sperre des Boards `mi` das Recht `bearbeiten` verliert, das Board gelöscht oder archiviert wird, dann 403 `recht.fehlt` bzw. 404 `board.nicht-gefunden`, und nichts ist reserviert oder bewegt; wird stattdessen „In Arbeit“ entfernt, dann 400 `spalte.ungueltig` oder die Karte liegt in einer aktiven Spalte, nie in einer entfernten (Angriffsmatrix B12, Mutant M3a rot).
- [ ] Gegeben `ed` hat `bearbeiten` nur auf dem Board „Plattform“ und ist auf „Entwicklung“ eingeladen, und die Karte `X3` liegt auf beiden, wenn `ed` mit Kopf von „Bereit“ auf „Entwicklung“ zieht, dann 403 `recht.fehlt`, `X3` ist weder reserviert noch bewegt (Angriffsmatrix H4, Mutant M3 rot).
- [ ] Gegeben ein Zug auf „Entwicklung“, wenn der Körper mit `Content-Length: 16385` oder chunked mit 1 MiB kommt, dann 413 `anfrage.zu-gross`; kein JSON → 415 `anfrage.kein-json`; `von` fehlt oder ist eine Zahl → 400 `spalte.ungueltig`; Kopf `lauf 7`, 65 Zeichen oder zweimal gesendet → 400 `instanz.ungueltig` — auch auf „Personal“, vor der Sichtprüfung.
- [ ] Gegeben `entw` zieht mit der Kennung `Markenwort-38` aus einer Spalte namens `Markenspalte-38`, wenn danach das Protokoll durchsucht wird, dann steht keines der beiden Wörter darin, wohl aber die Länge der Kennung (13).

### Angriffsmatrix I0038 (Allquantor)
- [ ] Gegeben die Welt der Angriffsmatrix I0038 (`Dokumentation/Sicherheit/Angriffsmatrix-I0038.md`), wenn für **jede** ihrer Muss-Zeilen A2, A3, A5, A6, C1, C2, C7, D2–D10, E1–E5, B13, B14, F2 und F3 die dort genannte Abnahme-Probe über `POST /api/boards/{slug}/ziehen` läuft, dann gilt die Erwartung der Zeile in allen dort genannten Varianten, und jeder Mutant der Matrix, der eine dieser Zeilen nennt, macht sie rot; abgenommen wird über die ganze Zeilenmenge, nicht über Beispiele, im Test der Bubble, die die Spalte „Bubble“ der Zeile nennt. Die Zeilen werden hier nicht abgeschrieben; maßgeblich ist der Wortlaut der Matrix.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Aufgaben/Ziehen/` (Baustein A00166: Folgespalte, Vorfilter-Leser, Interactor `AufgabeZiehen`); der Adapter `Ziehendpunkt` in `Source/KanbanE.Web/Aufgaben/` neben `Aufgabenreservierungsendpunkt`; keine Migration, keine neue Tabelle; Tests spiegeln die Themenordner, Akzeptanztests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Ziehen/`; die Zuordnung der Testauswahl in `Werkzeuge/Testauswahl/zuordnung.toml`.

## Technische Überlegungen

Entscheidungen: [ADR-0110](../Dokumentation/ADRs/0110-naechste-karte-ziehen-board-sperre-zuerst-lock-freier-vorfilter-versuch-je-kandidat-aus-adr-0099-zustaendig-ist-der-aufrufer-204-wenn-nichts-frei-ist-ein-weg-im-topic-aufgaben.md) (Festlegungen 1–10, Pre-Mortem 1–5, Durchsetzung), Baustein [A00166](../Dokumentation/Architektur/A00166-aufgabe-ziehen.md) mit dem „Ersten Test“ unter „Notizen“; Ergänzungen A00031, A00154, A00003, X00007 (Sperrfolge Board → Spalten → Aufgabe → Reservierung → Zuständige → Stand → Platz → Ereignisse); Vertrag aus [R00145](R00145-reservieren-und-freigeben.md) / ADR-0099 Festlegung 13; PO-Entscheidungen #38 (`AI-Team/po-entscheidungen.md`, Zeilen 557–559).

### Ablauf
1. **Adapter** `POST /api/boards/{slug}/ziehen`: Anmeldung (401), `Jsonanfrage` (415, 413 vor dem Puffern), Form von `von`/`nach` (400), Form des Instanz-Kopfes über `Instanzkennung.Lies` (400 `instanz.ungueltig`).
2. **Eine Transaktion** in `AufgabeZiehen`:
   - 2.1 Boardzeile `UPDLOCK, ROWLOCK` (`PlatzRepository.SperreBoardAsync`) → erst danach Board sichtbar (404) → Recht `bearbeiten` am Board des Slugs über `RechteRepository.Darf(board, …)` mit Durchgriff des Superadmin (403; nicht `Bearbeitungsrecht.Gilt`) → Kopf fehlt (400).
   - 2.2 Spalten mit `HOLDLOCK` lesen, Folgespalte als reine Funktion (400 `spalte.ungueltig`, `spalte.keine-folge`).
   - 2.3 Stelle `Zusatzregeln(agent)` — heute leer; I0045 (403) und I0044 (409) setzen hier an, vor der Auswahl, damit kein Schloss entsteht, das zurückzunehmen wäre.
   - 2.4 Auswahl: Vorfilter (eine Abfrage ohne Sperre, Schlüsselfolge über `Position`; überspringt fremd reservierte und unziehbare Karten — 20 Zuständige ohne Aufrufer — selbst) → Aufgabenzeile `UPDLOCK` (die erste wartet, jede weitere mit `NOWAIT`; 1222 ⇒ nächster Kandidat ohne Versuch) → zweite Linie: 20 Zuständige ohne Aufrufer ⇒ überspringen → `ReservierungRepository.VersucheAsync`; `Vergeben` ⇒ nächster Kandidat; kein Kandidat ⇒ `NichtsFrei`.
   - 2.5 Zug: Zuständige hinzufügen mit Stand + 1 (wie I0106), `Platzieren.AnAsync(index 0)` in die Folgespalte, Historie (`aufgabe.reserviert` bei `Neu`/`Uebernommen`, `aufgabe.zustaendige` bei neuer Zuständigkeit, Spaltenwechsel immer); ein `TimeProvider`-Wert für alle Zeilen.
3. **Nach dem Commit**: einmal `aufgabe.bewegt` nur am Board des Zuges und, wenn Reservierung oder Zuständigkeit geschrieben wurden, einmal `aufgabe.geaendert` an jedem nicht gelöschten Board der Aufgabe; Antwort 200 bzw. 204 ohne Körper.

### Grobentwurf

Vorplanung aus der WBS (I0038: B1617–B1625, `kein Feature noetig`) — welche Bubbles es am Ende werden, entscheidet der entwickler:

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B1617 Folgespalte bestimmen | Spaltenliste + `von` + `nach?` → Zugspalten / Ungueltig / KeineFolge | 2 |
| B1618 Vorfilter-Leser (lock-frei) | Transaktion, Spalte, Halter, jetzt, nach Position? → Kandidat? | 2-4 |
| B1619 Auswahl je Kandidat (mit Lastprobe vor dem Merge) | Transaktion, Spalte, Halter, Person, jetzt → Gewaehlt / NichtsFrei | 2-4 |
| B1620 Zug: zuständig, Platz oben, Historie | Transaktion, Gewaehlt, Person, Zugspalten, jetzt → Zugbild | 2-4 |
| B1621 `AufgabeZiehen` (Interactor, Stelle `Zusatzregeln`, Architekturtest) | Benutzer, Handelnder, Slug, Ziehanfrage, Kennung → Gezogen / NichtsFrei / Abweisung | 2-4 |
| B1622 Meldungen und Protokoll | Zugbild, Boards, Ergebnis → Meldungen, Protokollzeile | 2 |
| B1623 Endpunkt `POST /api/boards/{slug}/ziehen` | HTTP → Antwort | 2-4 |
| B1624 Testauswahl-Zuordnung des neuen Wegs | Pfade → Klassen mit Rang | 2 |
| B1625 Testfälle „Ziehen“ und Treiber | Bausteine → API-Treiber | 2 |
| B1626 Weitere Aufgabensperren mit `NOWAIT` (Test B8, Braucht B1619) | Transaktion, Kandidat, hält schon eine Sperre → gesperrt / Belegt (1222) | 2-4 |

Klassen-Entwurf (A00166 „Schnittstellen“):
- `AufgabeZiehen` (Interactor, Integration) — ein Zug in einer Transaktion; ruft nur bestehende Schreiber.
  - `Task<Ziehergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, Ziehanfrage anfrage, Instanzkennung? kennung, CancellationToken ct)`
- `Ziehanfrage` (DTO, immutable) — `Von`, `Nach?` als Spaltennamen.
- `Ziehergebnis` (Ergebnis-Union) — `Gezogen(Aufgabe, Von, Nach, Reservierungsbild) | NichtsFrei | OhneSichtbaresBoard | OhneBearbeitungsrecht | InstanzFehlt | UngueltigeSpalte | KeineFolgespalte`.
- Folgespalte (Operation, rein) — Spaltenliste, `von`, `nach?` → Zugspalten oder Fehlerfall.
- Vorfilter-Leser (Ressourcenzugriff, lock-frei) — nächster Kandidat nach Position; nimmt `Reservierungssicht.Lebend`.
- `Ziehendpunkt` (Adapter) — liest Körper und Kopf, ruft den Interactor, bildet Statuscodes.

Kein Artboard: I0038 ist reine API; die gezogene Karte erscheint über `aufgabe.bewegt` im bestehenden Strom, das Schloss zeigt I0074.

### Änderungen an bestehenden Klassen
- Wegliste und Endpunktbeschreibung — ein Weg mit Wirkung `BoardBearbeiten`, `.AuchMitKey()`, Kopfparameter `X-KanbanE-Instanz`, 204 beschrieben.
- Architekturtest der Reservierung (B1484) — um `AufgabeZiehen` und den Vorfilter-Leser als Nicht-Schreiber erweitert.
- `PlatzRepository` — ggf. Lesen der Spaltenliste mit `HOLDLOCK` (heute `LiesZielspalteAsync` für eine Spalte).
- `zuordnung.toml` der Testauswahl — Regel für den neuen Weg.

## Tests

Ebenen je Kriterium (Vorschlag; die endgültige nennt der entwickler): alle Kriterien als Integrationstest gegen `AufgabeZiehen` mit `GestellteUhr` und aufzeichnendem Verteiler; Form, 413/415, Abweisungsfolge und 204 ohne Körper über den API-Treiber (der Adapter trägt sie); die User Stories als Akzeptanztests gegen das echte Programm, Ablauf über einen in der Test-Datenbank zurückgeschobenen Beginn (kein Uhrschalter, ADR-0099 Frage 4 D). Kein Browser-E2E: kein Hot Path der Oberfläche, keine Bedienung. Reiner Unit-Test: Folgespalte.

**Erster Test** (A00166, wörtlich zu bauen, zuerst rot): Board `entwicklung` mit „Bereit“ (A, B, C), „In Arbeit“ (leer), „Fertig“; `st` mit Key und Wer `entw`, `tk` mit Key und Wer `rev`, `mi` Mensch, `jb` eingeladen. (1) `st` mit `lauf-7` zieht von „Bereit“ → 200, A zuoberst in „In Arbeit“, Reservierung `Neu` (Person `entw`, `lauf-7`, `Beginn` = Uhr, `laeuftAb` = + 24 h), `entw` zuständig, Stand + 1, Historie `aufgabe.reserviert`, `aufgabe.zustaendige`, ein Spaltenwechsel, Meldungen `bewegt` 1 und `geaendert` 1; (2) `tk` mit `lauf-8` → B; (3) eine freie Karte, zwei Aufrufe über den Haken zwischen Vorfilter und Versuch (deterministisch) → einer 200, einer 204, beim Verlierer Zeilen, Historie und Meldungen + 0; (4) A fremd und lebend → B; A abgelaufen (Uhr + 24 h) → A (`Uebernommen`); A eigen → A (`Verlaengert`, keine Reservierungshistorie); (5) `jb` ohne Kopf → 403, `nach` fehlt und `von` ist „Fertig“ → 400 `spalte.keine-folge`, unsichtbares Board ohne Kopf → 404 byte-gleich; (6) A mit 20 anderen Zuständigen → übersprungen, kein Schloss.

**Mutanten** (ADR-0110 Durchsetzung; je einer muss einen Test rot machen, zurückgenommen nur auf committetem Stand): Vorfilter ohne Frist (`Lebend` weg → 204 trotz freier Karte), Bedingung des Versuchs weg (2627 als 500), Boardsperre weg, Zuständigen-Prüfung nach statt vor dem Versuch, Zuständigen-Prüfung erst nach der Aufgabensperre statt im Vorfilter (M9), Recht über `Bearbeitungsrecht.Gilt` (M3), Sicht und Recht vor der Transaktion (M3a), `NOWAIT` weg, Platz unten statt oben, Zuständige ersetzen statt hinzufügen, Meldung vor dem Commit, Meldung auch bei 204, `bewegt` an jedes Board der Aufgabe; dazu alle Mutanten der Angriffsmatrix I0038 (M1–M29, M3a, M9a).

**Weitere Wächter**: Grenzprobe `Content-Length: 16385` und chunked 1 MiB → 413 ohne Puffern; Zählertest „Datenbankaufrufe je Zug gleich bei 1, 10 und 100 Karten in der Spalte, 0, 10 und 100 fremd reservierten und 0, 10 und 100 unziehbaren, 0 Aufgabensperren auf übersprungene Karten“; Architekturtest „kein Fremdschreiber“ (`AufgabeZiehen` und Vorfilter schreiben keine der Tabellen `AufgabeReservierung`, `Platz`, `AufgabeZustaendige`, `Aufgabe` mit eigenem SQL; keine Datenbank- oder Systemuhr im Baustein); Allquantor-Tests ADR-0088/0089 über den neuen Weg; Protokollprobe mit Markenwörtern; Messung der Kurz- und Vollform der Beschreibung vorher/nachher.

**Lastprobe vor dem Merge** (Probe des entwickler, kein Dauertest, Kriterium von B1619): Wegwerf-Datenbank mit `READ_COMMITTED_SNAPSHOT ON`, 4 Sitzungen, 3 Boards mit denselben Karten in gegenläufiger Reihenfolge, je Sitzung 400 Züge → 0 × 1205, 0 × 2627; zeigt sie 1205, hält der entwickler an und der architekt schreibt eine neue ADR zur Sperrfolge (ADR-0110 Pre-Mortem 2).

**Testauswahl**: der neue Weg wählt `ApiKeyAnlegenTests`, `FalscheMethodeTests`, die Superadmin-Abtastungen und `EingeladenerSiehtNurTests` auf Rang 0 (B1624).

## Abhängigkeiten
- Abhängig von: I0037 Reservieren und freigeben ([R00145](R00145-reservieren-und-freigeben.md), gruen) — `VersucheAsync`, `Reservierungssicht.Lebend`, `Instanzkennung`.
- Für Test B8 (B1626): Karte #36 Sammeländern (ADR-0098, `PATCH /api/aufgaben` Mengenform) muss auf `main` sein; #36 kommt vor #38.
- Blockiert: I0044 WIP-Grenze für Agenten und I0045 Spalten mit Eigentümer Mensch (beide setzen beim Ziehen an der Stelle `Zusatzregeln(agent)` an); der Arbeitsweg der Factory-Instanz („nächste Karte ziehen“).

## Offene Fragen
- keine, die diese Anforderung aufhalten; die beiden Fragen des architekt und die Festlegungen (a)–(d) hat der product-owner am 2026-12-15 nach Empfehlung entschieden.
- keine aus der Angriffsmatrix: sie ist eingearbeitet (Ergänzung 2026-12-15 unten); ihre 12 Entscheidungen gelten mit der Empfehlung.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine (keine Migration, keine Konfiguration)

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute muss eine Instanz der Factory, die Arbeit sucht, die Karten einer Spalte selbst lesen, eine wählen, sie reservieren und danach bewegen — vier Aufrufe, zwischen denen eine zweite Instanz dieselbe Karte wählen kann und ein Absturz ein Schloss ohne Zug zurücklässt. Wenn der Server die Auswahl, das Schloss, die Zuständigkeit und den Platzwechsel in einer Transaktion unter der Sperre des Boards erledigt und über den Besitz allein der Versuch aus R00145 entscheidet, dann bekommt jede Karte genau einen Gewinner und nie einen halben Zustand. Das führt dazu, dass mehrere Factory-Instanzen parallel an einem Board arbeiten können, ein Mensch die gezogene Karte sofort in „In Arbeit“ mit Schloss und Zuständigem sieht, und ein Agent nur noch eine Frage auswerten muss: 200 oder 204. Der Hebel liegt hier und nicht beim Reservieren (R00145), weil erst das Ziehen die Wahl der Karte vom Client auf den Server verlegt und damit den Wettlauf schließt, den das Schloss allein nicht verhindert.

## Missing-Docs
- Glossareinträge „Ziehen“, „Reservierung“ und „Instanz-Kennung“ fehlen (D00018 nennt Ziehen in einem Satz).

## Notizen
- Verworfene Alternativen: siehe ADR-0110 Optionen — Schreibweg in `KarteBewegen` (Kreis Boards → Aufgaben), Reservieren und Bewegen durch den Aufrufer (nicht atomar), zwei Transaktionen mit Kompensation (Teilzustand); `UPDLOCK, READPAST` (Sperrfolge umgekehrt, überspringt Karten in Bearbeitung), C#-Sperre, eine `UPDATE … OUTPUT`-Anweisung (zweite Ausdrucksform der Frist); 404 wie kanbanD, `200 {gezogen:false}`, 409; Zuständige ersetzen oder gar nicht setzen.
- Nicht Teil: Antwort-Kopf oder Zähler, warum nichts frei ist (PO #38 (d), Härtung, nie eine Karte); Filter „Karten meiner Kennung“ (offen seit #37).
- Grenzfälle, Kontrollpaare, Mutanten und Zähler stehen zusätzlich in den Fertig-Kriterien der Bubbles B1617–B1625.
- Umfang (`/planung zaehlen I0038`): 10 Bubbles, 4 Standardmuster (2h) und 6 unklar (2–4h), gezählt 20–32h (Richtwerte, ungemessen); vorher 9 Bubbles, +1 durch B1626.

## Ergänzung 2026-12-15 (Angriffsmatrix I0038, ADR-0110 nachgezogen)

Anlass: Angriffsmatrix I0038 (`Dokumentation/Sicherheit/Angriffsmatrix-I0038.md`, Bericht `.factory/laeufe/38-security-reviewer-1.md`) und Nachzug des architekt (ADR-0110 Festlegungen 2, 3, 5, neu 11; `.factory/laeufe/38-architekt-2.md`). Die Anforderung ist noch nicht gebaut (Status `Neu`). Eingearbeitet im Lauf 38-planer-2:

- **G1/E2**: der Vorfilter überspringt unziehbare Karten (20 Zuständige ohne den Aufrufer) selbst; Performance-Satz und neues Kriterium „0/10/100 unziehbare × 1/10/100 Karten“ (Mutant M9). Vorher: „hängt nur von verlorenen Rennen ab“ ohne unziehbare Karten.
- **B12**: Sicht und Recht nach der Boardsperre; neues Kriterium mit Entzug zwischen Anfrage und Zug (Mutant M3a).
- **H4**: Recht am Board des Slugs über `RechteRepository.Darf`; neues Kriterium (Mutant M3).
- **E4**: `aufgabe.bewegt` nur am Board des Zuges, `aufgabe.geaendert` an allen nicht gelöschten Boards der Aufgabe; Ablauf 3 und Kriterium „Nichts frei“ angepasst. Vorher: „je Board genau eine bewegt und eine geändert“.
- **Festlegung 11**: erste Aufgabensperre wartet, jede weitere `NOWAIT`, 1222 → nächste Karte; neues Kriterium (Test B8, Mutant „`NOWAIT` weg“), neue Bubble B1626; fahrbar, sobald #36 auf `main` ist.
- **Übrige Muss-Zeilen** (A2, A3, A5, A6, C1, C2, C7, D2–D10, E1–E5, B13, B14, F2, F3): ein Allquantor-Kriterium mit Verweis auf die Matrix, nicht abgeschrieben.
