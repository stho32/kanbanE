---
vorgaenger: /home/shoff/Projekte/kanbanD
stand: 1107c4b2c1892d487004d8df39ef9a1e360cf61d vom 2026-11-28
analysiert: 2026-11-28
---

# Analyse — kanbanD

## Überblick

kanbanD ist ein Kanban für Menschen im Browser und KI-Agenten an einer REST-API, das ein Ordner ist: Aufgaben und Boards liegen als Markdown-Dateien mit Frontmatter, jede Aktion ist ein Git-Commit unter dem Namen der handelnden Person H533, H567. Ein Rust-Programm (axum, etwa 30.000 Zeilen unter `src/`) liefert API und eingebettete Oberfläche (Vanilla-JavaScript und CSS, etwa 20.000 Zeilen unter `web/`) aus einem Prozess H007, H489. Es gibt keine Anmeldung und keine Rechte („Full-Trust“); die Identität wird je Browser-Tab gewählt oder an der API im Header genannt H022. Um das Board herum sind Zeiterfassung, zehn Berichte mit Prognose und Fever-Chart, Regeln für Agenten (WIP, Eigentümer, Reservierung) und die „Arbeit hinter der Karte“ (Commit-Verweise mit Diff- und Review-Seite, Transkripte mit Laufansicht) gewachsen.

Der Nachfolger kanbanE ist durch die Auftragsbeschreibung `Dokumentation/Auftrag/kanbanE-auftrag.md` vorgegeben. Diese Analyse ordnet deshalb nach deren Abschnitten und markiert je Fundstelle ihr Verhältnis zum Auftrag (`herkunft.md`, Spalte „Auftrag“).

## Inventar

| Was | Anzahl | Bemerkung |
|---|---|---|
| Einstiegspunkte | 119 | 89 API-Endpunkte (`src/web/endpunkte.rs:75–163`), 17 Seiten (Board, Aufgabenliste, Personen, 10 Berichte, Einrichten, Erster Start, Review, Lauf), 8 Ansichten des Aufgabenfensters, 4 Kontextmenüs, 1 Programmaufruf mit 6 Optionen |
| Datenmodell | 4 Dateiarten | Einstellungen (`kanbanD.md`), Board (`boards/<slug>.md`), Aufgabe (`aufgaben/<nr>-titel.md` mit Anhangsordner), Transkripte unversioniert; dazu Fever-Cache H049, H126, H232, H302 |
| Schnittstellen nach außen | 4 | REST-API mit OpenAPI 3.1, Server-Sent Events, CSV-Export der Zeiten, lesender Git-Zugriff auf Arbeits-Repositories |
| Anforderungen | 269 | R00000 Vision und 268 Anforderungen (176 Erledigt, 86 Neu, davon R00158 zurückgezogen, 6 In Arbeit); 258 User-Story-Dateien; 89 Status veraltet H570 |
| Dokumentation | 83 | README (14 Abschnitte), 45 ADRs, 11 Architektur-Bausteine und 5 Aspekte, WBS und Phasen, Anmerkungen, Sicherheit, Gelerntes, 3 Entwurfsdokumente |
| Domänenwissen | 12 Begriffe | Aufgabenfenster, Hauptbereich, Seitenleiste, Schmales Layout, Live-Ereignis, Leseposition, Hinweis, Rückgängig, Hauptnavigation, Klassenvorrat, Vorgabe des Ordners, Fremde Klasse |
| Wireframes | 20 Dateien | 9 Dialog-Artboards `D000n.dc.html`, Screen-Flow, 3 Entwurfsseiten, Prototyp mit 4 Skript-/Stildateien, 2 Token-Sheets, `canvas.json`, 1 Skizze; kopiert 2 (`wireframes/_herkunft.md`) |
| Tests | 3.107 Testfälle | 215 Playwright-Spezifikationen (2.135 Fälle), 92 Node-Einheitstests (1.531 Fälle laut Zählung `test(`), 132 Rust-Testdateien und 1.441 Rust-Testfälle in `src/` und `tests/` |

Fundstellen in `herkunft.md`: 584 — genannt 379 · entfallen 102 · nicht erwähnt 59 · kein Produktumfang 44; offene Fragen: 39.

## Themen

Geordnet nach den Abschnitten des Auftrags. Je Thema die Fähigkeiten aus Nutzersicht mit Fundstelle; die prüfbaren Kriterien stehen in `anforderungen-entwurf.md`.

