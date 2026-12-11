---
id: R00115
status: Erledigt
datum: 2026-12-11
---

# R00115: Spalte zusammenklappen

## Beschreibung

Wer ein Board ansieht, kann jede Spalte zu einem schmalen Streifen zusammenklappen und wieder aufklappen. Der Streifen zeigt den Namen gedreht und die Zahl der Karten, die Zahl bleibt live. Die Lage merkt sich der Browser je Gerät und Board, sie gilt also auch nach dem Neuladen. Zuklappen ist eine Sicht des Betrachters und keine Eigenschaft des Boards: Jeder darf es, auch Eingeladene, und für andere Personen ändert sich nichts.

Fertig-Kriterium (WBS I0060, wörtlich): „Gegeben eine Spalte mit 7 Karten, wenn sie zusammengeklappt wird, dann steht sie als Streifen mit gedrehtem Namen und der Zahl 7, und nach dem Neuladen bleibt sie zugeklappt.“

Zahlt ein auf: [Vision](R00000-vision.md) — Bedienung wie kanbanD ohne Maus und auf dem Telefon, Barrierefreiheit (Fokusführung, Zielgrößen, Kontrast) als Querschnitt der Application.

Nicht Umfang: Lage an jedem Gerät derselben Person gleich (Frage 1 an den PO, sonst eigene Interaction mit Kindtabelle), Ablegen einer Karte auf dem Streifen (Frage 2), Gestalt auf dem Handy (I0073), eine Lesung nur der Zahl (Optimierung, I0061), ein Eintrag im Spaltenmenü oder ein Tastenkürzel (ADR-0076 Entscheidung 3).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)

## User Stories

Personen und Daten: Board „Entwicklung“ mit den Spalten „Offen“ (2 Karten), „In Arbeit“ (3 Karten) und „Erledigt“ (7 Karten), dazu das Board „Planung“ mit eigenen Spalten. `mi` Mira Imhof ist Administratorin von „Entwicklung“, `tk` Tom Kraus hat die Stufe bearbeiten, `jb` Jonas Bauer ist eingeladen.

### US-1

**Erledigte Spalte zuklappen, damit die Arbeit Platz hat**

Als `mi`, die auf „Entwicklung“ vor allem „In Arbeit“ verfolgt, möchte ich „Erledigt“ zu einem schmalen Streifen zusammenklappen und so lassen, auch nachdem ich neu geladen habe. So bleibt die Bahn für die laufende Arbeit breit, und ich sehe trotzdem, wie viele Karten erledigt sind.

**Szenario: zuklappen und neu laden**
- **Gegeben** `mi` sieht „Entwicklung“, „Erledigt“ hat 7 Karten
- **Wenn** sie den Schalter im Kopf von „Erledigt“ wählt und danach die Seite neu lädt
- **Dann** steht „Erledigt“ als Streifen mit gedrehtem Namen „Erledigt“ und der Zahl 7 da, ohne Karten
- **Und** nach dem Neuladen ist „Erledigt“ sofort wieder ein Streifen, ohne zuerst offen zu erscheinen

**Szenario: aufklappen**
- **Gegeben** „Erledigt“ ist bei `mi` zugeklappt
- **Wenn** sie den Streifen wählt
- **Dann** zeigt „Erledigt“ die 7 Karten in Board-Reihenfolge, und der Fokus liegt auf dem Schalter im Kopf von „Erledigt“

**Szenario: ein anderes Board bleibt offen**
- **Gegeben** „Erledigt“ auf „Entwicklung“ ist bei `mi` zugeklappt
- **Wenn** sie „Planung“ öffnet
- **Dann** sind auf „Planung“ alle Spalten offen

### US-2

**Ohne Maus und mit Bildschirmleser umschalten**

Als `jb`, der als Eingeladener „Entwicklung“ nur liest und mit Tastatur und Bildschirmleser arbeitet, möchte ich eine Spalte zu- und aufklappen und dabei hören, welche Spalte es ist, ob sie offen ist und wie viele Karten sie hat. So kann ich mir das Board genauso einrichten wie andere.

**Szenario: per Tastatur zuklappen**
- **Gegeben** `jb` sieht „Entwicklung“, der Fokus liegt auf dem Schalter von „Erledigt“
- **Wenn** er Enter drückt
- **Dann** ist „Erledigt“ ein Streifen, der Fokus liegt auf diesem Streifen, und der Bildschirmleser nennt „Spalte „Erledigt“, 7 Karten“, zugeklappt

