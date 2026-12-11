---
id: R00116
status: In Arbeit
datum: 2026-12-11
---

# R00116: Board auf dem Handy

## Beschreibung

Auf einem Telefon mit 320 px Breite zeigt das Board je Bildschirm eine Spalte voll im Bild; ein Spaltenwähler und ein Wisch führen zu jeder anderen Spalte, Karten lassen sich weiter über den Rand in eine andere Spalte ziehen, und die Kopfzeile passt für jede Rolle in die Breite. Es ist dieselbe Oberfläche wie auf dem Desktop, kein zweiter Modus; unter 600 px ordnet sie sich anders an. Ein Wächter über alle Bedienziele hält das Ergebnis für spätere Karten fest.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7: „vollständig per Tastatur, barrierefrei, hell und dunkel, auf Desktop, Tablet und Handy“.

Lesart des Fertig-Kriteriums von I0073 (ADR-0077, entschieden vom product-owner 2026-12-11, PO #73 (1)): „nichts scrollt quer“ heißt, die **Seite** scrollt nicht quer; die Reihe der Spalten ist der einzige Behälter, der quer scrollt (dazu die Hüllen für Tabellen und Code im Fremdtext, I0211).

Ergänzung 2026-12-11 (PO #73 (6), Sollkonflikt mit R00048 K6): erlaubte quer scrollende Behälter (Allowlist des Wächters) sind `#bahnen`, das **Reiterband des Aufgabenfensters** und die Fremdtext-Hüllen; R00048 K6 bleibt unverändert. Für das Reiterband prüft der Wächter weiter: die Seite (Dokument) scrollt nie quer; jeder Reiter ist per Wischen und per Tastatur erreichbar (Pfeiltasten wie bisher, der Fokus holt den Reiter in Sicht); der aktive Reiter liegt in Sicht; ein am Rand angeschnittener Reiter ist nur Hinweis auf „mehr“ und kein Befund, ein nicht erreichbarer Reiter wohl; jeder Reiter misst mindestens 48 × 48 px. Geltung: alle Reiterbänder der Anwendung unter 600 px, die Wortlaut und Verhalten von R00048 K6 tragen.

Nicht Umfang: Weg ohne Ziehen auf Touch (Kartenmenü I0057, Tastatur I0063), Lang-Druck für Menüs, Merken der zuletzt gezeigten Spalte (PO-Frage 3), zugeklappte Spalten auf dem Handy (entfallen unter 600 px), ein Server-Weg.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)

## User Stories

Personen und Daten: Board „Entwicklung“ mit den Spalten „Zu erledigen“, „In Arbeit“ (3 Karten; für die Höhenprobe 60), „Prüfung“, „Erledigt“; `mi` Mira Imhof (Administratorin von „Entwicklung“, sieht „Einrichten“, „Rechte“, „Info“ im Kopf), `tk` Tom Kraus (Stufe bearbeiten), `jb` Jonas Bauer (eingeladen), der Superadmin und ein Benutzer mit 64 Zeichen Anmeldename. Telefon = 320 px Breite (zusätzlich 360 px) mit Touch.

### US-1

**Kopfzeile passt für jede Rolle**

Als `mi`, die ihr Board auf dem Telefon verwaltet, möchte ich die ganze Kopfzeile ohne Querscrollen treffen, damit ich auch unterwegs Board wechseln, einrichten und Rechte vergeben kann.

**Szenario: Administratorin mit allen Einträgen**
- **Gegeben** `mi` sieht „Entwicklung“ bei 320 px
- **Wenn** die Seite gezeigt wird
- **Dann** ist die Seite nicht breiter als das Fenster, und jedes Ziel der Kopfzeile misst mindestens 44 × 44 px
- **Und** „Einrichten“ und „Rechte“ erreicht sie mit höchstens zwei Tipps (im Kopf oder im Kontomenü)

**Szenario: andere Rollen und Seiten**
- **Gegeben** der Superadmin, `jb` bzw. der Benutzer mit 64-Zeichen-Namen bei 320 px
- **Wenn** „Entwicklung“, „Einrichten“ bzw. „Rechte“ gezeigt wird
- **Dann** ist die Seite nicht breiter als das Fenster, und der Mittelpunkt jedes Kopfziels trifft das Ziel selbst

**Szenario: breite Sicht unverändert**
- **Gegeben** `mi` bei 1280 px
- **Wenn** „Entwicklung“ gezeigt wird
- **Dann** stehen „Einrichten“ und „Rechte“ wie bisher im Kopf

### US-2

**Eine Spalte je Bildschirm**

Als `tk`, der unterwegs auf das Board schaut, möchte ich je Bildschirm eine ganze Spalte sehen und mit einem Wisch zur nächsten kommen, damit ich nie halbe Karten oder abgeschnittene Knöpfe vor mir habe.

**Szenario: Board öffnen**
- **Gegeben** `tk` öffnet „Entwicklung“ bei 320 px
- **Wenn** das Board gezeigt wird
- **Dann** steht „Zu erledigen“ voll im Bild — Name, Zahl, „+“ und Menüknopf ganz sichtbar —, keine zweite Spalte ist angeschnitten, und die Seite scrollt nicht quer

**Szenario: Wischen**
- **Gegeben** „Zu erledigen“ steht im Bild
- **Wenn** `tk` nach links wischt
- **Dann** rastet „In Arbeit“ voll im Bild ein

**Szenario: lange Spalte**
- **Gegeben** „In Arbeit“ mit 60 Karten steht im Bild
- **Wenn** `tk` in der Spalte nach unten scrollt
- **Dann** scrollen die Karten, Kopfzeile und Spaltenkopf bleiben stehen

**Szenario: zugeklappte Spalte**
- **Gegeben** `tk` hat „Erledigt“ in der breiten Sicht zugeklappt
- **Wenn** er „Entwicklung“ bei 320 px öffnet und danach wieder bei 1280 px
- **Dann** ist „Erledigt“ bei 320 px offen mit ihren Karten und bei 1280 px wieder zugeklappt

### US-3

**Jede Spalte mit dem Spaltenwähler**

Als `tk` möchte ich über einen Spaltenwähler direkt zu einer bestimmten Spalte springen, damit ich bei vielen Spalten nicht wischen und zählen muss.

**Szenario: Spalte wählen**
- **Gegeben** „Zu erledigen“ steht im Bild
- **Wenn** `tk` im Spaltenwähler das Menü öffnet und „Erledigt“ wählt
- **Dann** steht „Erledigt“ voll im Bild, der Wähler nennt „Erledigt“ mit „4/4“, und „Nächste Spalte“ ist deaktiviert
- **Und** die Ansage nennt „Spalte „Erledigt“, 4 von 4“

**Szenario: blättern**
- **Gegeben** „Erledigt“ steht im Bild
- **Wenn** `tk` „Vorige Spalte“ wählt
- **Dann** steht „Prüfung“ im Bild und der Wähler nennt „Prüfung“ mit „3/4“

**Szenario: Tastatur**
- **Gegeben** eine Tastatur am Telefon, der Fokus auf dem Wählerknopf
- **Wenn** `tk` Enter, ↓ und Enter drückt
- **Dann** steht die gewählte Spalte im Bild und der Fokus liegt wieder auf dem Wählerknopf

### US-4

**Karte in eine andere Spalte ziehen**

Als `tk` möchte ich auf dem Telefon eine Karte an den Rand ziehen, bis die Zielspalte kommt, damit ich den Stand einer Aufgabe auch unterwegs weitersetzen kann.

**Szenario: über den Rand ziehen**
- **Gegeben** Karte „X“ oben in „Zu erledigen“ bei 320 px
- **Wenn** `tk` X hält, an den rechten Rand zieht, bis „Erledigt“ im Bild steht, und loslässt
- **Dann** steht X oben in „Erledigt“, die Reihe steht ganz auf „Erledigt“, und der Wähler nennt „Erledigt“

**Szenario: Zug abbrechen**
- **Gegeben** `tk` zieht X und „In Arbeit“ ist im Bild
- **Wenn** er den Zug abbricht
- **Dann** steht X unverändert oben in „Zu erledigen“, und die Reihe steht auf einer ganzen Spalte

### US-5

**Der Wächter hält die Handy-Sicht**

Als `mi`, die das Board auf dem Telefon nutzt, möchte ich, dass keine spätere Änderung die Handy-Sicht wieder bricht, damit ich mich auf sie verlassen kann.

**Szenario: Abtastung über alles Bedienbare**
- **Gegeben** „Entwicklung“ bei 320 und 360 px mit Touch, hell und dunkel, für `mi`, den Superadmin, `jb` und den 64-Zeichen-Namen
- **Wenn** jede Spalte nacheinander über den Wähler, über ◀ ▶ und per Tastatur ins Bild geholt wird, in Ruhe und mit offenem Spaltenmenü, Umschalter, Wähler-Menü, Aufgabenfenster und laufendem Zug
- **Dann** scrollt die Seite nicht quer, nichts ist abgeschnitten, und jedes Bedienziel misst mindestens 44 × 44 px und ist frei

**Szenario: Mutant**
- **Gegeben** ein Bedienziel der Sicht ist auf 40 px verkleinert
- **Wenn** der Wächter läuft
- **Dann** wird er rot und nennt dieses Ziel

## Funktionale Anforderungen
- Unter 600 px Breite (nach Breite, nicht nach Zeigerart) steht je Bildschirm eine Spalte voll im Bild; die Spalten bilden eine einrastende Reihe.
- Ein Spaltenwähler aus „Vorige Spalte“, Wählerknopf (öffnet das Menü aller Spalten mit Name und Kartenzahl) und „Nächste Spalte“ führt zu jeder Spalte; die gezeigte Spalte wird aus der Reihe abgeleitet, nicht gespeichert.
- Ein Wechsel der gezeigten Spalte wird einmal angesagt, Zwischenstände nicht.
- Unter 600 px gibt es keine zugeklappten Spalten; die gespeicherte Lage bleibt unverändert und gilt wieder ab 600 px.
- Wortlaute (Artboard D0007 `#handy-ruhe` ff., freigegeben PO #73 (5)): Wähler-Gruppe und Wähler-Menü heißen „Spalten“; die Pfeile „Vorige Spalte“ und „Nächste Spalte“; der Wählerknopf trägt als zugänglichen Namen „‹Spalte›, ‹Stelle› von ‹Anzahl›, ‹n› Karten“ (Beispiel „In Arbeit, 2 von 4, 3 Karten“); die Ansage beim Wechsel lautet `Spalte „‹Spalte›“, ‹Stelle› von ‹Anzahl›, ‹n› Karten` (Beispiel `Spalte „In Arbeit“, 2 von 4, 3 Karten`).
- Die Kopfzeile hält ein Breitenbudget; reicht es nicht, stehen „Einrichten“ und „Rechte“ unter 600 px im Kontomenü (Wortlaut unverändert), „Info“ bleibt im Kopf. Ob der Rückfall nötig ist, entscheidet allein die Messung B1165 (PO #73 (4)).
- Ziehen in eine andere Spalte geht über den Rand; während des Zuges rastet die Reihe nicht ein, danach auf der Spalte unter dem Zeiger.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: jedes Bedienziel ≥ 44 × 44 px (WCAG 2.2 SC 2.5.8 mit dem Maß des Projekts), Wähler als Menu Button (`aria-haspopup`, Einträge mit `aria-current` für die gezeigte Spalte), deaktivierte Pfeile fokussierbar; Ansage über die Live-Fläche; `prefers-reduced-motion` ohne Animation; Kontrast 4,5:1 hell und dunkel.
- Darstellung: 320 und 360 px ohne Querscrollen der Seite; 600 px und breiter unverändert gegen heute.
- Sicherheit: kein neuer Server-Weg; Spaltennamen im Wähler als Text, nie als HTML.

## Akzeptanzkriterien

### Fertig-Kriterium I0073 (wörtlich)
- [ ] Gegeben eine Breite von 320 px mit Touch, wenn das Board gezeigt wird, dann scrollt nichts quer, nichts ist abgeschnitten, jede Spalte ist erreichbar, und jedes Bedienziel misst mindestens 44 px. Lesart: die Seite scrollt nicht quer; quer scrollen dürfen nur die Spaltenreihe `#bahnen`, das Reiterband des Aufgabenfensters (Ergänzung 2026-12-11, PO #73 (6)) und die Fremdtext-Hüllen; abgenommen über den Wächter (Gruppe „Wächter“) — Ebene: Browser (Browser-Eigenes: Darstellung).

### Kopfzeile (F0073)
- [x] Gegeben `mi` (Administratorin mit „Einrichten“, „Rechte“, „Info“) bei 320 px, wenn „Entwicklung“ gezeigt wird, dann ist die Seite nicht breiter als 320 px — heute rot (gerechnet ≈ 366 px, zuerst messen) — Ebene: Browser.
- [x] Gegeben `mi`, der Superadmin, `jb` und der 64-Zeichen-Name je auf „Entwicklung“, „Einrichten“ und „Rechte“ bei 320 und 360 px (12 Fälle je Breite), wenn die Seite gezeigt wird, dann misst jedes Kopfziel ≥ 44 × 44 px und sein Mittelpunkt trifft es selbst — Ebene: Browser, Abtastung Rolle × Seite.
- [x] Gegeben `mi` bei 320 px, wenn sie „Rechte“ öffnen will, dann gelingt es mit höchstens zwei Tipps; `jb` findet weder im Kopf noch im Kontomenü „Einrichten“ oder „Rechte“ — Ebene: Browser.
- [x] Gegeben `mi` bei 600 und 1280 px, wenn „Entwicklung“ gezeigt wird, dann stehen „Einrichten“ und „Rechte“ im Kopf wie heute und nicht im Kontomenü — Ebene: Browser (Positivkontrolle).
- [x] Gegeben die Messung B1165 nach dem Verdichten (B1166) für `mi` und den Superadmin mit 64-Zeichen-Name bei 320 und 360 px: misst sie einen Überlauf (Seite breiter als das Fenster), dann stehen unter 600 px „Einrichten“ und „Rechte“ mit unverändertem Wortlaut als Einträge im Kontomenü und nicht im Kopf, „Info“ bleibt im Kopf; misst sie keinen, stehen „Einrichten“, „Rechte“ und „Info“ im Kopf und das Kontomenü trägt keinen der beiden Einträge. Der Bericht des entwicklers nennt den gemessenen Zweig mit den Breiten aus B1165 — Ebene: Browser (PO #73 (4)).

### Eine Spalte je Bildschirm (F0074)
- [x] Gegeben „Entwicklung“ mit vier Spalten bei 320, 360 und 599 px, wenn das Board gezeigt wird, dann ist die gezeigte Spalte so breit wie die Reihe, keine zweite ragt ins Bild, und die Seite scrollt nicht quer; bei 600 px stehen mehrere Spalten nebeneinander wie heute (Grenzpaar 599/600) — Ebene: Browser.
- [x] Gegeben „Zu erledigen“ im Bild, wenn `tk` nach links wischt, dann rastet „In Arbeit“ ein (linker Rand der Spalte = linker Rand der Reihe) — Ebene: Browser mit Touch.
- [x] Gegeben „In Arbeit“ mit 60 Karten bei 320 × 640 px, wenn die Spalte 2000 px nach unten gescrollt wird, dann liegen Kopfzeile und Spaltenkopf an derselben Stelle wie vorher, und die Seite selbst hat nicht gescrollt — Ebene: Browser.
- [x] Gegeben ein Spaltenname aus 64 Zeichen ohne Leerzeichen bei 320 px, wenn die Spalte gezeigt wird, dann bleibt der Kopf im Bild, der Name bricht um oder endet mit Ellipse und steht voll im zugänglichen Namen, „+“ und Menüknopf messen je ≥ 44 × 44 px — Ebene: Browser.
- [x] Gegeben „Erledigt“ ist in der breiten Sicht zugeklappt, wenn das Board bei 320 px gezeigt wird, dann ist „Erledigt“ offen mit ihren Karten, kein Schalter „zuklappen“ ist im Bild oder im Tab-Weg, die gespeicherte Lage ist vorher und nachher gleich, und nach Vergrößern auf 1280 px ist „Erledigt“ wieder zugeklappt — Ebene: Browser.

### Spaltenwähler (F0075)
- [x] Gegeben `scrollLeft` 0 / 320 / 959 / 960 bei Breite 320 und 4 Spalten, wenn die gezeigte Spalte abgeleitet wird, dann ist es die 1. / 2. / 4. / 4. (gerundet auf die nächste ganze Spalte: 959 / 320 = 2,997 → 3, also die 4.); bei Breite 0 keine — Ebene: Test der reinen Funktion.
- [x] Gegeben „Zu erledigen“ im Bild, wenn `tk` im Wählermenü „Erledigt“ wählt, dann steht „Erledigt“ voll im Bild, der Wählerknopf nennt „Erledigt“ und „4/4“ (zugänglicher Name „Erledigt, 4 von 4, n Karten“), „Nächste Spalte“ ist `aria-disabled` und fokussierbar, und der Fokus liegt auf dem Wählerknopf — Ebene: Browser.
- [x] Gegeben eine der vier Spalten im Bild, wenn `tk` jede andere Spalte ansteuert, dann gelingt es per Menü mit zwei Aktionen und per ◀ ▶ zur Nachbarspalte mit einer (Abtastung aller 4 × 3 Paare über das Menü) — Ebene: Browser.
- [x] Gegeben der Fokus auf dem Wählerknopf, wenn Enter, ↓ und Enter gedrückt werden, dann steht die gewählte Spalte im Bild und der Fokus liegt auf dem Wählerknopf; im geöffneten Menü trägt die gezeigte Spalte `aria-current` — Ebene: Browser.
- [x] Gegeben „Zu erledigen“ im Bild und „In Arbeit“ mit 3 Karten bei 320 px, wenn `tk` „Nächste Spalte“ wählt, dann steht „In Arbeit“ voll im Bild, der Wählerknopf trägt den zugänglichen Namen „In Arbeit, 2 von 4, 3 Karten“, und die Live-Fläche sagt genau einmal `Spalte „In Arbeit“, 2 von 4, 3 Karten` an; die Wähler-Gruppe und das geöffnete Wähler-Menü tragen den zugänglichen Namen „Spalten“, die Pfeile „Vorige Spalte“ und „Nächste Spalte“ — Ebene: Browser (Wortlaute wörtlich, PO #73 (5)).
- [ ] Gegeben ein Wechsel von „Zu erledigen“ über „In Arbeit“ nach „Prüfung“ mit einem Wisch, wenn die Reihe zur Ruhe kommt, dann sagt die Live-Fläche genau einmal „Spalte „Prüfung“, 3 von 4, …“ an und der Wähler nennt „Prüfung“ — Ebene: Browser.
- [x] Gegeben eine Spalte namens `<b>x</b>`, wenn der Wähler sie nennt, dann als Text, und es entsteht kein Element `b` — Ebene: Browser.
- [x] Gegeben eine Breite von 600 px oder mehr, wenn das Board gezeigt wird, dann gibt es keinen Spaltenwähler im Bild und im Tab-Weg — Ebene: Browser.

### Ziehen auf dem Handy (F0076)
- [x] Gegeben X oben in „Zu erledigen“ bei 320 und bei 360 px mit Touch, wenn `tk` X hält, am rechten Rand verweilt, bis „Erledigt“ im Bild steht, und loslässt, dann steht X oben in „Erledigt“, die Reihe steht ganz auf „Erledigt“, und der Wähler nennt „Erledigt“ — Ebene: Browser mit Touch (Hot Path; B0198 bleibt grün).
- [x] Gegeben ein laufender Zug, wenn er mit Escape oder durch Zurücklegen an die alte Stelle endet, dann steht X unverändert, es ging 0-mal ein Bewegen an den Server (Positivkontrolle: gelungener Zug 1-mal), und die Reihe steht auf einer ganzen Spalte — Ebene: Browser.
- [x] Gegeben ein Zug innerhalb von „In Arbeit“ bei 320 px, wenn X an Platz 2 gelegt wird, dann steht X an Platz 2 wie in der breiten Sicht — Ebene: Browser.

### Wächter (F0077)
- [ ] Gegeben 320 und 360 px mit Touch, hell und dunkel, `mi`, der Superadmin, `jb` und der 64-Zeichen-Name, die Zustände Ruhe, Spaltenmenü offen, Umschalter offen, Wähler-Menü offen, Aufgabenfenster offen, Zug läuft, wenn jede Spalte per Wähler-Tipp, per ◀ ▶ und per Tastatur ins Bild geholt wird, dann meldet der Wächter 0 Verstöße bei mehr als 0 geprüften Zielen je Lauf — Ebene: Browser, Allquantor über Rolle × Zustand × Spalte.
- [ ] Gegeben 320 und 360 px mit Touch, hell und dunkel, das Aufgabenfenster einer Aufgabe in „Entwicklung“ offen mit dem Reiter „Inhalt“ gewählt (Reiterband nach R00048 K6, „Verlauf“ am rechten Rand angeschnitten), wenn der Wächter läuft und danach jeder Reiter einmal per Wischen über das Reiterband und einmal per Pfeiltaste fokussiert und gewählt wird, dann scrollt die Seite nicht quer (`scrollWidth` ≤ `clientWidth` an Dokument und `body`), das Reiterband steht als erlaubter Behälter nicht unter den Verstößen, jeder Reiter liegt nach Fokus bzw. Wahl ganz in Sicht, der aktive Reiter liegt ganz in Sicht, jeder Reiter misst mindestens 48 × 48 px, und der angeschnittene „Verlauf“ in Ruhe ist kein Verstoß; ein Mutant, der einen Reiter unerreichbar macht (Reiterband `overflow-x:hidden`), macht den Wächter rot und nennt den Reiter — Ebene: Browser (Ergänzung 2026-12-11, PO #73 (6)).
- [x] Gegeben der heutige Stand (vor F0073/F0074), wenn der Wächter für `mi` bei 320 px läuft, dann ist er rot (Seite zu breit, zweite Spalte angeschnitten) — Ebene: Browser (Rot-Beleg).
- [x] Gegeben je einer der sechs Mutanten (Ziel 40 px; Spalte mit Mindestbreite 340 px; zusätzlicher Kopfeintrag; Titel ohne Umbruchregel; zusätzlicher quer scrollender Behälter; Überzug über „+“), wenn der Wächter läuft, dann ist er rot und nennt den Verstoß — Ebene: Browser, Probe des entwicklers mit Beleg im Bericht.

## Betroffene Verzeichnisstruktur
Oberfläche unter `Source/KanbanE.Web/wwwroot/` (Board-Sicht, neuer Baustein des Spaltenwählers, Menü-Baustein, Ziehen, Kopfzeilen-CSS); Akzeptanztests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/` mit dem Wächter im Treiber; kein Server-Code, keine Migration.

## Technische Überlegungen

### Ablauf
Vorplanung — welche Bubbles es am Ende werden, entscheidet der Entwickler (WBS B1165–B1188).
1. **Kopfzeile (F0073)**: Kopfzeilenprobe um die Administratorin mit allen Einträgen erweitern, rot ziehen, Breiten messen (B1165) → verdichten nach Budget (B1166) → nur bei Überlauf Rückfall Kontomenü (B1167) → Testfälle Rolle × Seite (B1168).
2. **Eine Spalte je Bildschirm (F0074)**: Reihe aus Vollbreite-Bahnen mit Einrasten (B1169) → Höhe `100dvh`, Kartenliste scrollt (B1170) → Kopf der Bahn und Boardtitel (B1171) → keine Streifen unter 600 px (B1172) → Testfälle (B1173).
3. **Spaltenwähler (F0075)**: aktive Spalte ableiten, pur (B1174) → Wähler zeichnen (B1175) → Menü-Eintrag `aktuell` (B1176) → wählen, blättern, nachführen (B1177) → Ansage (B1178) → Testfälle (B1179).
4. **Ziehen (F0076)**: Probe Randscroll mit Einrasten (B1180) → Einrasten im Zug aus (B1181) → nur bei gescheiterter Probe Wechsel nach Verweilen (B1182) → Testfälle (B1183).
5. **Wächter (F0077)**: zuerst bauen und rot zeigen — Seite/Behälter (B1184), nichts abgeschnitten (B1185), Ziele ≥ 44 und frei (B1186), Abtastung (B1187), Mutanten (B1188).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Board-Sicht bindet den Wähler beim Zeichnen der Bahnen; Ziehen setzt den Zugschalter an der Reihe; die Kopfzeile in `index.html` ist allen Seiten gemeinsam; der Wächter sitzt im Browser-Treiber der Akzeptanztests (Muster `KopfzeileSchmalImBrowserTests`).

- `kanbanE.spaltenWaehler` (Baustein, Integration) — hält die gezeigte Spalte als Ableitung aus der Reihe, zeichnet den Wähler, ruft das Menü (A00126)
  - `bindeSicht(bahnenDomElement, waehlerDomElement, ansageDomElement)`, `waehle(spalteId)`, `vorige()`, `naechste()`
- `aktiveSpalteAus(scrollLeft, breite, anzahl)` (Operation, pur) — Index oder keiner
- `kanbanE.menue.oeffne` (bestehend, A00123) — Eintrag bekommt `aktuell`
- `HandySicht` (Treiber-Funktion im Test) — liefert Verstöße (Seite, Behälter, Abschnitt, Zielgröße, Überdeckung) für die gezeigte Spalte

### Änderungen an bestehenden Klassen
- `board-sicht.css` / `board-sicht.js`: Reihe unter 600 px, Wähler binden, Streifen und Schalter ausblenden.
- `karte-ziehen.js`: Klasse für „kein Einrasten“ an `#bahnen` vom Zugbeginn bis Zugende (auch Abbruch).
- `menue.js`: Eintrag `aktuell`.
- `anmeldung.css`, `board-anlegen.css`, `index.html`: Budget der Kopfzeile, ggf. Kontomenü-Einträge.

Artboard: `Dokumentation/Wireframes/D0007.dc.html`, Handy-Abschnitte (320/360 px, hell/dunkel: Wähler in Ruhe und offen, Pfeil am Ende deaktiviert, Kopf der Bahn, Boardtitel, Kopfzeile Administratorin/Superadmin mit langem Namen, Zug mit Wähler) — gilt für F0073–F0076; fehlt heute, Nachzeichnung durch den gestalter vor dem Bau. `Dokumentation/Auftrag/Wireframes/BoardHandy.html` ist Auftragsvorlage (Reiterleiste dort bewusst nicht übernommen, PO-Frage 2).

## Tests
Nach Test-Pyramide: Unit für `aktiveSpalteAus` und die Einträge des Wählermenüs (pur); Browsertests (Treiber in-process) für Darstellung, Tastatur, Ansage und Ziehen — das ist hier Browser-Eigenes (Darstellung, Touch, Tastatur), deshalb überwiegt die Browser-Ebene; Akzeptanztests gegen das echte Programm je Feature; der Wächter als Allquantor mit Mutanten. Hot Path: Ziehen über den Rand bei 320 px.

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (grün, R00007); I0060 Spalte zusammenklappen (R00115, auf `karte/60`, grün, noch nicht auf `main`) — Braucht an F0074; F0075 und F0076 brauchen F0074; F0077 braucht F0073–F0076.
- Blockiert: nichts unmittelbar; Karten mit neuen Bedienzielen der Board-Sicht (I0053–I0057, I0059, I0066) erben den Wächter.

## Offene Fragen
Keine. Entschieden vom product-owner am 2026-12-11 (`AI-Team/po-entscheidungen.md`, Zeilen „#73 I0073 (1)–(6)“ und „Zusatz“; alle gleich der Empfehlung, nicht richtungsweisend, keine Story betroffen):
1. ~~„Nichts scrollt quer“ für die Seite oder jedes Element?~~ — für die Seite; `#bahnen` darf einrastend quer wischen, Option C verworfen.
2. ~~Wähler-Menü mit ◀ ▶ statt Reiterleiste?~~ — ja, Wähler-Menü (Neuauslegung über Material 3).
3. ~~Gezeigte Spalte je Gerät merken?~~ — nein in dieser Anforderung; Sollte für später (Feld `aktiv` in `spaltenlage`), nur als eigene Anforderung.
4. ~~Kopfzeile bei Überlauf: „Einrichten“ und „Rechte“ unter 600 px ins Kontomenü?~~ — ja, bedingt nach Messung B1165; „Info“ bleibt im Kopf. Weicht von PO #206 (2026-12-03, I0049) ab; Ergänzung in R00072 vom 2026-12-11.
5. ~~Artboard D0007 `#handy-ruhe` ff. samt Wortlauten?~~ — freigegeben ohne Änderung; Wortlaute stehen wörtlich in den Funktionalen Anforderungen und unter „Spaltenwähler (F0075)“.
6. ~~Touch-Auslöser des Kartenmenüs (Notiz an I0057)?~~ — sichtbarer Menüknopf (≥ 48 px), Lang-Druck bleibt dem Ziehen; gehört zu I0057, kein Bau hier.
7. ~~Sollkonflikt mit R00048 K6: darf das Reiterband des Aufgabenfensters quer scrollen?~~ — ja, als erlaubter Behälter neben `#bahnen` und den Fremdtext-Hüllen, unter den Bedingungen der Ergänzung in der Beschreibung; R00048 K6 unverändert (PO #73 (6), 2026-12-11).

## Manuelle Vorbereitungstätigkeiten
- Artboard D0007, Handy-Abschnitte, durch den gestalter.

## Manuelle Nachbereitungstätigkeiten
- Probe auf einem echten Telefon (iOS-Randwisch „Zurück“, Wischen gegen Ziehen) im Menschen-Abnahmetest — Emulation ersetzt sie nicht.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: bei 320 px verbreitert die Kopfzeile einer Administratorin die Seite auf etwa 360 px, und die 272 px breiten Spalten zeigen 1,2 Spalten, die zweite angeschnitten — die Seite wackelt quer, Ziele liegen halb außerhalb, und wie viele Spalten es gibt, sieht niemand. Wenn jede Spalte so breit wie das Bild wird und einrastet, gibt es keinen angeschnittenen Zustand mehr; der Wähler nennt Stellung und Zahl und bringt jede Spalte mit zwei Aktionen ins Bild, auch per Tastatur. Weil die Reihe der Bestand bleibt, funktioniert das Ziehen über den Rand weiter, ohne R00014 umzuschreiben — das ist der Hebel statt eines zweiten Handy-Modus. Die Kopfzeile folgt einem Budget statt Einzelkorrekturen, weil jede Interaction ihr einen Eintrag gibt. Der Wächter über alle Bedienziele macht aus der Stichprobe eine Regel, sodass spätere Karten die Handy-Sicht nicht still wieder brechen.

## Missing-Docs
- Zusammenspiel von `scroll-snap` und programmatischem `scrollLeft` beim Randscroll auf Touch-Browsern — nur gedanklich geprüft, deshalb Probe B1180 zuerst.

## Notizen
Verworfene Alternativen (ADR-0077): Spalten schmaler mit angeschnittener Nachbarin (immer abgeschnitten); Spalten untereinander („Erledigt“ hinter 100–150 Karten, Ziehen über Seitenlänge); eine Spalte ohne quer scrollenden Behälter (Rückfall bei strenger Lesart, Umbau des Ziehens); Reiterleiste (scrollt selbst quer); Reiter mit Umbruch (Höhe wächst mit der Spaltenzahl); „≡“-Menü für die ganze Kopfzeile (PO #206 abgelehnt, „Info“ verlöre den Hinweispunkt).

Notiz an I0057 (PO-Frage 5, nicht Umfang): Auslöser des Kartenmenüs auf Touch — Empfehlung sichtbarer Menüknopf auf der Karte (≥ 44 px), Lang-Druck bleibt dem Ziehen.

Umfang (Hypothesen-Zählung, Untergrenze je Bubble 2, unklar 2–4): F0073 4 Bubbles (8–10), F0074 5 (10–12), F0075 6 (12–14), F0076 4 (8–12), F0077 5 (10–16) — zusammen 24 Bubbles, 48–64; B1167 und B1182 sind bedingt (Rückfall) und können entfallen.
