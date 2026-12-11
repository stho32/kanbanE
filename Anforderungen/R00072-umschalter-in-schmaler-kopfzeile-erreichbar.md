---
id: R00072
status: Neu
datum: 2026-12-03
ursprung: Bug-Report
ursprungslauf: R00040
---

# R00072: Behebung von „Kopfzeile bei 320 px verdeckt den Board-Umschalter“

## Beschreibung

Auf einem Fenster von 320 px Breite verdeckt der rechte Teil der Kopfzeile (Kontoknopf mit Anmeldename, Eintrag „Rechte“, Knopf „Info“) den Board-Umschalter, sobald die Board-Sicht geladen ist und „Rechte“ erscheint. Für den [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md) auf „Entwicklung“ misst die Probe aus Karte #206: Umschalter 80–104 px, Bereich des Kontos 87–320 px; ein Tippen oder Klicken auf den Umschalter trifft das Konto, das Popover „Boards“ öffnet nicht. Für `mi` passt die Zeile gerade noch (Umschalter 80–144 px, Konto ab 144 px); ein längerer [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md) (bis 64 Zeichen zulässig) verdeckt ihn ebenso.

Reproduktion: Superadmin meldet sich an, legt „Entwicklung“ an, Fenster 320 × 800 px, warten bis „Rechte“ in der Kopfzeile steht, Umschalter antippen. Erwartet: „Boards“ öffnet sich. Tatsächlich: nichts öffnet sich; Playwright meldet „`<div id="konto">` intercepts pointer events“.

Aufgefallen als Wackler im Browser-Test `BoardAnlegenImBrowserTests.Wenn_das_Popover_waehrend_der_Anfrage_verlassen_wird…`, Fälle `(…, Kontoknopf, superadmin)`: grün nur, wenn der Test schneller klickt, als die Board-Sicht lädt.

Zahlt ein auf: [Vision](R00000-vision.md) — Punkt 7 „vollständig per Tastatur, barrierefrei, hell und dunkel, auf Desktop, Tablet und Handy“.

### Domänenbezug

[Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md), [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)

## User Stories

### US-1
**Der Superadmin wechselt auf dem Handy das Board**

Als Superadmin auf dem Handy möchte ich den Board-Umschalter antippen können, auch wenn die Kopfzeile „Rechte“, „Info“ und meinen Anmeldenamen zeigt, damit ich ohne Querformat oder Desktop zu einem anderen Board komme oder eines anlege.

**Szenario: Umschalter bei 320 px mit voller Kopfzeile**
- **Gegeben** der Superadmin ist auf dem Board „Entwicklung“, die Kopfzeile zeigt „Rechte“ und „Info“, das Fenster ist 320 px breit
- **Wenn** er den Board-Umschalter antippt
- **Dann** öffnet sich „Boards“ mit dem Suchfeld im Fokus
- **Und** „Rechte“, „Info“ und der Kontoknopf bleiben jeder für sich antippbar

**Szenario: Langer Anmeldename**
- **Gegeben** der Benutzer `a234567890123456789012345678901234567890123456789012345678901234` (64 Zeichen) ist Administrator von „Entwicklung“ und sieht es bei 320 px
- **Wenn** er den Board-Umschalter antippt
- **Dann** öffnet sich „Boards“, und der Kontoknopf trägt weiter den vollen Anmeldenamen als zugänglichen Namen

## Ursachenanalyse

### Root Cause
- `Source/KanbanE.Web/wwwroot/board-anlegen.css:25` — bei schmaler Breite `.board-wahl{flex:1;max-width:none}` mit `min-width:0` (Zeile 2): der Umschalter darf auf 24 px schrumpfen.
- `Source/KanbanE.Web/wwwroot/anmeldung.css:2` — `.kz .rechts` (Kontobereich) schrumpft nicht unter seinen Inhalt; der Kontoknopf zeigt den vollen Anmeldenamen ohne Kürzung (`anmeldung.css:3`), dazu `.rechte-eintrag` (`board-rechte.css:1`) und `.info-knopf{order:-1}` (`info-bereich.css:9`).
- `.kz` (`einrichtung.css:6`) hat feste Höhe ohne Umbruch und ohne Verdichtung: ist der Inhalt breiter als 320 px, überlagern sich Umschalter und Kontobereich.
- Entstanden, als „Rechte“ in die Kopfzeile kam (I0087, Commit 430e52b, 2026-12-02) neben „Info“ (I0176); bis dahin passte der Superadmin knapp.
- Ausgeschlossen: Skript-Fehler im Umschalter (der Klick vor dem Laden der Board-Sicht öffnet „Boards“ in den Probeläufen), Rennen im Programm (die Überdeckung bleibt stabil, solange „Rechte“ sichtbar ist).