**Szenario: Grenze bei einer und keiner Karte**
- **Gegeben** „Offen“ hat 1 Karte und „In Arbeit“ hat 0 Karten
- **Wenn** `jb` beide zuklappt
- **Dann** nennen die Streifen „Spalte „Offen“, 1 Karte“ bzw. „Spalte „In Arbeit“, 0 Karten“

### US-3

**Die Zahl im Streifen bleibt richtig**

Als `mi` mit zugeklappter Spalte „Erledigt“ möchte ich sehen, wenn dort Karten hinzukommen, ohne dass sich die Spalte öffnet. So bleibt meine Sicht ruhig und stimmt trotzdem.

**Szenario: eine Karte kommt von außen**
- **Gegeben** „Erledigt“ ist bei `mi` zugeklappt und zeigt 7
- **Wenn** `tk` eine Karte aus „In Arbeit“ nach „Erledigt“ bewegt
- **Dann** zeigt der Streifen bei `mi` 8, und „Erledigt“ bleibt zu

**Szenario: Loslassen auf dem Streifen**
- **Gegeben** „Erledigt“ ist bei `tk` zugeklappt
- **Wenn** `tk` eine Karte aus „In Arbeit“ auf den Streifen zieht und dort loslässt
- **Dann** steht die Karte unverändert in „In Arbeit“, „In Arbeit“ zeigt weiter 3 und der Streifen 7

**Szenario: verfälschter Speicher**
- **Gegeben** der Browser von `mi` hat für „Entwicklung“ einen unlesbaren Eintrag der Spaltenlage
- **Wenn** sie „Entwicklung“ öffnet
- **Dann** sind alle Spalten offen, und es erscheint keine Fehlermeldung

## Funktionale Anforderungen
- Jede offene Spalte trägt im Kopf einen Schalter zum Zuklappen, für jede Stufe einschließlich eingeladen.
- Eine zugeklappte Spalte ist ein Streifen mit dem Namen (gedreht) und der Zahl der Karten, ohne Karten, ohne „+“ und ohne Spaltenmenü; der ganze Streifen ist der Schalter zum Aufklappen.
- Die Lage gilt je Gerät (Browser) und Board und wird über die Spalte selbst gemerkt, nicht über ihren Namen; Spalten, die das Board nicht mehr zeigt, fallen aus der Lage.
- Nach dem Umschalten liegt der Fokus auf dem Schalter derselben Spalte (offen: im Kopf, zu: der Streifen).
- Eine zugeklappte Spalte klappt nie von selbst auf: weder durch neue Karten noch durch eine ihrer Karten, die per Adresse oder nach dem Anlegen den Fokus bekommen soll — dann liegt der Fokus auf ihrem Streifen.
- Live-Änderungen ändern die Zahl im Streifen ohne Ansage.
- Der Streifen nimmt beim Ziehen keine Karte an; Loslassen dort ist ein Abbruch.
- Ein leerer, zu langer oder verfälschter Eintrag der Lage zeigt alle Spalten offen; ist der Speicher gesperrt oder voll, gilt die Lage für die offene Sicht, ohne Fehler.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: Disclosure-Muster mit `aria-expanded`; zugänglicher Name „Spalte „Name“, n Karten“ (Einzahl „1 Karte“) am Streifen, „Spalte „Name““ am Schalter im Kopf; Zustand nie nur über Farbe, Drehung oder Symbol; Fokus sichtbar; Kontrast 4,5:1 hell und dunkel.
- Zielgröße: der Streifen ist mindestens `--kd-ziel` breit (44 px bei grobem Zeiger), seine Trefferfläche ist die sichtbare Fläche.
- Sicherheit: kein neuer Server-Weg; die einzige nicht vertrauenswürdige Eingabe ist der Browserspeicher, gelesen mit Längenprüfung vor dem Parsen (höchstens 2048 Zeichen, höchstens 100 Spalten); Spaltennamen als Text, nie als HTML.

## Akzeptanzkriterien

Ebene je Kriterium: es gibt keinen Interactor am Server (Betrachterzustand im Browser, ADR-0076). Die Lage wird als Browser-Einheit ohne Server geprüft, alles Übrige ist Browser-Eigenes (Darstellung, Fokus, Tastatur, Ziehen) und läuft als Browser-Test gegen das echte Programm.

