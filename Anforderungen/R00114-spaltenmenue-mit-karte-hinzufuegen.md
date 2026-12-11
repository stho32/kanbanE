---
id: R00114
status: Erledigt
datum: 2026-12-11
---

# R00114: Spaltenmenü mit „Karte hinzufügen“

## Beschreibung

Jede Spalte eines Boards bekommt im Kopf ein Menü, das sich per Menüknopf, Rechtsklick, Menütaste oder Umschalt+F10 öffnen und ganz mit der Tastatur bedienen lässt. Sein erster Eintrag ist „Karte hinzufügen“: er öffnet „Neue Aufgabe“ mit dieser Spalte als Ort. Das Menü zeigt nur, was der Benutzer darf und was es schon gibt; die späteren Einträge „Alle n Karten archivieren“ (I0242) und „Spalte nach links/rechts“, „Spalten einrichten“ (I0243) kommen mit ihren eigenen Slices dazu, ohne das Menü neu zu bauen.

Zahlt ein auf: [Vision](R00000-vision.md) — Bedienung wie kanbanD (F01) ohne Maus und auf dem Telefon, Leitplanke 12 (Rechte an einer Stelle; das Menü ist Komfort, nie Schutz).

Nicht Umfang: „Alle n Karten archivieren“ (I0242, braucht I0111), „Spalte nach links/rechts“ und „Spalten einrichten“ (I0243, braucht I0075), das Menü der Karte (I0057), Langdruck auf Touch (Offene Fragen der WBS, Empfehlung nein), Umbau bestehender Menüs (Signal-Menü, Popover) auf den neuen Baustein.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)

## User Stories

Personen und Daten: Board „Entwicklung“ mit den Spalten „Offen“, „In Arbeit“, „Erledigt“ (6 Spalten für die Lageprobe: dazu „Prüfung“, „Freigabe“, „Archiv“); `mi` Mira Imhof (Administratorin von „Entwicklung“), `tk` Tom Kraus (Stufe bearbeiten), `jb` Jonas Bauer (eingeladen), dazu der Superadmin ohne eigenes Recht auf dem Board.

### US-1

**Karte über das Spaltenmenü anlegen**

Als `tk`, der auf „Entwicklung“ arbeitet, möchte ich im Kopf der Spalte „In Arbeit“ ein Menü öffnen und dort „Karte hinzufügen“ wählen, damit ich eine Karte direkt in der Spalte anlege, in der ich gerade bin — auch ohne Maus.

**Szenario: per Menüknopf**
- **Gegeben** `tk` sieht „Entwicklung“
- **Wenn** er den Menüknopf im Kopf von „In Arbeit“ wählt und „Karte hinzufügen“ wählt
- **Dann** ist „Neue Aufgabe“ offen mit dem Ort „Entwicklung · In Arbeit“
- **Und** die angelegte Karte „Login prüfen“ steht oben in „In Arbeit“

**Szenario: per Rechtsklick, Menütaste und Umschalt+F10**
- **Gegeben** `tk` sieht „Entwicklung“, der Fokus liegt im Kopf von „In Arbeit“
- **Wenn** er dort rechtsklickt bzw. die Menütaste bzw. Umschalt+F10 drückt
- **Dann** öffnet sich jeweils dasselbe Menü der Spalte „In Arbeit“, beim Rechtsklick ohne das Kontextmenü des Browsers

**Szenario: abbrechen**
- **Gegeben** `tk` hat „Neue Aufgabe“ über das Menü von „In Arbeit“ geöffnet
- **Wenn** er den Dialog abbricht
- **Dann** liegt der Fokus wieder auf dem Menüknopf von „In Arbeit“, und es ist keine Karte entstanden

### US-2

**Das Menü ohne Maus**

Als `tk`, der mit der Tastatur arbeitet, möchte ich das Menü wie jedes Menü einer Anwendung bedienen, damit ich nie mit der Maus nachhelfen muss.