### 1 Betrieb, Datenbank und Mengengerüst
- Der Betreiber startet kanbanD mit einem Ordner, Port, Host, ohne Browser und mit Protokollstufe — H007, H008 (belegt; Ordner und Browserstart entfallen, Protokolloptionen offen → F12)
- Bei belegtem Port weicht das Programm auf den nächsten freien aus — H009 (belegt, getestet in `src/start/server.rs:36`; offen → F11)
- Regel: eine Aktion ist ein Commit; Sammelanfragen bis 5000 Einträge — H017, H014 (getestet: `tests/mehrere.rs`)
- Regel: Kultur deutsch, Zeitpunkte mit Versatz — H001, H002 (getestet: `e2e/tests/kultur.spec.js`)
- Nebenwirkung: Protokoll je Instanz, eine Zeile je abgewiesener Anfrage ohne Inhalte; Episoden der Kapazitätsgrenzen in Arbeit — H335, H005 (offen → F13)
- Nebenwirkung: Release über GitHub Actions — H012 (nachträglich gefunden; offen → F31)

### 2 Anmeldung und Identität
- Der Mensch wählt je Tab „Ich bin …“; ein Agent nennt `X-KanbanD-Wer` — H022, H024 (belegt; Auftrag ersetzt durch Anmeldung und API-Keys)
- Der Agent fragt `GET /api/wer` — H327 (offen → F08)

### 3 Rechte
- Keine Rechte in kanbanD; einzige Einschränkungen sind die Regeln für Agenten (Abschnitt 5). Alles in diesem Abschnitt des Auftrags ist neu.

### 4 Einrichten
- Der Mensch pflegt Personen (Kürzel, Name, Art, aktiv), Klassen, Signale, Register der Anwendungen und „Transkripte erfassen“ auf der Seite Einrichten — H042, H026, H027, H029, H361 (belegt)
- Regel: Kürzel 1–8 Kleinbuchstaben oder Ziffern; Art und Zustand eines Menschen ändern nur Menschen — H046, H038 (getestet: `tests/personenart.rs`, `tests/personenstatus.rs`; offen → F06, F07)
- Regel: Klassen je Board mit Vorgabe des Ordners; eine fremde Klasse steht als Text — H032, H050 (getestet: `tests/klassen_je_board.rs`; Setzregel offen → F24)
- Regel: Board ohne Bindung ist bei genau einer Anwendung an sie gebunden — H048 (Auftrag ändert)
- Der erste Start fragt „ich“, Agenten, Board und Spalten — H025, H044 (Auftrag ersetzt)

### 5 Board
- Der Nutzer sieht, wechselt, legt an, benennt um, archiviert und löscht Boards; der Slug bleibt — H056, H059, H084, H125 (belegt; offen → F33)
- Der Nutzer richtet Spalten ein: WIP, Notiz, Farbe, Eigentümer, Datums-Trenner, Klappen — H060, H070, H071, H076, H082 (belegt)
- Der Nutzer bedient die Karte direkt und über Kontextmenüs (Karte, Mehrfachauswahl, Spaltenkopf, Aufgabenliste) — H112, H113, H114, H252 (belegt; Spaltenkopf und Liste offen → F01, F02)
- Der Nutzer bewegt per Ziehen, Tastatur, Mehrfachauswahl und nimmt mit Strg+Z zurück — H057, H069, H063 (belegt)
- Der Nutzer filtert mit Text, `#nr`, `@kürzel`, `class:`, `origin:`, `label:`, `signal:`, `is:archived` und dem Bereich alle/meine/Agenten — H117, H116 (getestet: `e2e/einheit/filter.test.js`; offen → F03, F04)
- Regel für Agenten: WIP 409 auf jedem Schreibweg, Eigentümer `human` 403, Einstellungen 403 — H075, H076, H077 (getestet: `tests/wip_grenze.rs`, `tests/spalteneigentuemer.rs`, `tests/spalteneinstellungen.rs`)
- Live: Ereignisstrom mit Herzschlag, nur die neueste Antwort zählt — H058, H072, H078 (belegt)