### Zuklappen und Merken
- [x] Gegeben „Erledigt“ mit 7 Karten bei `mi`, wenn sie „Erledigt“ zuklappt, dann steht „Erledigt“ als Streifen mit gedrehtem Namen und der Zahl 7 ohne Karten, und nach dem Neuladen bleibt sie zugeklappt — Ebene: Browser (Fertig-Kriterium).
- [x] Gegeben „Erledigt“ ist zugeklappt, wenn `mi` neu lädt, dann wird „Erledigt“ beim ersten Zeichnen als Streifen gezeigt und zu keinem Zeitpunkt mit Karten — Ebene: Browser (verzögert antwortender Fake beim Lesen).
- [x] Gegeben „Erledigt“ ist zugeklappt, wenn `mi` den Streifen wählt, dann zeigt „Erledigt“ die 7 Karten in Board-Reihenfolge, und nach dem Neuladen ist sie offen — Ebene: Browser.
- [x] Gegeben „Erledigt“ auf „Entwicklung“ ist zugeklappt, wenn `mi` „Planung“ öffnet, dann sind dort alle Spalten offen — Ebene: Browser-Einheit (Lage je Board) plus ein Browserfall.
- [x] Gegeben „Erledigt“ (Spalten-Id 3) ist zugeklappt, wenn das Board dieselbe Spalte unter dem Namen „Fertig“ liefert (Testumgebung), dann bleibt sie zugeklappt — Ebene: Browser-Einheit.
- [x] Gegeben eine Lage mit der Spalten-Id 9, die das Board nicht zeigt, wenn das Board öffnet und danach eine Spalte zugeklappt wird, dann sind alle gezeigten Spalten außer der zugeklappten offen und Id 9 steht nicht mehr in der Lage — Ebene: Browser-Einheit.

### Fehlerhafte Lage
- [x] Gegeben der Eintrag der Lage ist leer, kein JSON, 2049 Zeichen lang, enthält `"3"`, 0, −1 oder 2,5 statt einer Spalten-Id oder 101 Ids, wenn „Entwicklung“ öffnet, dann sind alle Spalten offen bzw. nur die gültigen gezeigten Ids zu, und es erscheint keine Fehlermeldung und keine Ausnahme (je Fall ein Test) — Ebene: Browser-Einheit; ein Fall zusätzlich im Browser.
- [x] Gegeben der Speicher des Browsers ist gesperrt oder voll, wenn `mi` „Erledigt“ zuklappt, dann ist „Erledigt“ in der offenen Sicht ein Streifen und es erscheint keine Fehlermeldung; nach dem Neuladen ist sie offen — Ebene: Browser-Einheit.

### Tastatur, Bildschirmleser und Fokus
- [x] Gegeben der Fokus auf dem Schalter von „Erledigt“, wenn Enter bzw. Leertaste gedrückt wird, dann ist „Erledigt“ zu bzw. wieder offen, und der Fokus liegt jeweils auf dem Schalter derselben Spalte, nie auf dem Seitenkörper — Ebene: Browser.
- [x] Gegeben „Erledigt“ mit 7 Karten, „Offen“ mit 1 und „In Arbeit“ mit 0, wenn alle drei zugeklappt sind, dann nennen die Streifen „Spalte „Erledigt“, 7 Karten“, „Spalte „Offen“, 1 Karte“ und „Spalte „In Arbeit“, 0 Karten“ mit `aria-expanded` „false“; offen nennt der Schalter „Spalte „Erledigt““ mit `aria-expanded` „true“ — Ebene: Browser.
- [x] Gegeben `jb` (eingeladen), `tk` (bearbeiten) bzw. `mi` (Administratorin), wenn „Entwicklung“ gezeigt wird, dann trägt jede der drei Spalten den Schalter, und jeder kann jede Spalte zuklappen (Abtastung 3 Personen × 3 Spalten) — Ebene: Browser.
- [x] Gegeben „Erledigt“ ist zugeklappt, wenn eine ihrer Karten per Adresse geöffnet bzw. dort eine Karte angelegt wird, dann bleibt „Erledigt“ zu und nach dem Schließen der Karte bzw. der Anlage liegt der Fokus auf ihrem Streifen — Ebene: Browser.
- [x] Gegeben eine Spalte namens `<b>x</b>`, wenn sie zugeklappt wird, dann nennt der Streifen „Spalte „<b>x</b>“, 0 Karten“ als Text und es entsteht kein Element `b` — Ebene: Browser.