### Betroffene Komponenten
- Kopfzeile `.kz` in `index.html` mit Board-Umschalter (I0049), Eintrag „Rechte“ (I0087), Knopf „Info“ (I0176), Kontoknopf (I0014)
- CSS: `board-anlegen.css`, `anmeldung.css`, `board-rechte.css`, `info-bereich.css`

## Lösungsvorschlag

### Langfristige Lösung
Option A (Empfehlung, Wahl beim product-owner): Bei schmaler Breite verdichtet sich der Kontobereich — der Kontoknopf zeigt nur sein Symbol (der Anmeldename bleibt zugänglicher Name und steht im geöffneten Kontomenü), bei breitem Fenster wird ein langer Anmeldename mit Auslassungszeichen gekürzt; der Board-Umschalter behält eine Mindestbreite in Zielgröße und kürzt seinen Titel. Nach Material 3 („Top app bar“, kompakte Breite: Aktionen verdichten statt überlagern) und im Rahmen des Wireframes `BoardHandy.html`, das in der Kopfzeile nur Symbolknöpfe zeigt.

### Alternative Ansätze
- Option B: „Rechte“, „Info“ und Konto bei schmaler Breite in ein Menü „≡“ falten wie `BoardHandy.html` — näher am Wireframe, aber ein neuer Bedienweg mit eigener Tastatur- und Fokusführung für „Rechte“ und „Info“; größer, als der Fehler verlangt.
- Option C: Kopfzeile bricht bei Platzmangel in eine zweite Zeile um — einfach, verschiebt aber die Board-Sicht nach unten und ändert die feste Kopfhöhe, an der andere Ansichten hängen.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
Browser-Test (Darstellung ist Browser-Eigenes, keine Interactor-Logik): `Wenn_die_Kopfzeile_320_px_breit_ist_dann_trifft_jedes_Bedienelement_sich_selbst` mit Abtastung Breite {320, 360} × Rolle {`mi`, Superadmin, 64-Zeichen-Anmeldename}; Gegeben wartet auf die geladene Board-Sicht mit sichtbarem „Rechte“ (nicht auf Zeit); für jedes sichtbare Element aus {Board-Umschalter, „Rechte“, „Info“, Kontoknopf} trifft `elementFromPoint` am Mittelpunkt das Element selbst, `scrollWidth` = `clientWidth`, und ein Klick auf den Umschalter öffnet „Boards“. Heute rot für Superadmin bei 320 px.

### Code-Extraktion für isoliertes Testing
Entfällt — reine Darstellung.

### Regressionstests
- `BoardAnlegenImBrowserTests.Wenn_das_Popover_waehrend_der_Anfrage_verlassen_wird…` 10 Läufe hintereinander grün (mit B0754).
- `Wenn_die_vergebene_Adresse_40_Zeichen_hat_dann_passt_sie_bei_320_px_ins_Fenster` und die Kontoknopf-Fälle von R00013 (Board wechseln) bleiben grün.

## Akzeptanzkriterien
- [x] Der Reproduktionstest ist ohne Fix rot und mit Fix grün — Beleg: `KopfzeileSchmalImBrowserTests` am Stand ohne CSS rot (18 von 36 Fällen, darunter Superadmin 320 px und 64-Zeichen-Name 320/360 px), mit Fix 36/36 grün (B0755)
- [x] Gegeben der Superadmin auf „Entwicklung“ mit „Rechte“ und „Info“ bei 320 px, wenn er den Board-Umschalter antippt, dann öffnet sich „Boards“ (Browser-E2E, Darstellung) — Beleg: `…trifft_jedes_Bedienelement_sich_selbst_und_der_Umschalter_oeffnet_Boards(320, Superadmin, fein|grob)`
- [x] Gegeben ein Administrator von „Entwicklung“ mit 64 Zeichen Anmeldename bei 320 px, wenn er den Board-Umschalter antippt, dann öffnet sich „Boards“, und der Kontoknopf nennt den vollen Anmeldenamen als zugänglichen Namen (Browser-E2E) — Beleg: `(320, LangerAnmeldename, …)` und `Wenn_das_Kontomenue_offen_ist_dann_steht_der_Anmeldename_als_erste_Zeile_und_der_Kontoknopf_nennt_ihn(…, LangerAnmeldename, …)`
- [x] Gegeben 320 und 360 px, `mi`, Superadmin und der 64-Zeichen-Benutzer, dann überdeckt kein Bedienelement der Kopfzeile ein anderes (Abtastung aller 6 Kombinationen, je Element Mittelpunkt trifft sich selbst), und die Seite scrollt nicht quer (Browser-E2E) — Beleg: Abtastung 320/360/601 px × 3 Rollen × fein/grob = 18 Fälle, je Element Mittelpunkt und Zielbreite, `scrollWidth` = `clientWidth`
- [x] Der ursprüngliche Fehler tritt im Szenario von US-1 nicht mehr auf — Beleg: `BoardAnlegenImBrowserTests` 10 Läufe in Folge grün (`--worker 1`, je 52/52), darin die 5 Fälle `(…, Kontoknopf, superadmin)` des Wacklers
- [x] Keine neuen Fehler: alle Tests aller Ebenen grün — Beleg: schlankes Worktree-Gate grün, siehe Bericht des Laufs 206-entwickler-1

