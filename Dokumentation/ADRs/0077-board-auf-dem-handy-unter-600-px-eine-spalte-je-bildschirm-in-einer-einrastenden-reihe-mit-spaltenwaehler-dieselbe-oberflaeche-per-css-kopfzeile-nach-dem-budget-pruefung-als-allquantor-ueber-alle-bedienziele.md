# ADR-0077: Board auf dem Handy — unter 600 px eine Spalte je Bildschirm in einer einrastenden Reihe mit Spaltenwähler, dieselbe Oberfläche per CSS, Kopfzeile nach dem Budget, Prüfung als Allquantor über alle Bedienziele

**Status**: Akzeptiert — die fünf Fragen an den PO sind am 2026-12-11 entschieden (alle gleich der Empfehlung, `AI-Team/po-entscheidungen.md` Z. 416–421); die Randzonen-Probe (Entscheidung 4) ist die erste Bubble des Ziehens auf dem Handy
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Karte #73, Lauf 73-architekt-1)
**Kontext-Anforderung**: — (WBS I0073 Board auf dem Handy, D0007; kein Requirement)
**Erprobt durch**: — (Bestand am Quelltext von `karte/73` = `main` 0ecdf802 gelesen; nichts gebaut, nichts gemessen; die Kopfzeilenbreite ist gerechnet, nicht gemessen — Konsequenzen, Durchsetzung (b))
**Ergänzt**: ADR-0022 (Ziehen per Zeiger), ADR-0075 (Spaltenmenü, Ziele ≥ 44 px), ADR-0076 (Spalte zusammenklappen, `karte/60`, noch nicht auf `main`: dort steht „I0073 erbt den Zustand, nicht die Gestalt“); PO-Entscheidung 2026-12-03 (#206 I0049, Kopfzeile verdichten) — **abgewichen** für „Einrichten“ und „Rechte“ unter Bedingung, siehe Frage 4

## Kontext

Fertig-Kriterium I0073: „Gegeben eine Breite von 320 px mit Touch, wenn das Board gezeigt wird, dann scrollt nichts quer, nichts ist abgeschnitten, jede Spalte ist erreichbar, und jedes Bedienziel misst mindestens 44 px.“ Notiz der WBS: Wireframe `BoardHandy.html`; dieselbe Oberfläche, kein zweiter Modus. Der Director liest „nichts scrollt quer“ als: die **Seite** scrollt nicht quer (Auftrag #73).

Bestand (gelesen):

- Die Bahnen sind eine Flex-Reihe `.bahnen{display:flex;overflow-x:auto}` mit `.bahn{flex:0 0 272px}`; jede Bahn trägt ihre Kartenliste `.karten{overflow-y:auto}` (`board-sicht.css`). Bei 320 px sieht man 1,2 Bahnen, die zweite angeschnitten.
- Ziehen (I0062, grün): Touch beginnt nach 350 ms Halten (`karte-ziehen.js` `fasseAn`), `touchmove` wird dann verhindert; am Rand scrollt `bahnenDomElement.scrollLeft` von selbst (Randzone = `--kd-ziel`, Schritt 0,55 px/ms, `scrolleAmRand`). B0198 und der Satz in R00014 (PO #62) verlangen genau das „auch bei 360 px“: X aus „Zu erledigen“ am rechten Rand halten, bis „Erledigt“ sichtbar ist, loslassen → X oben in „Erledigt“.
- Zielgröße: `--kd-ziel` 24 px, bei `pointer:coarse` 48 px (`kd-tokens.css:141`); `kd-base.css` setzt sie per `:where(...)` für Knöpfe, Links, Felder, Rollen; Menü und Menüknopf `max(44px, --kd-ziel)` (`menue.css`); Karte und Kartenlink bei grobem Zeiger `--kd-ziel` (`board-sicht.css`). Es gibt keine Prüfung über **alle** Ziele; der Kopfzeilentest `KopfzeileSchmalImBrowserTests` (B0755) tastet nur Umschalter, Rechte, Info, Kontoknopf für drei Rollen ab.
- Kopfzeile `.kz`: Flex ohne Umbruch, feste Höhe; bei < 600 px zeigt der Kontoknopf nur sein Symbol, der Umschalter hat `min-width: --kd-ziel` (PO #206, Option A „Kontobereich verdichten“, „Rechte“ und „Info“ bleiben sichtbar). Einträge im Kopf eines Board-Administrators: Marke „kanbanE“, Umschalter, „Einrichten“, „Rechte“, „Info“, Kontoknopf (`index.html`, `board-rechte.css`, `info-bereich.css`, `anmeldung.css`).
- Befund des Auftrags: bei 320 px verbreitert die Board-Kopfzeile die Seite auf 360 px. **Gerechnet** (Vermutung, nicht gemessen): Marke ≈ 80 + Umschalter 48 + „Einrichten“ ≈ 81 + „Rechte“ ≈ 61 + „Info“ 48 + Kontoknopf 48 ≈ 366 px. B0755 prüfte „Rechte“ und „Info“, nicht „Einrichten“ — das Zusammentreffen aller drei ist neu seit I0075/I0085 und stand in PO #206 nicht vor Augen.
- Wireframe `BoardHandy.html` (Auftragsvorlage, kein freigegebenes Artboard — PO 2026-12-03): Kopf mit Marke, Umschalter, „≡“; Filterzeile; Spaltenleiste als Reiter (`overflow-x:auto`, vier Reiter ≈ 480 px, scrollt also selbst quer) mit der aktuellen Spalte unterstrichen; darunter **eine** Spalte; Hinweis „Lange drücken öffnet das Kontextmenü; Wischen wechselt die Spalte“.
- Spaltenmenü (I0058, grün): `position:fixed`, höchstens Fensterbreite − 16 px, Einträge ≥ 44 px, Test bei 360 und 1280 px (B1154). Bausteine `menue.js` (A00123) sind für ein zweites Menü wiederverwendbar.
- Spalte zusammenklappen (I0060, `karte/60`): Streifen mit `writing-mode: vertical-rl`, Breite `--kd-ziel`; ADR-0076 Prüfpunkt an I0073: „Streifen als Leiste, falls die Spalten untereinander stehen“.

Qualitätsszenarien:

1. **Erreichbar** — auf einem 320-px-Telefon mit vier Spalten erreicht ein Mensch jede Spalte mit Daumen (Wischen oder Wähler) und ohne Maus mit Tastatur (Tab, Pfeile, Enter), mit höchstens zwei Aktionen von jeder Spalte zu jeder anderen.
2. **Dicht, aber treffbar** — jedes Bedienziel misst mindestens 44 × 44 px; kein Ziel liegt außerhalb des Bildes oder unter einem anderen (Mittelpunkt trifft sich selbst).
3. **Seite bleibt stehen** — die Seite scrollt nie quer, auch nicht mit offenem Menü, offenem Umschalter, offenem Aufgabenfenster, laufendem Ziehen.
4. **Ziehen zwischen Spalten bleibt möglich** — der grüne Zug „X von ‚Zu erledigen‘ nach ‚Erledigt‘“ (B0198, bei 360 px) geht weiter, ohne dass R00014 umgeschrieben wird.
5. **Wächter statt Stichprobe** — jede spätere Interaction der Board-Sicht (I0053–I0057, I0059, I0060, I0066 …), die ein Bedienziel einführt, fällt rot, wenn es unter 44 px misst oder die Seite verbreitert.

## Optionen

### Entscheidung 1 — Anordnung der Spalten bei < 600 px

| Option | Stärke | Schwäche |
|---|---|---|
| A Bahnen wie heute, schmaler gemacht (z. B. 85 % Breite, nächste angeschnitten) | Kleinster Eingriff; Ziehen und Randscrollen unverändert | Immer etwas „abgeschnitten“ (Kriterium); Ziele der Nachbarspalte halb im Bild; keine Anzeige, wie viele Spalten es gibt; Zahl der Wischer unbekannt |
| B Spalten untereinander | Nichts scrollt quer, auch kein Container; Streifen (I0060) wird natürlich zur Leiste | „Erledigt“ liegt hinter 100–150 Karten — „erreichbar“ nur in Theorie; Ziehen über Seitenlänge (Randscrollen senkrecht im Seitenbereich); verschachteltes Scrollen mit `.karten`; I0061 (10 000 Karten) macht die Seite unbenutzbar |
| C Eine Spalte, Reiter oder Wähler, **kein** quer scrollender Behälter (Wireframe-nah) | Wörtlichste Lesart des Kriteriums: kein Element scrollt quer; eine Spalte voll im Bild | Ziehen in andere Spalte verliert die Zielspalte aus dem Bild: B0198 und R00014-Satz („Bahnen scrollen“) müssen neu gefasst werden; Zustand „aktive Spalte“ und Sichtbarkeitslogik im Modell statt im Browser; Fokus-, Live- und Adresslogik prüfen jede Annahme „alle Bahnen sind da“; größter Umbau |
| D **Bahnen bleiben eine Reihe, aber jede Bahn ist so breit wie das Bild und rastet ein (`scroll-snap`), dazu ein Spaltenwähler** | Eine Spalte voll im Bild (nichts angeschnitten in Ruhe); Wischen, Tab-Wechsel und Randscrollen des Ziehens sind der Bestand (`scrollLeft`); jede Spalte in ≤ 2 Aktionen über den Wähler; dieselbe Oberfläche, nur CSS plus ein Baustein; kein neuer Zustand im Modell; grüne Proben (B0198, I0058) bleiben | Der Behälter `#bahnen` scrollt quer (nur die **Seite** nicht — Lesart des Directors); `scroll-snap` und programmatisches `scrollLeft` beim Ziehen streiten (Snap im Zug ausschalten); Bedienziele fremder Spalten liegen außerhalb des Bildes (Prüfweg muss Spalte für Spalte laufen) |

Gewählt: **D**. C ist der **Rückfall**, wenn der PO „nichts scrollt quer“ strenger liest als der Director (Frage 1): C verlangt dann den Umbau von Ziehen (Wechsel der Spalte nach Verweilen am Rand statt Scrollen), die Neufassung von B0198 und des R00014-Satzes durch den planer und `anforderung-pruefen`. Akzeptierte Schwäche von D: ein Behälter scrollt waagerecht; er ist der einzige und benannte (Allowlist des Wächters, Entscheidung 6).

Mechanik von D (Schwelle `width < 600px`, die bestehende Schmal-Abfrage der Seite; **nach Breite, nicht nach Zeigerart** — ein Handy im Querformat ≥ 600 px zeigt die breite Sicht mit Streifen und Menüs):

- `.bahn{flex:0 0 100%}` mit `scroll-snap-align:start`, `#bahnen{scroll-snap-type:x mandatory;overscroll-behavior-x:contain}`; die Trennlinie zwischen Bahnen liegt innerhalb der Breite (kein Überstand, kein Peek).
- Bei `prefers-reduced-motion` springt der Wähler ohne `behavior:"smooth"`.
- Die Kartenliste bleibt der senkrechte Scrollbereich je Spalte (`.karten`, unverändert; die Seite füllt die Resthöhe mit `100dvh`, damit Kopfzeile, Wähler und Spaltenkopf stehen bleiben): so bleibt der Wähler während des Ziehens im Bild, I0061 (Nachladen beim Blättern in `.karten`) bleibt unberührt.
- „Aktive Spalte“ ist **abgeleitet** (die Bahn, die am linken Rand der Reihe einrastet, nach `scrollend` bzw. Zeitgeber, Fallback für Browser ohne `scrollend`), nicht gespeichert; Neuladen beginnt bei der ersten Spalte (Frage 3: Merken je Gerät wäre ein Feld `aktiv` in `spaltenlage`, Sollte).

### Entscheidung 2 — Wie wird jede Spalte erreicht

Ein **Spaltenwähler** `div[role=group][aria-label="Spalten"]` zwischen Kopfzeile und Bahnen, immer sichtbar, aus drei Zielen ≥ 44 px: „Vorige Spalte“ (◀), der Wählerknopf, „Nächste Spalte“ (▶). Der Wählerknopf trägt Name, Zahl und Stellung („In Arbeit · 3 von 4“ als zugänglicher Name; sichtbar Name und Zahl, Stellung als „2/4“); er öffnet über `menue.oeffne` (A00123) das Menü aller Spalten (je Eintrag Name und Kartenzahl, der aktuelle markiert mit `aria-current` und Haken; ein Eintrag wählt, scrollt und gibt den Fokus an den Wählerknopf zurück). Die Pfeile sind deaktiviert (`aria-disabled`, nicht entfernt) an den Enden.

| Option für den Wähler | Stärke | Schwäche |
|---|---|---|
| a Reiterleiste wie im Wireframe | Alle Namen sichtbar; vertrautes Muster | Bei mehr als 2–3 Spalten scrollt die Leiste selbst quer (Wireframe: vier Reiter ≈ 480 px) — ein zweiter quer scrollender Behälter, genau das, was das Kriterium meidet; Spaltenzahl nicht begrenzt |
| b Reiterleiste mit Umbruch | Kein Querscroll | Höhe wächst mit der Spaltenzahl (8 Spalten = 4 Zeilen = 176 px des Bildes) |
| c **◀ Wähler-Menü ▶** | Feste Höhe 44 px bei jeder Spaltenzahl; Namen in Menüzeilen umbrechen (lang genug lesbar); Tastaturvertrag des Menüs vorhanden; Pfeile = ein Tipp zur Nachbarspalte | Namen nicht alle auf einmal sichtbar; ein Baustein-Zusatz (`aktuell` im Eintrag) |

Gewählt: **c**. Die Reiterleiste des Wireframes ist ein bewusster Abweichungspunkt (Frage 2); das Wireframe ist Auftragsvorlage, nicht freigegebenes Artboard (PO 2026-12-03). Tastatur: Wählerknopf und Pfeile sind Tab-Halte vor den Bahnen; Tab durch eine Spalte hinaus in die nächste lässt den Browser die Reihe nachführen (Fokus scrollt, Snap respektiert) — das ist der natürliche Weg und braucht keine eigene Logik, nur die Ansage; Pfeiltasten im Wähler wie im Menü-Vertrag. Neu: eine Ansage `role=status` bei Wechsel der aktiven Spalte („Spalte „In Arbeit“, 2 von 4, 3 Karten“), nicht bei jedem Zwischenstand des Wischens.

Wo der Wähler im Bild steht und ob der Boardtitel (`.titelzeile`, doppelt zum Umschalter) auf dem Handy entfällt oder mit dem Wähler eine Zeile teilt, ist Gestalt: Artboard D0007 (gestalter, Handy-Abschnitte), Bedingung: alles passt in 320 px, kein Ziel < 44 px.

### Entscheidung 3 — Kopfzeile bei 320 px: das Budget entscheidet

Die Kopfzeile ist die Wachstumsstelle der Seite: jede Interaction hat ihr einen Eintrag gegeben (Rechte, Info, Einrichten, Rollenhinweis). Statt jedem Eintrag einzeln nachzuregeln, gilt ein **Budget**: Breite 320 px = Marke + Umschalter (Mindestbreite 1 Ziel) + n Kopfziele × 48 px (grobe Zeiger), und der Umschalter behält mindestens zwei weitere Ziele Breite für seinen gekürzten Titel.

| Option | Stärke | Schwäche |
|---|---|---|
| A Alles in der Kopfzeile lassen, nur verdichten (PO #206 wörtlich) | Keine neue Bedienwege | Rechnerisch ≈ 366 px für einen Board-Administrator: geht nicht auf; weiteres Verdichten (Symbole für „Einrichten“/„Rechte“) kostet Verständlichkeit und lässt dem Umschalter nur noch 48 px |
| B Marke „kanbanE“ unter 600 px ausblenden | Spart ≈ 80 px | Die Marke ist die einzige Orientierung „wo bin ich“ außerhalb des Boards; reicht allein knapp nicht für Superadmin plus alle Einträge |
| C **„Einrichten“ und „Rechte“ wandern unter 600 px als Einträge ins Kontomenü** (der Kontoknopf bleibt als Symbol; „Info“ bleibt sichtbar, sie trägt den Hinweispunkt und ist ein Schalter, kein Ziel) | Das Kontomenü ist da, mit Tastaturvertrag und ≥ 44-px-Einträgen; Budget: Marke 80 + Umschalter ≥ 48 + Info 48 + Konto 48 ≈ 224 px, der Umschalter bekommt ≈ 140 px für seinen Titel; skaliert auf weitere seltene Einträge | Zwei Wege zum selben Ziel je nach Breite (ein Eintrag im Kopf ≥ 600 px, einer im Menü darunter); PO #206 hatte „Rechte“ bewusst sichtbar gelassen; das Menü ist ein Tipp tiefer |
| D „≡“-Menü wie im Wireframe (alles außer Umschalter ins Menü) | Skaliert am besten; das Wireframe | PO #206 hat es abgelehnt (neuer Bedienweg mit eigener Fokusführung für „Rechte“ und „Info“, Karte größer als der Fehler) — bei I0073 gilt dieser Grund nicht mehr, aber „Info“ mit Hinweispunkt im Menü verlöre den Punkt; größter Umbau der Kopfzeile |

Gewählt: **C** als **Rückfall nach Messung**: zuerst die Probe (rot ziehen: wer verbreitert die Seite? gerechnet ≈ 366 px, Messung steht aus — Durchsetzung (b)), dann C nur, wenn das Budget mit A/B nicht aufgeht; **D** nur, wenn nach C weitere Kopfeinträge kommen (Frage 4: Empfehlung C). Dieselbe Regel gilt für **alle** Seiten mit Kopfzeile (Einrichten, Rechte, Archiv, Benutzer, Personen — „Admin-Kopfzeile 360 px, Kontoknopf kaum treffbar“): die Kopfzeile ist ein gemeinsames Element (`index.html`), der Wächter (Entscheidung 6) läuft zusätzlich auf zwei Seiten außerhalb der Board-Sicht (Sollte).

### Entscheidung 4 — Ziehen auf Touch und der Weg ohne Ziehen

- **Ziehen innerhalb der Spalte** unverändert (350 ms Halten, Einfügemarke, senkrechtes Randscrollen der Kartenliste).
- **Ziehen in eine andere Spalte** ist der bestehende Randscroll: die Randzonen links und rechts der Reihe (Breite `--kd-ziel`) schieben `#bahnen` per `scrollLeft`; der Streit mit `scroll-snap` wird dadurch gelöst, dass `#bahnen` für die Dauer des Zuges `scroll-snap-type:none` trägt (Klasse am Zugbeginn gesetzt, am Zugende entfernt, danach rastet die Reihe auf der nächstliegenden Spalte ein; eine losgelassene Karte steht in der Spalte, in der der Zeiger liegt, nie „zwischen“ zwei Spalten, weil `listeAmPunkt` am Zeigerpunkt arbeitet). Der Wähler bleibt im Bild und zeigt die Spalte im Zug mit (Zeitgeber, ohne Ansagen im Zug, die Ansage „Einfügestelle …“ der Karte bleibt).
- **Probe vor Vertrauen**: Randscroll mit Snap auf einem echten Touch-Pfad (Emulation mit Touch, 320 und 360 px) — die erste Bubble; scheitert sie (Sprünge, Spalten werden übersprungen), gilt statt Randscroll der Wechsel der Spalte nach 600 ms Verweilen in der Randzone (ein Wechsel je Verweilen) und Option C aus Entscheidung 1 bleibt unberührt.
- **Weg ohne Ziehen** (Dragging Movements, WCAG 2.5.7; auf Touch heute nicht vorhanden): Tastatur ist I0063 (Umschalt+Pfeil, Ziffer). Für Touch ohne Ziehen braucht es das Kartenmenü (I0057 „Kontextmenü der Karte“) mit „Verschieben nach …“. **Konflikt, offen**: das Wireframe sagt „Lange drücken öffnet das Kontextmenü“, I0062 sagt „Halten beginnt den Zug“ (beides ≈ 350 ms auf derselben Karte). Entscheidung hier nur: I0073 baut **keines von beiden um**; der Wächter prüft nur Größen und Überlauf. Der Auslöser des Kartenmenüs auf Touch ist Frage 5 an den PO mit Empfehlung (ein sichtbarer Menüknopf auf der Karte, ≥ 44 px, statt Lang-Druck; Lang-Druck bleibt dem Ziehen). Er gehört zu I0057, nicht zu I0073; sein Ziel muss die Zielgrößen-Regel erfüllen.

### Entscheidung 5 — Zusammenspiel mit Streifen (I0060) und Spaltenmenü (I0058)

- **Zugeklappte Spalten gibt es auf dem Handy nicht**: unter 600 px zeigt jede Bahn voll, der Schalter „zuklappen/aufklappen“ ist ausgeblendet (`display:none`, also weder Ziel noch Tab-Halt); die gespeicherte Lage (`kanbanE.spalten.<slug>`, ADR-0076) wird weder gelesen-verworfen noch geändert, die breite Sicht zeigt sie wieder, wenn das Fenster ≥ 600 px wird. Begründung: die Reihe aus Vollbreite-Bahnen **ist** die Verdichtung; ein Streifen mit 100 % Breite oder ein 48-px-Streifen in einer einrastenden Reihe wären beide falsch (leere Seite, bzw. Wischen bleibt hängen). Damit erledigt sich der Prüfpunkt aus ADR-0076 („Leiste“ nur falls untereinander): sie steht nicht an.
- **Spaltenmenü** bleibt am Kopf der Bahn (Name, Zahl, „+“, Menüknopf je ≥ 44 px, Name nimmt den Rest ≈ 224 px); sein Auslöser Lang-Druck/Rechtsklick auf den Kopf bleibt; Position und Breite des Menüs sind durch B1154 gesichert.
- **Fokus auf eine Karte einer nicht aktiven Spalte** (Adresse, nach dem Anlegen, Fremdzug): die Reihe führt die Spalte nach (Fokus scrollt) und die Ansage nennt sie; anders als bei einem zugeklappten Streifen darf das geschehen, weil nur die Ansicht wechselt, kein Zustand des Betrachters.

### Entscheidung 6 — Prüfweg: ein Wächter als Allquantor

Ein Browsertest `HandySicht` (Muster `KopfzeileSchmal`, Treiber im Prozess, Touch, `hasTouch`, 320 und 360 px, hell und dunkel, grober Zeiger) misst über **alle** Elemente der sichtbaren Seite — eine Funktion im Treiber, keine Stichprobenliste:

1. **Seite**: `documentElement.scrollWidth <= clientWidth` und dasselbe für `body`.
2. **Quer scrollende Behälter**: jedes Element mit `overflow-x` ∈ {auto, scroll} und `scrollWidth > clientWidth` steht in einer **Allowlist** — `#bahnen` und die Hüllen für Tabelle/Codeblock des Fremdtexts (`.md-tab`, `pre` mit Tab-Halt, I0211); jeder andere Treffer fällt rot.
3. **Nichts abgeschnitten**: jedes sichtbare Element der aktiven Spalte, der Kopfzeile und des Wählers liegt mit seinem Rechteck innerhalb `[0, Breite]`; Text mit `text-overflow:ellipsis` ist erlaubt **nur**, wo der volle Text einen anderen Weg hat (zugänglicher Name; Boardtitel im Umschalter; Spaltenname im Wählermenü) — die Allowlist steht im Test und nennt je Eintrag den Weg; alles andere mit `scrollWidth > clientWidth` oder `overflow:hidden` über der Textbreite fällt rot.
4. **Bedienziel ≥ 44 × 44**: Menge = alles, was Fokus bekommt oder das `:where(...)`-Verzeichnis aus `kd-base.css` trifft (Knöpfe, Links, Felder, Rollen, Zusammenfassungen, `[tabindex]≥0`), sichtbar (`checkVisibility`), **ohne** Links im Fließtext (Elternblock mit Text) und ohne Tab-Hüllen des Fremdtexts (Fläche, kein Ziel; benannt in der Allowlist); Maß = `getBoundingClientRect` der Border-Box in beiden Achsen.
5. **Frei von Überdeckung**: der Mittelpunkt jedes Ziels trifft es selbst (`elementFromPoint`, wie B0755).
6. **Erreichbarkeit**: für jede Spalte des Fixture-Boards — über den Wähler per Tipp (Wählerknopf → Eintrag) **und** per Pfeil ◀ ▶, dazu per Tastatur (Fokus auf Wählerknopf, Enter, Pfeil, Enter) — wird die Spalte aktiv, ihr Kopf liegt im Bild, und die Punkte 3–5 laufen **für diese Spalte** (der Quantor läuft Spalte für Spalte, weil Ziele fremder Spalten außerhalb des Bildes liegen).

Fixture: Board mit vier Spalten, in einer 60 Karten (senkrechtes Scrollen), Karten mit Klasse, Signalen, Titel aus 200 Zeichen ohne Leerzeichen, Chips; Rollen Administrator (alle Kopfziele), Superadmin, Eingeladener, 64-Zeichen-Anmeldename; Zustände: Ruhe, Spaltenmenü offen, Umschalter offen, Wähler-Menü offen, Aufgabenfenster offen, Hinweisstreifen sichtbar, Ziehen läuft. **Mutanten** (je rot): ein Ziel auf 40 px, eine Bahn mit `min-width: 340px`, ein zusätzlicher Kopfeintrag, ein Titel ohne Umbruchregel, ein `overflow-x:auto` an einem Fremdelement, `pointer-events` eines Überzugs über „+“.

## Entscheidung

1. Unter 600 px steht je Bildschirm **eine** Spalte in der Reihe `#bahnen`, jede Bahn so breit wie das Bild, einrastend; die Seite scrollt nie quer; sonst keine zweite Sicht, kein zweiter Modus (Entscheidung 1).
2. **Spaltenwähler** ◀ Wähler-Menü ▶ über `menue.oeffne`; kein Reiterstreifen; „aktive Spalte“ abgeleitet, nicht gespeichert (Entscheidung 2).
3. Die Kopfzeile folgt einem **Breitenbudget**; Rückfall bei Überlauf: „Einrichten“ und „Rechte“ als Einträge im Kontomenü unter 600 px; vorher wird gemessen (Entscheidung 3).
4. Ziehen über Spalten bleibt der Randscroll, Snap ist im Zug aus, Probe zuerst; der Touch-Weg ohne Ziehen gehört I0057/I0063, Konflikt Lang-Druck ist Frage 5 (Entscheidung 4).
5. Auf dem Handy gibt es keinen Streifen; Spaltenmenü am Kopf der Bahn unverändert (Entscheidung 5).
6. Der Wächter `HandySicht` prüft Seite, Behälter-Allowlist, Abschnitte, Ziele ≥ 44 × 44, Überdeckung und Erreichbarkeit je Spalte (Entscheidung 6).

## Konsequenzen

- **Kein Server-Teil, keine Migration, keine Angriffsmatrix.** Änderungen in `board-sicht.css`, `board-sicht.js` (Wähler, Ansage), einem neuen Baustein `spalten-waehler.js` (A00126), `karte-ziehen.js` (Snap-Schalter im Zug), `anmeldung.css`/`board-anlegen.css` (Budget); `menue.js` bekommt den Eintrag `aktuell` (A00123).
- **Durchsetzung**: (a) Wächter `HandySicht` (Entscheidung 6) als Teil des Gates; (b) Kopfzeilenprobe um die Rolle „Administrator mit allen Einträgen“ erweitern (heute rot erwartet); (c) Mutantenliste im Test; (d) Review-Punkt: kein festes `px` für Breiten in Board-CSS unter 600 px außer Zielgrößen; keine Bedienelemente außerhalb des `:where`-Verzeichnisses ohne Zielregel; (e) die Allowlist des Wächters wächst nur mit Begründung im Test.
- **I0060** (Streifen): unter 600 px ausgeblendet (Entscheidung 5). **I0061**: Nachladen hängt an `.karten`, unverändert. **I0062**: B0198 bleibt grün, wenn die Randscroll-Probe besteht; der Zugschalter für Snap kommt dazu. **I0057** (Kartenmenü) und **I0056** (Karte direkt bedienen: Timer, „+ mich“, Fälligkeit): jedes neue Ziel erbt die Regel und den Wächter. **I0063**: der Tastaturweg „Karte bewegen“ nennt Spalten per Namen, nicht per Sicht (braucht den Wähler nicht).
- **Rückfall C** (Entscheidung 1) und **D** (Kopfzeile) sind ein Wechsel mit Kosten, die oben stehen; kippt eine Frage an den PO, ist es eine neue ADR.

## Pre-Mortem

- *Das Telefon verbreitert die Seite weiter, obwohl der Test grün ist* — Fixture und Rollen zu schmal; die Kopfzeilenprobe zählt jede Rolle, der Wächter jede Seite der Allowlist; Mutant „zusätzlicher Kopfeintrag“.
- *Snap macht das Randscroll unbenutzbar (Sprünge, übersprungene Spalten)* — Entscheidung 4: Probe vor dem Vertrauen, Rückfall Verweilen-Wechsel; Snap im Zug aus.
- *Der Prüfer liest „nichts scrollt quer“ streng und findet `#bahnen`* — Frage 1; Rückfall C mit Kosten benannt; die Allowlist steht sichtbar im Test.
- *Wischen in der Spalte löst den Zurück-Wisch des Browsers aus* — `overscroll-behavior-x:contain` an der Reihe; Probe auf dem echten Gerät ist nicht ersetzbar (Hinweis an den Menschen-Abnahmetest).
- *Lang-Druck öffnet ein Menü und beginnt zugleich einen Zug* — Konflikt benannt (Entscheidung 4), nicht von I0073 entschieden.
- *Der Wähler lügt (aktive Spalte stimmt nicht mit dem Bild)* — Ableitung aus der Reihe, nicht aus einer zweiten Quelle; Test „nach Wischen und nach Tab in die nächste Spalte stimmt der Wähler“.
- *Ein späteres Ziel unter 44 px wird nicht bemerkt, weil der Wächter es nicht trifft* — Menge = alles Fokussierbare plus `:where`-Verzeichnis, nicht eine Liste; Mutant „Ziel 40 px“.
- *Fremdtext mit breiter Tabelle verbreitert die Seite* — Hüllen sind in I0211 geregelt; der Wächter lässt sie als einzige Allowlist-Hülle zu und prüft die Seite danach trotzdem.

## Fragen an den PO — entschieden am 2026-12-11

Alle fünf nach Empfehlung entschieden (PO-Zeilen `AI-Team/po-entscheidungen.md` Z. 416–421, Lauf 73-product-owner-1); keine ist richtungsweisend, keine Story betroffen.

1. „Nichts scrollt quer“: **Seite**, nicht jedes Element; `#bahnen` ist der einzige quer scrollende Behälter (dazu die Hüllen für Tabellen und Code, I0211). Option C verworfen, der Umbau von Ziehen und R00014-Satz entfällt (PO Z. 416).
2. Spaltenwahl als **Wähler-Menü mit ◀ ▶**, nicht als Reiterleiste von `BoardHandy.html` (PO Z. 417).
3. **Nicht merken** in I0073; die aktive Spalte bleibt abgeleitet. Sollte für später: Feld `aktiv` in `spaltenlage`, als eigene Anforderung (PO Z. 418).
4. Kopfzeile: „Einrichten“ und „Rechte“ unter 600 px **ins Kontomenü, bedingt** — nur wenn die Messung B1165 (320 und 360 px, Administrator und Superadmin, 64-Zeichen-Name) zeigt, dass Verdichten nach #206 nicht reicht; Wortlaut unverändert, „Info“ bleibt im Kopf, ab 600 px alles wie heute; misst B1165 keinen Überlauf, bleibt alles in der Kopfzeile (B1166 verdichten, sonst B1167 Kontomenü) (PO Z. 419). **Abweichung von PO #206 (2026-12-03, I0049)**: dort blieben „Rechte“ und „Info“ sichtbar, „Kein Menü, kein Umbruch“; „Einrichten“ kam in der Rechnung nicht vor (gerechnet ≈ 366 px bei 360 px). #206 und #227 gelten für alles übrige weiter (Kontoknopf nur Symbol, Umschalter mit Mindestbreite).
5. Touch: **sichtbarer Menüknopf** (≥ 48 px) öffnet das Kartenmenü, Lang-Druck (350 ms) bleibt dem Ziehen; gehört zu I0057, kein Bau in I0073 (PO Z. 421 mit Artboard-Freigabe Z. 420: D0007 `#handy-ruhe` bindend, Wortlaute und Ansage wie gezeichnet).

## Quellen / Bezüge

- ADR-0022, ADR-0030, ADR-0075; ADR-0076 (`karte/60`, Prüfpunkt „Leiste“); PO-Entscheidungen 2026-11-30 (#62, Randscrollen), 2026-12-03 (#206 I0049, Kopfzeile; `BoardHandy.html` als Auftragsvorlage)
- [A00030 Board-Sicht](../Architektur/A00030-board-sicht-der-oberflaeche.md), [A00126 Handy-Sicht](../Architektur/A00126-handy-sicht-der-board-sicht.md), [A00057 Karte ziehen](../Architektur/A00057-karte-ziehen.md), [A00123 Menü-Baustein](../Architektur/A00123-menue-baustein.md), [A00124 Spaltenkopf-Menü](../Architektur/A00124-spaltenkopf-menue.md)
- Beleg im Code: `Source/KanbanE.Web/wwwroot/board-sicht.css` (`.bahnen`, `.bahn`, `.karten`), `karte-ziehen.js` (`fasseAn`, `scrolleAmRand`, `scrolleSpalteAmRand`), `kd-base.css` (Zielgröße), `kd-tokens.css:141`, `menue.css`, `anmeldung.css`, `board-anlegen.css`, `index.html` (`.kz`), `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/KopfzeileSchmalImBrowserTests.cs`
- Wireframe `Dokumentation/Auftrag/Wireframes/BoardHandy.html`; WCAG 2.2 SC 2.5.7 (Dragging Movements), 2.5.8 (Target Size Minimum)
