---
id: R00043
status: Neu
datum: 2026-12-02
---

# R00043: Beschreibung lesen und bearbeiten — Markdown sicher zeigen, mit dem Stift ändern, Konflikte sichtbar machen

## Beschreibung

Das Aufgabenfenster zeigt die Beschreibung einer Aufgabe als Markdown: Überschriften, Tabellen, Listen, Code und Links erscheinen formatiert, und fremder Text von Menschen oder Agenten führt nie Code aus und lädt nichts nach. Wer auf mindestens einem Board der Aufgabe `bearbeiten` hat, ändert die Beschreibung über das Stift-Symbol: Strg+Enter oder „Speichern“ speichert, Esc verwirft den Entwurf, die Grenze von 20 000 Zeichen steht sichtbar da, und wer gleichzeitig mit einem anderen schreibt, verliert seinen Entwurf nicht. Dieselbe Änderung geht über `PATCH /api/aufgaben/{guid}` mit Stand (`version`), Historie je Änderung und einer Meldung je Board der Aufgabe.

Diese Anforderung deckt Karte #102 mit I0102 und I0103 ab (eine Karte, weil Lesen ohne Schreiber nur über die Testumgebung prüfbar wäre). Sie bringt die Migration für Beschreibung und Stand. Der `PATCH`-Weg kennt hier nur `beschreibung` und `version`; Titel, Klasse, Labels und Fälligkeit kommen mit I0101 an denselben Weg.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 3 (Aufgaben unabhängig von Boards), Leitplanke 3 (Oberfläche nur über die REST-API, Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 11 (nie Inhalte von Aufgaben im Protokoll) und 12 (Mengengerüst, grobe Schranken).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md) und [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

„Eingerichtete Instanz“ wie in R00042: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“; die zweite Platzierung auf „Personal“ und die Aufgabe „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet. Eine Beschreibung entsteht über die Anwendung (`PATCH`, US-2). „Stand“ ist die Zahl `version` der Aufgabe, die jede Änderung um 1 erhöht (neu angelegt: 1).

### US-1

**Die Beschreibung lesen, wie sie gemeint ist — und sicher**

Als Mitarbeiterin `mi` möchte ich die Beschreibung einer Aufgabe formatiert lesen und daraus Text kopieren, damit ich Kriterien, Tabellen und Code einer Karte ohne Umweg verstehe — auch wenn ein Agent sie geschrieben hat.

**Szenario: Formatierte Beschreibung mit Fremdtext**
- **Gegeben** `mi` hat für `entwicklung#1` die Beschreibung `<script>window.__x=1</script> **fett**` mit Überschrift „Plan“, einer Tabelle „Schritt | Wer“ mit zwei Zeilen, einer zweistufigen Liste, einem Codeblock mit `<b>x</b>` und dem Link `[Doku](https://example.org)` gespeichert
- **Wenn** `mi` das Fenster von `#1` öffnet
- **Dann** steht der Skripttext als Text da und nichts wird ausgeführt, „fett“ ist fett, Überschrift, Tabelle, Liste und Code erscheinen als solche, `<b>x</b>` im Code als Text
- **Und** „Doku“ öffnet `https://example.org` in einem neuen Tab, und `mi` kann den Text markieren und kopieren

**Szenario: Keine Beschreibung**
- **Gegeben** `entwicklung#1` hat keine Beschreibung
- **Wenn** `mi` und `jb` ihr Fenster öffnen
- **Dann** sehen beide den Leerzustand; `mi` sieht den Stift, `jb` nicht

### US-2

**Die Beschreibung über die API ändern, nachvollziehbar und ohne stilles Überschreiben**

Als Mitarbeiterin `mi`, die ein Skript mit ihrer Sitzung benutzt, möchte ich die Beschreibung mit dem Stand ändern, den ich gelesen habe, damit eine Änderung eines anderen nicht still verloren geht und jede Änderung mit mir und Zeitpunkt in der Historie steht.

**Szenario: Speichern und veralteter Stand**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“
- **Wenn** `mi` die Beschreibung „## Plan“ mit Stand 1 speichert und denselben Aufruf danach noch einmal sendet
- **Dann** gelingt der erste mit Stand 2, eine Zeile in der Historie nennt den neuen Text und `mi`, und beide Boards bekommen je eine Meldung
- **Und** der zweite wird als veraltet abgewiesen, ohne etwas zu schreiben

**Szenario: Zu lang und ohne Recht**
- **Gegeben** `entwicklung#1` in Stand 1
- **Wenn** `mi` 20 001 Zeichen speichert und `jb` (eingeladen) irgendeinen Text
- **Dann** bekommt `mi` „zu lang“ und `jb` „Recht fehlt“; der Stand bleibt 1, die Historie bleibt leer

### US-3

**Mit dem Stift bearbeiten, verwerfen und die Grenze sehen**

Als Mitarbeiterin `mi` möchte ich die Beschreibung im Fenster bearbeiten, mit Strg+Enter speichern und mit Esc verwerfen, damit ich das Board nicht verlasse und nie raten muss, ob mein Text angekommen oder zu lang ist.