### 6 Aufgabe
- Der Nutzer legt Aufgaben im Dialog, als Liste und per Schnelleingabe an und dupliziert sie — H138, H147, H148, H150, H166 (belegt)
- Der Nutzer bearbeitet im Aufgabenfenster Inhalt, Zeiten, Details, Kosten, Commits, Läufe, Verlauf und Datei — H219, H220 (belegt; „Datei“ entfällt)
- Der Nutzer pflegt Teilaufgaben, Kommentare (nur anhängen), Zuständige, Anhänge, Herkunft und „braucht“ — H140, H229, H144, H181, H182 (belegt; Herkunftsregel offen → F27)
- Der Nutzer erfasst Zeit mit Timer, trägt nach und korrigiert über `wer@zeitpunkt`; unter 20 s wird verworfen — H142, H143, H157, H158 (belegt)
- Der Nutzer pflegt Preisetikett, Kosteneinträge, geschätzte Zeit, Durchläufe — H160, H174, H164, H159 (belegt)
- Der Nutzer archiviert, holt zurück, löscht endgültig — H145, H165 (belegt; R00158 im Vorgänger zurückgezogen, geltend wie Auftrag)
- Grenze: Anhang höchstens 50 MB je Anfrage — H226 (nachträglich gefunden, ungetestet; offen → F14)

### 7 Aufgabenliste
- Der Nutzer sieht alle Aufgaben, auch ohne Board und archiviert, zieht Zeilen auf Spalten und ins Archiv — H250, H251, H253 (belegt)

### 8 Personen
- Der Nutzer sieht je Person die Arbeit, laufende Timer und eine Tagesleiste 0–24 Uhr — H255, H256 (belegt)

### 9 Berichte
- Der Nutzer liest Stundenzettel mit CSV, Zeiten nach Aufgabe und Person, Burndown, Durchlaufzeit, Wie lange noch, Projekt-Fever-Chart, Kumulativer Fluss, Durchsatz, Bestand nach Labels, Kosten — H299, H259, H263, H264, H265, H270, H277, H278, H276, H287 (belegt)
- Regel: eine Bestandsregel für alle Berichte; Archiviertes außerhalb der Abschlussspalte ist ab dem Archivtag verworfen — H307, H280 (getestet: `e2e/einheit/r00152-bestandsregel.test.js`)
- Bauweise: die Berichte rechnen im Browser (`web/berichte.js`), der Browser schreibt den Fever-Cache — H296 (Auftrag ändert: Rechnung auf dem Server)
- Lesehinweise und Methodik unter den Diagrammen — H300 (nachträglich gefunden; offen → F26)
- „Soll-Ist“ nennt nur die Vision — H303 (nur im Dokument; offen → F37)

### 10 Agenten und API
- Der Agent liest die API-Beschreibung, arbeitet mit einheitlicher Fehlerform, zieht und reserviert Karten, legt idempotent über Schlüssel an und meldet „Befund erledigt sich“ — H313, H341, H311, H315, H316 (belegt)
- Der Agent liest Bewegungen und Verlauf eines Boards für eigene Auswertungen — H333, H310 (offen → F10)
- `GET /api/zustand` liefert Gesamtzustand mit defekten Dateien und Dubletten — H325 (offen → F09)

### 11 Arbeit hinter der Karte
- Der Agent hinterlegt Commit-Verweise, ersetzt sie nach einem Rebase; kanbanD prüft sie im Repository — H347, H348, H411 (belegt; Prüfung entfällt, Kurz-Hash offen → F30)
- Der Mensch liest Commits, Diff und Review-Seite mit Syntaxfarben, Gesehen-Haken, Nebeneinander — H350, H352, H354 (belegt; laut Auftrag entfallen bis auf die Liste)
- Der Agent legt Transkripte ab; der Mensch sieht Läufe und liest sie in der Laufansicht — H357, H360, H362 (belegt; Laufansicht entfällt)

### 12 Oberfläche
- Der Nutzer bedient alles per Tastatur nach Kanbanflow-Konvention, mit Hilfe `?` — H431, H432, H433, H480 (belegt; widersprüchlich README:25 gegen `web/tastatur.js:39`; offen → F17)
- Barrierefreiheit: Fokusführung, Kontrast 4,5:1, Zielgrößen, Struktur für Hilfstechnik — H440, H441, H442, H444 (getestet: `e2e/tests/kontrast.spec.js`, `e2e/tests/ziele.spec.js`)
- Hell, dunkel, System; 320 px bis Desktop; Menü „Mehr“ — H436, H465, H455 (belegt; Speicherort offen → F20)
- Bedienqualität aus vielen Behebungen — H439, H456, H086, H482, H483 (offen → F21); Gestaltungsregeln H445, H472 (offen → F22)