### Live und Ziehen
- [x] Gegeben „Erledigt“ ist bei `mi` zugeklappt und zeigt 7, wenn `tk` eine Karte aus „In Arbeit“ nach „Erledigt“ bewegt, dann zeigt der Streifen bei `mi` 8 (7 + 1), „Erledigt“ bleibt zu, und die Ansagefläche der Sicht sagt nichts an — Ebene: Browser.
- [x] Gegeben „Erledigt“ ist bei `tk` zugeklappt, wenn er eine Karte aus „In Arbeit“ auf den Streifen zieht und loslässt, dann wird kein Zug gesendet (0 Aufrufe; Positivkontrolle: Loslassen über „Offen“ sendet 1), die Karte steht an ihrer alten Stelle, „In Arbeit“ zeigt 3 und der Streifen 7 — Ebene: Browser.

### Darstellung
- [x] Gegeben „Entwicklung“ bei 320, 360 und 1280 px, hell und dunkel, wenn jede der drei Spalten zugeklappt ist, dann ist jeder Streifen mindestens 44 px breit (grober Zeiger), ein Klick in seine obere und untere Ecke klappt ihn auf, der Kontrast von Name und Zahl zum Grund ist mindestens 4,5:1 und der Fokusring sichtbar (Abtastung aller Spalten) — Ebene: Browser.

## Betroffene Verzeichnisstruktur
Oberfläche in `Source/KanbanE.Web/wwwroot/`: neuer Baustein `spaltenlage.js` (A00125), Änderungen in `board-sicht.js` (`zeigeBoard`, `baueBahn`, `ersetzeBahn`, `merkeFokusInDerBahn`, `fokussiereKarteDerAufgabe`) und `board-sicht.css`; kein Server-Code, keine Migration. Tests in `Source/KanbanE.AcceptanceTests/` (`Testfaelle/Boards/`, Treiber unter `Treiber/`, Bausteine unter `Testsprache/`).

## Technische Überlegungen

### Ablauf
1. **Board öffnen** (`zeigeBoard`)
   - 1.1 `kanbanE.spaltenlage.lade(slug, gezeigte Spalten-Ids)` → Menge zugeklappter Ids im Modell der Sicht
   - 1.2 je Spalte `baueBahn`: zu → Streifen, offen → Kopf mit Schalter und Karten
2. **Umschalten** (Klick, Enter, Leertaste am Schalter bzw. Streifen)
   - 2.1 Lage im Modell ändern, `setze(slug, spalteId, zu)`
   - 2.2 `ersetzeBahn` aus dem Modell, Fokus auf den Schalter derselben Spalte
3. **Live-Lesung** (`liesSpalte`, unverändert) → Zahl im Modell → Streifen neu gezeichnet ohne Ansage
4. **Fokus auf eine Karte** in zugeklappter Spalte → Fokus auf deren Streifen, die Spalte bleibt zu
5. **Ziehen** über dem Streifen → `listeAmPunkt` liefert ohne Kartenliste `null` → keine Marke, Abbruch

### Grobentwurf (Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler)

Datenfluss aus der WBS (B1159–B1164):
- B1159 Spaltenlage lesen und schreiben: Slug + gezeigte Spalten-Ids → Menge zugeklappter Ids; Slug + Spalten-Id + zu → Speicher
- B1160 Streifen und Schalter in der Bahn zeichnen: Spalte + Board + Lage → Bahn
- B1161 Umschalten, merken und Fokus halten: Auslösung → `setze` → Modell → `ersetzeBahn` → Fokus; Board-Aufbau → `lade`
- B1162 Live-Zahl und Streifen ohne Ablage: Live-Ereignis → `liesSpalte` → Zahl; Zeigerpunkt → `listeAmPunkt` = null
- B1163 Gestalt des Streifens: Lage + Spalte → CSS
- B1164 Testsprache, Treiber und Testfälle „Spalte zusammenklappen“

Elemente:
- `kanbanE.spaltenlage` (Baustein, Operation Speicher) — `lade(slug, spaltenIds)`, `setze(slug, spalteId, zu)`; Schlüssel `kanbanE.spalten.<slug>`, Wert `{ "zu": [Spalten-Id, …] }`; einziger Zugriff auf diesen Speicherschlüssel; Muster `info-lage.js`.

Artboard: `Dokumentation/Wireframes/D0007.dc.html` — Abschnitt „Spalte zugeklappt“ (Streifen, Schalter offen und zu, Fokus, 320/360 px, hell und dunkel) fehlt noch: Zeichenauftrag an den gestalter vor dem Bau. Das Artboard ist Absicht, kein Kriterium.

### Änderungen an bestehenden Klassen
- `board-sicht.js`: Lage beim Aufbau lesen, Streifen in `baueBahn`, Schalter im Kopf, `merkeFokusInDerBahn` kennt den Schalter, `fokussiereKarteDerAufgabe` fällt bei zugeklappter Spalte auf deren Streifen statt auf den Boardtitel.
- `karte-ziehen.js`: keine Änderung erwartet (`listeAmPunkt` liefert ohne `.karten` bereits `null`, gelesen am Stand 0af698b4); am Bau mit dem Test aus „Live und Ziehen“ belegen.