**Szenario: Ändern und speichern**
- **Gegeben** das Fenster von `entwicklung#1` mit „## Plan“
- **Wenn** `mi` den Stift wählt, „**Termin**: Freitag“ anhängt und Strg+Enter drückt
- **Dann** zeigt das Fenster „Termin“ fett, der Fokus liegt auf dem Stift, und nach Neuladen steht derselbe Text

**Szenario: Verwerfen**
- **Gegeben** `mi` hat den Stift gewählt und den Text geändert
- **Wenn** `mi` Esc drückt
- **Dann** steht die gespeicherte Fassung da, nichts wurde gesendet, das Fenster ist offen und der Fokus liegt auf dem Stift

**Szenario: Zu lang**
- **Gegeben** `mi` hat den Stift gewählt
- **Wenn** `mi` einen Text mit 20 001 Zeichen einfügt
- **Dann** nennt das Fenster die Grenze von 20 000 Zeichen, Speichern ist gesperrt, und der eingefügte Text ist vollständig im Feld

**Szenario: Schließen mit ungespeichertem Entwurf**
- **Gegeben** `mi` hat den Stift gewählt und den Text geändert
- **Wenn** `mi` das Fenster mit ✕ schließen will
- **Dann** fragt das Fenster „Entwurf verwerfen?“, bleibt offen und der Fokus liegt auf „Weiter bearbeiten“; erst „Entwurf verwerfen“ schließt es

### US-4

**Gleichzeitig schreiben, ohne den Entwurf zu verlieren**

Als Mitarbeiterin `mi` möchte ich merken, dass jemand anders die Beschreibung geändert hat, während ich schreibe, und dann selbst entscheiden, damit weder mein Entwurf noch die fremde Änderung still verloren geht.

**Szenario: Fremde Änderung während des Entwurfs**
- **Gegeben** `mi` hat einen Entwurf der Beschreibung von `entwicklung#1`
- **Wenn** der Superadmin in einer zweiten Sitzung die Beschreibung auf „Neu von sa“ speichert und `mi` danach speichert
- **Dann** sieht `mi` zuerst den Hinweis, dass die Beschreibung inzwischen geändert wurde, und ihr Entwurf bleibt unverändert
- **Und** nach dem Speichern bleibt der Entwurf mit „Meine Fassung speichern“ stehen; wählt `mi` es, steht ihr Text; wählt sie „Neu laden“ oder drückt Esc, steht „Neu von sa“

## Funktionale Anforderungen

- Die Beschreibung ist Markdown und wird im Browser mit dem vorhandenen Renderer (`markdown.js`, A00083) dargestellt: feste Elementliste, nie `img`, Adressen nur `http(s)://` mit Rechner, an jedem Link `target="_blank"` und `rel="noopener"`; alles andere erscheint als Text, auch HTML-Kommentare (`<!-- … -->`, Entscheidung des product-owner 2026-12-02: nichts Unsichtbares in fremdem Text).
- Renderer-Ausgabe gelangt nur über eine Senke in die Seite, die Info-Bereich und Fenster teilen; scheitert die Darstellung, steht der Rohtext als Text.
- Die Beschreibung erscheint im Fenster als eigener Abschnitt von „Inhalt“; scheitert die Darstellung eines Abschnitts, steht in seinem Platz eine Meldung und das übrige Fenster bleibt.
- `GET /api/aufgaben/{guid}` nennt zusätzlich `beschreibung` (Rohtext, `""` ohne Beschreibung), `version` und `darfBearbeiten`.
- `PATCH /api/aufgaben/{guid}` mit `application/json` nimmt `{beschreibung?, version?}`; fehlend heißt „bleibt“, ein unbekanntes Feld ist 400 `anfrage.ungueltig`.
- Die Beschreibung hat höchstens 20 000 Unicode-Codepunkte, Zeilenenden werden zu `\n`, U+0000 ist 400 `beschreibung.ungueltig`, ein unpaariges Ersatzzeichen 400 `anfrage.ungueltig` (R00060, PO 2026-12-03), mehr als 20 000 Codepunkte 400 `beschreibung.zu-lang`; ein leerer Text entfernt die Beschreibung. Der Körper hat höchstens 256 KiB (413 `anfrage.zu-gross`, auch chunked, ohne das Ganze zu puffern).
- Mit `version` prüft der Weg den Stand (409 `aufgabe.veraltet` ohne Inhalt), ohne `version` gewinnt der Letzte; jede Änderung erhöht den Stand um 1 und setzt „geändert am/von“; derselbe Text ändert nichts (kein Stand, keine Historie, keine Meldung).
- Ändern darf, wer auf mindestens einem Board der Aufgabe `bearbeiten` hat, und der Superadmin (ADR-0048, Entscheidung 8-A, vom product-owner am 2026-12-02 bestätigt; `darfBearbeiten` der Leseantwort rechnet dieselbe Regel); nicht sichtbar ist 404 wie unbekannt, sichtbar ohne Recht 403 `recht.fehlt`; ein API-Key ist an diesem Weg 403 `anmeldung.sitzung-erforderlich`, bis I0031 die Key-Wege erweitert; fremde Herkunft ist 403 wie an den übrigen schreibenden Wegen.
- Je Änderung genau eine Zeile `aufgabe.beschreibung` in der Historie mit dem vollen neuen Text, Benutzer und Person per Primärschlüssel; nach dem Speichern genau eine Meldung `aufgabe.geaendert` je Board der Aufgabe, die nur die Kennung der Aufgabe trägt.
- Im Fenster: der Stift erscheint nur mit `darfBearbeiten`; das Feld zeigt den Rohtext und einen Zähler in Codepunkten; Strg+Enter und „Speichern“ senden genau einmal, während des Sendens ist das Bearbeiten gesperrt; Esc im Feld verwirft den Entwurf und schließt das Fenster nicht; eine Abweisung lässt den Entwurf mit Meldung stehen; weicht der Entwurf vom gespeicherten Text ab und wird nicht gesendet, fragen ✕, Zurück-Taste und Adresswechsel inline „Entwurf verwerfen?“ (Fenster bleibt offen, Fokus auf „Weiter bearbeiten“, Esc in der Rückfrage wirkt wie dieser Knopf, „Entwurf verwerfen“ führt den Wunsch aus, bei Zurück und Adresswechsel bleibt die Adresse des Fensters, solange die Rückfrage steht); Neuladen und Tab-Schließen lösen den nativen Browserhinweis aus, ohne eigenen Text.
- Eine Meldung zur eigenen Aufgabe liest das Fenster nach und überschreibt nie einen offenen Entwurf (Hinweis „geändert“); bei 409 bleibt der Entwurf mit „Meine Fassung speichern“ und „Neu laden“, außer die Beschreibung ist seit Beginn des Entwurfs unverändert — dann sendet das Fenster ohne Rückfrage erneut.