**Szenario: Tastaturvertrag**
- **Gegeben** der Fokus liegt auf dem Menüknopf von „In Arbeit“
- **Wenn** `tk` Enter drückt
- **Dann** ist das Menü offen, der Fokus liegt auf „Karte hinzufügen“
- **Und** ↓, ↑, Home und End bleiben im Menü (zyklisch), Escape schließt es und der Fokus liegt wieder auf dem Menüknopf

**Szenario: Telefon**
- **Gegeben** `tk` sieht „Entwicklung“ bei 360 px Breite
- **Wenn** er das Menü der letzten Spalte öffnet
- **Dann** liegt das Menü ganz im Fenster, und „Karte hinzufügen“ ist mindestens 44 px hoch

### US-3

**Nur, was ich darf**

Als `jb`, der auf „Entwicklung“ nur eingeladen ist, möchte ich keine Bedienung sehen, die ich nicht nutzen darf, damit das Board für mich übersichtlich bleibt.

**Szenario: Eingeladener**
- **Gegeben** `jb` sieht „Entwicklung“
- **Wenn** er den Kopf von „In Arbeit“ betrachtet bzw. dort rechtsklickt oder die Menütaste drückt
- **Dann** gibt es keinen Menüknopf und es öffnet sich kein Spaltenmenü; der Kopf zeigt Name und Zahl wie bisher

**Szenario: Administratorin**
- **Gegeben** `mi` bzw. der Superadmin sieht „Entwicklung“
- **Wenn** sie das Menü von „In Arbeit“ öffnen
- **Dann** steht dort genau „Karte hinzufügen“ — die Einträge für Archivieren, Verschieben und Einrichten erscheinen erst mit I0242 bzw. I0243

## Funktionale Anforderungen
- Jede Spalte trägt im Kopf einen Menüknopf, sobald das Menü für den Benutzer mindestens einen Eintrag hat; „+“ bleibt daneben unverändert (Kürzel `n`, R00009).
- Das Menü öffnet sich per Menüknopf, Rechtsklick auf den Spaltenkopf, Menütaste und Umschalt+F10 mit dem Fokus im Spaltenkopf.
- Ein Eintrag fehlt, wenn das Recht fehlt oder sein Ziel noch nicht gebaut ist; ein Eintrag, den ein Zustand verbietet, wäre deaktiviert mit sichtbarem Grund (für I0242/I0243 vorbereitet, in diesem Slice ohne Anwendungsfall).
- „Karte hinzufügen“ öffnet „Neue Aufgabe“ mit dieser Spalte als Ort.
- Es ist immer höchstens ein Menü offen; ändert sich das Recht bei offenem Menü oder wird die Spalte neu gezeichnet, schließt es mit dem Fokus am Menüknopf.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: Tastaturvertrag WAI-ARIA „Menu Button“ (Knopf `aria-haspopup="menu"`, `aria-expanded`, `aria-controls`; Liste `role="menu"`, Einträge `role="menuitem"`); Fokus immer sichtbar; Kontrast 4,5:1 hell und dunkel.
- Zielgrößen: jeder Eintrag mindestens 44 × 44 px; Menüknopf `--kd-ziel` (48 px bei `pointer:coarse`).
- Darstellung: bei 360 px liegt das Menü ganz im Fenster (Breite höchstens Fensterbreite − 16 px).
- Sicherheit: kein neuer Server-Weg; „Karte hinzufügen“ nutzt das bestehende Anlegen mit seiner Rechteprüfung am Server; Eintragstexte als Text, nie als HTML.

## Akzeptanzkriterien

