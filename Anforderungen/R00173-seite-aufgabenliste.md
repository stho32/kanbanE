---
id: R00173
status: Neu
datum: 2026-12-16
---

# R00173: Seite Aufgabenliste

## Beschreibung

Eine angemeldete Person öffnet mit `g a` oder über das Menü „Mehr“ die Seite „Aufgaben“: alle Aufgaben, die sie sehen darf, seitenweise und neueste Anlage zuerst, mit den Reitern „Alle“ und „Ohne Board“, einer Filterleiste und der Zahl der passenden Aufgaben. Jede Zeile nennt den Board-Namen vor der Nummer (`entwicklung#12`) und öffnet ihre Aufgabe als Fenster über der Liste; eine Aufgabe, die sie nicht sehen darf, heißt „Aufgabe nicht gefunden“.

Diese Anforderung klammert das Feature F0168 „Seite Aufgabenliste“ der Interaction I0128 „Aufgabenliste seitenweise“; sie liest den Weg aus F0167 (R00172). Der Reiter „Archiv“ ist F0169 und erscheint erst mit F0115/I0111.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (einheitlich bedienbar, vollständig per Tastatur, hell und dunkel, 320 px bis Desktop); Auftrag Z. 309 (Board-Name vor der Nummer), Z. 396 (Aufgabenliste seitenweise und filterbar), Z. 568 (`g a`) und Navigation „seltene Ziele im Menü ‚Mehr‘“.

