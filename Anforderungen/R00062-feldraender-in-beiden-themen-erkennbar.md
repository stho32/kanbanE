---
id: R00062
status: Erledigt
datum: 2026-12-03
---

# R00062: Feldränder in beiden Themen erkennbar — Rand jedes Eingabefelds mindestens 3:1

## Beschreibung

Wer kanbanE bedient, erkennt jedes Eingabefeld an seinem Rand, auch wenn es leer ist und keinen Fokus hat: der Rand hebt sich im hellen wie im dunklen Thema, auf dem Telefon wie am Desktop, mit mindestens 3:1 von der umgebenden Fläche und von der eigenen Feldfläche ab (WCAG 2.2, 1.4.11 Kontrast von Nicht-Text-Inhalten). Heute erreicht der Rand 1,9 bis 2,1:1, weil alle Felder denselben Wert aus dem Token-Sheet nehmen — der Fehler liegt an einer Stelle und wird an einer Stelle behoben, nicht je Maske.

Diese Anforderung deckt die Befundkarte #204 ab (wiederkehrender Befund der UX-Reviews #87, #187, #197 u. a.; PO-Entscheidungen #12, #176, #188: „eigene Nacharbeitskarte für einen Rand-Token ≥ 3:1 über die ganze Anwendung“). Sie enthält **keine Server-Änderung, keine Migration und keine neue Zeichnung**: geändert werden ein Token und die Regeln, die ihn für Felder nutzen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (barrierefrei, hell und dunkel, auf Desktop, Tablet und Handy).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). `mi` („Mira Imhof“) hat `bearbeiten` auf „Entwicklung“. „Hell“ und „dunkel“ heißt: das Betriebssystem bzw. der Browser meldet das helle bzw. dunkle Farbschema; eine Wahl in kanbanE selbst kommt erst mit I0163. „Ansicht mit Eingabefeldern“ heißt heute: Anmeldung, Einrichtung, Passwortpflicht, Passwort ändern, Personen, Eigene API-Keys, Rechte eines Boards, die Einstellungen der Instanz (Benutzer, Ablageordner, Klassen, Signale, Anwendungen), Neue Aufgabe, Board anlegen, Board-Umschalter, Aufgabenfenster (Felder, Beschreibung, Herkunft) und Info-Bereich.

### US-1

**Leeres Feld im hellen Thema finden**

Als Mitarbeiterin `mi`, die mit nachlassender Kontrastempfindlichkeit am Laptop arbeitet, möchte ich die Grenze eines leeren Eingabefelds sehen, ohne es anzuklicken, damit ich weiß, wo ich tippen kann, und kein Feld übersehe.