### 13 Ordner, Git und WBS
- Dateiformat, Git-Commits, Dateiwächter, defekte Dateien, WBS-Sicht mit Wirkungen und Plausibilität (im Vorgänger schon entfernt), Board-Datei als Vorlage — H126, H565, H564, H535, H553 (laut Auftrag entfallen)

## Abgleich

- **belegt**: die große Mehrheit; Anforderung, README und Code stimmen überein.
- **nachträglich gefunden** (im Code, in keiner Anforderung): Bereichswahl alle/meine/Agenten H116, Inhalt von „Verweis kopieren“ H115, Anzeige-Vorlieben je Browser H477, Protokolloptionen H008, Release-Workflow H012, Anhangsgrenze 50 MB H226, Kommentare nur anhängen H229, CSV-Format H301, Methodik-Texte H300.
- **nur im Dokument**: Soll-Ist H303, Richtungsfrage doppelter Nummern H569, R00158 zurückgezogen H172, Werkzeugstand und E2E-Wackler H546, H459.
- **widersprüchlich** (offene Fragen F35, F36, F17, F38): README:136 gegen Ansicht Commits H415, README:97 gegen Schalter „Transkripte erfassen“ H414, README:25 gegen g-Kürzel H480, Status-Feld gegen Code H570.

## Wiederverwendbarer Quelltext

Übernommen werden darf Quelltext von kanbanD; die Spalte „Wiederverwendbar“ in `herkunft.md` nennt ihn je Fundstelle. Zusammengefasst:

- **Direkt übertragbar (JavaScript, CSS, Schriften)**: die reinen Module unter `web/` laufen im Browser und unter Node und hängen nicht am Rust-Server — `filter.js`, `tastatur.js`, `menue.js`, `auswahl.js`, `markdown.js`, `kultur.js`, `zeiten.js`, `kosten.js`, `reiter.js`, `eingabe.js`, `fokus.js`, `sichtzustand.js`, `sperre.js`, `uebernahme.js`, `warteschlange.js`, `verbindung.js`, `kopfzeile.js`, `seitenname.js`, `kartenname.js`, `klassenvorrat.js`, `adresse.js`, `braucht.js`, `berichte.js`, `laeufe.js`, `transkripte-schalter.js`, dazu `kd-tokens.css`, `kd-base.css`, `kd-app.css` und `fonts/` (OFL). `app.js` und `ansicht.js` (zusammen etwa 8.800 Zeilen) sind an die Dateiform der API gebunden (Nummer statt GUID, keine Rechte) und brauchen Umbau.
- **Nicht übernehmen**: `diff.js`, `gesamt.js`, `review-uebersicht.js`, `faerben.js`, `farbschlange.js`, `lauf.js`, `lauf-satz.js`, `lauf-commits.js`, `vendor/prism.js`, `register.js` nur teilweise, `einrichten-vorschau.js` — Review, Laufansicht und Datei-Vorschau entfallen.
- **Tests**: `e2e/einheit/*.test.js` gehören zu den übertragbaren Modulen; `e2e/tests/*.spec.js` taugen als Vorlage der Playwright-Proben, die Hilfen (`hilfen.js`, `kultur-hilfen.js`, `ziele-hilfen.js`, `kopfzeile-hilfen.js`) fast unverändert.
- **Vorlage der Logik (Rust, nicht übertragbar)**: Regeln in `src/modell/*.rs` (Kürzel, Herkunft, Kosten in Cent, geschätzte Zeit, Commit-Verweise, Transkripte, Braucht), Endpunkttabelle mit Zwecktexten `src/web/endpunkte.rs`, Fever-Rechnung `src/dienst/fieber.rs`, Akzeptanz-DSL `tests/akzeptanz/dsl.rs`.

## Nicht vertieft

- User Stories (`Anforderungen/user-stories/`, 258 Dateien) sind gezählt, nicht einzeln gelesen; ihre Kriterien decken sich mit den Anforderungen.
- Die Akzeptanzkriterien der 268 Anforderungen sind nicht einzeln gegen den Code geprüft; Beleg ist der Bezug von Code und Tests auf die ID.
- `AI-Team/po-entscheidungen*.md` enthält Gestaltungsentscheidungen des Product Owners von kanbanD; für die Gestaltung von kanbanE lohnt ein eigener Blick H575.
