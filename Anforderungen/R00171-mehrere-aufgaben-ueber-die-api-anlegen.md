---
id: R00171
status: Neu
datum: 2026-12-16
---

# R00171: Mehrere Aufgaben über die API anlegen

## Beschreibung

Ein Agent oder ein Mensch legt mit einem Aufruf bis zu 5000 Aufgaben auf einem Board an: Die Liste entsteht ganz oder gar nicht, die Nummern laufen in der Reihenfolge der Liste, die erste Zeile liegt oben, und wer das Board offen hat, sieht die neuen Karten ohne Neuladen. Ist eine Zeile ungültig, nennt die Antwort den Fehler des Einzelwegs und die Stelle in der Liste, und nichts ist angelegt.

Diese Anforderung klammert das Feature F0162 der Interaction I0096 „Mehrere Aufgaben aus einer Liste“ (Karte #96). Nicht Umfang: Schlüssel je Zeile (F0163), Schnelleingabe je Zeile (F0164), Vorschau einer Liste (F0165), Listenform im Dialog „Neue Aufgabe“ (F0166) — eigene Folgekarten. Bis F0163 und F0164 stehen, sind `key` im Eintrag und `schnelleingabe` am Kopf unbekannte Felder (400), nie still ignoriert.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt, jede Änderung sofort sichtbar), Leitplanke 7 (jede schreibende Aktion eine Transaktion), Leitplanke 8 (Sammelanfragen bis 5000 Einträge), Leitplanke 12 (Sammelanfragen mit 5000 Einträgen unter 10 s; live in unter 1 s). Kein Widerspruch zur Vision.

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

## User Stories

### US-1
**Agent legt eine Befundliste in einem Aufruf an**

Als Agent mit dem Key „factory“ des Benutzers `mi` möchte ich eine Liste von Aufgaben in einem Aufruf anlegen, damit eine Liste von Befunden entweder ganz auf dem Board steht oder gar nicht und ich bei einem Fehler weiß, welche Zeile es war.

**Szenario: Drei Zeilen**
- **Gegeben** `mi` mit `bearbeiten` auf „Entwicklung“, der Nummernkreis von „Entwicklung“ bei 0, in der ersten Spalte liegt schon die Karte „Alt“
- **Wenn** der Agent `POST /api/aufgaben/mehrere` mit `{board: "entwicklung", aufgaben: ["A", "B", "C"]}` sendet
- **Dann** antwortet die API 201 mit `#1` „A“, `#2` „B“, `#3` „C“ in dieser Reihenfolge, jede mit `neu: true`
- **Und** die erste Spalte zeigt von oben „A“, „B“, „C“, „Alt“

**Szenario: Eine Zeile ungültig**
- **Gegeben** wie oben
- **Wenn** der Agent `["A", "B", <Titel aus 201 Zeichen>]` sendet
- **Dann** antwortet die API 400 `titel.ungueltig` mit `eintrag: 2`
- **Und** es gibt keine neue Aufgabe, und die nächste Anlage auf „Entwicklung“ bekommt `#1`

**Szenario: Zu viele Zeilen**
- **Gegeben** wie oben
- **Wenn** der Agent 5001 Einträge sendet
- **Dann** antwortet die API 400 `sammel.zu-gross`, und es entsteht nichts

### US-2
**Neue Karten erscheinen live**

Als Teammitglied `jb` mit dem Board „Entwicklung“ offen möchte ich Aufgaben, die ein Agent als Liste anlegt, ohne Neuladen sehen, damit ich mit dem aktuellen Stand arbeite.

**Szenario: Liste eines Agenten**
- **Gegeben** `jb` hat „Entwicklung“ offen
- **Wenn** der Agent von `mi` drei Aufgaben als Liste anlegt
- **Dann** zeigt das Board von `jb` die drei Karten oben in Listenreihenfolge, ohne dass `jb` neu lädt

### US-3
**Die Liste verrät nichts über fremde Boards**

Als Betreiber der Instanz möchte ich, dass der neue Weg einem Aufrufer ohne Recht nichts anderes antwortet als das Anlegen einer einzelnen Aufgabe, damit er kein Board und keinen Inhalt offenlegt.

**Szenario: Board nicht sichtbar**
- **Gegeben** `ka` sieht „Entwicklung“ nicht
- **Wenn** `ka` eine Liste mit einer ungültigen ersten Zeile für „Entwicklung“ sendet
- **Dann** ist die Antwort Byte für Byte dieselbe wie beim Anlegen einer einzelnen Aufgabe auf „Entwicklung“ (404 `board.nicht-gefunden`)

## Funktionale Anforderungen
- Ein Aufruf trägt ein Board, optional eine Spalte und eine Vorbelegung der Zuständigen, und eine Liste von Einträgen; ein Eintrag ist ein Titel oder ein Objekt mit `titel`, `zustaendige`, `klasse`, `labels`, `faellig`, `herkunft` (ADR-0122 Entscheidung 1).
- Der Weg liest streng mit eigener Eingabeform, nicht mit der des Einzelwegs: unbekannte Felder, doppelte Felder und andere Schreibweisen (`Titel`, `Aufgaben`) an der Wurzel und im Eintrag sind 400 `anfrage.ungueltig`; `zeitpunkt` (Nachtrag) und `beschreibung` gibt es auf diesem Weg nicht (Angriffsmatrix E1).
- Jede Zeile wird geprüft und geschrieben wie `POST /api/aufgaben` mit denselben Feldern; Fehler tragen den Code des Einzelwegs und `eintrag` (0-basiert in `aufgaben`).
- Alles oder nichts: eine ungültige Zeile verhindert jede Aufgabe, jede Historienzeile, jede Nummer und jede Meldung (PO #96 (4)).
- Nummern laufen in Zeilenfolge aufwärts aus einer Reservierung; die erste Zeile liegt ganz oben in der Spalte, die Gruppe als Block über den vorhandenen Karten (PO #96 (1)).
- Nach dem Commit genau eine Meldung `aufgaben.angelegt` mit der Zahl je Board; das offene Board liest nach.
- Rechte einmal je Aufruf am Board, vor jedem Wert: 404 bzw. 403 byte-gleich zum Einzelweg; Key mit den Rechten seines Eigentümers und `X-KanbanE-Wer` wie dort; ein Eingeladener legt nie an.

## Nicht-funktionale Anforderungen
- Performance: Anweisungen je Aufruf unabhängig von der Zahl der Zeilen innerhalb der Scheibe (Zähler am einzigen Schreibort bei 1, 10, 1000, 5000 Zeilen; Gate); 5000 Zeilen in unter 5 s (ADR-0122 Szenario 3, Vision 12: unter 10 s) — Abnahme in der Maß-Probe und der Messung des Baus, gepaart bei vergleichbarer Last, nicht als Wanduhr-Assert im Gate (`zeitkriterien.md`).
- Sicherheit: Zählung der Einträge und Körpergrenze 8 MiB vor jeder Datenbank und vor dem Puffern; Recht vor Wert; das Protokoll nennt nie einen Titel im Wortlaut; Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0096.md` — ihre Muss-Zeilen sind die Abnahme-Proben, Zuordnung unter „Zuordnung Angriffsmatrix“.
- Endpunkte-Beschreibung: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, gemessen vorher und nachher; die Grenzen werden nie angehoben; Vollform über 46 000 B meldet der entwickler.

## Akzeptanzkriterien

Ebene je Kriterium: Integrationstest gegen den Interactor, wo nicht anders genannt; Akzeptanztest nur für Weg, Rechte an der Tür und Beschreibung; kein Browser-E2E (keine neue Bedienung).

### Fertig-Kriterium des Slice (F0162)
- [ ] (1) Gegeben `mi` mit `bearbeiten` auf „Entwicklung“, Nummernkreis bei 0, die Karte „Alt“ oben in der ersten Spalte, wenn ihr Agent mit dem Key „factory“ `["A", "B", "C"]` als Liste anlegt, dann antwortet die API 201 mit `#1` „A“, `#2` „B“, `#3` „C“ in Zeilenfolge, jede mit `neu: true`, und die Spalte zeigt von oben „A“, „B“, „C“, „Alt“ (Akzeptanztest)
- [ ] (2) Gegeben wie (1), wenn `["A", "B", <201 Zeichen>]` angelegt wird, dann antwortet die API 400 `titel.ungueltig` mit `eintrag: 2`, es gibt keine neue Aufgabe, keine Historienzeile und keine Meldung, und die nächste Anlage bekommt `#1` (Rechnung: 0 verbrauchte Nummern + 1 = `#1`)
- [ ] (3) Gegeben wie (1), wenn 5000 Einträge angelegt werden, dann entstehen `#1` bis `#5000`; mit 5001 Einträgen antwortet die API 400 `sammel.zu-gross` ohne einen Datenbankaufruf (Zähler 0), mit 0 Einträgen 400 `sammel.leer`, mit einem Körper von 8 MiB + 1 B 413 `anfrage.zu-gross` vor dem Puffern (Akzeptanztest für 413)

### Gleich dem Einzelweg
- [ ] (4) Gegeben ein Eintrag `{titel: "Login", zustaendige: ["jb"], klasse: "bug", labels: ["ui"], faellig: "2026-12-16", herkunft: ["kd:I0007"]}`, wenn er als Liste und als `POST /api/aufgaben` angelegt wird, dann tragen beide Aufgaben dieselben Felder, dieselben Historienzeilen und dieselben Antwortcodes bei denselben Fehlern (`klasse: "gibtsnicht"` und `klasse: "kl-p"` — Klasse nur des Boards „Personal“ — ⇒ 400 `klasse.unbekannt` mit `eintrag`, byte-gleich); `zustaendige: ["mi"]` am Kopf gilt für jede Zeile ohne eigene, ein Eintrag mit eigenen ersetzt sie ganz; der Kopf `spalte` wird gegen dieses Board geprüft: `4` (Spalte von „Personal“), `999`, `-1`, `"2"` ⇒ 400 `spalte.ungueltig` ohne `eintrag`, byte-gleich untereinander, nichts entsteht
- [ ] (5) Gegeben ein Eintrag mit `key`, `zeitpunkt`, `beschreibung` oder `board`, ein Eintrag mit `titel` zweimal oder als `Titel`, oder der Kopf mit `schnelleingabe` oder einem unbekannten Feld, wenn die Liste angelegt wird, dann antwortet die API 400 `anfrage.ungueltig` (im Eintrag mit `eintrag`, an der Wurzel ohne), und nichts entsteht — auf keinem Board; ein Eintrag `42` (weder Titel noch Objekt) ist 400 `anfrage.ungueltig` mit `eintrag: 0`, `{}` ohne `titel` 400 `titel.ungueltig`; die Form aller Zeilen geht dem Zustand vor: `42` in Zeile 3 und die stillgelegte Person `pk` als Zuständige in Zeile 1 ⇒ `anfrage.ungueltig` mit `eintrag: 2` (Angriffsmatrix E1, E2, E4)

### Rechte
- [ ] (6) Gegeben `ka` sieht „Entwicklung“ nicht, `jb` sieht es ohne `bearbeiten`, `gi` ist dort Eingeladener, wenn jeder eine Liste mit ungültiger erster Zeile sendet, dann antworten 404 `board.nicht-gefunden` bzw. 403 `recht.fehlt` Byte für Byte wie `POST /api/aufgaben` auf dasselbe Board, und kein Eintrag wird geprüft; was nur vom eigenen Körper abhängt, geht dem Recht vor: `ka` mit einem unbekannten Feld an der Wurzel ⇒ 400 `anfrage.ungueltig`, mit 5001 Einträgen ⇒ 400 `sammel.zu-gross` (Angriffsmatrix E3); ohne Ausweis, mit Passwortpflicht, fremder Herkunft, falschem Inhaltstyp oder fehlerhaftem `X-KanbanE-Wer` antwortet der Weg byte-gleich wie der Einzelweg, ohne den Körper zu lesen (Akzeptanztest)

### Nummern und Plätze unter Last
- [ ] (7) Gegeben der Nummernkreis bei 0, wenn 20 Listen zu je 10 Zeilen gleichzeitig auf „Entwicklung“ angelegt werden, dann tragen die 200 Aufgaben die Nummern 1 bis 200 ohne Lücke und ohne Dublette, jede Liste hat zusammenhängende Nummern in Zeilenfolge, und ihre Karten liegen als Block in Zeilenfolge; teilen sich zwei Boards einen Nummernkreis, entsteht auch bei gleichzeitiger Liste und Einzelanlage keine Dublette

### Live und Protokoll
- [ ] (8) Gegeben `jb` hat „Entwicklung“ offen, wenn der Agent von `mi` drei Aufgaben als Liste anlegt, dann kommt genau eine Meldung `aufgaben.angelegt` mit genau den Feldern `{id, art, board, zeit, zahl}` und `zahl: 3`, und das Board von `jb` zeigt „A“, „B“, „C“ oben ohne Neuladen; ein Teammitglied, das nur „Personal“ sieht und offen hat, bekommt nichts; eine abgewiesene oder zurückgerollte Liste meldet nichts (Modultest `strom.js` + Akzeptanztest)
- [ ] (9) Gegeben ein Titel mit dem Markenwort „Zebrafink“, wenn die Liste angelegt oder abgewiesen wird, dann steht „Zebrafink“ in keiner Protokollzeile und in keinem Fehlerkörper (der nennt nur `fehler` und `eintrag`); die Zeile `sammel.geschrieben` nennt Art `anlegen`, die Zahl der Einträge und den Benutzer

### Beschreibung
- [ ] (10) Gegeben `GET /api/endpunkte` und `GET /api/openapi.json`, wenn sie gelesen werden, dann nennen sie `POST /api/aufgaben/mehrere` mit Körper, Antwort und den Codes `sammel.zu-gross`, `sammel.leer` und dem Feld `eintrag`; Zusammenfassung ≤ 170 Zeichen, Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, gemessene Größen vorher und nachher im Bericht (Akzeptanztest)

### Zuordnung Angriffsmatrix → Kriterium
Die Proben stehen wörtlich in `Dokumentation/Sicherheit/Angriffsmatrix-I0096.md`; je Bubble die Zeilen und Mutanten in der WBS-Notiz.

| Muss-Zeilen (Matrix) | Kriterium |
|---|---|
| K1–K5 (Kontrollpaar) | (1), (3) |
| F1, F3, B10, I2 (Archiv/Löschen) | (2) |
| C1–C4 | (3) |
| D5, D6, E1, E4 | (4) |
| B3, D1–D4, E6 | (5) |
| A1, A2, A5, A6, A7, A8, B1, B2, B4–B7 | (6) |
| F4, F5 (Dublette) | (7) |
| G1, G2 | (8) |
| H1–H3 | (9) |
| G3, J1–J3, K2, D5 (Rohtext), L1–L5, M1, M4 | Folgekarten #317–#320 (F0163–F0166) |

## Betroffene Verzeichnisstruktur
- Logik: `Source/KanbanE.BL/Aufgaben/Sammeln/` (Rahmen, neue Art „anlegen“ neben „Felder ändern“) und `Source/KanbanE.BL/Aufgaben/` (Anlegeschritt, Zusammenführung), `Nummernkreise/`, `Boards/Platzierung/`.
- Adapter: `Source/KanbanE.Web/Aufgaben/` (neuer Sammelendpunkt neben `Aufgabensammelendpunkt`), `Source/KanbanE.Web/wwwroot/strom.js`.
- Tests spiegeln die Themenordner in Einheits-, Integrations- und Akzeptanztest-Projekt.

## Technische Überlegungen

### Ablauf
1. **Maß-Proben (a) und (c)** zuerst (≤ ½ h, Wegwerf-Datenbank): Schreibform V1 oder V2, Platzfolge (ADR-0122 Entscheidungen 2, 5).
2. **Tür**: 401 → 415 → 413 (8 MiB vor dem Puffern) → UTF-8/JSON → Zählung `aufgaben` (`sammel.zu-gross`, `sammel.leer`) → strenge Wurzel.
3. **Recht vor Wert**: Board sichtbar (404), `bearbeiten` (403), byte-gleich zum Einzelweg.
4. **Form aller Zeilen** in Anfragereihenfolge, kleinster fehlerhafter Index.
5. **Eine Transaktion**: Board aktiv → Spalte → Nachschlag (je Art eine Mengenabfrage) → Zusammenführung je Zeile, erster Fehler beendet → Schreiben (V1/V2) → Nummernreservierung zuletzt → Commit; Verklemmung einmal wiederholt, dann 409 `sammel.konflikt`.
6. **Meldung** `aufgaben.angelegt` je Board nach dem Commit; `strom.js` liest das Board nach.

### Grobentwurf (Vorplanung, die Bubbles entscheidet der entwickler)
Bubbles B1822–B1830 in der WBS (`Dokumentation/Planung/kanbane.md`, F0162): Maß-Proben → Listenanfrage prüfen (rein) → Zeilen auflösen und zusammenführen → Aufgaben mengenweise schreiben → Nummern aus einer Reservierung → Interactor → Weg (dünner Adapter, gemeinsame Hilfen aus `Aufgabensammelendpunkt` gehoben) → Board folgt neuen Aufgaben (`strom.js`) → Äquivalenztest zum Einzelweg.

**Wichtige Einstiegsstellen:** neuer Weg `POST /api/aufgaben/mehrere` (`.AuchMitKey()`, kein `.AuchBeiPasswortpflicht()`, `.Wirkung(Wirkungen.BoardBearbeiten)`); Rahmen A00152 bekommt die zweite Art (A00182); `strom.js` behandelt die neue Meldungsart.

**Klassen-Entwurf** (Namen als Vorschlag nach A00182):
- `AufgabenMehrereAnlegen` (Interactor) — Tür bis Meldung wie im Ablauf.
  - `Task<Listenanlageergebnis> LegeAnAsync(Listenanlage anlage, Handelnder wer, CancellationToken ct)`
- `Listenanlage` (DTO, immutable) — Board, Spalte, Vorbelegung, Einträge in Anfragereihenfolge.
- `Listenanlageergebnis` (DTO) — Aufgaben in Zeilenfolge (`id`, `nummer`, `titel`, `neu`) oder Abweisung mit Code und `eintrag`.
- `NummernkreisRepository.ReserviereAsync(tx, kreis, anzahl)` (Operation) — eine Anweisung `Letzte = Letzte + N`.

### Änderungen an bestehenden Klassen
- `Aufgabensammelendpunkt`: gemeinsame Hilfen (Mindestrate, Lesefrist, Abweisung mit `eintrag`) in einen gemeinsamen Baustein heben (Vorschlag 6 des architekt), statt sie zu kopieren.
- `Schnelleingabenachschlag` bleibt unverändert (Liste von Zerlegungen erst in F0164).

### Artboard
Kein Artboard für diesen Slice: keine neue Bedienung; die Listenform des Dialogs (D0010) gehört F0166.

## Tests
Nach Test-Pyramide und „Interactor je Interaction“ (`gemeinsam/regeln.md`):

**Einheitstests:** Prüfung der Listenanfrage (Form, strenge Wurzel, Index), Abbildung Kopf-Vorbelegung ↔ Eintrag.
**Integration** (gegen SQL Server, Uhr, GUID-Folge, Verteiler ersetzt): Kriterien (1)–(9) gegen den Interactor; Haken nach dem ersten Schreibblock ⇒ nichts steht, 0 Meldungen; Zähler der Anweisungen bei 1, 10, 1000, 5000; 5001 ⇒ 0 Datenbankaufrufe; Mutanten nach ADR-0122 „Durchsetzung“ (Grenze 4999/5000/5001, Meldung vor dem Commit, Meldung je Aufgabe, Nummer je Zeile, Nummern/Plätze rückwärts).
**Akzeptanztests:** Weg, 413, Rechte byte-gleich, Beschreibung, Live-Nachlesen.
**E2E:** keines (kein Hot Path; keine neue Bedienung).

## Abhängigkeiten
- Abhängig von: I0036 (Rahmen A00152, grün), I0094 (Anlegen, grün), F0123 (Felder beim Anlegen, grün), I0039 (Schlüssel, für F0163).
- Blockiert: F0163 Schlüssel je Zeile, F0164 Schnelleingabe je Zeile (und damit F0165, F0166).

## Offene Fragen
- keine an den Auftraggeber. Maß-Probe (a) entscheidet V1/V2 (ADR-0122); die Kriterien gelten für beide.

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix I0096 liegt vor (Lauf 96-security-reviewer-1); der entwickler baut ihre Muss-Zeilen je Bubble zuerst als Test (Reihenfolge in der Matrix, „Abnahme-Proben für den Bau“).

## Manuelle Nachbereitungstätigkeiten
- keine (keine Migration, keine Konfiguration).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Ohne diesen Weg muss ein Agent der Software Factory eine Befundliste mit N Einzelaufrufen anlegen; bricht die Verbindung mitten in der Liste ab, steht eine halbe Liste auf dem Board, und niemand weiß, welche Zeilen fehlen. Mit einem Weg, der die ganze Liste in einer Transaktion prüft und schreibt, entsteht entweder alles oder nichts (Leitplanke 7), und die Antwort nennt die fehlerhafte Zeile; der Agent korrigiert genau diese Zeile und sendet erneut, ohne aufzuräumen. Nummern aus einer Reservierung in Zeilenfolge und die erste Zeile oben lassen die Liste auf dem Board lesen, wie sie geschrieben wurde. Eine Meldung je Board statt je Aufgabe hält die Ereignisströme bei 5000 Zeilen offen, und das Nachlesen zeigt Menschen die Liste live (Zielbild 1). Der API-Kern ist der Hebel, weil Schlüssel, Schnelleingabe, Vorschau und Dialog alle auf genau diesem Weg aufsetzen.

## Missing-Docs
- Glossar ohne „Schlüssel (einer Aufgabe)“ und „Liste (beim Anlegen)“ — Frage an den fachspezialist.

## Notizen

### Verworfene Alternativen (ADR-0122)
- Zweite Form am Einzelweg `POST /api/aufgaben`: zwei Grenzen und zwei Antworten an einem Weg.
- Server zerlegt einen Textblock: Zeilenregel in zwei Sprachen.
- N Einzelaufrufe: bricht „eine Transaktion“.
- Teilerfolg bzw. Liste aller Fehler: bricht das Kriterium bzw. wird zum Orakel über 5000 Zeilen; alle Fehler zeigt die Vorschau (F0165).
- Ein Slice für alles: mehr als 20 Bubbles und rund 30 Kriterien — nach „Schlank planen“ (höchstens etwa zehn Kriterien) geschnitten in fünf Features.
