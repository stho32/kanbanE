---
id: R00099
status: Neu
datum: 2026-12-08
---

# R00099: Thema je Benutzer

## Beschreibung

Wer mit kanbanE arbeitet, wählt sein Thema (System, Hell, Dunkel) einmal und findet es in jedem Browser wieder, in dem er sich anmeldet. „System“ folgt der Einstellung des Betriebssystems, auch wenn diese sich während der Arbeit ändert. Beide Themen halten für jeden Text den Kontrast 4,5:1, und das Thema steht schon im ersten gezeichneten Bild, ohne hellen Zwischenzug.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 „barrierefrei, hell und dunkel“ (F20 des Auftrags).

Nicht Umfang (PO #163, `AI-Team/po-entscheidungen.md` Z. 297–300): „Signale oben“ — Schalter, Vorliebe und Wirkung entstehen zusammen in I0069; die Lage des Info-Bereichs und das Ausblenden erledigter Teilaufgaben bleiben je Gerät.

### Domänenbezug
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

`mi` und `jb` sind Benutzer einer eingerichteten Instanz mit Passwort, ohne Passwortpflicht; „anderer Browser“ heißt ein Browserkontext mit leerem Speicher. Die Wahl des Themas liegt im Kontomenü unter „Anzeige“ (Gestalt: Artboard D0018 `#anzeige`).

### US-1

**Thema überall gleich**

Als `mi`, die am Arbeitsplatz und am Laptop mit kanbanE arbeitet, möchte ich das dunkle Thema einmal wählen, damit ich es nicht an jedem Gerät neu einstellen muss.

**Szenario: Anmeldung in einem anderen Browser**
- **Gegeben** `mi` hat in Browser A „Dunkel“ gewählt
- **Wenn** sie sich in Browser B anmeldet
- **Dann** erscheint kanbanE in B dunkel, und unter „Anzeige“ ist „Dunkel“ gewählt
- **Und** `jb` sieht nach seiner Anmeldung weiter sein eigenes Thema („System“, solange er keines gewählt hat)

**Szenario: Zwei offene Sitzungen**
- **Gegeben** `mi` ist in A und B angemeldet und wählt in A „Hell“
- **Wenn** sie B neu lädt
- **Dann** erscheint B hell (eine offene Sicht übernimmt die Wahl beim nächsten Laden, nicht live)

### US-2

**System folgen**

Als `mi` möchte ich „System“ wählen, damit kanbanE abends mit meinem Betriebssystem dunkel wird, ohne dass ich etwas umstelle.

**Szenario: Das System wechselt**
- **Gegeben** `mi` hat „System“ gewählt, und das System steht auf hell
- **Wenn** das System auf dunkel umstellt
- **Dann** wird kanbanE dunkel, ohne Neuladen, und zurück hell, wenn das System wieder hell wird

**Szenario: Gerät und Konto widersprechen sich**
- **Gegeben** Browser B hat zuletzt „Hell“ gezeigt, `mi` hat inzwischen „Dunkel“ gewählt
- **Wenn** sie sich in B anmeldet
- **Dann** gilt „Dunkel“ (das Konto gewinnt)

### US-3

**Kein heller Blitz**

Als `mi` mit dunklem Thema möchte ich beim Laden nie einen hellen Zug sehen, damit das Neuladen am Abend nicht blendet.

**Szenario: Neuladen**
- **Gegeben** `mi` hat „Dunkel“ gewählt
- **Wenn** sie die Seite bei gedrosseltem Rechner (4× CPU) neu lädt
- **Dann** ist schon das erste gezeichnete Bild dunkel

**Szenario: Nach dem Abmelden**
- **Gegeben** `mi` hat in diesem Browser zuletzt „Dunkel“ benutzt
- **Wenn** sie sich abmeldet
- **Dann** steht die Anmeldeseite dunkel; ein Browser, in dem nie jemand angemeldet war, zeigt sie nach der Systemeinstellung

### US-4

**Ehrlich, wenn das Sichern scheitert**

Als `mi` möchte ich sehen, wenn meine Wahl nicht gespeichert wurde, damit ich mich nicht in einem anderen Browser über ein anderes Thema wundere.

**Szenario: Server nicht erreichbar**
- **Gegeben** `mi` hat „Hell“ gespeichert, und der Server antwortet gerade nicht
- **Wenn** sie „Dunkel“ wählt
- **Dann** wird kanbanE sofort dunkel, kehrt nach dem Fehlschlag zu „Hell“ zurück und zeigt „Nicht gespeichert“ sichtbar am Ort

**Szenario: Nur der eigene Benutzer**
- **Gegeben** ein Programm arbeitet mit dem API-Key von `mi`
- **Wenn** es das Thema setzen will
- **Dann** wird es abgewiesen (403); lesen darf es das Thema von `mi`, ein fremdes Thema kann niemand lesen oder setzen

### US-5

**Lesbar in beiden Themen**

Als `mi` mit nachlassender Sehschärfe möchte ich in hellem und dunklem Thema jeden Text lesen können, damit die Wahl des Themas nie die Lesbarkeit kostet.

**Szenario: Alle Texte der Hauptansichten**
- **Gegeben** das helle, das gewählte dunkle und das dem System folgende dunkle Thema
- **Wenn** Kopfzeile, Board, Aufgabenfenster, Kontomenü und Anmeldeseite gezeigt werden
- **Dann** hält jeder sichtbare Text mindestens 4,5:1 gegen seine Fläche

## Funktionale Anforderungen
- Das Thema ist eine Vorliebe je Benutzer mit den Werten `system`, `hell`, `dunkel`; ohne Wahl gilt `system`.
- Die Leseantwort des eigenen Benutzers nennt das Thema; geändert wird es nur mit einer Sitzung, nur für den Benutzer der Sitzung.
- Eine Wahl wirkt sofort und wird danach gesichert; scheitert das Sichern, kehrt die Anzeige zum gespeicherten Thema zurück und meldet „Nicht gespeichert“.
- Der Browser merkt sich das zuletzt benutzte Thema nur für den ersten Zug; nach der Anmeldung gilt das Thema des Kontos.
- Die Speicherung bleibt für weitere Vorlieben offen: eine weitere Vorliebe ist eine Spalte mit Vorgabe, kein offener Schlüsselraum (I0069 ergänzt „Signale oben“).

## Nicht-funktionale Anforderungen
- Sicherheit: kein Weg nennt eine Benutzerkennung; Körper höchstens 16 KiB (16 384 Byte), größer → 413 vor dem Puffern; Schreiben mit Cookie unterliegt der Herkunftsprüfung; Protokoll ohne Wert.
- Benutzerfreundlichkeit: Auswahl vollständig per Tastatur, gewählter Wert ohne Farbe erkennbar, Meldung angesagt; 320 bis 1280 px.
- Barrierefreiheit: Text 4,5:1 in beiden Themen, Linien und Zeichen 3:1, wo die Gestaltung 3:1 vorsieht.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Akzeptanzkriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für den Kriteriumssatz (anderer Browser) und Browser-Eigenes (Medienabfrage, erstes Zeichnen, Tastatur, Kontrast der Darstellung).

### Thema je Benutzer (F0038)

- [ ] Gegeben `mi` wählt in Browser A „Dunkel“, wenn sie sich in einem Browser B mit leerem Speicher anmeldet, dann erscheint kanbanE dort dunkel und „Dunkel“ ist gewählt; `jb` sieht danach in Browser C „System“. (Browser-Test, zwei bzw. drei Kontexte — Hot Path des Kriteriums)
- [ ] Gegeben `mi` ohne gespeicherte Wahl, wenn ihre Leseantwort gelesen wird, dann nennt sie das Thema `system`; nachdem sie `dunkel` gesetzt hat, nennen die Leseantworten ihrer zweiten Sitzung und ihres API-Keys `dunkel`, die von `jb` weiter `system`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` hat „System“ gewählt, wenn das System von hell auf dunkel und zurück umstellt, dann folgt kanbanE jedes Mal ohne Neuladen. (Browser-Test mit Emulation `prefers-color-scheme`)
- [ ] Gegeben Browser B hat zuletzt „Hell“ gezeigt und das Konto von `mi` sagt „Dunkel“, wenn sie sich in B anmeldet, dann gilt „Dunkel“. (Test des Moduls; Browser-Test für den Gesamtweg)
- [ ] Gegeben `mi` hat „Dunkel“ gewählt, wenn sie bei 4× CPU-Drosselung neu lädt, dann ist der erste gezeichnete Zug dunkel; ein zuletzt benutztes Thema `x`, ein Text von 1 MB oder kein lesbarer Speicher führen ohne Fehler zur Systemeinstellung. (Browser-Test; Mutant: Startskript verzögert geladen → rot)
- [ ] Gegeben `mi` hat in diesem Browser zuletzt „Dunkel“ benutzt, wenn sie sich abmeldet, dann steht die Anmeldeseite dunkel; in einem Browser ohne zuletzt benutztes Thema nach der Systemeinstellung. (Browser-Test)
- [ ] Gegeben `mi` hat „Hell“ gespeichert und der Server antwortet 503, mit Netzfehler oder nach Frist, wenn sie „Dunkel“ wählt, dann ist kanbanE sofort dunkel, danach wieder hell, und „Nicht gespeichert“ ist sichtbar und wird angesagt; wählt sie „Dunkel“ und gleich danach „System“, und nur die erste Sicherung scheitert, bleibt „System“. (Test des Moduls mit verzögert antwortendem Fake; Browser-Test für die Meldung)
- [ ] Gegeben die Sitzung von `mi`, wenn sie `{"thema":"dunkel"}` sendet, dann 200 mit dem vollständigen Satz; `{}` und `{"andere":1}` → 400 `anfrage.ungueltig`; `{"thema":"x"}` und `{"thema":"Hell"}` → 400 `vorlieben.ungueltig`; anderer Inhaltstyp → 415; ohne Sitzung → 401; mit dem API-Key von `mi` → 403 `anmeldung.sitzung-erforderlich`; Datenbank nicht erreichbar → 503 `vorlieben.ueberlastet`. (Akzeptanztest über den API-Treiber; Werte zusätzlich Unit am Interactor)
- [ ] Gegeben die Sitzung von `mi`, wenn sie einen Körper von 16 385 Byte (16 KiB + 1) mit `Content-Length` bzw. chunked sendet, dann je 413 `anfrage.zu-gross`, und das Thema ist unverändert; ein gültiger Körper von genau 16 384 Byte (mit Leerraum aufgefüllt) → 200. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` setzt ihr Thema, wenn das Protokoll gelesen wird, dann steht dort `vorlieben.gesetzt` mit ihrer Benutzerkennung und dem Feldnamen `thema`, aber nicht der Wert; es entsteht kein Ereignis und kein Verlaufseintrag. (Integrationstest mit Protokolldatei)
- [ ] Gegeben das Kontomenü, wenn `mi` es per Tastatur öffnet, „Anzeige“ wählt und ein Thema wählt, dann wirkt es sofort, der gewählte Wert ist ohne Farbe erkennbar, Esc gibt den Fokus an den Kontoknopf zurück, und das gelingt bei 320 und 1280 px. (Browser-Test)

### Kontrast beider Themen (F0039)

- [ ] Gegeben die Farbwerte beider Themen, wenn die Paarliste (Text auf Grund, Fläche, Mulde; Kopfzeilentexte auf Kopfzeile; Akzent-, Modus-, Personen-, Status- und Fehlertexte auf ihren Flächen; Verweis und Warnung auf Fläche; Syntaxfarben auf Fläche — Liste aus ADR-0060 Entscheidung 7) geprüft wird, dann hält jedes Textpaar 4,5:1 und jedes Linien- oder Zeichenpaar 3:1; der dunkle Block der Systemeinstellung und der Block des gewählten Dunkels sind gleich. Rechenbeispiel: heutiges `--kd-muted` dunkel `oklch(0.74 0.014 250)` besteht; auf `oklch(0.55 0.014 250)` gesetzt ergibt es 3,74 / 3,30 / 3,95:1 auf Grund / Fläche / Mulde → rot. (Unit ohne Browser über `kd-tokens.css`)
- [ ] Gegeben hell, gewähltes Dunkel und System mit emuliertem Dunkel, wenn Kopfzeile, Board (Spaltenkopf, Karte), Aufgabenfenster, Kontomenü und Anmeldeseite gezeigt werden, dann hält jeder sichtbare Text (nicht deaktiviert, nicht verborgen) mindestens 4,5:1 gegen seine Fläche; der Befund nennt Ansicht, Thema, Text und Wert; eine Lücke im Bestand ist über die Farbwerte in `kd-tokens.css` behoben. (Browser-Test, Abtastung aller Textknoten der fünf Ansichten)

## Betroffene Verzeichnisstruktur
Server: Topic `Source/KanbanE.BL/Vorlieben/` (Interactor, Repository, Werte), Migration in `Source/KanbanE.BL/Migrationen/`, Adapter neben `Source/KanbanE.Web/Anmeldung/Passwortendpunkt.cs` und `Werantwort.cs`. Browser: `Source/KanbanE.Web/wwwroot/thema-start.js`, `vorlieben.js`, Kontomenü in `index.html`, Farbwerte nur in `kd-tokens.css`. Tests spiegeln die Themenordner (`KanbanE.BL.Tests/Vorlieben/`, Kontrastpaare neben `KanbanE.BL.Tests/Klassenvorgabe/KontrastprobeTests.cs`; Browser- und API-Tests in `KanbanE.AcceptanceTests/Testfaelle/`).

## Technische Überlegungen

### Ablauf
1. **Laden**
   - 1.1 `thema-start.js` (erstes Skript im `<head>`, ohne `defer`) liest den Gerätespiegel `kanbanE.anzeige`, prüft Länge und Wert, setzt `data-theme` (`light`/`dark`) oder lässt es weg (`system`).
   - 1.2 `GET /api/wer` liefert `vorlieben.thema`; `kanbanE.vorlieben.anwenden(satz)` stellt um, falls abweichend, und schreibt den Spiegel (Server gewinnt).
2. **Wählen**
   - 2.1 Kontomenü „Anzeige“ → `kanbanE.vorlieben.setze("thema", wert)`: anwenden, Spiegel schreiben, `PATCH /api/wer/vorlieben`.
   - 2.2 Fehlschlag → Rücknahme auf den letzten Serverstand, Meldung „Nicht gespeichert“; eine spätere Wahl gewinnt gegen einen späten Fehlschlag einer früheren.
3. **Andere Tabs desselben Browsers** folgen über das `storage`-Ereignis; andere Browser beim nächsten Laden.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Migration `00NN_benutzervorliebe.sql` (Nummer zum Bauzeitpunkt); Route `PATCH /api/wer/vorlieben` neben `PUT /api/wer/passwort`; Erweiterung von `GET /api/wer`; `index.html` (`<meta name="color-scheme">`, erstes Skript, Kontomenü).

**Vorplanung** (Bubbles B0965–B0975 der WBS; welche es am Ende werden, entscheidet der entwickler):

| Bubble | Eingabe → Ausgabe |
|---|---|
| B0965 Migration Benutzervorliebe | Migrations-SQL → `dbo.Benutzervorliebe` (`BenutzerId` PK/FK, `Thema` mit `CHECK`, `GeaendertAm`) |
| B0966 Vorliebe lesen und schreiben | `BenutzerId` (+ `Thema`) ↔ `Anzeigevorlieben` |
| B0967 Interactor | Benutzer der Sitzung + Änderung → `Vorliebenergebnis` |
| B0968 `GET /api/wer` | Sitzung oder Key → `Werantwort` mit `vorlieben` |
| B0969 `PATCH /api/wer/vorlieben` | HTTP → Interactor → JSON bzw. Fehlercode |
| B0970 anwenden, sichern, zurücknehmen | Satz bzw. Wahl → `data-theme` + Spiegel + `PATCH` |
| B0971 vor dem ersten Zeichnen | Spiegel → `data-theme` |
| B0972 „Anzeige“ im Kontomenü | Wahl → `kanbanE.vorlieben` |
| B0973 Testfall anderer Browser | drei Browserkontexte → Befund |
| B0974 Tokenpaare | `kd-tokens.css` + Paarliste → Befundliste |
| B0975 Kontrast im Browser | Ansichten × Thema → Befundliste |

- `Vorlieben` (Interactor, Integration) — liest und setzt die Vorlieben des Benutzers der Sitzung.
  - `Anzeigevorlieben Lies(Benutzerkennung benutzer)`
  - `Vorliebenergebnis Setze(Benutzerkennung benutzer, Vorliebenaenderung aenderung)`
- `Anzeigevorlieben` (DTO, immutable) — der vollständige Satz; heute nur `Thema`.
- `Thema` (Wert: `System`, `Hell`, `Dunkel`, mit Abbildung auf die Wörter `system`, `hell`, `dunkel`).
- `Vorliebenaenderung` (DTO) — die gesendeten Felder; leer oder unbekanntes Feld ist eine Ablehnung, kein Satz.
- `VorliebenRepository` (Operation/Ressourcenzugriff, wirft) — Lesen mit Vorgabe, Upsert je `BenutzerId`.
- `Vorliebenendpunkt` (dünner Adapter) — Sitzung prüfen, Körper begrenzt lesen (`Jsonanfrage.LiesBegrenztAsync`), Interactor rufen, Antwort schreiben.

Quellen: [ADR-0060](../Dokumentation/ADRs/0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md) (Entscheidungen 1–4, 6, 7; die Teile zu „Signale oben“ sind nicht Umfang), [A00107](../Dokumentation/Architektur/A00107-vorlieben.md), [A00108](../Dokumentation/Architektur/A00108-anzeige-vorlieben-der-oberflaeche.md). Artboard: `Dokumentation/Wireframes/D0018.dc.html` `#anzeige` (entsteht vor dem Bau der Oberfläche) — gilt für den Eintrag „Anzeige“, die drei Werte und den Zustand „Nicht gespeichert“.

### Änderungen an bestehenden Klassen
- `Werantwort` / Anmeldeendpunkt: Feld `vorlieben`.
- `index.html`: Meta `color-scheme`, `thema-start.js` als erstes Skript, Kontomenüeintrag „Anzeige“.
- `kd-tokens.css`: nur, wenn die Browserprobe eine Lücke findet (Tokenebene heute ohne Lücke, siehe Notizen).

## Tests
Nach Skill `test-pyramide`; jeder neue Test war einmal rot (vorher-Stand oder Mutant).

**Kandidaten für Unit Tests (pure Logik nach IOSP):** `Vorlieben` mit Fake-Zugriff (Vorgabe, Ablehnungen, Zähler), Wertabbildung `Thema`, Tokenpaare über `kd-tokens.css` (Datei als Eingabe, keine Infrastruktur).

**Integration:** `VorliebenRepository` und Migration gegen SQL Server (Wegwerf-Datenbank); Protokollzeile mit Protokolldatei; Modultests für `vorlieben.js` und `thema-start.js` über den Treiber in-process.

**E2E:** US-1 (anderer Browser), US-2 (System live), US-3 (erstes Zeichnen, Anmeldeseite), Meldung aus US-4, Tastatur im Kontomenü, Kontrast im Browser (US-5).

## Abhängigkeiten
- Abhängig von: I0014 (Anmeldung, grün, auf `main`); Kontomenü und `GET /api/wer` auf `main`; R00070 (Themenblöcke in `kd-tokens.css`, auf `main`).
- Vor dem Bau: Artboard D0018 `#anzeige` (gestalter, Freigabe product-owner), Angriffsmatrix-I0163 für `PATCH /api/wer/vorlieben` (security-reviewer), Ergänzungsvermerk zu PO #163 in ADR-0060 (architekt).
- Blockiert: I0069 „Signale auf dem Board“ („Signale oben“ als weitere Spalte der Vorlieben-Tabelle).

## Offene Fragen
- keine an den Betreiber; die vier Fragen des ADR hat der product-owner am 2026-12-08 entschieden (PO #163).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute gibt es zwar ein dunkles Thema, aber kein Skript setzt es: kanbanE folgt nur dem System, und wer dunkel will, während sein System hell ist, hat keinen Weg. Wenn das Thema am Benutzer gespeichert und in der Leseantwort des eigenen Benutzers mitgeliefert wird, dann findet `mi` ihre Wahl in jedem Browser wieder, ohne sie neu zu treffen; der Gerätespiegel sorgt dafür, dass der erste Zug schon stimmt, und das Konto gewinnt, sobald es antwortet. Weil die Zusage „hell und dunkel“ der Vision nur so viel wert ist wie die Lesbarkeit beider Themen, gehört der Kontrastnachweis in denselben Schritt: zwei Schichten (Farbwerte ohne Browser, gemessene Darstellung) machen jede spätere Farbänderung, die einen Text unter 4,5:1 drückt, sofort rot. Der Hebel ist die Wahl am Konto, nicht ein weiterer Gerätespeicher — der löste das Wiederfinden in einem anderen Browser nicht.

## Missing-Docs
- Messung des ersten gezeichneten Zugs unter CPU-Drosselung im Browser-Treiber (Beobachtung `first-contentful-paint` gegen Bildschirmprobe): kein Beleg im Projekt; der entwickler wählt und nennt den Weg im Bericht.

## Notizen
- **Gemessen am Bestand** (2026-12-08, Rechnung oklch → sRGB, Ablage `plan-163/paare.py`): alle 64 Paare der Paarliste halten in hell und dunkel, kleinster Textwert 5,9:1 (`--kd-muted` auf `--kd-bg`, hell); Medienblock und Attributblock ohne Drift. Eine Lücke ist nur noch in der gerenderten Darstellung zu erwarten (Mischflächen, Regeln außerhalb der Liste); deren Behebung ist Teil dieser Anforderung.
- **Abtastung statt Stichprobe** im Browser (abweichend vom Wort „Stichprobe“ in ADR-0060 Entscheidung 7): das Kriterium sagt „jeder Text“, also werden alle sichtbaren Textknoten der fünf Ansichten gemessen.
- **Verworfene Alternativen:** (a) „Signale oben“ als Schalter ohne Wirkung mitliefern — PO #163: kein wirkungsloser Schalter, alles dazu in I0069; (b) erst nach der Antwort umstellen — fühlt sich träge an, PO #163 Frage 4; (c) nur Gerätespeicher — verletzt das Kriterium „in einem anderen Browser“; (d) Meldung an andere offene Sitzungen — ein Benutzerstrom für einen Farbwert, ADR-0060 Entscheidung 6.