### Wortlaute (bindend, vom product-owner am 2026-12-02 mit dem Artboard D0011 freigegeben)

| Stelle | Wortlaut |
|---|---|
| Stift (Name und Tooltip, nur mit `darfBearbeiten`) | „Beschreibung bearbeiten“ |
| Leerzustand (mit und ohne Recht gleich) | „Noch keine Beschreibung.“ |
| Feldbeschriftung, Zähler, Hilfe | „Beschreibung (Markdown)“ · „28 von 20 000 Zeichen“ · „Strg + Enter speichert · Esc verwirft.“ |
| Knöpfe | „Verwerfen“ · „Speichern“ |
| Zu lang (am Feld, auch bei 400 `beschreibung.zu-lang` und 413) | „Die Beschreibung darf höchstens 20 000 Zeichen haben.“ |
| Senden (Status) | „Beschreibung wird gespeichert …“, Knopf „Speichert …“ |
| 400 `beschreibung.ungueltig` | „Der Text enthält ein ungültiges Zeichen. Prüfe deine Eingabe.“ |
| 403 | „Du darfst diese Beschreibung nicht mehr ändern. Dein Entwurf bleibt erhalten.“ |
| 404 | „Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.“ |
| 5xx, Abbruch, alles Übrige (401 behandelt der Rahmen) | „Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.“ |
| Hinweis „geändert“ (Status, bewegt Fokus und Eingabe nicht) | „Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.“ |
| Konflikt nach 409 | „Die Beschreibung wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Text.“ mit „Neu laden“ und „Meine Fassung speichern“ |
| Rückfrage beim Schließen | „Entwurf verwerfen?“ · „Deine Änderungen sind noch nicht gespeichert.“ · „Weiter bearbeiten“ (Startfokus) · „Entwurf verwerfen“ |
| Rohtext-Rückfall (Status) | „Die Formatierung konnte nicht angezeigt werden. Hier ist der Originaltext.“ |
| Abschnitt nicht darstellbar (am Platz des Abschnitts) | „Dieser Abschnitt konnte nicht angezeigt werden.“ |
| Zusatz an jedem Link für Hilfstechnik | „ (öffnet in einem neuen Tab)“ |

## Nicht-funktionale Anforderungen