### Anlegen über das Menü
- [x] Gegeben `tk` (bearbeiten) auf „Entwicklung“, wenn er im Menü von „In Arbeit“ „Karte hinzufügen“ wählt und „Login prüfen“ anlegt, dann steht „Login prüfen“ oben in „In Arbeit“ — Ebene: Browser (Browser-Eigenes: Menü und Fokus; das Anlegen selbst prüft R00009).
- [x] Gegeben das Menü von „In Arbeit“ ist über Menüknopf, Rechtsklick, Menütaste bzw. Umschalt+F10 geöffnet, wenn „Karte hinzufügen“ gewählt wird, dann zeigt „Neue Aufgabe“ jeweils den Ort „Entwicklung · In Arbeit“ (vier Auslöser, je ein Fall) — Ebene: Browser.
- [x] Gegeben „Neue Aufgabe“ wurde aus dem Menü von „In Arbeit“ geöffnet, wenn der Dialog abgebrochen wird, dann liegt der Fokus auf dem Menüknopf von „In Arbeit“ und die Spalte zählt unverändert viele Karten — Ebene: Browser.

### Tastatur
- [x] Gegeben der Fokus auf dem Menüknopf, wenn Enter, Leertaste bzw. ↓ gedrückt wird, dann ist das Menü offen und der Fokus liegt auf dem ersten bedienbaren Eintrag; bei ↑ auf dem letzten — Ebene: Browser.
- [x] Gegeben ein offenes Menü mit drei Einträgen (Testmenü am Baustein), wenn ↓ dreimal gedrückt wird, dann liegt der Fokus wieder auf dem ersten (zyklisch); Home und End springen auf den ersten bzw. letzten — Ebene: Browser, Baustein ohne Server.
- [x] Gegeben ein offenes Menü, wenn Escape gedrückt wird, dann ist es geschlossen, `aria-expanded` ist „false“ und der Fokus liegt auf dem Menüknopf; bei Tab ist es geschlossen und der Fokus liegt auf dem nächsten Element nach dem Menüknopf; bei einem Klick daneben ist es geschlossen und der Fokus bleibt beim Geklickten — Ebene: Browser.
- [x] Gegeben ein Testmenü mit einem deaktivierten Eintrag mit Grund „Die Spalte ist leer“, wenn der Fokus mit ↓ dorthin geht und Enter gedrückt wird, dann bleibt er fokussierbar, der Grund ist sichtbar und dem Eintrag zugeordnet, und die Aktion wurde 0-mal ausgelöst (Positivkontrolle: bedienbarer Eintrag 1-mal) — Ebene: Browser, Baustein ohne Server.
- [x] Gegeben ein offenes Menü an der Spalte „Offen“, wenn das Menü von „In Arbeit“ geöffnet wird, dann ist genau ein Menü offen — Ebene: Browser.

### Rechte
- [x] Gegeben `jb` (eingeladen), wenn „Entwicklung“ gezeigt wird, dann hat keiner der Spaltenköpfe einen Menüknopf, und Rechtsklick, Menütaste und Umschalt+F10 im Spaltenkopf öffnen kein Spaltenmenü — Ebene: Browser; Positivkontrolle `tk` hat den Knopf.
- [x] Gegeben `tk`, `mi` bzw. der Superadmin, wenn das Menü von „In Arbeit“ geöffnet wird, dann enthält es genau den Eintrag „Karte hinzufügen“ — Ebene: Test der Eintragsfunktion je Stufe (eingeladen → leer, bearbeiten → 1, administrator → 1) plus ein Browserfall je Person.
- [x] Gegeben ein offenes Menü von `tk`, wenn sein Recht auf „eingeladen“ sinkt und die Sicht das erfährt, dann ist das Menü geschlossen und der Menüknopf verschwunden — Ebene: Browser.

### Darstellung
- [x] Gegeben „Entwicklung“ mit 6 Spalten bei 360 px und bei 1280 px, hell und dunkel, wenn das Menü jeder der 6 Spalten nacheinander geöffnet wird, dann liegt es jedes Mal ganz im Fenster und jeder Eintrag ist mindestens 44 × 44 px groß (Abtastung aller Spalten, nicht nur der letzten) — Ebene: Browser.
- [x] Gegeben eine Spalte namens `<b>x</b>`, wenn ihr Menü geöffnet wird, dann nennt der Menüknopf „Menü der Spalte <b>x</b>“ als Text und es entsteht kein Element `b` — Ebene: Browser.

