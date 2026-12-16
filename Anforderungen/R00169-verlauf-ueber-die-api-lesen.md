---
id: R00169
status: Neu
datum: 2026-12-16
---

# R00169: Verlauf einer Aufgabe über die API lesen

## Beschreibung

Wer eine Aufgabe sehen darf, liest über `GET /api/aufgaben/{guid}/verlauf` ihre Spur — Anlegen, Änderungen, Bewegungen, je mit Person und fachlichem Zeitpunkt —, neueste zuerst und seitenweise. Jeder Eintrag nennt nur die Felder, die seine Art in der festen Positivliste hat. Eine Bewegung auf einem Board, das der Betrachter nicht sehen darf, steht als anonymer Eintrag ohne Board und Spalte, das Anlegen dort ohne Board und Spalte, und das Entfernen von diesem Board fehlt. Feldänderungen (Titel, Labels, Teilaufgaben …) gehören der Aufgabe: wer sie sieht, sieht alle (PO #113 Zeile 589).

Diese Anforderung klammert das Feature F0160 der Interaction I0113 (Karte #113). Die Ansicht im Fenster ist F0161 (R00170). Nicht Umfang: Kommentare und Fortschritt (PO #113 Frage 5, eigene Ansicht bzw. keine Historienzeile); der frühere Wortlaut einer Beschreibung (PO #113 Frage 3, später eigene Interaction); Archivieren und Zurückholen (die Arten schreibt erst I0111, ihre Zeilen der Positivliste stehen schon, das Kriterium kommt mit I0111); die Board-Folge der Spaltenwechsel (I0043, nutzt dieselbe Sichtregel); eine endgültig gelöschte Aufgabe (I0112, dann 404 wie jeder Weg der Aufgabe).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 4 (vollständiges Archiv, Verlauf daraus gerechnet), Zielbild 1 (Agent liest über die REST-API wie ein Mensch), Zielbild 2 (Rechte je Board), Leitplanke 7 (unveränderliche Historie) und Leitplanke 11 (keine Werte im Protokoll).

### Domänenbezug
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)
- [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) und [abgelöstes Kürzel](../Dokumentation/Domaenenwissen/D00056-abgeloestes-kuerzel.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)

„Verlauf“ (die gelesene Sicht auf die Historie einer Aufgabe) und „Seite (einer Liste)“ fehlen im Glossar (Missing-Docs).

## User Stories

### US-1
**Die Spur einer Aufgabe lesen**

Als Mitarbeiterin `mi` (bearbeiten auf „Entwicklung“) möchte ich lesen, wer eine Aufgabe wann angelegt, geändert und bewegt hat, damit ich ohne Nachfragen nachvollziehe, wie sie zu ihrem heutigen Stand kam.

**Szenario: Grundfall**
- **Gegeben** `entwicklung#1`, um T0 als „Login“ in „Zu erledigen“ angelegt, um T1 in „Login reparieren“ umbenannt, um T2 nach „In Arbeit“ und um T3 nach „Erledigt“ bewegt, alles von `mi`
- **Wenn** `mi` den Verlauf von `entwicklung#1` liest
- **Dann** stehen 4 Einträge in der Folge Bewegung T3, Bewegung T2, Umbenennung T1, Anlegen T0, je mit `mi` und ihrem Zeitpunkt
- **Und** die Umbenennung nennt „Login“ als alt und „Login reparieren“ als neu, `anzahl` ist 4

**Szenario: Nachgetragen**
- **Gegeben** `entwicklung#2`, heute mit dem Zeitpunkt 01.03.2026, 09:00 Uhr angelegt und danach umbenannt
- **Wenn** `mi` den Verlauf liest
- **Dann** steht das Anlegen nach der Umbenennung mit dem Zeitpunkt `2026-03-01T09:00:00+01:00` und der wahren Schreibzeit unter `nachgetragen`

**Szenario: Seitenweise**
- **Gegeben** `entwicklung#1` aus dem Grundfall
- **Wenn** `mi` den Verlauf mit `limit=2` liest und danach mit `nach=<weiter>`
- **Dann** enthält die erste Seite die beiden Bewegungen und `weiter`, die zweite Umbenennung und Anlegen und `weiter: null`

### US-2
**Nur sehen, was ich sehen darf**

Als eingeladener Mitarbeiter `jb` (Leserecht auf „Entwicklung“, kein Recht auf „Personal“) möchte ich im Verlauf einer gemeinsamen Aufgabe erkennen, dass sie anderswo bewegt wurde, ohne zu erfahren wo, damit ich keine Lücke sehe, die ich mir nicht erklären kann, und nichts über „Personal“ erfahre.

**Szenario: Bewegung auf einem verborgenen Board**
- **Gegeben** `entwicklung#1` aus dem Grundfall, um T4 auf „Personal“ gezogen und um T5 dort bewegt
- **Wenn** `jb` den Verlauf liest
- **Dann** stehen die 4 Einträge von „Entwicklung“ und davor 2 Einträge `aufgabe.bewegt-anonym` mit Person und Zeitpunkt, ohne Board, Spalte und Richtung
- **Und** `anzahl` ist 6, wie bei `mi`, der dieselben Stellen mit Board und Spalten sieht

**Szenario: Auf einem verborgenen Board angelegt**
- **Gegeben** `personal#2`, auf „Personal“ als „Einarbeitung“ angelegt, dort in „Einarbeitung jb“ umbenannt und danach zu „Entwicklung“ hinzugefügt
- **Wenn** `jb` ihren Verlauf liest
- **Dann** steht das Anlegen mit Titel, ohne Board und Spalte, die Umbenennung mit altem und neuem Titel und der Zugang zu „Entwicklung“ mit Board und Spalte

**Szenario: Aufgabe nicht sichtbar**
- **Gegeben** `personal#1` liegt nur auf „Personal“
- **Wenn** `jb` ihren Verlauf liest
- **Dann** bekommt er dieselbe Antwort 404 `aufgabe.nicht-gefunden` wie für eine Kennung, die es nicht gibt

### US-3
**Als Agent den Verlauf lesen**

Als Agent `entw` mit dem Key von `mi` möchte ich den Verlauf einer Aufgabe lesen und sehen, welche Änderungen über einen Key kamen, damit ich vor einer Handlung weiß, was zuletzt geschah und durch wen.

**Szenario: Änderung über einen Key**
- **Gegeben** `entw` hat mit dem Key von `mi` den Titel von `entwicklung#1` geändert
- **Wenn** `entw` mit diesem Key den Verlauf liest
- **Dann** nennt der Eintrag der Umbenennung `wer` `entw` und `ueber` `mi`; Einträge, die `mi` selbst schrieb, tragen `ueber: null`

## Funktionale Anforderungen

- Ein lesender Weg `GET /api/aufgaben/{guid}/verlauf` mit `limit` (1–100, Vorgabe 50) und `nach` (Cursor aus `weiter`); Antwort `{eintraege, anzahl, weiter}`, neueste zuerst nach fachlichem Zeitpunkt.
- Sitzung und API-Key, auch eingeladene Benutzer (Wirkung `aufgabe`, ohne Mindeststufe); `Cache-Control: no-store`.
- Je Eintrag die Grundfelder `art`, `zeitpunkt`, `nachgetragen`, `wer`, `ueber` und nur die Felder der Positivliste seiner Art (A00180); eine Art ohne Zeile nur mit Grundfeldern.
- Der Zugang beim Anlegen auf dem Anlegeboard ist kein eigener Eintrag; jeder spätere Zugang ist einer.
- Sichtregel (PO #113 Frage 1, B eng; Zeilen 586–593; ADR-0121 Nachtrag zu Festlegung 4): auf einem nicht sichtbaren Board wird jede Bewegung und jeder Zugang ein anonymer Eintrag `aufgabe.bewegt-anonym`, das Anlegen bleibt ohne Board und Spalte, `aufgabe.board-entfernt` und jede neue Art mit Board ohne Regel fehlen; Feldänderungen tragen kein Board und stehen für jeden, der die Aufgabe sieht; Seite und `anzahl` folgen derselben Regel.
- Nicht sichtbar ist ein Board ohne Recht, ein archiviertes und ein gelöschtes Board — für jeden, Superadmin eingeschlossen; die Sicht gilt zur Lesezeit (ein erteiltes oder entzogenes Recht wirkt beim nächsten Lesen auf die ganze Spur).
- `anzahl` ist die Gesamtzahl der gezählten Einträge, auf jeder Seite gleich, unabhängig von `nach` und `limit`.
- Jede ungültige Abfrage (`limit` außerhalb 1–100 oder nicht kanonisch, `nach` nicht kanonisch `<Ticks>.<Nr>`, doppelte, unbekannte oder anders geschriebene Felder) ist 400 `verlauf.ungueltig`, nie 500; Reihenfolge 401 → 400 `aufgabe.ungueltig` → 400 `verlauf.ungueltig` → 404 → 200.
- Die Route mit festem Segment `verlauf` geht dem Direktweg `{kreis}/{nummer}` vor, ohne ihn zu verdrängen.
- Die feste Ausnahmeliste der Sichtbarkeit (A00144, R00136) hat für diesen Weg genau zwei Zeilen: Zeile 9 (Ereignisnummer nur in `weiter` und `nach`) und Zeile 10 (anonyme Bewegung).
- Protokollzeile `aufgabe.verlauf-gelesen` mit Aufgaben-Id, Benutzer, `anzahl` und `limit`.

## Nicht-funktionale Anforderungen

- Performance: feste Zahl Abfragen je Aufruf (höchstens 8, gleich bei 1, 50 und 100 Einträgen; gezählt über `Lesemass`). Messung beim Bau (kein Gate): Aufgabe mit 10 000 Ereignissen, erste Seite und Seite 100 — über 50 ms oder 5 000 logischen Lesezugriffen kommt der Reserve-Index vor dem Weitergehen (ADR-0121 „Messung beim Bau“).
- Sicherheit: nie `schluessel`, Beschreibungstext, Commit-Hashes, Kennungen fremder Boards oder Ereignisnummern außerhalb des Cursors; Titel ≤ 200 Zeichen, Labels ≤ 20 × 50, Teilaufgabentext ≤ 500 je Eintrag (ADR-0121 Festlegung 7).
- Wartbarkeit: die Beschreibung der Endpunkte bleibt in der Kurzform ≤ 24 576 B und in der Vollform ≤ 49 152 B; die Grenzen werden nie angehoben, der Bau meldet die Größe vorher → nachher. Eine neue Ereignisart ohne Zeile in der Positivliste macht den Architekturtest rot.

## Akzeptanzkriterien

### Spur und Seiten
- [ ] **K1** Gegeben `entwicklung#1` aus US-1 (angelegt T0 „Login“ in „Zu erledigen“, umbenannt T1, bewegt T2 nach „In Arbeit“, T3 nach „Erledigt“), wenn `mi` den Verlauf liest, dann kommen genau 4 Einträge: `aufgabe.bewegt` T3 (Board „Entwicklung“, von „In Arbeit“ nach „Erledigt“), `aufgabe.bewegt` T2 (von „Zu erledigen“ nach „In Arbeit“), `aufgabe.titel` T1 (alt „Login“, neu „Login reparieren“), `aufgabe.angelegt` T0 (Titel „Login“, Board „Entwicklung“, Spalte „Zu erledigen“), je `wer` `mi`, `anzahl` 4, `weiter` `null`. Rechenbeispiel: 5 Zeilen der Historie (Anlegen, Zugang beim Anlegen, Titel, 2 Bewegungen) − 1 gefalteter Zugang = 4. (Integration gegen den Interactor)
- [ ] **K2** Gegeben `entwicklung#2`, heute mit Zeitpunkt `2026-03-01T09:00:00+01:00` angelegt und danach umbenannt, wenn `mi` den Verlauf liest, dann steht `aufgabe.titel` vor `aufgabe.angelegt`, das Anlegen trägt `zeitpunkt` `2026-03-01T09:00:00+01:00` und `nachgetragen.geschriebenAm` mit der Schreibzeit, die Umbenennung `nachgetragen: null`. (Integration)
- [ ] **K3** Gegeben `entwicklung#1` aus K1, wenn `mi` mit `limit=2` liest und danach mit `nach=<weiter>`, dann trägt Seite 1 die beiden Bewegungen und ein `weiter`, Seite 2 Umbenennung und Anlegen und `weiter: null`, `anzahl` ist auf beiden Seiten 4, und beide Seiten zusammen sind dieselben 4 Einträge in derselben Folge wie mit `limit=50`; mit `limit=1` trägt jede der 4 Seiten `anzahl` 4 (die Gesamtzahl, nicht der Rest ab der Schranke), nur die vierte `weiter: null`. Rechenbeispiel: 4 Seiten × 1 Eintrag = 4 = `anzahl`. (Integration)

### Sichtbarkeit
- [ ] **K4** Gegeben `entwicklung#1` aus K1, um T4 auf „Personal“ gezogen und um T5 dort bewegt, wenn `mi` und `jb` den Verlauf lesen, dann bekommt `mi` 6 Einträge (davor `aufgabe.bewegt` T5 und `aufgabe.zugang` T4 mit Board „Personal“), `jb` die 4 Einträge von K1 und davor 2 Einträge `aufgabe.bewegt-anonym` (T5, T4), die genau `art`, `zeitpunkt`, `nachgetragen`, `wer`, `ueber` tragen und sich nur im Zeitpunkt unterscheiden; `anzahl` ist bei beiden 6. Gibt `mi` danach `jb` Leserecht auf „Personal“, liest `jb` beim nächsten Aufruf ohne neue Anmeldung dieselben 6 Einträge wie `mi`; nach dem Entzug wieder die beiden anonymen (Sicht zur Lesezeit). Rechenbeispiel: 4 Einträge von „Entwicklung“ + 2 Zeilen auf „Personal“ (Zugang T4, Bewegung T5) = 6. (Integration; „Personal“ über den Testseeder, B1821)
- [ ] **K5** Gegeben `personal#2`, auf „Personal“ als „Einarbeitung“ angelegt, dort in „Einarbeitung jb“ umbenannt und danach zu „Entwicklung“ hinzugefügt, wenn `jb` ihren Verlauf liest, dann stehen genau 3 Einträge: zuerst der Zugang zu „Entwicklung“ mit Board und Spalte, dann `aufgabe.titel` mit alt „Einarbeitung“ und neu „Einarbeitung jb“ (Feldänderungen sind aufgabenweit sichtbar, auch aus der Zeit nur auf „Personal“), zuletzt `aufgabe.angelegt` mit Titel „Einarbeitung“, ohne `board` und `spalte` (der Zugang beim Anlegen auf „Personal“ ist gefaltet, kein anonymer Eintrag); Rechenbeispiel: 4 Zeilen (Anlegen, Anlegezugang „Personal“, Titel, Zugang „Entwicklung“) − 1 gefalteter Zugang = 3; liest `jb` den Verlauf von `personal#1` (nur auf „Personal“), bekommt er dieselbe Antwort 404 `aufgabe.nicht-gefunden` wie für eine unbekannte Kennung. (Integration und API-Treiber)
- [ ] **K6** Gegeben die Marker-Welt der Sichtbarkeit (R00136) mit einer Aufgabe auf „Entwicklung“ und „Personal“ und einem Marker in jedem Text von „Personal“, wenn `jb` den Verlauf mit Sitzung und mit seinem Key in der Welt mit und ohne „Personal“ liest, dann steht in keiner Antwort ein Marker, und beide Antworten sind byte-gleich bis auf genau Zeile 9 (`weiter`, `nach`) und Zeile 10 (Zahl und Stellen der anonymen Einträge); ein anonymer Eintrag mit einem Feld mit Board- oder Spaltenbezug oder eine Feldänderung von „Personal“ als anonymer Eintrag lässt den Test scheitern (Positivkontrolle). (API-Treiber)

### Inhalt der Einträge
- [ ] **K7** Gegeben `entwicklung#1` mit je einer Handlung jeder Art, die heute geschrieben wird (Titel, Klasse, Labels, Fälligkeit, Beschreibung mit 1 234 Zeichen und danach leer, Herkunft, 3 Commit-Verweise, Signal, Zuständige, Reservierung und Freigabe durch einen Agenten mit Idempotenzschlüssel, Teilaufgaben anlegen bis wiederherstellen) und einem Marker in jedem gespeicherten Wert, wenn `mi` den Verlauf liest, dann trägt jeder Eintrag genau die Grundfelder und die Felder seiner Zeile der Positivliste (A00180), die Beschreibung nur `laenge` 1234 bzw. 0, die Commit-Verweise nur `anzahl` 3, und der Beschreibungstext, die Hashes und der Schlüssel stehen in keiner Antwort. (Integration, abgetastet über alle Arten)
- [ ] **K8** Gegeben die Teilaufgabe „B“ von `entwicklung#1` wurde als Aufgabe ausgegliedert, die nur auf „Personal“ liegt, wenn `mi` und `jb` den Verlauf von `entwicklung#1` lesen, dann steht bei beiden `teilaufgabe.ausgegliedert` mit `text` „B“, bei `mi` mit `neueAufgabeId` und `neueAufgabeNummer` der neuen Aufgabe (die Nummer so, wie sie im Kopf der neuen Aufgabe steht), bei `jb` mit `neueAufgabeId: null` und `neueAufgabeNummer: null`, sonst byte-gleich zu dem Eintrag, den `jb` sähe, wenn die neue Aufgabe gelöscht wäre; der Verlauf der neuen Aufgabe zeigt `mi` `aufgabe.ausgegliedert` ohne Felder (kein Titel, keine Nummer, keine Kennung der Quelle). (Integration)
- [ ] **K9** Gegeben der Agent `entw` hat mit dem Key von `mi` den Titel von `entwicklung#1` geändert, wenn `entw` mit diesem Key den Verlauf liest, dann antwortet der Weg 200 mit denselben Einträgen wie für `mi` mit Sitzung, die Umbenennung trägt `wer` `entw` und `ueber` `mi`, die Einträge von `mi` tragen `ueber: null`; dieselbe Lesung durch `jb` (eingeladen) antwortet 200. (API-Treiber)

### Abweisungen
- [ ] **K10** Gegeben `entwicklung#1`, wenn ohne Sitzung, mit `xyz` statt Kennung, mit `limit=0`, `limit=101`, `limit=05`, `nach=abc`, `nach=01.1`, `nach=9999999999999999999.1`, doppeltem `limit` oder einem unbekannten Feld gelesen wird, dann kommen in dieser Reihenfolge der Prüfung 401 `anmeldung.erforderlich` (auch mit `xyz` und `limit=0`), 400 `aufgabe.ungueltig` (`xyz`, auch mit `limit=0`), 400 `verlauf.ungueltig` für jede ungültige Abfrage — gleich für `personal#1` bei `jb` und für eine unbekannte Kennung, weil die Form vor der Sicht geprüft wird —, nie 500; eine gültige Anfrage an `personal#1` bei `jb` bekommt 404 `aufgabe.nicht-gefunden`, byte-gleich zur unbekannten Kennung, an `entwicklung#1` 200. Der Weg verdrängt den Direktweg nicht: `GET /api/aufgaben/entwicklung/1` liefert weiter die Aufgabe, und `GET /api/aufgaben/<guid>/verlauf` fällt nicht in `{kreis}/{nummer}` (heute 400 `aufgabe.ungueltig`). (API-Treiber)

### Archiviertes und gelöschtes Board
- [ ] **K11** Gegeben `entwicklung#1` aus K4 (um T4 zu „Personal“ hinzugefügt, um T5 dort bewegt) und `mi` ist Administratorin von „Personal“, wenn `mi` „Personal“ archiviert und `mi` und `sa` den Verlauf lesen, dann tragen bei beiden die Einträge T5 und T4 `aufgabe.bewegt-anonym` (ein archiviertes Board ist für jeden nicht sichtbar), `anzahl` 6; nach dem Zurückholen stehen sie wieder mit Board „Personal“. Wird „Personal“ stattdessen gelöscht, sehen `mi` und `sa` T5 und T4 dauerhaft anonym, „Personal“ steht in keiner Antwort, ein Eintrag `aufgabe.board-entfernt` erscheint nie, und `anzahl` und die Cursor der Seiten bleiben wie vor dem Löschen. Rechenbeispiel: vor dem Löschen 6 Einträge; nach dem Löschen dieselben 6 (2 davon anonym), die neue Zeile `aufgabe.board-entfernt` zählt nicht: 6 + 0 = 6. (Integration und API-Treiber)

### Zuordnung zur Angriffsmatrix

Die Proben stehen wörtlich in `Dokumentation/Sicherheit/Angriffsmatrix-I0113.md`; hier nur, welches Kriterium welche Muss-Zeile trägt. Muss-Zeilen ohne Kriterium sind Regeln, die über die Anwendung nicht als fachliches Beispiel herstellbar sind (Haken, gestellte Uhr, Kopf- und Pfadvarianten); sie trägt die genannte Bubble (WBS F0160).

| Kriterium | Muss-Zeilen der Matrix |
|---|---|
| K1 | B4 |
| K3 | E1 |
| K4 | C1, C2, E1, B6 (Lesezeit) |
| K5 | A3, B3, B5, C6, D3 |
| K6 | B1, B2, C7, D3 |
| K7 | G5, I1, I2, I3, I4 |
| K8 | G1, G2, G6 |
| K9 | A4, H1, H2, H4 |
| K10 | A1, A2, A3, B8, E5, E6, E7 |
| K11 | B6 (Superadmin), B9, D1, D2 |
| nur Bubble | A5, A6, A7, A9, A10, K2, L3 (B1811) · B7 (B1812) · C3, D4 (B1806) · C4, G3, G4 (B1808) · E2, E3, E4, E8 (B1807) · H3, I5, I7 (B1809) · K1, K4 (B1810) |

## Betroffene Verzeichnisstruktur

- Einstieg: `Source/KanbanE.Web/Aufgaben/` — dünner Adapter des Wegs neben `Kommentarendpunkt`, Eintrag in Wegliste und `Pfadfeld`.
- Logik: `Source/KanbanE.BL/Aufgaben/Verlauf/` (Interactor, Verlaufswahl, Sichtregel, Positivliste) und `Source/KanbanE.BL/Ereignisse/Aufgabenverlauf/` (lesendes Repository).
- Tests: `KanbanE.BL.UnitTests` und `KanbanE.BL.IntegrationTests` unter `Aufgaben/Verlauf/`, Architekturtest der Positivliste bei den Architekturtests, Akzeptanztests unter `Testfaelle/Verlauf/` und `Testfaelle/Sichtbarkeit/`.

## Technische Überlegungen

### Ablauf
1. **Anfrage prüfen** — `Verlaufswahl` aus `limit` und `nach` (`Abfragewert.Aus`, X00015); Fehler → 400 `verlauf.ungueltig`
2. **Sicht der Aufgabe** wie der Direktweg (A00098); nicht sichtbar → 404
3. **Seite und Anzahl lesen** in einer Abfrage-Familie mit einem Sichtprädikat
   - 3.1 `UNION ALL` aus `dbo.AufgabeEreignis` und `dbo.Spaltenwechsel` je `AufgabeId`
   - 3.2 Anlegezugang falten; `Zeitpunkt DESC, Nr DESC`; `TOP (limit + 1)`; Schranke aus `nach`
4. **Verweise auflösen** — je Verweisart eine Abfrage für die Seite; Sicht der ausgegliederten Aufgaben eine Abfrage
5. **Einträge bilden** nach Sichtregel und Positivliste; `weiter` aus der letzten gelieferten Zeile
6. **Protokoll** `aufgabe.verlauf-gelesen`

### Grobentwurf (Vorplanung — welche Bubbles es wirklich werden, entscheidet der entwickler)

Bubbles F0160 (WBS): B1804 Messung bei 10 000 Ereignissen (zuerst, kein Gate) · B1805 Abfragewerte → `Verlaufswahl` · B1806 Ereigniszeile + sichtbare Boards → `Voll | OhneOrt | Anonym | Verborgen` · B1807 Aufgabe + Boards + Wahl → `Verlaufszeilen` + `anzahl` · B1808 Zeilen → aufgelöste Verweise · B1809 Zeile + Verweise + Sicht → Eintrag (Positivliste, Architekturtest) · B1810 Interactor · B1811 Weg · B1812 Sichtbarkeitstest · B1813 Testsprache · B1821 Testseeder (Aufgabe auf einem zweiten Board per `INSERT`, vor B1806).

**Wichtige Einstiegsstellen:** Route im Aufgaben-Endpunktmodul; `Pfadfeld.MengenEinerAufgabe` (`verlauf`); Ausnahmeliste des Differenzvergleichs (`AusnahmelisteTests`, B1369).

**Klassen-Entwurf** (Namen nach A00180):
- `AufgabeVerlaufLesen` (Interactor) — Sicht, Lesen, Auflösen, Bilden, Protokoll
  - `Task<Verlaufsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, Verlaufswahl wahl, CancellationToken ct)`
- `Verlaufswahl` (DTO, immutable) — `Limit`, `Nach?`; `static Verlaufswahl? Aus(Abfragewerte werte)`
- `Verlaufssicht` (Kalkulator, rein) — `static Verlaufssichtart Beurteile(Verlaufszeile zeile, SichtbareBoards boards, bool istSuperadmin)`
- `Verlaufsdarstellung` (Kalkulator, rein) — `static Verlaufseintrag Bilde(Verlaufszeile zeile, AufgeloesteVerweise verweise)`
- `AufgabenverlaufRepository` (Repository, nur lesend, `Ereignisse/Aufgabenverlauf/`) — `Task<Verlaufslesung> LiesAsync(long aufgabeId, Sichtquelle sicht, Verlaufswahl wahl, CancellationToken ct)`
- `Verlaufszeilen` (benannte Collection), `Verlaufseintrag` (DTO), `Verlaufsergebnis` (`Seite | NichtGefunden`)

### Änderungen an bestehenden Klassen
- `Pfadfeld` — `verlauf` in die Mengen einer Aufgabe.
- Ausnahmeliste des Differenzvergleichs (B1369) — Zeilen 9 und 10 für diesen Weg.

## Tests

**Unit:** `Verlaufswahl`, `Verlaufssicht`, `Verlaufsdarstellung` — reine Funktionen, abgetastet über alle Arten und Sichtfälle.
**Integration:** `AufgabenverlaufRepository` und `AufgabeVerlaufLesen` gegen SQL Server mit gestellter Uhr (K1–K5, K7, K8, K11); Zähler `Lesemass`; die zweite Board-Zugehörigkeit legt der Testseeder per `INSERT` an (B1821, Matrix E7 — kein API-Weg setzt eine Aufgabe auf ein zweites Board).
**E2E / Akzeptanz:** API-Treiber gegen das echte Programm für K5 (404), K6, K9, K10, K11; kein Browser.

## Abhängigkeiten

- Abhängig von: I0099 (gruen), I0041 Nachtragen (gruen), I0106 Zuständige (gruen), I0229 Ausgliedern (gruen), I0090 Nur Sichtbares (R00136, Marker-Welt).
- Blockiert: F0161 / R00170 (Ansicht), I0043 (gleiche Sichtregel).

## Offene Fragen

- keine. Die Nummer der neuen Aufgabe ist entschieden (PO-Zeile 588, A00180 Nachtrag: Feld `neueAufgabeNummer`) und steht in K8.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0113.md` (security-reviewer) vor dem Bau.

## Manuelle Nachbereitungstätigkeiten

- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute schreibt kanbanE jede Änderung und Bewegung einer Aufgabe in zwei Historientabellen, aber niemand kann sie lesen — das Fenster zeigt im Reiter „Verlauf“ nur einen Platzhalter, und ein Agent hat keinen Weg, vor einer Handlung nachzusehen, was zuletzt geschah. Wenn ein lesender Weg die beiden Tabellen zur Lesezeit zusammenführt und je Art nur die freigegebenen Felder ausgibt, dann ist die Spur für Mensch und Agent dieselbe, ohne eine zweite Wahrheit oder eine Migration (Zielbild 4: Verlauf aus dem Archiv gerechnet). Die eine Sichtregel für Seite und `anzahl` sorgt dafür, dass eine Aufgabe auf zwei Boards weder Lücken zeigt, die sich der Betrachter nicht erklären kann, noch etwas über das verborgene Board verrät außer Dasein, Zeit und Person einer Bewegung — genau das, was der Auftrag (Z. 392) verlangt. Der Hebel liegt beim Lesen und nicht beim Schreiben, weil die Tabellen alles Nötige schon tragen; die Positivliste mit Architekturtest verhindert, dass eine künftige Ereignisart roh (mit Schlüssel oder Beschreibungstext) nach außen kommt.

## Missing-Docs

- Glossar: „Verlauf“ und „Seite (einer Liste)“.
- Ob die Abfrage über 10 000 Ereignisse ohne Index trägt, ist nicht gemessen (B1804).

## Notizen

**Optionen** (aus ADR-0121, entschieden vom architekt bzw. PO): Quelle UNION ALL zur Lesezeit (gewählt) statt Projektion oder SQL-Sicht; Schlüssel-Cursor statt Offset; Beschreibung nur Länge statt Auszug oder Volltext; Sicht B eng (PO) statt strikt oder Marker ohne Person.

Verworfene Alternativen:
- eine Anforderung für Weg und Ansicht — über etwa zehn Kriterien (`AI-Team/factory.md` A), deshalb R00169 und R00170.
- F0160 weiter schneiden (erst ohne Sichtregel) — bei einer Aufgabe auf zwei Boards nicht auslieferbar, der Teil ohne Sichtregel wäre ein Leck.

**Drei Amigos (still, Empfehlung übernommen):** Grenzwert `limit` 1/100/0/101 → aufgenommen (K10, Bubble B1805); Leerfall „kein Eintrag“ → verworfen (jede lesbare Aufgabe hat mindestens ihr Anlegen, auch ohne Ort); gleicher Zeitpunkt zweier Einträge → Bubble B1807 (nur über gestellte Uhr herstellbar); gelöschte Aufgabe → verworfen (I0112 rot); `aufgabe.board-entfernt` → zuerst verworfen, mit dem Nachzug als K11 aufgenommen (Löschen und Archivieren eines Boards sind über die API herstellbar, PO-Zeilen 586 und 590); Archivieren einer Aufgabe → mit I0111; unbekannte Art → Bubble B1809 (über die Anwendung nicht herstellbar).

**Umfang** (gezählt aus der WBS): F0160 10 Bubbles, Aufwand-Untergrenze 20 (10 × 2, Hypothese je Bubble), mit `2-4` bis 32 (6 × 4 + 4 × 2). Nach dem Nachzug: 11 Bubbles (B1821 Testseeder neu), Untergrenze 22 (11 × 2), mit `2-4` bis 36 (7 × 4 + 4 × 2; B1811 jetzt `2-4`).

**Nachtrag 2026-12-16** (Karte #113, Lauf 113-planer-2, über `/anforderung review`; Grundlage Angriffsmatrix-I0113 Entscheidungen E1–E8, PO `AI-Team/po-entscheidungen.md` Zeilen 586–593, ADR-0121 Nachtrag zu Festlegung 4, A00180 Nachtrag): Feldänderungen aufgabenweit sichtbar; archiviertes und gelöschtes Board nicht sichtbar; Sicht zur Lesezeit; `anzahl` Gesamtzahl; `verlauf.ungueltig` kanonisch mit fester Reihenfolge; Route vor `{kreis}/{nummer}`; `neueAufgabeNummer`. Geändert: Beschreibung (Satz zur Sichtregel), Story US-2 „Auf einem verborgenen Board angelegt“ (Umbenennung, „hinzugefügt“ statt „gezogen“: kein API-Weg setzt eine Aufgabe auf ein zweites Board, Matrix E7), Funktionale Anforderungen (Sichtregel, nicht sichtbare Boards, Lesezeit, `anzahl`, Fehler und Reihenfolge, Route), K3, K4, K5, K8, K10 erweitert, K11 neu, Abschnitt „Zuordnung zur Angriffsmatrix“, Tests, Offene Fragen, Notizen.
