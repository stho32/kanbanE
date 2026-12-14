---
id: R00140
status: Neu
datum: 2026-12-14
---

# R00140: Kürzelhilfe

## Beschreibung

Eine angemeldete Person öffnet mit `?` oder über den Eintrag „Tastenkürzel“ im Kontomenü eine Hilfe, die genau die Tastenkürzel nennt, die an ihrem Ort jetzt gelten und die sie bedienen darf: am Board, im Aufgabenfenster und auf Seiten ohne eigenen Ort. Im Aufgabenfenster gelten dazu die Fensterkürzel `e b s k d m` (Titel, Beschreibung, Teilaufgabe, Kommentar, Ansicht, mich zuständig). Die Hilfe nennt nie ein Kürzel ohne Wirkung; jedes genannte löst gedrückt seine Aktion aus.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 „vollständig per Tastatur, barrierefrei, auf dem Handy bedienbar“.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)

„Kürzel“ meint in dieser Anforderung immer ein **Tastenkürzel**, nie das Kürzel einer Person ([D00041](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)); Personen werden hier mit ihrem Kürzel genannt (`sa`, `mi`, `jb`).

## User Stories

### US-1
**Hilfe am Ort öffnen**

Als Bearbeiterin `mi` auf dem Board „Entwicklung“ möchte ich mit `?` sehen, welche Tastenkürzel hier gelten, damit ich sie nicht auswendig wissen muss.

**Szenario: Hilfe am Board**
- **Gegeben** `mi` ist angemeldet, sieht das Board „Entwicklung“, der Fokus liegt in keinem Eingabefeld
- **Wenn** sie `?` drückt
- **Dann** öffnet sich der Dialog „Tastenkürzel“ mit dem Ort „Board“, der Fokus liegt auf der Überschrift
- **Und** unter „Hier“ steht „Neue Aufgabe n“, unter „Überall“ der Board-Umschalter `b`, „g dann b“, „g dann p“ und `?` — kein „g dann e“, weil `mi` das Board nicht einrichten darf

**Szenario: `?` im Eingabefeld**
- **Gegeben** `mi` tippt im Suchfeld der Boardübersicht
- **Wenn** sie `?` tippt
- **Dann** steht „?“ im Feld, und es öffnet sich nichts

### US-2
**Hilfe im Aufgabenfenster, danach weiterarbeiten**

Als Administrator `sa` im Aufgabenfenster von `entwicklung#1` möchte ich die Kürzel des Fensters sehen und danach im Fenster weiterarbeiten, damit die Hilfe mich nicht aus der Aufgabe wirft.

**Szenario: Hilfe über dem Aufgabenfenster**
- **Gegeben** `sa` hat das Aufgabenfenster von `entwicklung#1` offen
- **Wenn** er `?` drückt
- **Dann** nennt die Hilfe mit dem Ort „Aufgabenfenster“ unter „Hier“ `e`, `b`, `s`, `k`, `d`, `m` und unter „Überall“ nur `?`
- **Und** nach Esc ist die Hilfe zu, das Aufgabenfenster offen, und `e` setzt den Titel in Bearbeitung

### US-3
**Hilfe ohne Tastatur**

Als Bearbeiterin `mi`, die mit Maus oder Sprachsteuerung arbeitet, möchte ich die Hilfe über das Kontomenü öffnen, damit ich sie auch ohne `?` erreiche.

**Szenario: Eintrag im Kontomenü**
- **Gegeben** `mi` sieht das Board „Entwicklung“
- **Wenn** sie im Kontomenü „Tastenkürzel“ wählt
- **Dann** öffnet sich dieselbe Hilfe mit dem Ort „Board“
- **Und** nach „Schließen“ steht der Fokus wieder am Kontoknopf

### US-4
**Fensterkürzel nach Recht**

Als Bearbeiterin `mi` im Aufgabenfenster möchte ich mit einer Taste Titel, Beschreibung, Teilaufgabe, Kommentar, Ansicht und meine Zuständigkeit bedienen, damit ich eine Aufgabe ohne Maus pflege.

**Szenario: `m` setzt und nimmt die Zuständigkeit**
- **Gegeben** `mi` ist für `entwicklung#1` nicht zuständig und hat ihr Aufgabenfenster offen
- **Wenn** sie `m` drückt
- **Dann** steht `mi` als Zuständige im Fenster und auf der Karte des Boards
- **Und** nach einem zweiten `m` ist sie wieder entfernt

**Szenario: Eingeladener**
- **Gegeben** `jb` ist auf „Entwicklung“ nur eingeladen und hat das Aufgabenfenster von `entwicklung#1` offen
- **Wenn** er `?` drückt und danach `e`, `b`, `s`, `k`, `d`, `m`
- **Dann** nennt die Hilfe unter „Hier“ nichts und unter „Überall“ nur `?`
- **Und** keine der Tasten ändert etwas oder öffnet ein Feld zur Bearbeitung