**Szenario: Neue Aufgabe im hellen Thema** (Abnahme-Probe der Karte #204, hell)
- **Gegeben** eine eingerichtete Instanz im hellen Thema, ein Browser mit 1280 px Breite, `mi` sieht das Board „Entwicklung“
- **Wenn** sie „Neue Aufgabe“ öffnet und noch nichts eingibt
- **Dann** hebt sich der Rand des leeren Titelfelds mit mindestens 3:1 von der Fläche des Dialogs und von der Feldfläche ab (heute 2,11:1)
- **Und** bei 360 px Breite gilt dasselbe

**Szenario: Felder auf dem Seitengrund**
- **Gegeben** dieselbe Instanz im hellen Thema
- **Wenn** `sa` die Anmeldung, „Passwort ändern“ und die Einstellungen der Instanz öffnet
- **Dann** hält jedes leere, nicht fokussierte Feld dort mindestens 3:1 gegen die Fläche, auf der es steht — auch dort, wo es auf dem Seitengrund steht (heute 1,94:1)

### US-2

**Dasselbe im dunklen Thema, Fokus bleibt erkennbar**

Als Superadmin `sa`, der abends im dunklen Thema Benutzer anlegt, möchte ich die Felder genauso gut erkennen wie im hellen Thema und den Fokusring weiterhin sehen, damit ich in einem Formular nicht raten muss, welches Feld welches ist.

**Szenario: Benutzer anlegen im dunklen Thema** (Abnahme-Probe der Karte #204, dunkel)
- **Gegeben** eine eingerichtete Instanz im dunklen Thema, Breite 360 px
- **Wenn** `sa` in den Einstellungen der Instanz „Benutzer“ den Dialog zum Anlegen öffnet
- **Dann** hält der Rand jedes leeren Felds mindestens 3:1 gegen die Fläche des Dialogs und die Feldfläche (heute 1,89:1)
- **Und** bei 1280 px gilt dasselbe

**Szenario: Fokusring unverändert**
- **Gegeben** dieselbe Instanz, hell und dunkel
- **Wenn** `sa` per Tab in ein Feld wechselt
- **Dann** umgibt das Feld ein Ring von 2 px, der mindestens 3:1 gegen die umgebende Fläche hält (heute hell ≥ 5,07:1, dunkel ≥ 3,42:1), und der Rand des Felds stört den Ring nicht

### US-3

**Jede Ansicht, auch künftige**

Als Superadmin `sa` möchte ich mich darauf verlassen, dass jede Ansicht mit Eingabefeldern die Regel hält — auch eine Maske, die erst später dazukommt —, damit derselbe Befund nicht in jedem Review neu auftaucht.

**Szenario: Abtastung über alle Ansichten**
- **Gegeben** alle Ansichten mit Eingabefeldern (siehe oben), je hell und dunkel, je 360 und 1280 px
- **Wenn** die Abtastung jedes leere, nicht fokussierte, nicht deaktivierte Feld misst
- **Dann** hält jedes mindestens 3:1 gegen umgebende Fläche und Feldfläche, und jede Ansicht hat mindestens ein Feld beigetragen

**Szenario: Neue Maske ohne Prüfung** (Grenze)
- **Gegeben** eine neue Maske, die ein Eingabefeld erzeugt, aber in der Abtastung nicht vorkommt
- **Wenn** die Prüfungen laufen
- **Dann** ist die Prüfung rot und nennt die Datei der neuen Maske

**Szenario: Deaktiviertes Feld und Fehlerrand** (Grenze)
- **Gegeben** ein deaktiviertes Feld (z. B. im Einrichtungsschritt, der noch nicht dran ist) und ein Feld mit Fehler
- **Wenn** die Abtastung misst
- **Dann** ist das deaktivierte Feld ausgenommen (WCAG nimmt inaktive Bedienelemente aus) und behält sein gedämpftes Aussehen, und das Feld mit Fehler behält seinen Fehlerrand

## Funktionale Anforderungen

- Der Rand jedes leeren, nicht fokussierten, nicht deaktivierten Eingabefelds hält in hellem und dunklem Thema mindestens 3:1 gegen die umgebende Fläche und gegen die eigene Feldfläche.
- Der Wert des Feldrands steht an genau einer Stelle je Thema im Token-Sheet; jede Feldregel nimmt ihn, keine Maske hat einen eigenen Wert.
- Linien, die keine Feldgrenzen sind (Bahnen und Spalten des Boards, Tabellen, Karten, Hinweise, Knöpfe), behalten ihr heutiges Aussehen.
- Dunkel nach System und dunkel erzwungen (`data-theme="dark"`) ergeben denselben Feldrand.
- Fokusring (2 px, Akzentfarbe, außen) bleibt unverändert.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: Feldrand ≥ 3:1, Fokusring ≥ 3:1 (WCAG 2.2, 1.4.11), in beiden Themen, bei 360 und 1280 px; Textkontrast 4,5:1 (A0001) bleibt.
- Keine zusätzliche Anfrage an den Server; keine neue Datei der Oberfläche nötig.

## Akzeptanzkriterien

### Feldrand
- [x] Gegeben eine eingerichtete Instanz im **hellen** Thema bei 360 und 1280 px, wenn eine Ansicht mit Eingabefeldern angezeigt wird, dann hält der Rand jedes leeren, nicht fokussierten Felds mindestens 3:1 gegen die umgebende Fläche und die Feldfläche (Rechnung WCAG: (L_hell + 0,05) / (L_dunkel + 0,05); heute `--kd-line-strong` 1,94:1 auf dem Seitengrund, 2,11:1 auf der Fläche → rot).
- [x] Gegeben dieselbe Instanz im **dunklen** Thema, nach System und erzwungen, bei 360 und 1280 px, wenn eine Ansicht mit Eingabefeldern angezeigt wird, dann gilt dasselbe (heute 2,14:1 auf dem Seitengrund, 1,89:1 auf der Fläche → rot), und beide Wege ergeben denselben Rand.

### Abtastung
- [x] Gegeben alle Ansichten mit Eingabefeldern, wenn die Abtastung je Thema und Breite jedes Feld im Dokument misst, dann meldet sie keinen Befund, jede Ansicht trägt mindestens ein Feld bei, und ein Befund nennt Ansicht, Thema, Breite, den zugänglichen Namen des Felds (sonst seine Kennung) und den Messwert (abgetastet über die Menge, nicht über Beispiele).
- [x] Gegeben eine Oberflächendatei, die ein Eingabefeld erzeugt und keiner Ansicht der Abtastung zugeordnet ist, wenn die Prüfungen laufen, dann sind sie rot und nennen die Datei.

### Fokus und Grenzen
- [x] Gegeben jede Ansicht der Abtastung in hell und dunkel, wenn ein Feld per Tastatur den Fokus bekommt, dann trägt es einen Ring von 2 px, der mindestens 3:1 gegen die umgebende Fläche hält (heute hell ≥ 5,07:1, dunkel ≥ 3,42:1 — bleibt grün).
- [x] Gegeben ein deaktiviertes Feld und ein Feld im Fehlerzustand, wenn die Abtastung misst, dann ist das deaktivierte ausgenommen und unverändert gedämpft, und das Feld im Fehlerzustand zeigt weiter seinen Fehlerrand; Linien des Boards (Bahnen, Spaltenköpfe) haben denselben Wert wie vorher.

## Betroffene Verzeichnisstruktur

Oberfläche in `Source/KanbanE.Web/wwwroot/` (`kd-tokens.css` für den Token, `kd-base.css` und die CSS-Dateien der Masken mit Feldregeln: `aufgabe-felder.css`, `aufgabe-beschreibung.css`, `aufgabe-herkunft.css`, `info-bereich.css`); Akzeptanztests in `Source/KanbanE.AcceptanceTests/` (Testfälle unter `Testfaelle/Oberflaeche/`, Messung im Treiber Browser); keine Änderung in `KanbanE.BL`, keine Migration.

## Technische Überlegungen

### Ablauf
1. **Token festlegen** (`kd-tokens.css`)
   - 1.1 neuer Token `--kd-feld-rand` im hellen Block (`:root, .klasse-vorschau[data-theme="light"]`)
   - 1.2 derselbe Token in beiden dunklen Blöcken (`@media (prefers-color-scheme:dark)` und `:root[data-theme="dark"], .klasse-vorschau[data-theme="dark"]`) mit gleichem Wert
2. **Feldregeln umstellen**
   - 2.1 `.inp` (`kd-base.css`), `.felder-editor :is(input,textarea)`, `.felder-wahl` (`aufgabe-felder.css`), `.beschr-feld`, `.herkunft-feld :is(input,select)`, `.info-feld` nehmen `var(--kd-feld-rand)`
   - 2.2 `.inp:disabled` (`--kd-line`) und die Fehlerränder (`--kd-status-error`) bleiben
3. **Messen** (Browser-Test)
   - 3.1 je Ansicht der Abtastliste öffnen; je Thema (`EmulateMedia`) und Breite (`SetViewportSize`) ohne Neuladen umschalten
   - 3.2 je Feld Rand-, Feld- und Umgebungsfarbe lesen (Umgebung = nächster Vorfahr mit deckendem Hintergrund), über ein 1×1-Canvas in sRGB wandeln, Verhältnis rechnen
   - 3.3 Befunde sammeln und am Ende gesammelt melden

**Werte (Hypothese, gerechnet oklch → sRGB, nicht gemessen):** hell L 0,60 bei Farbton und Sättigung von `--kd-line-strong` → 3,56 / 3,89 / 3,31:1 gegen `--kd-bg` / `--kd-surface` / `--kd-sunken`; dunkel L 0,55 → 3,73 / 3,30 / 3,94:1. Den endgültigen Wert legt der entwickler mit der Abtastung fest.

**Breiten:** 320 und 1120 px liegen in denselben Klassen wie 360 und 1280 px — keine Farbregel der Oberfläche hängt an einer Breite (Brüche nur bei 600, 720, 900 px, alle für Anordnung). Gemessen wird bei 360 und 1280 px wie in der Abnahme-Probe der Karte.

### Grobentwurf (Vorplanung — die Bubbles entscheidet der Entwickler)

**Wichtige Einstiegsstellen:** `kd-tokens.css` (drei Themenblöcke), die sechs Feldregeln oben; im Test der Treiber Browser.

Bubbles aus der WBS (I0209), als Datenfluss:
- B0698 Kontrast im Browser messen: CSS-Farbe + Element → Leuchtdichte, Umgebungsfläche, Verhältnis
- B0699 Abtasttest „Feldrand auf jeder Ansicht“: Abtastliste × Thema × Breite → Befundliste (zuerst rot)
- B0700 Wächter „Abtastliste vollständig“: Dateien der Oberfläche + Zuordnung → fehlende Zuordnungen
- B0701 Token `--kd-feld-rand` in beiden Themen: Token-Sheet + Feldregeln → ein Feldrand für alle Felder
- B0702 Testfall „Fokusring hält“: Abtastliste × Thema × Breite → Befundliste Fokusring

- `Kontrastmessung` (Treiber, Operation im Browser) — liest Farben über ein Canvas, rechnet die relative Leuchtdichte und das Verhältnis; heute dreimal kopiert (`Ablageansicht`, `Anmeldeseite.RingkontrastDesMenueeintragsAsync`, `KartenzugImBrowser`), die Kopien dürfen umziehen.
  - `Task<Feldkontraste> MissFelderAsync()`
- `Feldkontrast` (DTO, immutable) — Ansicht, Thema, Breite, Feldname, Rand gegen Umgebung, Rand gegen Feldfläche.
- `Feldkontraste` (benannte Collection) — `Feldkontraste UnterDreiZuEins()`.
- `Abtastliste` (Testsprache) — Ansicht → Weg dorthin, Zuordnung Oberflächendatei → Ansicht.

Artboards: keine Änderung vor dem Bau. Die Artboards D0002, D0003, D0004, D0005, D0007, D0009, D0010, D0011, D0015 tragen eine Kopie von `--kd-line-strong` im Kopf; D0002, D0003, D0007, D0010 notieren den Befund „Feldrand unter 3:1“. Gemessen wird die Anwendung, nicht das Artboard.

### Änderungen an bestehenden Klassen
- `kd-tokens.css`: ein Token mehr je Themenblock; sonst nichts.
- Sechs Feldregeln nehmen `--kd-feld-rand` statt `--kd-line-strong`.

## Tests

Nach der Projektregel „Interactor je Interaction, E2E nur für den Hot Path“: diese Interaction hat **keinen Interactor**, weil sie keine Fachlogik trägt — Kontrast ist Darstellung und damit Browser-Eigenes. Ebene je Kriterium (Vorschlag):

| Kriterium | Ebene | Grund |
|---|---|---|
| Feldrand hell | Browser (Abtastung B0699) | berechnete Farben gibt es nur im Browser |
| Feldrand dunkel, beide Wege | Browser (Abtastung B0699, dazu ein Fall mit `data-theme="dark"`) | dito |
| Abtastung über alle Ansichten | Browser (B0699) | Allquantor über die Menge |
| Neue Datei ohne Zuordnung | Test ohne Browser (B0700) | liest nur Dateien |
| Fokusring | Browser (B0702) | `:focus-visible` gibt es nur im Browser |
| Ausnahmen und Struktur unverändert | Browser (B0699 mit je einem Fall) | dito |

**Unit:** keine Kandidaten in C# (die Rechnung läuft im Browser; ihre Probe mit bekannten Paaren gehört zu B0698).
**Integration:** keine neue.
**E2E (Browser):** Abtastung je Ansicht, eine Instanz, ein Kontext je Ansicht; Thema und Breite umschalten statt neu laden. Mutanten: Token zurück auf den alten Wert, eine Feldregel zurück auf `--kd-line-strong`, `--kd-accent` auf den Wert von `--kd-line-strong`, neue Datei mit Feld ohne Zuordnung — je rot.

## Abhängigkeiten
- Abhängig von: keine offene Interaction — alle Ansichten der Abtastliste stehen auf main.
- Blockiert: keine. Jede künftige Maske mit Eingabefeldern (z. B. I0204, I0205 Git-Remotes, I0101 Felder) fällt unter die Abtastung, sobald ihre Datei ein Feld erzeugt.

## Offene Fragen

- **An den product-owner — Option A oder B?** Empfehlung B (eigener Token `--kd-feld-rand`); bis zur Antwort gilt B (Notizen, „Verworfene Alternativen“).
- Kontrollkästchen, Optionsfelder und der Farbwähler zeichnet der Browser selbst; sie sind nicht Teil dieser Anforderung (die Karte nennt Eingabefelder).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- gestalter (nicht blockierend, nach dem Merge): in D0002, D0003, D0007, D0010 die Notiz „Befund am Token-Sheet“ auf „behoben durch R00062“ setzen und `--kd-feld-rand` in die kopierten Token-Köpfe der neun Artboards aufnehmen; keine neue Zeichnung.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist ein Befund, den die UX-Reviews seit der ersten Maske wiederholen (#87, #187, #197 u. a.): leere Felder heben sich mit 1,9 bis 2,1:1 kaum von der Fläche ab, und Menschen mit geringer Kontrastempfindlichkeit übersehen sie. Der product-owner hat den Befund jedes Mal auf eine eigene Karte verwiesen, weil alle Felder ihren Rand aus einem gemeinsamen Token nehmen. Wenn dieser Feldrand einen eigenen Token mit mindestens 3:1 bekommt, den alle Feldregeln nehmen, dann erfüllen alle Felder aller Ansichten 1.4.11 auf einen Schlag, ohne dass eine Maske einen Sonderweg bekommt. Die Abtastung über alle Ansichten und der Wächter über die Oberflächendateien halten das für künftige Masken fest — der Befund taucht dann nicht mehr im Review auf, sondern im Test der Maske, die ihn einführt. Der Hebel ist der Token und nicht die einzelne Maske, weil der Fehler am Token liegt; und ein eigener Feldrand-Token statt `--kd-line-strong` selbst, weil sonst das Board mit seinen Bahnen und Tabellen sichtbar dunkler würde, was die Karte ausdrücklich nicht will.

## Missing-Docs

- Keine Projektregel, welche Linien als Grenze eines Bedienelements (1.4.11) und welche als Schmuck gelten; diese Anforderung zieht die Grenze bei Eingabefeldern. Material 3 trennt `outline` (Grenzen, z. B. Outlined Text Field) und `outline-variant` (Schmuck), Fundstelle `rollen/ux-reviewer/spezialisierungen/material3/notizen.md` der Factory.

## Notizen

### Verworfene Alternativen
- **A — `--kd-line-strong` selbst anheben**: eine Stelle statt sechs Regeln, aber Bahnen, Spaltenköpfe, Tabellen, Karten, Hinweise und Knöpfe werden in der ganzen Anwendung sichtbar kräftiger; das ist eine neue Gestaltung, die die Karte („nur Token, nicht neu zeichnen“) nicht verlangt. Wählt der product-owner A, entfällt der neue Token und das letzte Kriterium verliert den Satz zu den Linien des Boards.
- **C — Feldfläche abdunkeln bzw. aufhellen statt den Rand**: verschiebt den Kontrast zum Text im Feld und zur Umgebung zugleich und ändert das Aussehen jedes Felds stärker als ein Rand.
- **D — Korrektur je Maske**: vom product-owner ausdrücklich abgelehnt (#12, #176, #188: „kein Sonderweg“).

### Außerhalb des Umfangs
- Kontrollkästchen, Optionsfelder, Farbwähler (vom Browser gezeichnet).
- Kontrast der Knöpfe und Schalter (sie tragen eine Beschriftung, die sie kennzeichnet).
- Themenwahl in kanbanE selbst (I0163).