- Sicherheit: Neue Senke für Fremdtext (Beschreibung als Markdown) und neuer schreibender Weg mit Rechten, Körpergrenze und Herkunftsprüfung. Die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0102.md` (deckt I0102 und I0103) entsteht vor dem Bau (security-reviewer); Kandidaten aus ADR-0048: G3 Rechte am `PATCH`, G4 Körper (Länge, chunked, Form, unbekannte Felder), G5 Herkunft, G6 gespeichertes XSS mit maskierten Formen, G7 Renderer-Last, G9 Stand bei gleichzeitigem Schreiben, G10 Meldung ohne Inhalt und nur an Boards der Aufgabe, G11 Text nicht im Protokoll. Durchsetzung: `HtmlSenkenTests` nennt genau die eine Senke.
- Arbeit begrenzt: Das Lesen kostet weiter eine feste Zahl von Abfragen (wie R00042); Meldungen werden am Meldeort gezählt (je Board eine, bei jeder Abweisung keine). Keine Wanduhrgrenze im Gate; Antwortzeiten (p95 unter 300 ms, Leitplanke 12) werden in der Lastmessung abgenommen.
- Protokoll: je Änderung eine Zeile mit Aufgabe, Feld, Stand und Länge, nie der Text (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus bleibt im Fenster (auch mit Feld), hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen des Fensters; Meldungen je Feld zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, Fehlermeldungen, veraltete Antworten); Wortlaute und Gestalt aus dem freigegebenen Artboard D0011.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K1, K5) und Browser-Eigenes (DOM-Sicherheit, Tastatur, Fokus, Zähler, Sendesperre, Konflikt). Alle Kriterien sind heute rot: `GET /api/aufgaben/{guid}` liefert weder `beschreibung` noch `version`, einen `PATCH`-Weg und einen Abschnitt „Beschreibung“ gibt es nicht (geprüft auf `karte/102` nach dem Merge von `karte/99`). Wortlaute der Meldungen stehen in der Tabelle „Wortlaute“ und stammen aus dem vom product-owner freigegebenen Artboard D0011.

### Beschreibung als Markdown lesen (I0102)

- [ ] **K1** Gegeben `mi` hat für `entwicklung#1` die Beschreibung `<script>window.__x=1</script> **fett**` mit Überschrift `## Plan`, Tabelle „Schritt | Wer“ mit zwei Zeilen, zweistufiger Liste, Codeblock mit `<b>x</b>` und `[Doku](https://example.org)` gespeichert, wenn `mi` das Fenster öffnet, dann steht `<script>window.__x=1</script>` als Text da und `window.__x` bleibt ungesetzt, „fett“ ist fett, Überschrift, Tabelle (zwei Spalten, zwei Zeilen) und Liste (zweite Ebene unter der ersten) erscheinen als solche, `<b>x</b>` steht im Code als Text, „Doku“ ist ein Link auf `https://example.org/` mit `target="_blank"` und `rel="noopener"`, und eine Auswahl über die Beschreibung liefert den sichtbaren Text (Positivkontrolle: sie enthält „fett“). (Browser, Hot Path)
- [ ] **K2** Gegeben die Beschreibungen `[x](javascript:alert(1))`, `[x](JaVaScRiPt:alert(1))`, `[x](jav&#x61;script:alert(1))`, `[x](data:text/html,x)`, `[x](//evil.example)`, `[x](mailto:a@b.example)`, `![b](https://x.example/y.png)`, `<img src=x onerror="window.__x=1">`, `<!-- k -->` und die Belegliste feindlicher Texte aus ADR-0030 (mindestens 34 Eingaben), wenn das Fenster je eine zeigt, dann gibt es kein `img`, kein Skript und keinen Dialog, jedes Element stammt aus der festen Liste von A00083, und jeder Link zeigt auf `http://` oder `https://` mit Rechner und trägt `rel="noopener"` — abgetastet über die ganze Liste, nicht an Beispielen (Positivkontrolle: `https://example.org` wird ein Link, `window.__x` steht im gesendeten Text). (Browser, DOM-Sicherheit, eine Seite)
- [ ] **K3** Gegeben `entwicklung#1` ohne Beschreibung, wenn `mi` (bearbeiten) und `jb` (eingeladen) ihr Fenster öffnen, dann steht bei beiden der Leerzustand, bei `mi` mit Stift, bei `jb` ohne; `GET /api/aufgaben/<guid>` liefert `beschreibung: ""`, `version: 1` und `darfBearbeiten` `true` für `mi` (auch wenn die Aufgabe zusätzlich auf „Personal“ liegt), `false` für `jb`, `true` für den Superadmin; nach dem Speichern von „## Plan\n😀“ liefert es genau diesen Rohtext; die übrigen Felder und Fehler aus R00042 bleiben gleich, ebenso die Zahl der Abfragen bei 1, 10 und 30 Zuständigen und Boards. (Akzeptanztest über den API-Treiber, Zähler an den Lesestellen; Browser für Leerzustand und Stift)
- [ ] **K4** Gegeben eine Beschreibung mit einer Tabelle von 50 Spalten × 100 Zeilen, eine mit 8 Listenebenen, eine aus 20 000 `*` und eine mit einer Zeile aus 20 000 Zeichen ohne Leerraum, wenn das Fenster je eine zeigt, dann ist sie lesbar da, das Fenster schließt danach mit Esc, die Zahl der erzeugten Elemente ist höchstens die Zahl der Eingabezeichen (Beispiel: die Tabellenzeile `|a|…|a|` mit 50 Zellen hat 101 Zeichen und ergibt 51 Elemente, 50 Zellen und eine Zeile), und bei 360 und 320 px scrollt nur Tabelle bzw. Code in ihrer Hülle waagerecht, nicht das Fenster; scheitert die Darstellung eines Abschnitts, steht in seinem Platz eine Meldung (bei der Beschreibung der Rohtext als Text), und Kopf, Boards und Spalten, Zuständige und die übrigen Abschnitte bleiben sichtbar (Positivkontrolle: ohne Fehler erscheint der Abschnitt). (Browser; Fehlerpfad über einen Test-Abschnitt, der wirft)

### Beschreibung bearbeiten (I0103)

**Im Fenster (F0004)**