## Funktionale Anforderungen
- Die Hilfe liest die Kürzel aus derselben Liste, aus der sie ausgelöst werden; es gibt keine zweite Aufzählung.
- Die Hilfe nennt nur Kürzel, die am Ort gelten und für die Person erlaubt sind; Folgen stehen als „g dann p“.
- Die Hilfe ist auch ohne Taste erreichbar (Kontomenü „Tastenkürzel“).
- Nach dem Schließen der Hilfe gelten wieder genau die Kürzel des Orts darunter.
- Die Abschnitte des Aufgabenfensters melden ihr Fensterkürzel selbst an, mit dem Recht „bearbeiten“ an der Aufgabe als Bedingung.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: modaler Dialog mit Namen „Tastenkürzel“, Fokus auf der Überschrift, Fokus nach dem Schließen zurück am vorigen Element, keine Ansage beim Öffnen außer dem Dialog selbst; Tasten werden zugänglich als „Kürzel g dann p“ genannt.
- Breite: bei 360 und 320 px und 200 % Zoom scrollt nichts quer.

## Akzeptanzkriterien

### Hilfe
- [ ] Gegeben `sa` (Administrator), `mi` (Bearbeiterin) und `jb` (Eingeladener) je am Board „Entwicklung“, im Aufgabenfenster von `entwicklung#1` und auf der Seite „Benutzer“, wenn jede Person an jedem dieser neun Orte `?` drückt, dann nennt die Hilfe genau die Soll-Liste des Orts und der Person (für `sa` am Board „Hier“ `n`, „Überall“ `b`, „g dann b“, „g dann p“, „g dann e“, `?`; im Aufgabenfenster „Überall“ nur `?`; auf der Seite „Benutzer“ keine Gruppe „Hier“), und jede genannte Zeile löst nach dem Schließen gedrückt ihre Aktion aus.
- [ ] Gegeben dieselben neun Orte, wenn ein Kürzel aus `t m a e b s k d n` dort nicht genannt ist und gedrückt wird, dann geschieht nichts.
- [ ] Gegeben der Fokus in einem Eingabefeld, wenn `?` getippt wird, dann steht das Zeichen im Feld und keine Hilfe öffnet sich.
- [ ] Gegeben `mi` am Board, wenn sie `?` drückt, dann bekommt die Überschrift „Tastenkürzel“ den Fokus; Esc, ein zweites `?` und „Schließen“ beenden die Hilfe je, und der Fokus steht danach wieder dort, wo er vorher stand.
- [ ] Gegeben `sa` mit offenem Aufgabenfenster, wenn er `?` und danach Esc drückt, dann ist das Aufgabenfenster weiter offen und `e` setzt dessen Titel in Bearbeitung.
- [ ] Gegeben `mi` am Board, wenn sie im Kontomenü „Tastenkürzel“ wählt (Klick oder Enter), dann zeigt die Hilfe den Ort „Board“ mit denselben Zeilen wie nach `?`.

### Fensterkürzel
- [ ] Gegeben `mi` im Aufgabenfenster von `entwicklung#1`, wenn sie `e`, `b`, `s` bzw. `k` drückt, dann ist der Titel bzw. die Beschreibung in Bearbeitung bzw. liegt der Fokus im Feld für eine neue Teilaufgabe bzw. einen neuen Kommentar, und nichts ist gesendet.
- [ ] Gegeben `mi` ist für `entwicklung#1` nicht zuständig, wenn sie im Aufgabenfenster `m` drückt, dann ist sie Zuständige (im Fenster und auf der Karte), und ein zweites `m` entfernt sie wieder.
- [ ] Gegeben `jb` ist auf „Entwicklung“ nur eingeladen, wenn er im Aufgabenfenster `e`, `b`, `s`, `k`, `d` oder `m` drückt, dann wird nichts geändert und kein Feld zur Bearbeitung geöffnet.
- [ ] Gegeben `mi` im Aufgabenfenster, wenn sie `d` drückt, dann wechselt die Ansicht wie vom product-owner entschieden (siehe Offene Fragen; bis zur Antwort ohne Kriterium).

## Betroffene Verzeichnisstruktur
Oberfläche in `Source/KanbanE.Web/wwwroot/`: neues Modul `kuerzelhilfe.js`, Änderungen in `tasten.js` (Fensterstapel, `auchImFenster`, `geltende()`), `aufgabe-fenster.js` (`abschnitt`-Vertrag mit `kuerzel`), in den Abschnittsmodulen `aufgabe-felder.js`, `aufgabe-beschreibung.js`, `aufgabe-teilaufgaben.js`, `aufgabe-kommentare.js`, `aufgabe-zustaendige.js`, dazu `index.html` (Dialog, Kontomenü) und `anmeldung.js`; Tests in `Source/KanbanE.AcceptanceTests/Testfaelle/Oberflaeche/` über `Treiber/Tastenprobe.cs` und die Browser-Treiber, die Erweiterung der Eingeladenen-Abtastung in `Testfaelle/Eingeladener/`.

