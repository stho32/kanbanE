---
id: R00065
status: Erledigt
datum: 2026-12-03
---

# R00065: Esc im Aufgabenfenster ohne Fokus in einem Abschnitt

## Beschreibung

Drückt jemand im Aufgabenfenster Esc, während der Fokus in keinem Abschnitt liegt (etwa auf „Aufgabenfenster schließen“, auf dem Knopf des Kopfmenüs, auf dem Reiter der Ansicht oder nach einem Klick auf eine Fläche ohne Bedienelement), dann wirkt Esc wie ✕: ein geänderter Entwurf (Beschreibung, Titel, Labels, Fälligkeitstext, Verweis der Herkunft) hält das Fenster mit der Rückfrage „Entwurf verwerfen?“ auf, und ohne geänderten Entwurf schließt das Fenster. Heute verwirft Esc an diesen Stellen einen Entwurf der Beschreibung oder der Felder still, und der getippte Text ist ohne Rückfrage verloren. Liegt der Fokus in einem Abschnitt, bleibt alles wie mit #108 gebaut: Esc gehört dem Abschnitt mit dem Fokus.

Diese Anforderung deckt die Befundkarte #214 ab (Herkunft: Code-Nachprüfung #108, `108-code-reviewer-2`, Härtung 1, Probe P5). Sie enthält **keine Server-Änderung, keine Migration und keine neue Gestaltung**: die Rückfrage gibt es schon (R00043 K11, Artboard D0011).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)

„Entwurf“, „Abschnitt“ und „Herkunft“ haben keinen Glossareintrag; sie werden wie in R00043, R00045 und R00047 gebraucht.

## User Stories

„Eingerichtete Instanz“ wie in R00047: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“, im Register `kd` „kanbanD“. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ mit der Beschreibung „## Plan“ und ohne Herkunft; das Fenster zeigt die Ansicht „Inhalt“. „Abschnitt“ heißt: Beschreibung, Felder (samt Titel im Kopf) oder Herkunft. „Geänderter Entwurf“ heißt: Text, der vom gespeicherten abweicht und gerade nicht gesendet wird.

### US-1

**Esc an einer Stelle außerhalb der Abschnitte verwirft nichts still**

Als Mitarbeiterin `mi`, die die Beschreibung von `entwicklung#1` umschreibt und dann per Tab zu „Aufgabenfenster schließen“ geht, möchte ich, dass Esc dort genauso nachfragt wie ✕, damit mein Text nicht ohne Rückfrage verschwindet.