- [ ] **K5** Gegeben das Fenster von `entwicklung#1` mit „## Plan“ bei `mi`, wenn `mi` den Stift wählt, „**Termin**: Freitag“ anhängt und Strg+Enter drückt, dann geht genau eine Änderung mit Stand 1 an den Server, das Fenster zeigt „Termin“ fett, der Fokus liegt sichtbar auf dem Stift, und nach Neuladen steht derselbe Text; wählt `mi` danach erneut den Stift, ändert den Text und drückt Esc, wird nichts gesendet, die gespeicherte Fassung steht da, das Fenster ist offen und der Fokus liegt auf dem Stift, ein zweites Esc schließt das Fenster; während des Bearbeitens führt Tab vom letzten Bedienelement an den Anfang des Fensters und Umschalt+Tab vom ersten ans Ende. (Browser, Hot Path)
- [ ] **K6** Gegeben `mi` hat den Stift gewählt, wenn `mi` 20 000 × „😀“ einfügt, dann zeigt der Zähler 20 000 von 20 000 und Speichern ist frei; mit einem weiteren Zeichen (20 001) steht die Grenze als Meldung am Feld und als Ansage, Speichern ist gesperrt, nichts wird gesendet und der Text ist vollständig im Feld (kein Abschneiden, auch beim Einfügen von 25 000 Zeichen); bei einem Server, der 2 s braucht, senden Doppelklick auf „Speichern“ und zweimal Strg+Enter genau eine Änderung, währenddessen sind Feld und Speichern gesperrt; weist der Server ab (400) oder antwortet er 500 bzw. bricht die Verbindung ab, bleibt der Entwurf mit Meldung stehen und der Fokus im Feld, ein erneutes Speichern gelingt; schließt `mi` das Fenster oder öffnet eine andere Aufgabe während des Sendens, zeigt die späte Antwort nichts. Rechenbeispiel: „😀“ ist ein Codepunkt aus zwei UTF-16-Einheiten — 20 000 × „😀“ zählen 20 000, obwohl die Länge des Feldwerts im Browser 40 000 ist. (Browser mit verzögertem Server)
- [ ] **K7** Gegeben `mi` hat einen Entwurf der Beschreibung von `entwicklung#1`, wenn der Superadmin in einer zweiten Sitzung „Neu von sa“ speichert, dann erscheint bei `mi` ohne Neuladen der Hinweis, dass die Beschreibung inzwischen geändert wurde, und der Entwurf bleibt Zeichen für Zeichen; speichert `mi` danach, bleibt der Entwurf mit „Meine Fassung speichern“ stehen, das ihren Text mit dem neuen Stand speichert (danach Stand 3, ihr Text steht da), „Neu laden“ und Esc verwerfen den Entwurf und zeigen „Neu von sa“; hat `mi` keinen Entwurf, zeigt ihr Fenster „Neu von sa“ ohne Neuladen. (Browser, zwei Sitzungen)

- [ ] **K11** Gegeben `mi` hat den Stift gewählt und den Text geändert, wenn `mi` ✕ wählt, die Zurück-Taste drückt oder zu einer anderen Aufgabe wechselt, dann bleibt das Fenster offen, die Adresse bleibt die der Aufgabe, „Entwurf verwerfen?“ steht da mit dem Fokus auf „Weiter bearbeiten“ (Esc dort und der Knopf stellen Feld, Cursor und Text her, nichts wird gesendet), und „Entwurf verwerfen“ führt den Wunsch aus (✕ schließt, Zurück geht zurück, der Wechsel öffnet die andere Aufgabe); ist der Entwurf gleich dem gespeicherten Text oder wird gerade gesendet, schließt ✕ ohne Rückfrage; Neuladen mit geändertem Entwurf löst `beforeunload` aus, ohne Änderung nicht. (Browser, Tastatur, Fokus; auf `dialog` und `beforeunload` hören)

**Über die API (F0003)**

- [ ] **K8** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“, wenn `mi` `{beschreibung: "## Plan", version: 1}` sendet, dann ist die Antwort 200 mit `beschreibung` „## Plan“ und `version` 2, die Historie hat genau eine Zeile `aufgabe.beschreibung` mit „## Plan“, Benutzer und Person von `mi` (per Primärschlüssel, nicht Kürzel) und ohne alten Wert, und nach dem Speichern geht genau je eine Meldung `aufgabe.geaendert` an „Entwicklung“ und „Personal“, die nur die Kennung der Aufgabe trägt; derselbe Aufruf mit Stand 1 noch einmal → 409 `aufgabe.veraltet`, nichts geschrieben, keine Meldung; „## Plan“ mit Stand 2 → 200, Stand bleibt 2, keine Zeile, keine Meldung; ohne Stand → gespeichert (der Letzte gewinnt); `""` → Beschreibung entfernt, das Fenster zeigt den Leerzustand. Rechenbeispiel: Stand 1 → speichern → 2; erneut mit 1 → 409; gleicher Text mit 2 → bleibt 2; anderer Text ohne Stand → 3. (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler; Akzeptanztest über den API-Treiber)
- [ ] **K9** Gegeben `entwicklung#1` in Stand 1, wenn `mi` 20 000 × „😀“ maskiert als `😀` sendet, dann 200 (12 Byte je Zeichen = 240 000 Byte plus Hülle, unter 262 144); 20 001 Zeichen → 400 `beschreibung.zu-lang`; U+0000 → 400 `beschreibung.ungueltig`, ein einzelnes `\ud83d` → 400 `anfrage.ungueltig` (R00060, PO 2026-12-03); `a\r\nb` wird als `a\nb` gespeichert; Content-Length 262 145 und chunked 1 MiB → 413 `anfrage.zu-gross`, ohne das Ganze zu lesen (gelesene Bytes höchstens 256 KiB, gezählt); kein JSON-Objekt → 400 `anfrage.ungueltig`, anderer Inhaltstyp → 415; unbekanntes Feld `nummer` → 400 `anfrage.ungueltig`; `version: "1"` → 400 `version.ungueltig`; in jedem Abweisfall bleibt Stand 1, keine Historienzeile, keine Meldung. (Akzeptanztest über den API-Treiber; Unit für die Prüfregel mit 20 000 und 20 001 Zeichen außerhalb der Grundebene)
- [ ] **K10** Gegeben `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn sie geändert werden sollen, dann bekommt `jb` an `entwicklung#1` 403 `recht.fehlt`, `mi` an „Gehalt prüfen“ und an der unbekannten Kennung je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge; ohne Sitzung 401 `anmeldung.erforderlich`, mit API-Key 403 `anmeldung.sitzung-erforderlich`, mit Sitzung und fremdem `Origin` bzw. `Sec-Fetch-Site: cross-site` 403 wie an den übrigen schreibenden Wegen; `mi` ändert `entwicklung#1`, obwohl sie zusätzlich auf „Personal“ liegt; das Protokoll nennt Aufgabe, Feld, Stand und Länge, aber nie den Text (Markenwort als Beschreibung; Positivkontrolle: die Marke steht im gesendeten Wert). (Akzeptanztest über den API-Treiber; Integration für das Protokoll)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, A00098, A00099, A00100 und A00083:

- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_aufgabe_beschreibung.sql` (heute `0017`, zum Bauzeitpunkt über alle Zweige prüfen).
- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/Lesen/` (Beschreibung, Stand, Bearbeitungsrecht mitlesen) und neu `Source/KanbanE.BL/Aufgaben/Aendern/` (Prüfregel, Repository-Schreiben, Interactor `AufgabeAendern`); Historienzeile über `Ereignisse` (A00026), Meldung über den Ereignisverteiler (A00080).
- Host: `Source/KanbanE.Web/Aufgaben/` — `PATCH /api/aufgaben/{guid}` neben dem Leseendpunkt (dünner Adapter), Leseantwort um drei Felder.
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-beschreibung.js` (+ `.css`) am Rahmen, gemeinsame Senke `markdown-senke.js` (Vorschlag), Änderungen in `aufgabe-fenster.js` (Fokusfalle, Fehlerpfad je Abschnitt, Esc-Rangfolge) und `info-bereich.js` (Senke statt eigener Zeile), Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/` und `Architektur/HtmlSenkenTests.cs`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Beschreibung“ — fehlt heute, der gestalter zeichnet ihn (gerendert, leer mit und ohne Stift, im Bearbeiten mit Zähler, zu lang, Senden, abgewiesen, Konflikt, Hinweis „geändert“, Fehler eines Abschnitts), Freigabe durch den product-owner vor dem Bau von B0489 und F0004.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0102.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (I0102: B0485–B0492, F0003: B0493–B0499, F0004: B0500–B0503); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. F0003 braucht aus I0102 nur die Migration (B0485) und kann gebaut werden, während der gestalter den Abschnitt „Beschreibung“ zeichnet.

1. **Beschreibung lesen** (I0102)
   - 1.1 Migration `AufgabeBeschreibung` und `Aufgabe.Version` (B0485)
   - 1.2 Beschreibung und Stand mitlesen (B0486), Leseantwort um `beschreibung`, `version`, `darfBearbeiten` (B0487)
   - 1.3 Eine Senke für Renderer-Ausgabe, Info-Bereich zieht um (B0488)
   - 1.4 Abschnitt „Beschreibung“ lesend (B0489), feindliche und große Beschreibungen (B0490), Fehlerpfad je Abschnitt (B0491)
   - 1.5 Testsprache, Treiber, Testfälle (B0492)
2. **Beschreibung über die API ändern** (F0003)
   - 2.1 Prüfregel (B0493), Änderungsanfrage lesen mit Körpergrenze (B0494)
   - 2.2 Schreiben mit Stand (B0495), Historienzeile (B0496)
   - 2.3 Interactor `AufgabeAendern` mit Rechten, Transaktion, Meldungen nach dem Commit, Protokoll (B0497)
   - 2.4 Adapter `PATCH /api/aufgaben/{guid}` (B0498), Testfälle (B0499)
