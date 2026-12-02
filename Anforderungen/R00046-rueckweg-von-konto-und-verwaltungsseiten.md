---
id: R00046
status: Neu
datum: 2026-12-02
---

# R00046: Rückweg von Konto- und Verwaltungsseiten — zurück zum Board und zu den Einstellungen der Instanz

## Beschreibung

Wer über das Kontomenü eine Konto- oder Verwaltungsseite öffnet („Passwort ändern“, „Personen“, „Eigene API-Keys“, jeden Bereich der Einstellungen der Instanz), findet dort einen sichtbaren Rückweg „Zurück zum Board“. Er führt auf das zuletzt benutzte Board, gibt es keines, auf den Hinweis „Noch kein Board“. Der Superadmin erreicht von den drei Konto-Seiten aus zusätzlich die Einstellungen der Instanz. Der Rückweg ist auf jeder dieser Seiten gleich benannt, steht an derselben Stelle, ist per Tastatur bedienbar und auch auf einem Telefon mit 360 px Breite sichtbar.

Diese Anforderung deckt die Befundkarte #198 ab (Betreiber 2026-12-02, Demo: „Auf der Seite Eigene API-Keys fehlt ein Weg zurück zum Board und/oder zurück zu den Instanz-Einstellungen.“). Sie enthält **keine Server-Änderung und keine Migration**: das Ziel löst die Startadresse über das zuletzt benutzte Board schon heute auf (R00007). Die Hauptnavigation („Board“, „Berichte“, „Portfolio“, „Mehr“) und das Menü „Mehr“ bleiben I0161.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei, auf Desktop, Tablet und Handy), Leitplanke 3 (Gestaltung vor dem Bau freigegeben).

### Domänenbezug
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md) und [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). `mi` („Mira Imhof“) hat `bearbeiten` auf „Entwicklung“ (Adresse `entwicklung`) und auf „Personal“ (`personal`); `jb` („Jonas Bauer“) hat auf keinem Board ein Recht. „Zuletzt angesehen“ heißt: das Board wurde in der Oberfläche geöffnet (das merkt das zuletzt benutzte Board).

### US-1

**Von einer Konto- oder Verwaltungsseite zurück zum Board**

Als Mitarbeiterin `mi`, die zwischendurch einen API-Key anlegt oder ihr Passwort ändert, möchte ich von dort mit einem Schritt zurück zu meinem Board, damit ich nicht über die Adresszeile oder den Board-Umschalter suchen muss, wo ich herkam.