## Tests
- **Browser-Einheit ohne Server**: `spaltenlage` — Rundlauf, zwei Boards, Id statt Name, alle verfälschten Einträge, gesperrter und voller Speicher; Mutanten: Schlüssel ohne Slug, Name statt Id, Längenprüfung nach dem Parsen → je rot.
- **Akzeptanz gegen das echte Programm** (Browser-Treiber): US-1 bis US-3, Neuladen als eigener Schritt, Abtastung 3 Personen × 3 Spalten, Live-Zug über die API, Ziehen mit Positivkontrolle, Darstellung 3 Breiten × hell/dunkel.
- Begründung der Browser-Ebene: der Zustand lebt nur im Browser, es gibt keinen Interactor am Server; Darstellung, Fokus, Tastatur und Ziehen sind Browser-Eigenes.

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (gruen)
- Blockiert: keine; Prüfpunkte an I0063 Karte per Tastatur bewegen (Zielspalte zugeklappt) und I0073 Board auf dem Handy (Gestalt des Streifens) stehen in deren Notiz

## Offene Fragen
- An den PO, ohne Antwort gilt die Empfehlung: (1) „zugeklappt“ je Gerät statt an jedem Gerät derselben Person — Empfehlung je Gerät; (2) Karte auf einen Streifen ziehen — Empfehlung nein; (3) Aufklappen bei neuer Karte oder per Adresse — Empfehlung nein (WBS, Offene Fragen „Spalte zusammenklappen“).
- Sollte, kein Kriterium: ein zweiter Tab folgt der Lage über das `storage`-Ereignis.

## Manuelle Vorbereitungstätigkeiten
- Artboard-Abschnitt „Spalte zugeklappt“ in D0007 durch den gestalter.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Bahn „Erledigt“: sie wächst mit jeder fertigen Karte und nimmt auf schmalen Bildschirmen den Platz, den die laufende Arbeit braucht. Wenn der Betrachter sie zu einem Streifen mit Zahl zuklappen kann, dann bleibt die Breite für „In Arbeit“ frei, und die Zahl im Streifen hält die Information, die er aus „Erledigt“ tatsächlich braucht. Weil die Lage im Browser je Board gemerkt wird, muss er das nicht nach jedem Neuladen wiederholen — sonst würde niemand die Funktion benutzen. Der Hebel liegt beim Betrachter und nicht am Board, weil jede Person andere Spalten im Blick hat; eine Einstellung für alle würde einem die Sicht des anderen aufzwingen.

## Missing-Docs
- Verhalten von `writing-mode: vertical-rl` mit Ellipse bei langen Namen im verwendeten Chromium, am Bau im Browser-Treiber zu belegen.

## Notizen

### Verworfene Alternativen
- **Lage am Server je Benutzer** (Kindtabelle): an jedem Gerät gleich, aber neue Tabelle, Weg, Recht und Angriffsmatrix ohne Anlass; bleibt Folge-Interaction, falls der PO es will (ADR-0076 Entscheidung 1, Option B).
- **Lage am Board für alle**: Zuklappen ist Sicht des Betrachters, nicht Eigenschaft des Boards (Option C).
- **Nur im Arbeitsspeicher**: verfehlt „nach dem Neuladen“ (Option D).
- **Eintrag im Spaltenmenü statt Schalter**: Eingeladene haben kein Menü, und im Streifen gäbe es keinen Weg zurück (ADR-0076 Entscheidung 3).

### Drei Amigos (still, Empfehlung angewandt)
- 0 und 1 Karte im Namen: als Kriterium aufgenommen.
- Umbenannte Spalte bleibt zu: aufgenommen, als Browser-Einheit, weil Umbenennen in der Oberfläche erst mit I0075 kommt.
- Entfernte Spalte in der Lage: aufgenommen (fremde Id 9).
- Alle Spalten zugeklappt: in die Abtastung der Darstellung aufgenommen.
- Zweiter Tab folgt live: verworfen als Kriterium, Sollte nach ADR-0076.

Umfang (Zählung der vorgeplanten Bubbles, Untergrenze 2 h je Bubble): I0060 6 Bubbles (2, 2-4, 2-4, 2-4, 2, 2-4) = 12–20 h — Hypothese, nicht gemessen; vollständig bis Bubble geplant.