3. **Beschreibung im Fenster bearbeiten** (F0004)
   - 3.1 Bearbeiten öffnen, zählen, verwerfen, Fokusfalle (B0500)
   - 3.2 Speichern mit Sendesperre und Fehlerpfaden (B0501)
   - 3.3 Konflikt und Änderung während des Entwurfs (B0502)
   - 3.4 Testfälle (B0503)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Aufgabenleseendpunkt` und `Aufgabenleseantwort` (drei Felder mehr); neuer Änderungsendpunkt daneben; `AufgabeLesen` (Bearbeitungsrecht); Rahmen `kanbanE.aufgabenfenster.abschnitt(…)`; `info-bereich.js:116` (Senke); Tastenregister Ort „Fenster“ (A00034); Strom-Anschluss `beiEreignis("aufgabe.geaendert", …)` (A00084); API-Beschreibung und `/api/endpunkte`.

- `Beschreibung` (DTO, immutable) — normalisierter Text bis 20 000 Codepunkte; leer erlaubt.
- `Beschreibungspruefung` (Operation, pur) — Text → `Beschreibung` oder `Beschreibungsgrund` (`ZuLang`, `Ungueltig`).
- `Aenderungsanfrage` (DTO, immutable) — `Beschreibung?`, `Version?`; I0101 ergänzt Titel, Klasse, Labels, Fälligkeit.
- Schreiben im Repository des Topics `Aufgaben` (Operation, Ressourcenzugriff) — Aufgabe mit `UPDLOCK` lesen, Beschreibung und Stand schreiben gegen den Stand.
- `AufgabeAendern` (Integration, Interactor) — `AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Aenderungsanfrage, ct)` → `Geaendert(Aufgabenbild) | Unveraendert(Aufgabenbild) | Ungueltig(Grund) | NichtGefunden | OhneBearbeitungsrecht | Veraltet` (A00099).
- Bearbeitungsrecht (Operation) — eine Regel „`bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin“, genutzt von `AufgabeLesen` und `AufgabeAendern`.
- Oberfläche: `zeigeMarkdown(ziel, text)` (die eine Senke); Modul der Beschreibung meldet sich mit `abschnitt({name: "beschreibung", reihenfolge, zeige})` an.

### Änderungen an bestehenden Klassen

- `Aufgabenleseantwort`, `Aufgabenbild`, Lese-Repository: `beschreibung`, `version`, `darfBearbeiten`.
- `EreignisRepository`: `AufgabeGeaendertAnhaengenAsync(tx, …)` für `aufgabe.beschreibung`.
- `aufgabe-fenster.js`: `halteDenFokusImFenster` um `textarea`, `input`, `select`; `zeigeAbschnitte` mit Fehlerpfad je Abschnitt; `cancel` (Esc) gibt einen offenen Entwurf zuerst an den Abschnitt.
- `info-bereich.js`: Renderer-Ausgabe über die gemeinsame Senke; `HtmlSenkenTests` nennt die neue Zeile statt `info-bereich.js:116`.

## Tests