**Szenario: Von „Eigene API-Keys“ zurück — Klick und Tastatur** (Abnahme-Probe der Karte #198)
- **Gegeben** `mi` hat zuletzt das Board „Entwicklung“ angesehen
- **Wenn** sie über das Kontomenü „Eigene API-Keys“ öffnet und „Zurück zum Board“ wählt
- **Dann** zeigt kanbanE das Board „Entwicklung“, der Umschalter nennt „Entwicklung“, und der Fokus liegt auf dem Board
- **Und** per Tastatur (vom Seitentitel mit Umschalt+Tab bzw. aus der Kopfzeile mit Tab zum Rückweg, Enter) ist das Ergebnis dasselbe, der Fokus ist dabei sichtbar markiert; Browser-Zurück zeigt wieder „Eigene API-Keys“

**Szenario: Jede Konto- und Verwaltungsseite**
- **Gegeben** `sa` hat zuletzt „Entwicklung“ angesehen
- **Wenn** er nacheinander jede Seite öffnet, die das Kontomenü und die Navigation „Instanz“ anbieten (heute: Passwort ändern, Personen, Eigene API-Keys, Benutzer, Ablageordner, Klassen-Vorgabe, Signale, Anwendungen), und dort jeweils „Zurück zum Board“ wählt
- **Dann** trägt jede Seite genau einen Rückweg mit diesem Namen an derselben Stelle, und jeder führt auf „Entwicklung“; auf „Passwort ändern“ auch nach dem Erfolg, ohne zusätzlichen Knopf „Zur Startseite“

**Szenario: Auf dem Telefon**
- **Gegeben** ein Browser mit 360 px Breite und Touch-Bedienung, `mi` hat zuletzt „Entwicklung“ angesehen
- **Wenn** sie „Personen“ öffnet
- **Dann** ist „Zurück zum Board“ ohne waagrechtes Scrollen sichtbar, mindestens 48 px hoch, und führt auf „Entwicklung“
- **Und** dasselbe gilt in den Einstellungen der Instanz für `sa`, wo die Hauptnavigation bei dieser Breite ausgeblendet ist

### US-2

**Als Superadmin zurück zu den Einstellungen der Instanz**

Als Superadmin `sa`, der aus den Einstellungen der Instanz kurz in „Eigene API-Keys“ wechselt, möchte ich von dort direkt zurück zu den Einstellungen der Instanz, damit ich nicht erst das Kontomenü öffnen muss.

**Szenario: Von „Eigene API-Keys“ zu den Einstellungen**
- **Gegeben** `sa` ist auf „Eigene API-Keys“
- **Wenn** er „Einstellungen der Instanz“ neben dem Rückweg wählt
- **Dann** zeigt kanbanE die Einstellungen der Instanz im Bereich „Signale“ (dasselbe Ziel wie der Eintrag im Kontomenü)
- **Und** von „Passwort ändern“ und „Personen“ aus ebenso

**Szenario: Ohne Instanzrecht kein Weg**
- **Gegeben** `mi` hat kein Instanzrecht
- **Wenn** sie „Passwort ändern“, „Personen“ und „Eigene API-Keys“ öffnet
- **Dann** steht dort nur „Zurück zum Board“, kein Weg zu den Einstellungen der Instanz

### US-3

**Ohne zuletzt benutztes Board**

Als Kollege `jb`, der noch kein Board sehen darf, möchte ich auch über den Rückweg eine verständliche Seite erreichen, damit ich nicht vor einer Fehlermeldung stehe.

**Szenario: Noch kein Board**
- **Gegeben** `jb` hat auf keinem Board ein Recht
- **Wenn** er „Passwort ändern“ öffnet und „Zurück zum Board“ wählt
- **Dann** steht „Noch kein Board“ mit dem Hinweis auf den Board-Umschalter, keine Fehlermeldung

**Szenario: Das zuletzt benutzte Board ist nicht mehr sichtbar**
- **Gegeben** `mi` hat erst „Entwicklung“, danach „Personal“ angesehen, und ihr Recht auf „Personal“ wird entzogen
- **Wenn** sie auf „Eigene API-Keys“ „Zurück zum Board“ wählt
- **Dann** zeigt kanbanE „Entwicklung“

## Funktionale Anforderungen

- Jede Konto- und Verwaltungsseite, die das Kontomenü oder die Navigation „Instanz“ anbietet, trägt genau einen Rückweg „Zurück zum Board“; er führt auf die Startadresse (`#/`), die das zuletzt benutzte Board öffnet oder „Noch kein Board“ zeigt.
- Der Rückweg steht auf allen diesen Seiten an derselben Stelle zwischen Kopfzeile und Seiteninhalt, in jeder Breite ab 320 px sichtbar, in der Tab-Folge nach der Kopfzeile und vor dem Seiteninhalt.
- Board, Rechte eines Boards, Anmeldung, Einrichtung und Passwortpflicht zeigen keinen Rückweg (dort ist man schon am Board oder noch nicht angemeldet).
- Auf „Passwort ändern“, „Personen“ und „Eigene API-Keys“ steht neben dem Rückweg für Benutzer mit Instanzrecht „Einstellungen der Instanz“ mit demselben Ziel wie der Eintrag im Kontomenü; ohne Instanzrecht fehlt er. Der Rückweg trägt sichtbar einen Pfeil (← Zurück zum Board; der Pfeil ist für Hilfstechnik verborgen); der zugängliche Name lautet „Zurück zum Board“. „Einstellungen der Instanz“ steht rechts neben dem Rückweg. In den Bereichen der Einstellungen bleibt die Navigation „Instanz“ der Weg zwischen den Bereichen; dort trägt die Leiste nur „Zurück zum Board“.
- Auf „Passwort ändern“ entfällt nach erfolgreicher Änderung der Knopf „Zur Startseite“; der Rückweg ist der einzige Weg zum Board.
- Nach dem Rückweg liegt der Fokus auf dem Board, bei Bedienung per Tastatur sichtbar markiert; Browser-Zurück führt auf die verlassene Seite.
- Ein Einmalwert der verlassenen Seite (Klartext eines gerade angelegten Keys, Eingaben im Passwortformular) erscheint nach Browser-Zurück nicht wieder.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: Zielgröße 24 px, bei `pointer:coarse` 48 px; Kontrast 4,5:1 hell und dunkel; zugänglicher Name des Rückwegs gleich dem sichtbaren Text.
- Keine zusätzliche Anfrage an den Server beim Öffnen einer Konto- oder Verwaltungsseite (der Rückweg nennt kein Board beim Namen).

## Akzeptanzkriterien

### Rückweg zum Board
- [ ] Gegeben `mi` hat zuletzt „Entwicklung“ angesehen, wenn sie über das Kontomenü „Eigene API-Keys“ öffnet und per Klick oder per Tastatur „Zurück zum Board“ wählt, dann zeigt kanbanE „Entwicklung“ mit dem Fokus auf dem Board (per Tastatur sichtbar markiert); ebenso von „Personen“ und „Passwort ändern“.
- [ ] Gegeben `sa` hat zuletzt „Entwicklung“ angesehen, wenn er jede Seite öffnet, die Kontomenü und Navigation „Instanz“ anbieten (heute 8: 3 Konto-Seiten + 5 Bereiche der Einstellungen), dann trägt jede genau einen Rückweg „Zurück zum Board“ an derselben Stelle, der auf „Entwicklung“ führt (8 von 8; abgetastet über die Menge, nicht über Beispiele).
- [ ] Gegeben `mi` hat ihr Passwort erfolgreich geändert, wenn die Erfolgsmeldung steht, dann gibt es genau einen Link zum Board („Zurück zum Board“) und keinen „Zur Startseite“.
- [ ] Gegeben ein Telefon mit 360 px Breite, wenn `mi` „Personen“ und `sa` „Signale“ öffnet, dann ist „Zurück zum Board“ ohne waagrechtes Scrollen sichtbar, mindestens 48 px hoch, und führt auf das zuletzt benutzte Board.

### Einstellungen der Instanz
- [ ] Gegeben `sa` auf „Passwort ändern“, „Personen“ oder „Eigene API-Keys“, wenn er „Einstellungen der Instanz“ wählt, dann zeigen sich die Einstellungen der Instanz (Bereich „Signale“); `mi` ohne Instanzrecht findet diesen Weg auf keiner der drei Seiten.

### Grenzen
- [ ] Gegeben `jb` ohne Recht auf ein Board, wenn er auf „Passwort ändern“ „Zurück zum Board“ wählt, dann steht „Noch kein Board“ mit Hinweis auf den Board-Umschalter und keine Fehlermeldung; gegeben `mi` hat zuletzt „Personal“ angesehen und ihr Recht darauf ist entzogen, dann führt der Rückweg auf „Entwicklung“.
- [ ] Gegeben das Board „Entwicklung“, die Anmeldung, die Einrichtung und die Rechte von „Entwicklung“, wenn sie angezeigt werden, dann trägt keine dieser Seiten einen Rückweg „Zurück zum Board“.

## Betroffene Verzeichnisstruktur

Oberfläche in `Source/KanbanE.Web/wwwroot/` (`index.html`, `anmeldung.js` für Route und Fokus, `signale.js` für das Instanzrecht, eine CSS-Datei für den Rückweg); Akzeptanztests in `Source/KanbanE.AcceptanceTests/` (Testfälle in der Fachsprache, Treiber Browser), keine Änderung in `KanbanE.BL` und keine Migration.

## Technische Überlegungen

### Ablauf
1. **Seite öffnen** (bestehend: `zeigeKontoroute` in `anmeldung.js`)
   - 1.1 Route bestimmen (`aktuelleKontoroute`)
   - 1.2 Rückweg sichtbar, wenn die Route eine Konto- oder Verwaltungsseite ist; sonst verborgen
   - 1.3 „Einstellungen der Instanz“ im Rückweg sichtbar, wenn Konto-Seite und Instanzrecht (Quelle: `setzePflegerecht`, wie `signale-kontoeintrag`)
2. **Rückweg wählen** (Link `#/`)
   - 2.1 die verlassene Seite wird verworfen (bestehend: `verwirf` je Seite, Einmalwerte eingeschlossen)
   - 2.2 Startadresse öffnet das zuletzt benutzte Board (bestehend: `oeffneZuletztBenutztes` in `board-sicht.js`, ersetzt `#/` durch `#/board/<slug>`) oder zeigt „Noch kein Board“
   - 2.3 Fokus auf die Board-Fläche, weil der Fokus mit der verlassenen Seite verschwand (`fokusIstVerloren` um den Rückweg und die Seiten Keys und Personen ergänzt)

### Grobentwurf (Vorplanung — die Bubbles entscheidet der Entwickler)

**Wichtige Einstiegsstellen:** `index.html` (ein Element „Rückweg“ zwischen `</header>` und dem Seiteninhalt), `anmeldung.js` `zeigeKontoroute` (Sichtbarkeit je Route) und Fokusregel, `signale.js` `setzePflegerecht` (Instanz-Eintrag).

Bubbles aus der WBS (I0197), als Datenfluss:
- B0526 Testfall „Zurück von Eigene API-Keys“: Testsprache → Testfall gegen das echte Programm (Abnahme-Probe der Karte)
- B0527 Abtasttest „Rückweg auf jeder Konto- und Verwaltungsseite“: Links aus Kontomenü und Navigation „Instanz“ → je Seite Befund (fehlt, doppelt, zu klein, falsches Ziel)
- B0528 Rückweg-Leiste: `index.html` + CSS → ein Rückweg-Element für alle Seiten
- B0529 Sichtbarkeit je Route: Route + Instanzrecht → Sichtbarkeit von Rückweg und Instanz-Eintrag
- B0530 Fokus nach dem Rückweg: verlassene Seite → Fokusziel Board-Fläche
- B0531 Testfall „Superadmin erreicht die Einstellungen der Instanz“: Testsprache → Testfall je Rolle
- B0532 Testfall „Kein zuletzt benutztes Board“: Testsprache → Leerfall und Nachrücken

Artboards: `Dokumentation/Wireframes/D0005.dc.html` (Eigene API-Keys), `D0015.dc.html` (Personen), `D0003.dc.html` (Passwort ändern), `D0004.dc.html` (Einstellungen der Instanz) — je ein additiver Abschnitt „Rückweg“ des gestalter, hell, dunkel, 1120 und 360 px; die vorhandenen Zustände bleiben unverändert. Gebaut wird nach der Freigabe durch den product-owner.

### Änderungen an bestehenden Klassen
- Der Bestandsknopf „Zur Startseite“ im Erfolgszustand von „Passwort ändern“ (`Source/KanbanE.Web/wwwroot`) entfällt ersatzlos; nach dem Erfolg bleibt der Fokus wie bisher auf der Seitenüberschrift. Die vier älteren Zeichnungen `passwort-geaendert-*` in D0003 (mit dem Knopf) und die Randnotiz „„Zur Startseite“ führt zu `#/`“ sind überholt und werden nicht gebaut; maßgeblich ist der Abschnitt `#rueckweg` von D0003.
- Der Rückweg zeigt vor dem Namen einen Pfeil `←` mit `aria-hidden`, der zugängliche Name bleibt „Zurück zum Board“.
- `anmeldung.js`: `zeigeKontoroute` blendet den Rückweg je Route ein und aus; die Fokusregel nach dem Wechsel aufs Board gilt für jede verlassene Konto- und Verwaltungsseite, nicht nur für Passwort und Instanz.
- `signale.js`: `setzePflegerecht` steuert zusätzlich den Instanz-Eintrag im Rückweg.

## Tests

Nach der Projektregel „Interactor je Interaction, E2E nur für den Hot Path“: diese Interaction hat **keinen Interactor**, weil sie keine Fachlogik trägt — das Ziel löst die Startadresse über das zuletzt benutzte Board auf, die mit R00007 schon über API und Interactor geprüft ist. Alle sechs Kriterien sind Browser-Eigenes (Sichtbarkeit, Stelle, Tastatur, Fokus, Breite) und laufen darum als Browser-Akzeptanztests.

**Unit:** keine Kandidaten (keine pure Logik; die Sichtbarkeitsregel ist eine Zuordnung Route → sichtbar, geprüft über die Abtastung).
**Integration:** keine neue.
**E2E (Browser):** US-1 bis US-3 je Szenario; Abtastung über die Menge der Seiten aus Kontomenü und Navigation „Instanz“ bei 1280 und 360 px, mit Mutant „Rückweg auf einer Seite verborgen“ und „Instanz-Eintrag für alle sichtbar“; Fokus mit `:focus-visible` und `elementFromPoint` am Mittelpunkt (Prüfliste Oberfläche „Fokus“, „Kopf und Navigation“).

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (R00007, gruen — Startadresse und zuletzt benutztes Board), I0016 Eigenes Passwort ändern (gruen), I0028 API-Key anlegen (R00034, gruen), I0022 Signale der Instanz pflegen (R00030, gruen — Rahmen und Instanzrecht); Personen (I0190, R00038) und Ablageordner (I0194, R00041) stehen auf main und bekommen den Rückweg mit.
- Blockiert: keine. Neue Konto- und Verwaltungsseiten (z. B. „Transkripte erfassen“, „Nummernkreise“) tragen den Rückweg von selbst, sobald sie im Kontomenü oder in der Navigation „Instanz“ verlinkt sind — die Abtastung wird für sie rot, bis er da ist.

## Offene Fragen

- keine an den Auftraggeber. Wortlaut „Zurück zum Board“ und „Einstellungen der Instanz“ sowie Stelle und Aussehen gibt der product-owner mit dem Artboard frei.

## Manuelle Vorbereitungstätigkeiten
- gestalter zeichnet den Rückweg in D0003, D0004, D0005, D0015; product-owner gibt frei.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Befund des Betreibers in der Demo: auf „Eigene API-Keys“ gab es keinen Weg zurück; der Board-Umschalter nennt dort „Kein Board“, und die Hauptnavigation mit „Board“ fehlt auf den Konto-Seiten ganz und ist in den Einstellungen der Instanz unter 600 px ausgeblendet. Wenn jede über das Kontomenü erreichbare Seite denselben sichtbaren Rückweg an derselben Stelle trägt, dann findet der Benutzer ihn auf jeder Seite am selben Ort, was den Schritt zurück an die Arbeit zu einem Klick oder einem Enter macht — auf dem Desktop wie auf dem Telefon. Der Hebel ist der Rückweg auf der Seite selbst und nicht die Hauptnavigation, weil die Hauptnavigation mit „Mehr“ und den Seitenkürzeln als Ganzes zu I0161 gehört (PO #189) und auf dem Telefon keinen Platz hat. Das Ziel braucht keine neue Logik, weil die Startadresse das zuletzt benutzte Board schon heute je Benutzer und über Geräte hinweg kennt.

## Missing-Docs

- Keine Regel im Projekt, welche Seite als „Konto- oder Verwaltungsseite“ gilt; diese Anforderung definiert sie über die Links des Kontomenüs und der Navigation „Instanz“.

## Notizen

### Entscheidung zum Fokus nach Mausklick (Befund #187)
Browser zeigen `:focus-visible` nach Mausklick bewusst nicht; WCAG 2.4.7 verlangt den sichtbaren Fokus für die Tastaturbedienung. Darum liegt der Fokus nach dem Klick auf dem Board, sichtbar markiert ist er bei Bedienung per Tastatur. Das Programm bleibt, die Story ist präzisiert (PO 2026-12-02, `AI-Team/po-entscheidungen.md`; wie Entscheidung #20).

### Verworfene Alternativen
- **Knopf „Zur Startseite“ im Passwort-Erfolg umbenennen statt entfernen**: ergäbe zwei gleich benannte Links zum Board auf einer Seite; der Rückweg der Leiste ist schon da (PO 2026-12-02).
- **Hauptnavigation („Board“) auf allen Konto-Seiten einblenden**: deckt das Telefon nicht ab (dort ausgeblendet), und „Board“ als Navigationspunkt liest sich nicht als Rückweg; die Hauptnavigation gehört I0161.
- **Rückweg nennt das Board beim Namen („Zurück zu Entwicklung“)**: braucht auf jeder Konto-Seite eine Anfrage nach dem zuletzt benutzten Board und kann veralten; der feste Name „Zurück zum Board“ führt auf dasselbe Ziel.
- **Je Seite ein eigener Rückweg im Seitenkopf**: acht Kopien von Name, Ziel und Stelle; ein Element mit Sichtbarkeit je Route hält sie gleich.

### Außerhalb des Umfangs
- Die Seite „Rechte“ eines Boards (nicht über das Kontomenü erreichbar, Navigation „Einrichten“ des Boards).
- Die Meldungsseiten „Nur der Superadmin darf …“ (nur über die Adresse erreichbar, tragen schon „Zur Startseite“).
- Seitenkürzel für den Rückweg (gehören zu I0161).