Nicht Umfang: Reiter „Archiv“ (F0169); Auswahlleiste, Zeilenmenü, „+ Neue Aufgabe“ und Ziehen (I0129–I0131); Spalte „Geändert“ und Sortierwahl (PO #128 (1)); Suche (I0132).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)

## User Stories

### US-1
**Alle meine Aufgaben über alle Boards durchsehen**

Als Teamleiterin `mi`, die auf drei Boards arbeitet, möchte ich alle Aufgaben, die ich sehen darf, an einem Ort seitenweise durchsehen und eingrenzen, damit ich ohne Board-Wechsel finde, was liegt, auch meine Aufgabe ohne Board.

**Szenario: Liste öffnen**
- **Gegeben** `mi` sieht „Entwicklung“, „Plattform“ und „Buchhaltung“ mit 120 Aufgaben und hat eine Aufgabe ohne Board angelegt
- **Wenn** sie am Board `g a` drückt
- **Dann** steht die Seite „Aufgaben“ mit dem Untertitel „Alle, die du sehen darfst“, die ersten 50 Aufgaben neueste zuerst, die Reiter „Alle 121“ und „Ohne Board 1“
- **Und** eine Aufgabe auf „Entwicklung“ und „Buchhaltung“ steht einmal, mit beiden Boards; ihre Aufgabe ohne Board zeigt Nummer „–“ und „ohne Board“

**Szenario: Eingrenzen ohne Treffer**
- **Gegeben** keine ihrer Aufgaben trägt die Klasse „bug“ und das Label „gibt-es-nicht“
- **Wenn** sie Klasse „bug“ wählt und als Label „gibt-es-nicht“ eintippt
- **Dann** liest sie „Keine Aufgabe passt zu den Filtern.“ und kann mit „Filter zurücksetzen“ zur ganzen Liste zurück

### US-2
**Eine Aufgabe aus der Liste öffnen**

Als `mi` möchte ich eine Zeile anklicken und die Aufgabe über der Liste lesen, damit ich danach an derselben Stelle der Liste weitermache.

**Szenario: Aufgabe ohne Board öffnen und neu laden**
- **Gegeben** `mi` steht im Reiter „Ohne Board“ mit ihrer einen Aufgabe
- **Wenn** sie die Zeile anklickt und danach die Seite neu lädt
- **Dann** steht ihre Aufgabe als Fenster unter `#/aufgaben/aufgabe/<guid>` über der Liste, vor und nach dem Neuladen

**Szenario: Fremde Aufgabe**
- **Gegeben** `jb` hat eine Aufgabe ohne Board angelegt
- **Wenn** `mi` deren Adresse `#/aufgaben/aufgabe/<guid>` öffnet
- **Dann** liest sie „Aufgabe nicht gefunden“, wie bei einer GUID, die es nicht gibt

## Funktionale Anforderungen
- Die Seite liest nur `GET /api/aufgaben` (R00172, R00143) und schreibt nichts.
- Reiter und Filter stehen in der Adresse, der Cursor nie.
- Die Zahl wird einmal je Filterstand geholt, die Reiterzahlen einmal nach der ersten Zeichnung, nie bei „Weiter“ oder „Zurück“.

## Nicht-funktionale Anforderungen
- Benutzerfreundlichkeit: vollständig per Tastatur, Fokusführung, Kontrast 4,5:1 hell und dunkel, 360 px bis Desktop (unter 600 px Karten statt Tabelle).
- Sicherheit: Text nur als Text (keine Auswertung von Titeln, Labels, Namen).

## Akzeptanzkriterien

### Liste
- [ ] Gegeben `mi` sieht 3 Boards mit 120 Aufgaben und hat eine eigene Aufgabe ohne Board, wenn sie die Aufgabenliste öffnet, dann stehen unter „Aufgaben“ / „Alle, die du sehen darfst“ die ersten 50 Aufgaben neueste Anlage zuerst, jede einmal mit Board-Namen vor der Nummer (`entwicklung#12`), eine Aufgabe auf zwei Boards mit beiden Boards, ihre Aufgabe ohne Board mit Nummer „–“ und „ohne Board“.
- [ ] Gegeben dieselbe Lage, wenn die Liste gezeichnet ist, dann tragen die Reiter die Zahlen ohne Filter, „Alle 121“ (120 + 1) und „Ohne Board 1“, bei vierstelligen Zahlen mit Tausenderpunkt (`Alle 2.418`); solange die Zahl fehlt oder ihre Zählung scheitert, steht der Reiter ohne Zahl und ohne Fehlermeldung.
- [ ] Gegeben 12 der 121 Aufgaben tragen das Label „ui“, wenn `mi` als Label „ui“ eingibt, dann zeigt die Liste genau diese 12 mit „12 Aufgaben“ darunter (vor der Antwort „wird gezählt …“, bei einer „1 Aufgabe“), der Reiter bleibt „Alle 121“; „Filter zurücksetzen“ stellt die ganze Liste wieder her; Board, Klasse, Zuständig und Signal (Vorgabe „alle“) grenzen ebenso ein.
- [ ] Gegeben 121 Aufgaben bei 50 je Seite, wenn `mi` zweimal „Weiter“ und einmal „Zurück“ wählt, dann sieht sie 50, 50, 21 und wieder dieselben 50 der zweiten Seite; auf der ersten Seite gibt es kein „Zurück“, auf der letzten kein „Weiter“, und der Fokus steht dann auf der Überschrift der Liste.

### Zustände
- [ ] Gegeben `mi` hat keine Aufgabe ohne Board bzw. sieht keine Aufgabe, wenn sie den Reiter „Ohne Board“ bzw. „Alle“ öffnet, dann liest sie „Keine Aufgabe ohne Board“ bzw. „Keine Aufgaben“; passt nichts zu den Filtern, liest sie „Keine Aufgabe passt zu den Filtern.“ mit „Filter zurücksetzen“.
- [ ] Gegeben die Antwort lässt auf sich warten bzw. scheitert (5xx, Netz), wenn die Liste lädt, dann steht „Aufgaben werden geladen …“ bzw. „Die Aufgaben konnten nicht geladen werden.“ mit „Erneut versuchen“, das denselben Reiter und dieselben Filter neu lädt.

### Öffnen
- [ ] Gegeben `mi` im Reiter „Ohne Board“, wenn sie die Zeile ihrer Aufgabe anklickt (oder mit den Pfeilen wählt und Enter drückt), dann öffnet die Aufgabe als Fenster unter `#/aufgaben/aufgabe/<guid>` über der Liste; Neuladen zeigt dasselbe, Schließen zeigt die Liste mit demselben Reiter und denselben Filtern.
- [ ] Gegeben `jb` hat eine Aufgabe ohne Board angelegt, wenn `mi` deren Adresse öffnet, dann liest sie „Aufgabe nicht gefunden“ — gleich wie für eine GUID, die es nicht gibt.
- [ ] Gegeben `mi` hat Reiter „Ohne Board“ und Klasse „bug“ gewählt, wenn sie die Seite neu lädt oder im Browser zurück- und wieder vorgeht, dann stehen derselbe Reiter und derselbe Filter (erste Seite).

### Navigation
- [ ] Gegeben `mi` sieht mindestens ein Board, wenn sie am Board `g a` drückt oder im Menü „Mehr“ „Aufgaben“ wählt, dann öffnet die Aufgabenliste; einer Person ohne sichtbares Board (nicht Superadmin) wird der Eintrag nicht angeboten; die Kürzel der Aufgabenliste (Pfeile, Enter) stehen in der Kürzelhilfe, und jedes dort genannte löst aus; `a` und `c` kommen erst mit I0131.

Ebene je Kriterium (Vorschlag): 1–6 Browser-Test gegen einen verzögert antwortenden Fake (Darstellung, Zustände); 7–10 Browser-E2E gegen das Programm (Tastatur, Adresse, Fenster — A00183 „Notizen“); die Zahlen selbst prüft R00172 am Interactor.

**Zeilen „Seite“ der Angriffsmatrix → Kriterium** (`Dokumentation/Sicherheit/Angriffsmatrix-I0128.md`, Abschnitt „Seite“; die Probe steht dort): S1 Fremdtext nur als Text (Muss) → 1 und „Sicherheit“; S4 Reiterzahl ohne Orakel (Muss) → 2; S5 fremd gleich unbekannt (Muss) → 8; S6 Markerscan, kein Cursor und keine Antwortkopie im Browser-Speicher, nach Abmelden leer (Muss) → 1 und 8; S2 Fenster nur aus einer GUID (Sollte) → 8; S3 Filter aus der Adresse nur über die Positivliste (Sollte) → 9; S7 Eintrag und `g a` nur mit sichtbarem Board (Sollte) → 10; S8 keine Anfrage durch Fokus (Sollte) → 7 und 10.

## Betroffene Verzeichnisstruktur
Oberfläche `Source/KanbanE.Web/wwwroot/aufgabenliste.js` (A00183) mit Anmeldung des Ziels im eigenen Modul; Browser-Tests unter `Source/KanbanE.AcceptanceTests/` im Topic der Aufgaben.

## Technische Überlegungen

Artboard: `Dokumentation/Wireframes/D0014.dc.html` (zeichnet der gestalter, gibt der product-owner frei) — gilt für die ganze Seite mit allen Zuständen; Quelle ist das Bild, nicht diese Anforderung.

Vorplanung (Bubbles der WBS, F0168) — welche Bausteine es am Ende werden, entscheidet der entwickler:

1. Adresse und Blätterzustand (B1853): Adresse ↔ {Reiter, Filter}, Keller der Cursor.
2. Liste zeichnen (B1854), nur `textContent`.
3. Reiter mit Zahlen (B1855): je Reiter `limit=1&gesamt=ja` nach der ersten Zeichnung.
4. Filterleiste (B1856): Werte aus Boards, `GET /api/klassen`, `GET /api/signale`, Personensuche; Label als Textfeld.
5. Zahl und Seitenwechsel (B1857).
6. Zustände (B1858).
7. Zeile öffnet ihre Aufgabe (B1859): bestehendes `aufgabe-fenster.js`.
8. Ziel, Menü, Kürzel (B1860): `navigation.registriereZiel`, Wächter B1419.

## Tests
Browser-Tests mit verzögertem Fake für Darstellung und Zustände; E2E nur für Tastatur, Adresse und Fenster (Seite ist kein Hot Path). Unit: Adresse ↔ Zustand.

## Abhängigkeiten
- Abhängig von: F0167 / R00172 (Weg, rot), I0099 „Aufgabe über ihre Adresse öffnen“ (grün), I0161 „Hauptnavigation und Seitenkürzel“ (grün), I0162 „Kürzelhilfe“ (grün); Artboard D0014 freigegeben
- Blockiert: F0169 „Reiter Archiv“; I0129–I0132 (hängen sich an die Seite)

## Offene Fragen
- keine (Kürzel entschieden: PO 2026-12-16 #128 — in I0128 Pfeile und Enter, `a` und `c` mit I0131)

## Manuelle Vorbereitungstätigkeiten
- Artboard D0014 zeichnen und freigeben (gestalter, product-owner).

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Bisher gibt es Aufgaben nur am Board; wer auf drei Boards arbeitet oder eine Aufgabe ohne Board hat, muss Boards wechseln oder findet sie gar nicht. Wenn eine Seite den Weg `GET /api/aufgaben` mit Reitern, Filtern und Zahl zeigt, dann sieht die Person an einem Ort alles, was sie sehen darf, und weiß, wie viel es ist; weil jede Zeile ihre Aufgabe über der Liste öffnet und Reiter und Filter in der Adresse stehen, verliert sie beim Lesen und Neuladen ihre Stelle nicht. Der Hebel ist die Seite und nicht ein weiterer Weg, weil der Weg samt Zugriffsgrenze schon in R00143 und R00172 steht und die Seite nur liest.

## Missing-Docs
- Glossar: „Aufgabenliste“, „Reiter“.

## Notizen
- Wortlaute aus PO #128 (4) (`AI-Team/po-entscheidungen.md`): Titel „Aufgaben“, Untertitel „Alle, die du sehen darfst“, Reiter „Alle“, „Ohne Board“, Spalten Nummer, Titel, „Boards · Spalte“, Klasse, Zuständig, Labels, Fällig, Filter „Filter:“ Board, Klasse, Zuständig, Signal („alle“), Label, „Filter zurücksetzen“, Zahl „<n> Aufgaben“, „1 Aufgabe“, „wird gezählt …“, Leer „Keine Aufgaben“, „Keine Aufgabe ohne Board“, „Keine Aufgabe passt zu den Filtern.“, „Aufgaben werden geladen …“, „Die Aufgaben konnten nicht geladen werden.“, „Erneut versuchen“, „Zurück“, „Weiter“, „Aufgabe nicht gefunden“.
- **Berichtigungen** (über `/anforderung review`, still nach Empfehlung; 2026-12-16, Lauf 128-planer-2, Anlass PO #128 Kürzel und Angriffsmatrix-I0128 „Seite“): Kriterium Navigation nennt die Kürzel (Pfeile, Enter); Zuordnung S1–S8 → Kriterium; Offene Frage geschlossen; User Stories unverändert.
- Umfang: 8 Bubbles (B1853–B1860), Untergrenze 16–20 Einheiten nach Aufwandsspalte (gezählt).
