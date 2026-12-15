---
id: R00150
status: Neu
datum: 2026-12-15
---

# R00150: Schnelleingabe mit Kürzeln

## Beschreibung

Wer eine Aufgabe anlegt, schreibt Zuständige, Klasse, Label, Fälligkeit und Herkunft direkt in den Titel (`Login reparieren @jb class:bug label:ui due:morgen kd:I0007`). Der Dialog „Neue Aufgabe“ zeigt vor dem Anlegen, was daraus wird (Resttitel, erkannte Felder, Wörter, die Text bleiben, Fehler); Strg+Enter legt jederzeit an. Agenten setzen dieselben Felder strukturiert beim Anlegen, und ihr Titel bleibt wörtlich, solange sie die Schnelleingabe nicht ausdrücklich verlangen.

Diese Anforderung klammert die vier Features der Interaction I0095: F0123 Felder beim Anlegen setzen, F0124 Titel als Schnelleingabe deuten, F0125 Vorschau der Schnelleingabe, F0126 Schnelleingabe und Felder im Dialog.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Mensch und Agent gleichberechtigt; vollständige Oberfläche), Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer), Leitplanke 7 (eine Transaktion je Aktion, Historie), Leitplanke 12 (Mengengerüst). Kein Widerspruch zum Nicht-Ziel „keine @-Mentions“: `@kürzel` weist zu und benachrichtigt niemanden (PO #95 (5)).

Nicht Umfang: die Beschreibung im Anlegedialog (I0256, PO #95 (2)); mehrere Aufgaben aus einer Liste (I0096, nutzt die Zerlegung je Zeile); Duplizieren (I0097, nutzt die Felder des Schreibkerns); die Tageszone der Instanz (I0141 tauscht nur den Provider `Kalendertag`).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Erwähnung](../Dokumentation/Domaenenwissen/D00057-erwaehnung.md) (verschieden von der Schnelleingabe: hier zählen nur eigenständige Wörter)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

## User Stories

### US-1
**Aufgabe mit Feldern in einer Zeile anlegen**

Als Teammitglied mit Recht `bearbeiten` auf einem Board möchte ich Zuständige, Klasse, Label, Fälligkeit und Herkunft beim Tippen des Titels mitgeben und vorher sehen, was erkannt wird, damit ich eine vollständige Karte ohne zweiten Bearbeitungsgang anlege.

**Szenario: Alle Kürzel erkannt**
- **Gegeben** `mi` mit `bearbeiten` auf „Entwicklung“, die Person `jb` aktiv, die Klasse `bug` auf „Entwicklung“, die Anwendung `kd` im Register, heute Dienstag, 15.12.2026 (Zone des Servers)
- **Wenn** `mi` im Dialog „Neue Aufgabe“ `Login reparieren @jb class:bug label:ui due:morgen kd:I0007` tippt
- **Dann** zeigt die Vorschau `jb` mit Namen, `bug`, `ui`, „Fällig Mittwoch, 16.12.2026“, `kd:I0007` und den Titel „Login reparieren“
- **Und** nach Strg+Enter liegt die Karte oben in der ersten Spalte, heißt „Login reparieren“, hat `jb` als einzigen Zuständigen (die Vorbelegung `mi` entfällt), Klasse `bug`, Label `ui`, Fälligkeit 16.12.2026 und Herkunft `kd:I0007`

**Szenario: Unbekanntes bleibt Text**
- **Gegeben** wie oben, es gibt keine Person `jbb`, keine Klasse `xyz` auf „Entwicklung“
- **Wenn** `mi` `Mail an hans@firma.de @jbb class:xyz due:29.02.` tippt und anlegt
- **Dann** nennt die Vorschau `@jbb`, `class:xyz` und `due:29.02.` als Wörter, die Text bleiben
- **Und** die Karte heißt genau `Mail an hans@firma.de @jbb class:xyz due:29.02.` und hat `mi` als Zuständige

**Szenario: Wort ausdrücklich als Text**
- **Gegeben** wie oben
- **Wenn** `mi` `\class:bug erklären` anlegt
- **Dann** heißt die Karte „class:bug erklären“ und hat keine Klasse

**Szenario: Stillgelegte Person**
- **Gegeben** die Person `pk` ist stillgelegt
- **Wenn** `mi` `Login @pk` tippt
- **Dann** zeigt die Vorschau den Fehler an `@pk`
- **Und** Strg+Enter legt nichts an, der Dialog meldet den Fehler und behält die Eingabe

**Szenario: Anlegen, ohne auf die Vorschau zu warten**
- **Gegeben** die Vorschau hat noch nicht geantwortet oder ist ausgefallen („Vorschau nicht verfügbar“)
- **Wenn** `mi` sofort Strg+Enter drückt
- **Dann** entsteht genau eine Karte mit denselben Feldern wie im ersten Szenario

### US-2
**Agent setzt Felder strukturiert**

Als Agent mit dem Key „factory“ des Benutzers `mi` möchte ich Klasse, Labels, Fälligkeit und Herkunft beim Anlegen als Felder mitgeben, damit ich keinen Text bauen muss und mein Titel nie umgedeutet wird.

**Szenario: Felder ohne Schnelleingabe**
- **Gegeben** wie US-1
- **Wenn** der Agent `POST /api/aufgaben` mit Titel `Login @jb due:morgen`, `zustaendige: ["jb"]`, `klasse: "bug"`, `labels: ["ui"]`, `faellig: "2026-12-16"`, `herkunft: ["kd:I0007"]` sendet
- **Dann** heißt die Aufgabe wörtlich „Login @jb due:morgen“ und trägt genau diese Felder in Stand 1
- **Und** die Historie hat je gesetztem Feld eine Zeile

**Szenario: Schnelleingabe ausdrücklich verlangt**
- **Gegeben** wie oben
- **Wenn** der Agent denselben Titel mit `schnelleingabe: true` sendet
- **Dann** heißt die Aufgabe „Login“ mit Fälligkeit 16.12.2026 und `jb` als Zuständigem

### US-3
**Kein Blick hinter fremde Boards**

Als Betreiber einer Instanz möchte ich, dass die Vorschau nichts verrät, was der Aufrufer über die Anlage nicht ohnehin erfährt, damit ein neuer Weg keine Personen, Klassen oder Boards offenlegt.

**Szenario: Board nicht sichtbar**
- **Gegeben** `ka` sieht „Entwicklung“ nicht
- **Wenn** `ka` die Vorschau für „Entwicklung“ mit `@jb class:bug` anfragt
- **Dann** ist die Antwort Byte für Byte dieselbe wie beim Anlegen auf „Entwicklung“ (404) und nennt weder `jb` noch `bug`

## Funktionale Anforderungen
- Der Titel wird nur gedeutet, wenn die Anlage `schnelleingabe: true` trägt; sonst bleibt er wörtlich (PO #95 (8)).
- Die Regel der Deutung gibt es genau einmal, auf dem Server; Vorschau und Anlage nutzen sie gleich (ADR-0104 Entscheidung 1 A).
- Erkannte Wörter: `@<kürzel>`, `class:<schlüssel>`, `label:<text>` und `label:"<text mit Leerzeichen>"`, `due:<wert>`, `<anwendung>:<verweis>`; Wörter stehen zwischen Leerraum, Reihenfolge beliebig.
- `due:` kennt `heute`, `morgen`, `übermorgen` (auch `uebermorgen`), `+N` (1–3650 Tage), `JJJJ-MM-TT`, `TT.MM.JJJJ` und `TT.MM.` (nächstes Vorkommen ab heute); `heute` ist der Kalendertag der Serverzone (PO #95 (1), (7)).
- Schlüsselwörter und Datumswörter ohne Unterscheidung von Groß- und Kleinschreibung, Kürzel und Verweise binär; ein Schlüsselwort geht einem gleichnamigen Anwendungskürzel vor (PO #95 (6)).
- Das erste `class:` und das erste `due:` gelten, jedes weitere bleibt Text; `@`, `label:` und Herkunft dürfen mehrfach vorkommen (PO #95 (4)).
- Ein Rückstrich vor einem Wort macht es zu Text, der Rückstrich entfällt (PO #95 (4)).
- Unbekannter Bezug (Person, Klasse des Boards, Anwendung, unlesbares Datum) bleibt Text; unzulässiger Bezug (stillgelegte Person, mehr als 20 je Art) ist ein Fehler (PO #95 (3)).
- Erkannte `@kürzel` ersetzen die Vorbelegung der Zuständigen ganz (PO #95 (5)); erkannte Klasse und Fälligkeit ersetzen die gesendeten, Labels und Herkünfte ergänzen sich.
- Die Anlage nimmt die strukturierten Felder `klasse`, `labels`, `faellig`, `herkunft` mit oder ohne Schnelleingabe, geprüft wie bei ihren Einzelwegen.
- Die Vorschau ist eine eigene Anfrage nur mit Sitzung; sie legt nichts an und nennt Fehler der Anlage im Ergebnis, nicht als Status.
- Der Dialog „Neue Aufgabe“ zeigt die Vorschau und bietet Klasse, Labels, Fälligkeit und Herkunft auch als eigene Felder.

## Nicht-funktionale Anforderungen
- Performance: höchstens vier Datenbankabfragen je Vorschau, gleich bei 1, 10 und 30 Wörtern (Zähler am Abfrageort, Gate); p95 der Vorschau < 300 ms bei 20 gleichzeitig tippenden Menschen — Abnahme-Probe in der Messung des Baus, nicht im Gate (`zeitkriterien.md`: Leistungsziel in der Messung).
- Sicherheit: Recht vor Wert (Sicht und `bearbeiten` vor jeder Zerlegung und Auflösung); Antworten ohne Recht byte-gleich zur Anlage; Körpergrenze beider Wege 16 KiB vor dem Puffern; das Protokoll nennt nie den Text oder ein Wort im Wortlaut; Angriffsmatrix vor dem Bau (ADR-0104 D1–D10).
- Benutzerfreundlichkeit: Strg+Enter wartet nie auf die Vorschau; Plaketten und Fehler mit Text, nie Farbe allein; 360 px bis Desktop, hell und dunkel; per Tastatur vollständig bedienbar.
- Endpunkte-Beschreibung: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, gemessen vorher und nachher; die Grenzen werden nie angehoben (ab 22 118 B Kurzform: Frage an den PO).

## Akzeptanzkriterien

Ebene je Kriterium: Integrationstest gegen den Interactor, wo nicht anders genannt; Browser-E2E nur für den Hot Path (Dialog: tippen → Plaketten → Strg+Enter).

### Fertig-Kriterium der Interaction (I0095)
- [ ] Gegeben `mi` auf „Entwicklung“, heute 15.12.2026, wenn sie `Login reparieren @jb class:bug label:ui due:morgen kd:I0007` im Dialog tippt und anlegt, dann zeigt die Vorschau vorher die erkannten Felder, und die Aufgabe heißt „Login reparieren“ mit `jb` als einzigem Zuständigen, Klasse `bug`, Label `ui`, Fälligkeit 16.12.2026 und Herkunft `kd:I0007` (E2E, Hot Path)

### Felder beim Anlegen (F0123)
- [ ] Gegeben der Agent von `mi`, wenn er `Login @jb due:morgen` mit `klasse: "bug"`, `labels: ["ui"]`, `faellig: "2026-12-16"`, `herkunft: ["kd:I0007"]` ohne Flag anlegt, dann heißt die Aufgabe wörtlich so und trägt die vier Felder in Stand 1 mit je einer Historienzeile (g)
- [ ] Gegeben eine Klasse `ops`, die nur auf „Personal“ existiert, wenn `mi` auf „Entwicklung“ mit `klasse: "ops"` anlegt, dann ist die Antwort 400 `klasse.unbekannt`, byte-gleich zu `klasse: "gibtsnicht"`, und es entsteht keine Aufgabe
- [ ] Gegeben 21 Labels oder 21 Herkünfte, wenn angelegt wird, dann 400 `labels.ungueltig` bzw. `herkunft.zu-viele`; 20 gehen
- [ ] Gegeben `schnelleingabe: "ja"` oder `1`, wenn angelegt wird, dann 400 `anfrage.ungueltig`
- [ ] Gegeben ein Fehler in einem Feld, wenn angelegt wird, dann gibt es weder Aufgabe noch Nummer noch Historie (eine Transaktion)

### Deutung des Titels (F0124)
- [ ] Gegeben `schnelleingabe: true`, wenn `Mail an hans@firma.de @jbb class:xyz due:29.02. Fehler:Login` angelegt wird (heute 15.12.2026, 2027 kein Schaltjahr), dann bleibt der Titel unverändert und die Vorbelegung `mi` gilt (b)
- [ ] Gegeben heute 15.12.2027, wenn `due:29.02.` angelegt wird, dann ist die Fälligkeit 29.02.2028
- [ ] Gegeben heute 15.12.2026, wenn `due:20.12.` bzw. `due:10.12.` angelegt wird, dann ist die Fälligkeit 20.12.2026 bzw. 10.12.2027; `due:+3650` ergibt 12.12.2036, `due:+0`, `due:+3651` und `due:31.02.` bleiben Text
- [ ] Gegeben `pk` stillgelegt, wenn `Login @pk` angelegt wird, dann 400 `zustaendige.stillgelegt` und keine Aufgabe (c)
- [ ] Gegeben `\@jb erklären` bzw. `\class:bug erklären`, wenn angelegt wird, dann heißt die Aufgabe „@jb erklären“ bzw. „class:bug erklären“ ohne Zuständigen `jb` bzw. ohne Klasse (d)
- [ ] Gegeben `Login class:bug class:ops due:morgen due:heute`, wenn angelegt wird, dann Klasse `bug`, Fälligkeit morgen, Titel „Login class:ops due:heute“
- [ ] Gegeben `Login Class:bug DUE:Morgen @JB`, wenn angelegt wird, dann Klasse `bug`, Fälligkeit morgen und `@JB` bleibt Text
- [ ] Gegeben eine Anwendung mit Kürzel `due` im Register, wenn `Login due:morgen` angelegt wird, dann ist das eine Fälligkeit, keine Herkunft
- [ ] Gegeben `@jb class:bug` ohne weiteres Wort, wenn angelegt wird, dann 400 `titel.ungueltig`
- [ ] Gegeben ein Text aus 2 000 Codepunkten, wenn angelegt wird, dann wird er gedeutet; bei 2 001 Codepunkten 400 `schnelleingabe.zu-lang`
- [ ] Gegeben `label:"zwei Worte"`, wenn angelegt wird, dann trägt die Aufgabe das Label „zwei Worte“
- [ ] Gegeben `@jb` im Titel und `zustaendige: ["mi", "ka"]`, wenn mit Flag angelegt wird, dann ist `jb` einziger Zuständiger; mit `labels: ["a"]` und `label:b` im Titel trägt sie `a` und `b`
- [ ] Gegeben eine Datei außerhalb des Bausteins Schnelleingabe (auch unter `wwwroot`) mit `due:`, wenn die Architekturprüfung läuft, dann ist sie rot; ohne diese Datei grün (Positivkontrolle; e)

### Vorschau (F0125)
- [ ] Gegeben `mi`, wenn sie die Vorschau mit dem Titel des Fertig-Kriteriums für „Entwicklung“ anfragt, dann nennt das Ergebnis Resttitel, `jb` mit Namen, `bug` mit Bezeichnung, `ui`, 2026-12-16 und `kd:I0007`, und die Zahl der Aufgaben bleibt gleich
- [ ] Gegeben jeder Fall des Fallbuchs (mindestens alle Titel dieses Abschnitts und von F0124), wenn er als Vorschau und als Anlage läuft, dann sind Resttitel und Felder gleich (a; Differenztest)
- [ ] Gegeben 1, 10 und 30 Wörter, wenn die Vorschau läuft, dann zählt der Zähler am Abfrageort höchstens vier Abfragen (e); ein Mutant „Abfrage je Wort“ macht den Test rot
- [ ] Gegeben `ka` ohne Sicht auf „Entwicklung“ bzw. `jb` ohne `bearbeiten`, wenn die Vorschau angefragt wird, dann ist die Antwort Byte für Byte die der Anlage (404 `board.nicht-gefunden` bzw. 403 `recht.fehlt`), und die Zerlegung wird nicht aufgerufen
- [ ] Gegeben ein Key statt einer Sitzung, wenn die Vorschau angefragt wird, dann 401 bzw. 403, nie 200
- [ ] Gegeben `@pk` (stillgelegt) oder 21 Labels, wenn die Vorschau angefragt wird, dann ist der Status 200 und der Fehler steht in `fehler` mit Feld und Code
- [ ] Gegeben ein Text mit einem Markenwort, wenn die Vorschau läuft, dann steht das Markenwort in keiner Protokollzeile
- [ ] Gegeben 20 Menschen tippen gleichzeitig (Messung im Bau, gepaart vorher/nachher bei vergleichbarer Last), dann ist p95 der Vorschau < 300 ms (Abnahme-Probe, nicht Gate)

### Grenzen der Wege
- [ ] Gegeben `Content-Length: 16385` bzw. ein chunked Körper von 1 MiB, wenn `POST /api/aufgaben` bzw. `POST /api/aufgaben/schnelleingabe` gerufen wird, dann 413 `anfrage.zu-gross` vor dem Puffern; 16 384 B gehen bis zur Prüfung des Inhalts
- [ ] Gegeben die Endpunkte-Beschreibung vor und nach dem Bau, wenn sie gemessen wird, dann ist die Kurzform ≤ 24 576 B und die Vollform ≤ 49 152 B, beide Messzeilen stehen im Bericht

### Dialog (F0126)
- [ ] Gegeben die Vorschau antwortet erst nach 2 s bzw. gar nicht, wenn `mi` sofort Strg+Enter drückt, dann entsteht genau eine Aufgabe mit den Feldern des Titels (f)
- [ ] Gegeben `mi` tippt weiter, während eine Vorschau unterwegs ist, wenn die ältere Antwort nach der jüngeren eintrifft, dann zeigt der Dialog die jüngere
- [ ] Gegeben die Vorschau, wenn eine Fälligkeit erkannt ist, dann steht sie ausgeschrieben mit Wochentag und Jahr da („Fällig Mittwoch, 16.12.2026“)
- [ ] Gegeben ein Fehler der Anlage (400), wenn angelegt wird, dann steht die Meldung am Titel bzw. am Feld, und der Dialog bleibt mit der Eingabe offen
- [ ] Gegeben `mi` setzt Klasse, Labels, Fälligkeit und Herkunft über die eigenen Felder des Dialogs (Klasse aus den Klassen des Boards), wenn sie anlegt, dann trägt die Aufgabe diese Felder
- [ ] Gegeben 360 px und Desktop, hell und dunkel, wenn die Vorschau mit Plaketten, Text gebliebenen Wörtern und Fehler steht, dann ist alles lesbar und per Tastatur erreichbar (Prüfung gegen Artboard D0010 durch den ux-reviewer)

## Betroffene Verzeichnisstruktur
Logik der Deutung unter `Source/KanbanE.BL/Aufgaben/Schnelleingabe/` (A00159), Anlegen und Schreibkern unter `Source/KanbanE.BL/Aufgaben/`, Wege unter `Source/KanbanE.Web/Aufgaben/`, Oberfläche in `Source/KanbanE.Web/wwwroot/aufgabe-neu.js` und neu `aufgabe-neu-vorschau.js` (A00160); Tests spiegeln die Themenordner (Einheit für Zerlegung und Datumswort, Integration gegen SQL Server für Auflösung, Anlage, Vorschau, Akzeptanz für die Wege, Browser nur Hot Path).

## Technische Überlegungen

### Ablauf
1. **Anlage** (`AufgabeAnlegen`)
   - 1.1 Form des Körpers (Felder, Flag), Recht vor Wert, Nachtragsrecht
   - 1.2 Transaktion: Anlageort; bei Flag Zerlegung, Auflösung, Zusammenführung mit den gesendeten Feldern
   - 1.3 Aufgabe, Zuständige, Platz oben, `aufgabe.angelegt`, Zugang; je gesetztem Feld Klasse, Labels, Fälligkeit, Herkunft mit Historienzeile (Stand 1); Nummer zuletzt
   - 1.4 nach dem Commit Meldung `aufgabe.angelegt` je Board
2. **Vorschau** (`SchnelleingabeVorschau`)
   - 2.1 Sitzung, Board, Sicht, `bearbeiten` — vor jeder Zerlegung
   - 2.2 dieselbe Zerlegung, Auflösung, Zusammenführung; nichts schreiben; Fehler ins Ergebnis
3. **Dialog**: entprellt Vorschau anfragen, Plaketten zeigen; Strg+Enter sendet sofort mit Flag

### Grobentwurf

Vorplanung aus der WBS (I0095, 17 Bubbles B1540–B1556) — welche Bubbles es am Ende werden, entscheidet der Entwickler:

| Feature | Bubble | Eingabe → Ausgabe |
|---|---|---|
| F0123 | B1540 Anlegeanfrage mit Feldern prüfen | JSON-Körper → Anlegeanfrage oder Eingabefehler |
| F0123 | B1541 Felder im Schreibkern schreiben | `Aufgabenfelder` + Transaktion → Felder und Historienzeilen |
| F0123 | B1542 Klasse gegen das Anlageboard auflösen | Klassenschlüssel + Board, Anwendungskürzel → Ids oder Fehler |
| F0123 | B1543 Anlegen mit Feldern | Anlegeanfrage + Benutzer → `Angelegt` oder Fehler |
| F0123 | B1544 Anlegeweg mit Feldern und Beschreibung | HTTP ↔ Anlegeanfrage |
| F0124 | B1545 Rohtext zerlegen | Rohtext → `Zerlegung{Resttitel, Woerter}` |
| F0124 | B1546 Datumswort lesen | Wort + heute → `DateOnly?` |
| F0124 | B1547 Kalendertag der Serverzone | `TimeProvider` + Zone → `DateOnly` |
| F0124 | B1548 Bezüge auflösen | Zerlegungen + Board → `Schnelleingabebild` |
| F0124 | B1549 Bild und Felder zusammenführen | Bild + gesendete Felder → `Aufgabenfelder` + Resttitel |
| F0124 | B1550 Anlegen mit Schnelleingabe | Anlegeanfrage mit Flag → `Angelegt` oder Fehler |
| F0125 | B1551 Vorschau als Trockenlauf | Vorschauanfrage → `Vorschau(Bild)` oder Tür-/Rechtsfehler |
| F0125 | B1552 Vorschauweg | HTTP ↔ Vorschauanfrage |
| F0125 | B1553 Vorschau gleich Anlage | Fallbuch → Gleichheit, Abfragezähler |
| F0126 | B1554 Vorschau im Dialog zeigen | Titeltext → Anzeige |
| F0126 | B1555 Felder im Dialog | Eingaben → strukturierte Felder |
| F0126 | B1556 Anlegen per Strg+Enter ohne Warten | Tastendruck → `POST /api/aufgaben` |

**Wichtige Einstiegsstellen:** `POST /api/aufgaben` (`Aufgabenendpunkt`), neu `POST /api/aufgaben/schnelleingabe`; `AufgabeAnlegen`; `Aufgabenanlegeschritt`; Dialog `aufgabe-neu.js`.

**Klassen-Entwurf** (nach A00159, ADR-0104):
- `Schnelleingabezerlegung` (Operation, rein) — `Zerlegung Zerlege(string rohtext)`; Scanner, linear
- `Faelligkeitswort` (Operation, rein) — `DateOnly? Lies(string wort, DateOnly heute)`
- `Kalendertag` (Provider) — `DateOnly Heute()`
- `Schnelleingabeaufloesung` (Integration über Auskünfte) — `Task<Schnelleingabebilder> LoeseAufAsync(Zerlegungen, BoardId, DateOnly heute, ct)`
- `Aufgabenfelder` (DTO, immutable) — KlasseId?, Labels, Faellig?, Herkunft
- `SchnelleingabeVorschau` (Interactor) — `Task<Vorschauergebnis> AusfuehrenAsync(AngemeldeterBenutzer, Vorschauanfrage, ct)`

### Änderungen an bestehenden Klassen
- `AufgabeAnlegen`: Felder und Flag, Zerlegung und Auflösung in der Transaktion
- `Aufgabenanlegeschritt` / `AufgabenRepository.SchreibeUebernahmeAsync`: um Fälligkeit und Herkunft erweitert (Parameter `Aufgabenfelder`)
- `Aufgabenendpunkt`: Felder, Flag, neuer Weg; Endpunkte-Beschreibung
- `aufgabe-neu.js`: Felder, Flag, Einbindung der Vorschau

## Tests
Nach Test-Pyramide: Einheit für Zerlegung, Datumswort und Zusammenführung (Fallbuch mit Unicode-Fällen `＠jb`, U+202E, Surrogate, `DİE:`); Integration gegen SQL Server für Auflösung (Abfragezähler), Anlage (Transaktion, Historie, Wettläufe), Vorschau (Recht vor Wert, nichts geschrieben) und Differenztest; Akzeptanz für beide Wege (Byte-Gleichheit, 413, Key); Modultests des Dialogs mit verzögert antwortendem Fake; Browser-E2E nur Hot Path.

## Abhängigkeiten
- Abhängig von: I0094 Aufgabe im Dialog anlegen (R00009, grün); innerhalb: F0124 braucht F0123, F0125 braucht F0124, F0126 braucht F0123 und F0125; F0126 zusätzlich Artboard D0010 (gestalter, vor dem Bau)
- Nachbar: I0039 / R00146 (`karte/39`, ADR-0100) — Schlüsselabgleich vor der Auflösung, eine Wiederholung liest nur; wer als Zweiter auf `main` kommt, führt beides in `AufgabeAnlegen` zusammen (kein Braucht)
- Blockiert: I0096 (Zerlegung je Zeile, Auflösung über die Liste), I0097 (Felder des Schreibkerns)

## Umfang
I0095 Schnelleingabe mit Kürzeln: 17 Bubbles (gezählt) · 11 klar (Richtwert 2 h, ungemessen) · 6 unklar (Bandbreite 2–4 h: B1541, B1545, B1548, B1553, B1554, B1555) · keine Ausbaustufen.

## Offene Fragen
- ADR-0104 (Grammatik) nennt für `TT.MM.` mit `29.02.` „das nächste Schaltjahr“; PO #95 (7) und sein Zusatz sagen „wird Text“, wenn das nächste Vorkommen in ein Nichtschaltjahr fiele. Diese Anforderung folgt dem PO; der architekt zieht die ADR-Zeile nach.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0010 durch den gestalter ergänzen und vom PO freigeben lassen (vor F0126).
- Angriffsmatrix I0095 durch den security-reviewer (D1–D10), vor dem Bau; ihre Zeilen werden Akzeptanzkriterien.

## Manuelle Nachbereitungstätigkeiten
- Messzeilen der Endpunkte-Beschreibung und die Lastmessung der Vorschau (p95) in den Bericht des Baus.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Auftrag „Schnelleingabe mit Kürzeln“ und der Kartenkommentar „Dialog mit allen Feldern“: heute legt der Dialog nur Titel und Zuständige an, Klasse, Labels, Fälligkeit und Herkunft kosten einen zweiten Gang im Aufgabenfenster. Wenn der Server den Titel auf ausdrücklichen Wunsch deutet und dieselbe Deutung als Vorschau zurückgibt, dann sieht der Mensch beim Tippen, was die Karte tragen wird, und legt sie mit Strg+Enter vollständig in einem Zug an. Weil die Regel nur einmal auf dem Server lebt, können Vorschau und Anlage nicht verschieden deuten, und Agenten wie I0096 nutzen dieselbe Regel; weil Unbekanntes Text bleibt und das Flag Pflicht ist, verliert kein Titel mit `@` oder `x:y` still Wörter. Der Hebel sitzt am Anlegen, nicht am Aufgabenfenster, weil dort die Felder ohnehin schon änderbar sind und nur der zweite Gang fehlt.

## Missing-Docs
- Glossar: „Klasse“, „Label“, „Fälligkeit“, „Herkunft (einer Aufgabe)“, „Schnelleingabe“ fehlen (Frage an den fachspezialist).

## Notizen

Verworfene Alternativen (ADR-0104): Regel in zwei Laufzeiten (Browser und Server) — Auflösung braucht den Server trotzdem, zwei Regeln mit Wächter; Browser zerlegt wie kanbanD — 300 Personen und Klassen je Board im Browser, Agenten bekämen nichts; Server parst immer — bricht Agenten-Titel; Anlegen nur strukturiert — Strg+Enter müsste auf die Vorschau warten; alles Unbekannte 400 — ein Titel mit „@“ wäre unmöglich.

Schnitt (planer): F0123 vor der Deutung, weil strukturierte Felder ohne Zerlegung schon Agenten und I0097 dienen und die Deutung nur noch Felder erzeugt, die der Schreibkern dann kennt; Vorschau als eigenes Feature, weil sie eine eigene Zugriffsgrenze ist; Oberfläche zuletzt, weil sie Artboard und beide Wege braucht.

Kriterien (a)–(g) des Architekten (Bericht 95-architekt-1) stehen in den Gruppen oben und tragen ihren Buchstaben.