**Szenario: Beschreibungsentwurf, Fokus auf Schließen** (Abnahme-Probe P5 der Karte #214)
- **Gegeben** `mi` hat den Stift der Beschreibung gewählt und „Entwurf-X“ eingefügt
- **Wenn** `mi` den Fokus auf „Aufgabenfenster schließen“ setzt und Esc drückt
- **Dann** steht „Entwurf-X“ weiter im Feld, das Fenster ist offen und fragt „Entwurf verwerfen?“, der Fokus liegt sichtbar auf „Weiter bearbeiten“
- **Und** nichts wurde an den Server gesendet

**Szenario: Jeder Entwurf, jede Stelle**
- **Gegeben** `mi` hat einen geänderten Entwurf im Titel („Login reparieren!“), in den Labels („dringend“), im Fälligkeitstext („31.12.2026“, nicht bestätigt) oder im Verweis der Herkunft (`kd` und „I0007“, nicht hinzugefügt)
- **Wenn** der Fokus auf „Aufgabenfenster schließen“, auf dem Knopf des Kopfmenüs, auf dem Reiter „Inhalt“ oder nach einem Klick auf eine Fläche ohne Bedienelement auf dem Dokument liegt und `mi` Esc drückt
- **Dann** fragt der Abschnitt mit dem Entwurf „Entwurf verwerfen?“, und der Entwurf steht Zeichen für Zeichen

**Szenario: Zwei Entwürfe**
- **Gegeben** `mi` hat „Entwurf-X“ in der Beschreibung und „Login reparieren!“ im Titel
- **Wenn** `mi` mit dem Fokus auf „Aufgabenfenster schließen“ Esc drückt und in der Rückfrage zweimal „Entwurf verwerfen“ wählt
- **Dann** fragt das Fenster je Entwurf einmal, schließt erst nach der zweiten Wahl, und nichts wurde gesendet

### US-2

**Ohne Entwurf schließt Esc wie gewohnt**

Als Mitarbeiterin `mi`, die nur gelesen hat, möchte ich das Fenster von jeder Stelle mit Esc schließen, damit die Rückfrage nur kommt, wenn etwas verloren ginge.

**Szenario: Nichts geändert**
- **Gegeben** `mi` hat den Stift der Beschreibung gewählt, aber nichts geändert
- **Wenn** `mi` den Fokus auf „Aufgabenfenster schließen“ setzt und Esc drückt
- **Dann** schließt das Fenster ohne Rückfrage, wie mit ✕

**Szenario: Rückfrage steht schon**
- **Gegeben** die Rückfrage „Entwurf verwerfen?“ zum Entwurf „Entwurf-X“ steht, und `mi` geht per Tab zu „Aufgabenfenster schließen“
- **Wenn** `mi` Esc drückt
- **Dann** steht genau eine Rückfrage, der Fokus liegt sichtbar auf „Weiter bearbeiten“, und „Entwurf-X“ bleibt

## Funktionale Anforderungen

- Esc mit dem Fokus außerhalb jedes Abschnitts ist ein Schließwunsch wie ✕: ein geänderter Entwurf hält mit seiner Rückfrage auf, sonst schließt das Fenster (auch während eines Sendens, wie ✕ in R00043 K11).
- Ein offenes Kopfmenü schließt Esc weiterhin zuerst, ohne Schließwunsch (R00042).
- Liegt der Fokus in einem Abschnitt, entscheidet weiter dieser Abschnitt (R00043, R00045, R00047, Regel aus #108); in einer anderen Ansicht als Inhalt gilt R00048 K4 unverändert.
- „Fokus außerhalb jedes Abschnitts“ umfasst jedes per Tastatur erreichbare Element des Fensters außerhalb der Abschnitte und das Dokument selbst (nach einem Klick auf eine Fläche ohne Bedienelement).

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: Fokus nach der Rückfrage sichtbar auf „Weiter bearbeiten“ (Fokusregel PO #101: nie auf dem Dokument, per Tastatur sichtbar).
- Keine Anfrage an den Server durch Esc.

## Akzeptanzkriterien

### Kein stiller Verlust
- [x] **K1** Gegeben `mi` hat den Stift der Beschreibung von `entwicklung#1` gewählt und „Entwurf-X“ eingefügt, wenn sie den Fokus auf „Aufgabenfenster schließen“ setzt und Esc drückt, dann steht „Entwurf-X“ im Feld, das Fenster ist offen und fragt „Entwurf verwerfen?“ mit dem Fokus sichtbar auf „Weiter bearbeiten“, und keine Änderung ging an den Server (heute rot, geprobt in P5: der Editor ist weg, „## Plan“ steht).
- [x] **K2** Gegeben je ein geänderter Entwurf im Titel („Login reparieren!“), in den Labels („dringend“), im Fälligkeitstext („31.12.2026“) und im Verweis der Herkunft („I0007“ zu `kd`), wenn `mi` mit dem Fokus auf „Aufgabenfenster schließen“ Esc drückt, dann fragt der Abschnitt mit dem Entwurf „Entwurf verwerfen?“ und der Entwurf steht unverändert — 4 von 4 Fällen (heute nach Codelesung rot: Titel, Labels, Fälligkeitstext; grün: Herkunft, deren Esc schon auf den eigenen Fokus achtet).
- [x] **K3** Gegeben der Entwurf „Entwurf-X“ der Beschreibung, wenn Esc von jeder Stelle außerhalb der Abschnitte gedrückt wird — jedes per Tab erreichbare Element des Fensters, das in keinem Abschnitt liegt (heute 3: „Aufgabenfenster schließen“, Knopf des Kopfmenüs, gewählter Reiter, gelesen aus dem Fenster statt aus einer festen Liste), und das Dokument nach einem Klick auf eine Fläche ohne Bedienelement —, dann fragt das Fenster in jedem Fall „Entwurf verwerfen?“ und „Entwurf-X“ steht (heute nach Codelesung 4 von 4 rot); eine Stelle, die die Abtastung nicht erreicht, lässt sie fehlschlagen.
- [x] **K4** Gegeben „Entwurf-X“ in der Beschreibung und „Login reparieren!“ im Titel, wenn `mi` mit dem Fokus auf „Aufgabenfenster schließen“ Esc drückt und zweimal „Entwurf verwerfen“ wählt, dann erscheint die Rückfrage genau zweimal (je Entwurf einmal), das Fenster schließt erst nach der zweiten Wahl, und es ging keine Änderung an den Server (heute rot: der Beschreibungsentwurf verschwindet ohne Rückfrage, das Fenster bleibt offen).

### Esc bleibt Schließen
- [x] **K5** Gegeben die Rückfrage zu „Entwurf-X“ steht und `mi` geht per Tab zu „Aufgabenfenster schließen“, wenn sie Esc drückt, dann steht genau eine Rückfrage, der Fokus liegt sichtbar auf „Weiter bearbeiten“, und „Entwurf-X“ bleibt; „Weiter bearbeiten“ stellt Feld und Text her.
- [x] **K6** Gegeben `mi` hat den Stift der Beschreibung gewählt und nichts geändert (und ebenso: kein Entwurf offen), wenn sie mit dem Fokus auf „Aufgabenfenster schließen“ Esc drückt, dann schließt das Fenster ohne Rückfrage, wie mit ✕ (heute rot für den offenen, unveränderten Editor: Esc schließt nur den Editor; grün ohne Entwurf).

## Betroffene Verzeichnisstruktur

Oberfläche in `Source/KanbanE.Web/wwwroot/` (Rahmen `aufgabe-fenster.js`, Esc-Weg); die Module `aufgabe-beschreibung.js`, `aufgabe-felder.js`, `aufgabe-herkunft.js` bleiben voraussichtlich unverändert. Akzeptanztests in `Source/KanbanE.AcceptanceTests/` (Testfälle `Testfaelle/Aufgaben/`, Treiber `Treiber/Aufgabenfenster.cs` und die Abschnitts-Treiber). Keine Änderung in `KanbanE.BL`, keine Migration.

## Technische Überlegungen

### Ablauf
1. **Esc im Fenster** (nach #100: `keydown` am Fenster und `cancel` als Rückfall, beide in `beiSchliessanfrage`)
   - 1.1 offenes Kopfmenü → schließen, fertig (unverändert)
   - 1.2 gewählte Ansicht ist nicht Inhalt → Schließwunsch (unverändert, R00048 K4)
   - 1.3 Abschnitt mit dem Fokus gefunden (`findeAbschnittMitFokus`, #108) → dessen `beiEsc`; nimmt er es nicht → Schließwunsch (unverändert)
   - 1.4 **neu**: kein Abschnitt mit dem Fokus → Schließwunsch (`wuenscheSchliessen`) statt der Reihenfolge über alle Abschnitte
2. **Schließwunsch** (unverändert): `haeltAuf` fragt die Abschnitte der Reihe nach; „Entwurf verwerfen“ ruft den Wunsch erneut auf, sodass ein zweiter Entwurf seine eigene Rückfrage zeigt; hält keiner auf, schließt das Fenster.

### Grobentwurf (Vorplanung — die Bubbles entscheidet der Entwickler)

**Wichtige Einstiegsstellen:** `gibEscAnDieAbschnitte` in `aufgabe-fenster.js` (heute: Rückfall „Reihenfolge“, wenn kein Abschnitt den Fokus hat). Nach #100 ruft `beiSchliessanfrage` sie nur bei gewähltem Inhalt auf; dort fällt der Rückfall weg.

Bubbles aus der WBS (I0212), als Datenfluss:
- B0725 Testfall P5 und Entwurfsarten am Schließen: Testsprache → Testfälle gegen das echte Programm (K1, K2), zuerst rot
- B0726 Abtastung der Stellen außerhalb der Abschnitte: Fenster im Browser → Menge der Stellen → je Stelle Rückfrage ja/nein (K3), zuerst rot
- B0727 Esc ohne Abschnitt wird Schließwunsch: Esc mit Fokus außerhalb → `wuenscheSchliessen` (K1–K4, K6)
- B0728 Testfälle zwei Entwürfe, stehende Rückfrage, unveränderter Editor: Testsprache → Testfälle (K4, K5, K6)

**Umfang** (`/planung zaehlen I0212`, gezählt): Esc ohne Fokus in einem Abschnitt (I0212) = 4 Bubbles: 3 Standard (~2h), 1 unklar (2–4h). Rest: 6h klar + 2–4h unklar · Richtwerte (ungemessen). Nicht enthalten: nichts — I0212 ist bis Bubble geplant.

Artboard: `Dokumentation/Wireframes/D0011.dc.html`, Rückfrage „Entwurf verwerfen?“ der Abschnitte Beschreibung, Felder und Herkunft — gilt unverändert, kein Nachtrag (kein neuer Zustand, nur ein weiterer Auslöser für einen gezeichneten).

### Änderungen an bestehenden Klassen
- `aufgabe-fenster.js`: `gibEscAnDieAbschnitte` gibt ohne Abschnitt mit dem Fokus `false` zurück (oder der Aufrufer geht direkt in den Schließwunsch); der Kommentar „Nur wenn der Fokus in keinem Abschnitt mit eigenem Esc liegt, gilt die Reihenfolge.“ entfällt.
- Treiber `Aufgabenfenster`: Fokus auf „Aufgabenfenster schließen“ und auf den Knopf des Kopfmenüs setzen, Fokus auf das Dokument (Klick auf eine Fläche ohne Bedienelement, mit Positivkontrolle `document.activeElement === document.body`), Liste der per Tab erreichbaren Stellen außerhalb der Abschnitte; Zahl der Rückfragen im Fenster.

## Tests

Nach der Projektregel „Interactor je Interaction, E2E nur für den Hot Path“: diese Interaction hat **keinen Interactor**, weil sie keine Fachlogik und keinen Serverweg trägt; alle sechs Kriterien sind Browser-Eigenes (Tastatur, Fokus) und laufen als Browser-Akzeptanztests.

**Unit:** keine Kandidaten.
**Integration:** keine.
**E2E (Browser):** K1 wörtlich als Testfall (Vorbild `HerkunftImBrowserTests.B1_Wenn_der_Fokus_in_der_Herkunft_ohne_Entwurf_liegt_dann_fragt_Esc_nach_statt_den_Beschreibungsentwurf_zu_verwerfen`; Probe P5 in `108-code-reviewer-2`). K2 als Fälle aus einer Aufzählung der Entwurfsarten (`[TestCaseSource]`, Prüfliste Oberfläche in `AI-Team/entwickler.md`), K3 als Abtastung über die Stellen, die der Treiber aus dem Fenster liest, plus das Dokument; je Fall zählt der Test die Änderungsanfragen (0) und die Rückfragen (1). K4–K6 je ein Testfall. Mutanten (je einer muss rot werden): „Rückfall Reihenfolge zurück“ (K1–K4 rot), „Fokus außerhalb schließt sofort“ (`schliesse()` statt Schließwunsch: K1 rot), „Esc außerhalb wird verschluckt“ (K6 rot), „Fokusbezug entfernt“ (die B1-Tests aus #108 rot). Wache: die Esc-Tests aus #102, #17, #108 und #100 (`BeschreibungImBrowserTests`, Felder, `HerkunftImBrowserTests` B1/M1, `AnsichtenImBrowserTests` K4) bleiben grün; ein Test, der den Rückfall „Reihenfolge“ voraussetzt, wird rot und ist im Bericht zu nennen.

## Abhängigkeiten
- Abhängig von: I0100 Ansichten des Fensters (R00048, `karte/100`, wird gerade auf `main` umgesetzt — ändert den Esc-Weg: `keydown`, `beiSchliessanfrage`, Reiter), I0108 Herkunft setzen und entfernen (R00047, auf `main`: Esc gehört dem Abschnitt mit dem Fokus), I0103 Beschreibung bearbeiten (R00043, auf `main`), I0101 Felder der Aufgabe bearbeiten (R00045, grün).
- Blockiert: keine. Künftige Abschnitte des Fensters (Teilaufgaben I0104, Kommentare I0105, Zuständige I0106) fallen unter die Abtastung von K3, sobald sie Stellen außerhalb ihres Platzes anbieten, und unter K2, sobald sie Entwürfe haben.

## Offene Fragen

- keine an den Auftraggeber.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist Probe P5 der Code-Nachprüfung #108: mit „Entwurf-X“ in der Beschreibung und dem Fokus auf „Aufgabenfenster schließen“ verschwand der Entwurf nach Esc ohne Rückfrage. Ursache ist der Rückfall im Esc-Weg: findet der Rahmen keinen Abschnitt mit dem Fokus, gibt er Esc der Reihe nach an alle Abschnitte, und der erste mit Entwurf verwirft ihn. Wenn Esc ohne Abschnitt mit dem Fokus stattdessen der Schließwunsch ist, dann greift dieselbe Rückfrage wie bei ✕, was jeden geänderten Entwurf schützt und ohne Entwurf weiter schließt. Der Hebel ist der Rahmen, nicht die Module: der Schließwunsch und die Rückfragen sind schon gebaut und geprüft (R00043 K11), nur der Auslöser Esc umging sie; eine Abtastung über die Stellen außerhalb der Abschnitte verhindert, dass eine künftige Stelle (ein neuer Kopfknopf, ein weiterer Reiter) die Lücke wieder öffnet.

## Missing-Docs

- Die Esc-Rangfolge des Fensters steht verteilt in R00042, R00043, R00045, R00047, R00048 und hier; ein Abschnitt im Architekturmodell (A00100) mit der ganzen Rangfolge würde Folgekarten das Zusammensuchen ersparen.

## Notizen

### Verworfene Alternativen
- **Esc ohne Abschnitt verwirft weiter, aber nur unveränderte Entwürfe**: bleibt eine zweite Regel neben ✕ und lässt den Nutzer raten, was Esc an welcher Stelle tut.
- **Esc ohne Abschnitt tut gar nichts**: bricht „Esc schließt das Fenster“ (R00042) für jede Stelle außerhalb der Abschnitte, auch ohne Entwurf.
- **Je Modul prüfen, ob der Fokus im eigenen Platz liegt** (wie die Herkunft): schützt nur, solange jedes künftige Modul daran denkt; die Regel gehört an die eine Stelle, die Esc verteilt.

### Außerhalb des Umfangs
- Esc in einer anderen Ansicht als Inhalt (R00048 K4) und Esc mit dem Fokus in einem Abschnitt (#108).
- Abgewiesene Auswahl der Felder (Klasse, Spalte): sie ist kein Entwurf und geht wie bei ✕ mit dem Schließen.