Nach `test-pyramide`: Die Kriterien K8 bis K10 laufen als Integrationstests gegen den Interactor `AufgabeAendern` und als Akzeptanztests über den API-Treiber; K3 über den API-Treiber für die Felder, der Browser nur für Leerzustand und Stift. Browser-Tests für den Hot Path (K1 lesen, K5 bearbeiten) und Browser-Eigenes (K2 DOM-Sicherheit, K4 Darstellung und Fehlerpfad, K6 Zähler und Sendesperre, K7 Konflikt, K11 Rückfrage beim Schließen).

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Beschreibungspruefung` — Codepunkte, Normalisierung der Zeilenenden, U+0000, unpaarige Ersatzzeichen, Grenze 20 000/20 001 (auch außerhalb der Grundebene).
- Zähler im Browser (Modul ohne Browser) — dieselben Grenzen wie die Prüfregel, größter und kleinster zulässiger Wert **beider** Seiten.

**Integration:** Schreiben mit Stand, Wettlauf über einen Haken zwischen Lesen und Schreiben, Historienzeile, Transaktion mit Haken nach der Historienzeile, Meldungen gezählt am aufzeichnenden Verteiler, Protokoll ohne Text mit Positivkontrolle.
**E2E:** K1, K2, K4 bis K7 und K11 durch die Oberfläche; ein verzögert antwortender Server nur für K6; zwei Browser-Kontexte für K7.

## Abhängigkeiten

- Abhängig von: I0099 Aufgabe über ihre Adresse öffnen (R00042, auf `karte/99` in den Reviews — dieser Zweig enthält es per Merge); F0003 braucht die Migration aus I0102, F0004 braucht F0003; die Oberfläche braucht den Abschnitt „Beschreibung“ im Artboard D0011.
- Blockiert: I0101 Felder der Aufgabe bearbeiten (erweitert denselben `PATCH`-Weg, Stand und Meldung), I0105 Kommentieren und I0104 Teilaufgaben pflegen (nutzen die Senke und das Muster Entwurf/Konflikt).

**Umfang (Zählung aus der WBS, Richtwerte, ungemessen):** I0102: 8 Bubbles · 14 h klar + 2–4 h unklar (1 Bubble). F0003: 7 Bubbles · 8 h klar + 6–12 h unklar (3 Bubbles). F0004: 4 Bubbles · 2 h klar + 6–12 h unklar (3 Bubbles). Zusammen 19 Bubbles · 24 h klar + 14–28 h unklar. Nicht enthalten: Abschnitt „Beschreibung“ im Artboard D0011 (gestalter), Angriffsmatrix (security-reviewer).

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung; alle stehen auch in der WBS unter „Offene Fragen“. Die Fragen an den product-owner (HTML-Kommentare, Schreibrecht, Schließen mit geändertem Entwurf) sind am 2026-12-02 beantwortet und stehen in den Funktionalen Anforderungen, den Wortlauten und K11.

- **Adressen `mailto:`** (architekt): Der Auftrag der Karte nennt Links „http/https/mailto“, der gemeinsame Renderer lässt nur `http(s)` zu. Empfehlung: bei `http(s)` bleiben, `mailto:` erscheint als Text; eine Erweiterung wäre eine Änderung von ADR-0030/A00083 mit eigener Probe.
- **Bearbeitungsrecht in der Leseantwort** (architekt): Empfehlung: Feld `darfBearbeiten` in `GET /api/aufgaben/{guid}`, A00098 nachziehen.
- **Begriff „Version“** (fachspezialist): D00049 meint die Release-Version; Empfehlung: im Fachtext „Stand der Aufgabe“, im API-Feld `version`.

## Manuelle Vorbereitungstätigkeiten

- Abschnitt „Beschreibung“ im Artboard D0011 durch den gestalter, Freigabe durch den product-owner, vor dem Bau von B0489 und F0004 — erteilt am 2026-12-02 (mit einer Änderung und zwei Ergänzungen der Wortlaute).
- Angriffsmatrix `Angriffsmatrix-I0102.md` durch den security-reviewer vor dem Bau.

## Manuelle Nachbereitungstätigkeiten

- A00098 und A00099 um `darfBearbeiten` und den tatsächlichen Umfang des `PATCH` nachziehen (architekt).
- Glossar: „Stand der Aufgabe“ bzw. Abgrenzung in D00049 (fachspezialist).

## Warum löst diese Anforderung das Problem?

Nach Karte #99 öffnet sich jede Aufgabe als Fenster, zeigt aber nur Nummer, Titel, Boards und Zuständige — der Betreiber kann darin nicht festhalten, was zu tun ist, und Agenten der Factory haben keinen Ort für Kriterien und Kontext. Wenn die Beschreibung als Markdown erscheint und über Stift und `PATCH` änderbar ist, tragen Menschen und Agenten die Arbeit einer Karte dort ein, wo sie gelesen wird, und das Fenster wird zum Arbeitsplatz statt zur Visitenkarte. Weil Stand, Historie und Meldung je Board einmal im Topic `Aufgaben` entstehen, verliert niemand still einen Entwurf, und I0101 baut die übrigen Felder auf denselben Weg. Weil fremder Text nur durch den einen Renderer und die eine Senke geht, führt die Beschreibung eines Agenten in keinem Browser Code aus. Die Beschreibung ist der Hebel vor den Einzelfeldern, weil sie den meisten Inhalt einer Aufgabe trägt (Schnitt S2 des architekt).

## Missing-Docs

- Chunked-Körper mit 413 ohne Puffern: Vorbild ist der Info-Weg (`BoardInfoEndpunkt`); ob dieselbe Grenze für `PATCH` ohne Änderung des gemeinsamen Helfers greift, ist am laufenden Programm nicht erprobt (B0494, unklar).
- „Höchstens so viele Elemente wie Eingabezeichen“ (K4) ist eine Hypothese aus dem Aufbau des Renderers (jedes Element braucht mindestens ein Zeichen der Eingabe), nicht gemessen; die Belegliste aus ADR-0030 nennt nur „Ausgabe in der Größenordnung der Eingabe“.

## Notizen

**Optionen (Schnitt der Karte #102):**

| Option | Komplexität | Testbarkeit | Risiko | Wahl |
|---|---|---|---|---|
| A I0102 ohne Feature (8 Bubbles), I0103 mit zwei Features (API 7, Fenster 4), eine Anforderung | mittel | der Schreibweg ist ohne Artboard prüfbar, Lesen über `PATCH` herstellbar | gering; F0003 läuft, während der gestalter zeichnet | **gewählt** |
| B zwei Anforderungen, je Interaction eine | gering | Lesen nur über die Testumgebung herstellbar, bis I0103 steht | Karte und Anforderungen spalten sich; das Gegeben von I0102 wäre nicht über die Anwendung herstellbar | verworfen: der Auftrag verlangt eine Anforderung, der architekt bündelt aus diesem Grund |
| C I0103 ohne Features (11 Bubbles) | gering | ein Block | über der Faustregel von etwa acht Bubbles; das Artboard blockiert auch den API-Teil | verworfen |

**Technikwahl Renderer:** entschieden in ADR-0048 (Entscheidung 6-A: vorhandener Renderer im Browser über eine Senke; 6-C Rendern auf dem Server mit Markdig verworfen, schon in ADR-0030 Entscheidung 4) — keine offene Frage an den architekt.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** aufgenommen: „😀“ als ein Zeichen (K6, K9), genau 20 000 und 20 001 (K6, K9), leerer Text entfernt (K8), derselbe Text ändert nichts (K8), Aufgabe zusätzlich auf einem Board ohne Recht (K3, K10), späte Antwort nach dem Schließen (K6), Esc schließt das Fenster nicht (K5). Verworfen: Beschreibung nur aus Leerraum (ADR-0048 regelt nur „leer“; gespeichert wie geschrieben), stilles Wiederholen nach 409 bei unverändertem Feld als Kriterium (über die Anwendung erst mit I0101 herstellbar; steht in B0502 und den funktionalen Anforderungen). Offene Frage: Schließen mit geändertem Entwurf (oben).

**Hinweise aus dem Review von #99** (`99-code-reviewer-1`, Sollte 3 und 4): Fokusfalle für Formularfelder (B0500) und Fehlerpfad je Abschnitt (B0491) sind eingeplant; „`ansicht()` ohne Leser, fester Reiter“ gehört I0100.