## Technische Überlegungen

### Ablauf
1. **Ort setzen** — Seiten und Fenster setzen ihren Ort mit Anzeigenamen (`setzeOrt(ort, titel)`, `oeffneFenster(ort, titel)`); Fenster liegen auf einem Stapel
2. **Öffnen** — `?` (Ort `*`, `auchImFenster`) oder Kontomenü „Tastenkürzel“ ruft `kuerzelhilfe.oeffne()`
   - 2.1 `tasten.geltende()` liefert Ort, Titel und Einträge `hier`/`ueberall`, gefiltert nach `angeboten()` und `giltFuer`
   - 2.2 Dialog zeichnen, Fenster `kuerzelhilfe` auf den Stapel, Fokus auf die Überschrift
3. **Schließen** — Esc, `?`, „Schließen“: Fenster `kuerzelhilfe` vom Stapel, Fokus zurück
4. **Fensterkürzel** — Abschnitte melden `kuerzel: { taste, text, aktion, angeboten }` am Aufgabenfenster an; das Fenster trägt sie im Ort `aufgabe-fenster` ein

### Grobentwurf (Vorplanung, Bubbles B1420–B1432 der WBS; welche es am Ende werden, entscheidet der entwickler)

**Wichtige Einstiegsstellen:** Tastenregister `tasten.js` (A00034); neuer Baustein `kuerzelhilfe.js` (A00149) mit `<dialog id="kuerzelhilfe">` in `index.html`; Kontomenü in `index.html`/`anmeldung.js`; `abschnitt`-Vertrag des Aufgabenfensters (`aufgabe-fenster.js:737`, A00100).

F0107 Hilfe zeigt die geltenden Kürzel:
- B1420 Tastenregister: Fensterstapel — Fensterorte öffnen und schließen → geltender Ort
- B1421 Tastenregister: `?` auch im Register-Fenster — keydown, Ort, Fensterstapel → ausgelöster Eintrag oder keiner
- B1422 Tastenregister: geltende Kürzel lesen — Register-Zustand → `{ort, titel, eintraege}` oder `null`
- B1423 Hilfe zeichnen — geltende Kürzel → Inhalt des Dialogs
- B1424 Hilfe öffnen und schließen — `?` bzw. `oeffne()` → offener Dialog; Schließen → voriger Ort und Fokus
- B1425 Eintrag „Tastenkürzel“ im Kontomenü — Wahl → Hilfe mit dem Ort vor dem Menü
- B1426 Wächter: Hilfe über Orte und Rollen — Orte × Rollen → Abweichungsliste (leer)

F0108 Fensterkürzel im Aufgabenfenster:
- B1427 Abschnitte melden ihr Kürzel an — `abschnitt` mit `kuerzel` → Register-Eintrag
- B1428 `e` und `b`: Titel und Beschreibung bearbeiten
- B1429 `s` und `k`: Teilaufgabe und Kommentar beginnen
- B1430 `m`: mich als Zuständige setzen oder nehmen
- B1431 `d`: Ansicht wechseln (offen, siehe Offene Fragen)
- B1432 Fensterkürzel für Eingeladene und im Wächter

- `kuerzelhilfe` (Baustein, Integration) — öffnet und schließt die Hilfe, zeichnet aus `geltende()`
  - `oeffne()`
- `tasten` (Register, bestehend) — neu `geltende()`, Stapel in `oeffneFenster(ort, titel?)`/`schliesseFenster(ort?)`, `setzeOrt(ort, titel?)`, Eintragsfeld `auchImFenster`
- `aufgabenfenster.abschnitt({ …, kuerzel })` (Vertrag, erweitert)

Entscheidung und Varianten: [ADR-0094](../Dokumentation/ADRs/0094-kuerzelhilfe-eigener-baustein-liest-die-liste-des-tastenregisters-fensterstapel-und-hilfe-in-jedem-register-fenster-zugang-auch-ohne-taste-fensterkuerzel-melden-die-abschnitte-an.md), Baustein [A00149](../Dokumentation/Architektur/A00149-kuerzelhilfe-der-oberflaeche.md). Artboard: `Dokumentation/Wireframes/D0018.dc.html`, Abschnitt `#kuerzelhilfe` (Board, Aufgabenfenster, Seite ohne Ort, Kontomenü, Fehlerzustand, Fläche für die Schalterzeile von I0254; freigegeben, PO 2026-12-14, fabdfa47); `#kh-vergleich` ist verworfen.