## Betroffene Verzeichnisstruktur
Oberfläche in `Source/KanbanE.Web/wwwroot/`: neuer Baustein `menue.js` mit `menue.css` (A00123), neue Eintragsfunktion `spalten-menue.js` (A00124), Einhängen in `board-sicht.js` (`baueBahn`); kein Server-Code. Tests in `Source/KanbanE.AcceptanceTests/` (Testfälle unter `Testfaelle/Boards/`, Treiberbausteine unter `Testsprache/`).

## Technische Überlegungen

### Ablauf
1. **Spalte zeichnen** (`baueBahn`)
   - 1.1 `spaltenMenueEintraege(board.recht, spalte, position, anzahlSpalten)` berechnen
   - 1.2 Wenn mindestens ein Eintrag: Menüknopf neben „+“ einhängen
2. **Menü öffnen** (Knopf, Rechtsklick im Kopf, Menütaste, Umschalt+F10)
   - 2.1 Einträge beim Öffnen neu berechnen (Recht und Platz von jetzt)
   - 2.2 `menue.oeffne({ anker: menueknopf, eintraege, beiSchliessen })`
3. **Eintrag wählen**
   - 3.1 Menü schließt, Fokus zurück an den Menüknopf
   - 3.2 `aktion()` → `kanbanE.aufgabeNeu.oeffne(spalte.id)`; der Dialog merkt sich den Menüknopf als Auslöser
4. **Neuzeichnen oder Rechtewechsel** bei offenem Menü → `menue.schliesse(true)`, Fokus auf den Menüknopf derselben Spalte

### Grobentwurf (Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler)

**Wichtige Einstiegsstellen:** `board-sicht.js` `baueBahn` (Kopf der Spalte), `aufgabe-neu.js` `oeffne(spalteId)` (unverändert), Tastenregister `tasten` (Menütaste und Umschalt+F10 nur bei Fokus im Spaltenkopf, keine globale Belegung).

Datenfluss aus der WBS (B1152–B1158):
- B1152 Menü öffnen und schließen: `{anker, eintraege, beiSchliessen}` → Menü im Dokument, Fokus, Schließen
- B1153 Tastatur im Menü: Taste bzw. Klick + Menüzustand → Fokuswechsel, Auslösen, Schließen
- B1154 Lage und Zielgröße: Rechteck des Ankers + Fenstergröße → Lage und Breite
- B1155 Einträge des Spaltenmenüs: `recht, spalte, position, anzahlSpalten` → Einträge (reine Funktion)
- B1156 Menüknopf und Auslöser im Spaltenkopf: Recht + Spalte → Knopf; Auslöser → `menue.oeffne`
- B1157 „Karte hinzufügen“: Eintrag → `aufgabeNeu.oeffne(spalteId)`
- B1158 Testsprache, Treiber und Testfälle „Spaltenmenü“

Elemente:
- `kanbanE.menue` (Baustein, Operation DOM) — zeigt ein Menü an einem Anker und führt es nach WAI-ARIA; kennt keine Rechte.
  - `oeffne({ anker, eintraege, beiSchliessen })`, `schliesse(mitFokus)`
- Eintrag (Datensatz) — `{ id, text, grund?, aktion }`; `grund` gesetzt heißt deaktiviert.
- `spaltenMenueEintraege(recht, spalte, position, anzahlSpalten)` (reine Funktion) — Eintragsmatrix aus ADR-0075 Entscheidung 2, heute nur „Karte hinzufügen“.

Artboard: `Dokumentation/Wireframes/D0007.dc.html` — neuer Abschnitt „Spaltenmenü“ (Menüknopf im Kopf, Menü offen mit Fokus auf „Karte hinzufügen“, 360 px an der letzten Spalte, hell und dunkel) fehlt noch: Zeichenauftrag an den gestalter vor dem Bau. Das Artboard ist Absicht, kein Kriterium.

### Änderungen an bestehenden Klassen
- `board-sicht.js`: `baueBahn` hängt den Menüknopf ein; Schließen des Menüs beim Neuzeichnen und beim Rechtewechsel.
- `aufgabe-neu.js`: keine Änderung erwartet — der Auslöser kommt aus `document.activeElement`, das nach dem Schließen des Menüs der Menüknopf ist.