## Implementierungshinweise
- Nur CSS und gegebenenfalls ein `title`/`aria-label` am Kontoknopf; keine Logik in `board-anlegen.js`.
- Der Test-Treiber hat mit `TrifftMittelpunktAsync` (Boardumschalter.cs) schon den Baustein der Abtastung.
- WBS: B0755 unter I0049 (Braucht B0754, das den Fall deterministisch macht).

## Offene Fragen
- Gestaltung der schmalen Kopfzeile (Option A, B oder C) — an den product-owner; bis zur Antwort gilt Option A.

## Warum löst diese Anforderung das Problem? (Pflicht)
Der Kontobereich ist bei 320 px breiter als der Platz neben dem Umschalter → er legt sich über den Umschalter → Tippen trifft das Konto statt den Umschalter. Verdichtet sich der Kontobereich (nur Symbol, Name gekürzt) und behält der Umschalter eine Mindestbreite, ist die Summe der Mindestbreiten kleiner als 320 px → keine Überdeckung → der Umschalter ist für jede Rolle und jeden zulässigen Anmeldenamen antippbar. Die Abtastung über Breite × Rolle × Namenslänge hält das für jede künftige Ergänzung der Kopfzeile fest.

## Notizen
- Priorität: Hoch — der Superadmin kann auf dem Handy kein Board wechseln oder anlegen; außerdem macht der Fehler einen Gate-Test wackelig (Karte #206).
- Betroffene Nutzer/Systeme: Superadmin und jeder Benutzer mit langem Anmeldenamen bei schmalem Fenster.
- Workaround: Querformat oder breiteres Fenster (Tastaturweg ungeprüft).

## Ergänzung 2026-12-11 (PO, #73)

Anlass: Karte #73 (I0073 Board auf dem Handy, R00116, ADR-0077) bringt „Einrichten“ in dieselbe Kopfzeile; beim Administrator treffen „Einrichten“, „Rechte“, „Info“ und der Kontoknopf erst jetzt zusammen (gerechnet ≈ 366 px bei 360 px, nicht gemessen). Die Anforderung oben bleibt unverändert stehen; folgende Lesart gilt ab diesem Datum und ersetzt sie, wo sie abweicht (Protokoll: `AI-Team/po-entscheidungen.md`, Zeile „#73 I0073 (4)“ vom 2026-12-11; weicht von Zeile #206 vom 2026-12-03 ab, die sonst weiter gilt):

- **Szenario „Umschalter bei 320 px mit voller Kopfzeile“** (US-1) gilt unter 600 px in der Lesart des Rückfalls: „volle Kopfzeile“ heißt alle Einträge, die der Rolle zustehen, gleich ob im Kopf oder im Kontomenü. Misst B1165 (R00116, 320 und 360 px, Administrator und Superadmin, 64-Zeichen-Name) nach dem Verdichten noch einen Überlauf, stehen „Einrichten“ und „Rechte“ unter 600 px mit unverändertem Wortlaut als Einträge im Kontomenü; „Info“ und der Kontoknopf bleiben im Kopf. Misst B1165 keinen Überlauf, bleibt alles in der Kopfzeile wie oben.
- **„„Rechte“, „Info“ und der Kontoknopf bleiben jeder für sich antippbar“** heißt im Rückfall: „Info“ und der Kontoknopf im Kopf, „Rechte“ (und „Einrichten“) im geöffneten Kontomenü, je ≥ 44 × 44 px, Mittelpunkt trifft das Ziel selbst.
- Ab 600 px gilt alles unverändert wie oben; die abgehakten Kriterien bleiben gültig, den Rückfall weist R00116 nach (Kriterium zum gemessenen Zweig unter „Kopfzeile (F0073)“).