### Änderungen an bestehenden Klassen
- `tasten.js`: Fensterstapel, `auchImFenster`, `geltende()`, Titel des Orts; `liste(ort)` bleibt
- `aufgabe-fenster.js`: `abschnitt`-Vertrag um `kuerzel`, Ort mit Titel „Aufgabenfenster“
- `aufgabe-felder.js`, `aufgabe-beschreibung.js`, `aufgabe-teilaufgaben.js`, `aufgabe-kommentare.js`, `aufgabe-zustaendige.js`: je ein `kuerzel`
- `index.html`, `anmeldung.js`: Dialog `kuerzelhilfe`, Kontomenü-Eintrag „Tastenkürzel“ zwischen „Anzeige“ und „Abmelden“
- Seitenmodule, die einen Ort setzen (Board-Sicht): Anzeigename „Board“

## Tests
Kein Interactor: die Interaction hat keinen Server-Weg. Alle Kriterien laufen als Browser-Tests, weil sie Browser-Eigenes prüfen (Tastatur, Fokus, modaler Dialog, Breite). Erster Test ist B1420 (Fensterstapel) in der `Tastenprobe`, ohne Programm. Die Kriterien unter „Hilfe“ (erste zwei) deckt der Wächter B1426 als Abtastung über alle neun Orte mit Positivkontrolle ab; das Eingeladenen-Kriterium der Fensterkürzel die erweiterte Abtastung aus F0102 (B1432).

## Abhängigkeiten
- Abhängig von: I0161 Hauptnavigation und Seitenkürzel (grün, R00139); die Aktionen der Fensterkürzel aus I0101, I0103, I0104, I0105, I0106 (grün)
- Blockiert: I0254 Tastenkürzel ein- und ausschalten; die Zusatzkriterien von I0114 (`t`), I0111 (`a`) und I0128 (Kürzel der Aufgabenliste)

## Offene Fragen
- `d` (Frage an den product-owner): In kanbanD wechselt `d` zwischen den Ansichten „Inhalt“ und „Datei“; die Ansicht „Datei“ entfällt in kanbanE laut Auftrag (`Dokumentation/Vorgaenger/kanband/herkunft.md` H220), das Aufgabenfenster bietet Inhalt, Zeiten, Details, Verlauf. Empfehlung: `d` entfällt, die Hilfe nennt im Aufgabenfenster `e b s k m`; Alternative: `d` wechselt zur nächsten Ansicht. Bis zur Antwort hat das `d`-Kriterium keine Probe.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute gibt es keine Hilfe: wer ein Tastenkürzel nicht kennt, findet es nirgends, und im Aufgabenfenster gibt es gar keine Einzeltasten, obwohl der Auftrag sie verlangt (F17). Wenn die Hilfe die Kürzel aus derselben Liste liest, aus der das Tastenregister auslöst, dann kann sie nichts Falsches nennen, und jedes künftige Kürzel erscheint ohne Änderung an der Hilfe. Weil das Register Fenster stapelt, wirkt das Aufgabenfenster nach der Hilfe weiter, statt still taub zu werden. Der Eintrag im Kontomenü macht die Hilfe auch ohne `?` erreichbar, was Zielbild 7 und WCAG 2.1.4 zusammen mit dem Schalter aus I0254 verlangen. Der Hebel liegt bei der Liste und nicht bei Hilfetexten: eine zweite Aufzählung liefe auseinander, sobald die nächste Seite ein Kürzel bekommt.

## Missing-Docs
- keine

## Notizen
- Fertig-Kriterium von I0162 nach PO 2026-12-14 #162 (1) zugeschnitten: der Ort „Aufgabenliste“ und die Kürzel `t`, `a` kommen mit I0128, I0114, I0111 (Zusatzkriterium dort).
- Im Aufgabenfenster steht unter „Überall“ nur `?` (PO #162, Artboard-Freigabe): dort heißt `b` „Beschreibung bearbeiten“, und Seitenwechsel gelten nicht.
- Kürzel, die nur in einem Bedienelement gelten (`giltFuer`), stehen nur, wenn sie beim Öffnen gelten — am Board ohne laufendes Ziehen also kein „Bewegen abbrechen“ (Artboard: „Hier“ nur `n`).
- Der Schalter „Tastenkürzel ein/aus“ ist I0254 und gehört nicht zu dieser Anforderung; I0162 baut für seine Zeile keinen Erweiterungspunkt vorab (PO #162 (2)).
- Verworfene Alternativen (ADR-0094): Hilfe zeichnet das Register selbst, weil das Register dann DOM bekäme; statische Hilfetexte je Ort, weil sie auseinanderliefen; Hilfe als Seite `#/hilfe`, weil der Ort verloren ginge; eine Tabelle der Fensterkürzel im Fenstermodul, weil das Fenster dann jede Aktion der Abschnitte kennen müsste.