## Tests
- **Baustein ohne Server** (Browser, Treiber in-process): Tastaturvertrag, deaktivierter Eintrag, ein Menü zugleich, Lage bei 360 px — Testmenü mit drei Einträgen.
- **Reine Funktion**: `spaltenMenueEintraege` je Stufe (eingeladen, bearbeiten, administrator, unbekannt).
- **Akzeptanz gegen das echte Programm** (Browser-Treiber): US-1 bis US-3, vier Auslöser, Abbrechen mit Fokusrückgabe, Eintragsmatrix je Person mit Positivkontrolle, Abtastung 6 Spalten × 2 Breiten × hell/dunkel.
- Begründung der Browser-Ebene: Tastatur, Fokus und Darstellung sind Browser-Eigenes; es gibt keinen Interactor am Server (kein neuer Weg), das Anlegen selbst ist durch R00009 abgedeckt.

## Abhängigkeiten
- Abhängig von: I0050 Board zeigen (gruen)
- Blockiert: I0242 Alle Karten einer Spalte archivieren, I0243 Spalte nach links/rechts und Spalten einrichten im Spaltenmenü; später nutzen I0057 Kontextmenü der Karte und I0131 den Baustein

## Offene Fragen
- Langdruck auf Touch im Spaltenkopf? Empfehlung: nein (WBS, Offene Fragen „Spaltenmenü auf Touch“); ohne Antwort gilt sie.
- Superadmin erscheint in der Board-Sicht als `administrator` — am Bau belegen (ADR-0075 Entscheidung 2).

## Manuelle Vorbereitungstätigkeiten
- Artboard-Abschnitt „Spaltenmenü“ in D0007 durch den gestalter.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist F01 aus kanbanD: der Spaltenkopf soll ein Menü tragen, über das Spaltenaktionen ohne Maus und auf dem Telefon erreichbar sind; der architekt hat festgestellt, dass drei der vier Einträge an fehlenden Slices hängen (I0111, I0075). Wenn wir jetzt den Menü-Baustein mit dem einen baubaren Eintrag liefern, dann ist der Tastaturvertrag einmal gebaut und geprüft, und I0242, I0243, I0057 und I0131 hängen nur noch Einträge an — statt viermal einen leicht anderen Vertrag zu bauen. Für den Benutzer entsteht sofort ein zweiter, tastaturbedienbarer Weg zum Anlegen in einer bestimmten Spalte (Menütaste und Umschalt+F10 dort, wo „+“ nur per Tab erreichbar ist). Der Hebel liegt am Baustein und nicht am einzelnen Eintrag, weil Fokusführung und Schließwege die Fehlerquelle sind, die sonst in jedem Menü neu entsteht.

## Missing-Docs
- Verhalten von Menütaste und Umschalt+F10 im verwendeten Chromium (Ereignis `contextmenu` vs. `keydown`), am Bau im Browser-Treiber zu belegen.

## Notizen

### Verworfene Alternativen
- **Ganzes I0058 erst nach I0111 und I0075 bauen**: hält den Baustein, den I0057 und I0131 auch brauchen, ohne Grund zurück.
- **Alle Einträge zeigen, nicht gebaute deaktiviert („kommt später“)**: zeigt Bedienung, die es nicht gibt, und widerspricht ADR-0075 Entscheidung 2 (Recht fehlt → Eintrag fehlt).
- **Natives `popover` mit `<menu>`**: kein Menü-Tastaturvertrag, Fokusrückgabe je Browser verschieden (ADR-0075 Entscheidung 1, Option C).

Umfang (Zählung der vorgeplanten Bubbles, Untergrenze 2 h je Bubble): I0058 7 Bubbles (2-4, 2-4, 2, 2, 2-4, 2, 2-4) = 14–22 h — Hypothese, nicht gemessen; vollständig bis Bubble geplant.
