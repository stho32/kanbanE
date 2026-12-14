---
id: R00141
status: Neu
datum: 2026-12-14
ursprung: Bug-Report
ursprungslauf: R00005
---

# R00141: Sitzungsende verwirft alle Boardinhalte im Browser (#301)

## Beschreibung

`mi` öffnet das Board „Personal“, geht über „Alle Boards“ zur Übersicht und meldet sich ab. Danach meldet sich `jb` im selben Tab an, ohne dass die Seite neu geladen wird. Sichtbar ist korrekt nur „Entwicklung“. Im versteckten Teil der Seite stehen aber weiter Aufgabentitel, Herkunft, Klassenbezeichnung, Spaltenname und Info von „Personal“: 17 Fundstellen nach dem Abmelden und nach der Anmeldung, 16 nach dem Öffnen des Umschalters. Dazu bleiben im Browserspeicher Schlüssel mit dem Slug von „Personal“. Ein anderes Konto im selben Browser kann so fremde Inhalte lesen.

Erwartet: Bei jedem Sitzungsende (Abmelden, Ablauf, 401, Widerruf auf dem Server) verwirft die Oberfläche Boardinhalt, Info, Auswahl, Übersicht und die boardbezogenen Speicherschlüssel, bevor das Anmeldeformular erscheint. R00005 sagt das schon: „Das Abmelden verwirft den Zustand der Seite“ (Funktionale Anforderungen) und „sieht … die Anmeldeseite und keine Daten“ (Kriterium Abmelden). Gebaut wurde nur das Verstecken.

Zahlt ein auf: [Vision](R00000-vision.md) — Benutzer mit Rechten je Board: jeder sieht nur, wofür er Rechte hat.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)

## User Stories

### US-1
**Nach dem Abmelden liest das nächste Konto nichts vom vorigen**

Als Bestandsbenutzerin `mi`, die sich an einem geteilten Rechner abmeldet, möchte ich, dass nach meinem Abmelden nichts von meinen Boards in der Seite oder im Browser bleibt, damit der nächste Mensch an diesem Browser nur seine eigenen Boards lesen kann.

**Szenario: Abmelden über „Alle Boards“, dann Anmeldung eines anderen Kontos**
- **Gegeben** `mi` hat Recht auf „Personal“ mit der Aufgabe „Marker-Aufgabe-P7“ (Herkunft „Marker-Herkunft-P7“) in der Spalte „Marker-Spalte-P7“, der Klasse „Marker-Klasse-P7“ und der Info „Marker-Info-P7“; `jb` hat Recht nur auf „Entwicklung“ mit drei Aufgaben
- **Wenn** `mi` „Personal“ öffnet, über „Alle Boards“ zur Übersicht geht, sich abmeldet und `jb` sich ohne Neuladen im selben Tab anmeldet und den Umschalter öffnet
- **Dann** steht ab „Abgemeldet.“ in keinem Schritt einer der fünf Marker oder der Slug von „Personal“ in der Seite, auch nicht versteckt, und nicht im Browserspeicher
- **Und** `jb` sieht „Entwicklung“ mit seinen drei Aufgaben

**Szenario: Sitzung endet mitten im Board**
- **Gegeben** wie oben, `mi` hat „Personal“ mit offener Info geöffnet
- **Wenn** ihre Sitzung auf dem Server endet und die nächste Anfrage mit 401 antwortet
- **Dann** steht ab der Anmeldeseite kein Marker von „Personal“ in der Seite oder im Browserspeicher
- **Und** meldet sich `mi` wieder an, kehrt sie zu „Personal“ zurück und sieht ihre Inhalte neu geladen (Rückkehr nach R00005)

**Szenario: Abmelden schlägt fehl (Grenze)**
- **Gegeben** `mi` hat „Personal“ geöffnet, und das Abmelden endet mit 503
- **Wenn** sie auf „Abmelden“ klickt
- **Dann** bleibt „Personal“ unverändert stehen und die Meldung aus R00005 („Abmelden hat nicht geklappt. …“) erscheint — verworfen wird erst nach der Antwort 204 oder 401

**Szenario: Abmelden, wenn die Sitzung schon abgelaufen ist** (Ergänzung 2026-12-14)
- **Gegeben** `mi` hat „Personal“ geöffnet, und ihre Sitzung ist auf dem Server schon beendet
- **Wenn** sie auf „Abmelden“ klickt und das Abmelden mit 401 antwortet
- **Dann** erscheint die Anmeldeseite mit „Deine Sitzung ist abgelaufen.“ statt „Abmelden hat nicht geklappt. …“, und ab da steht kein Marker von „Personal“ in der Seite oder im Browserspeicher

**Szenario: Antwort aus der alten Sitzung trifft spät ein** (Ergänzung 2026-12-14)
- **Gegeben** `mi` öffnet „Personal“, und die Antwort mit den Aufgaben von „Personal“ ist noch unterwegs
- **Wenn** `mi` sich abmeldet, `jb` sich im selben Tab ohne Neuladen anmeldet und erst danach die Antwort eintrifft
- **Dann** zeichnet sie nichts: `jb` sieht nur „Entwicklung“, und kein Marker von „Personal“ steht in der Seite

## Ursachenanalyse

### Root Cause
- Es gibt bereits **ein** Tor: alle 49 Wege zum Anmeldeformular in 27 Dateien laufen durch `anmeldung.zeigeAnmeldeseite` (`Source/KanbanE.Web/wwwroot/anmeldung.js:18`). Es ruft eine feste Liste von 23 Funktionen (`anmeldung.js:20–42`). Die Liste ist unvollständig, und zwei ihrer Einträge verstecken nur:
  - `boardsicht.verberge` (`board-sicht.js:70–84`) setzt Variablen zurück und ruft `zeigeZustand("", [])`, leert aber `bahnen`, Titelzeile und Chips nicht.
  - `infoBereich.schliesse` (`info-bereich.js:93–103`) setzt `hidden`, lässt Ausgabe, Feld und Editor gefüllt.
  - Boardwechsel (`board-wechsel.js`, Liste, Suchfeld, `board-aktuell`) und Board-Anlegen (`board-anlegen.js:40` hat ein `verwirf`, das niemand ruft) fehlen in der Liste; `navigation.board` (`navigation.js:46`) bleibt stehen.
- Browserspeicher: `info-lage.js:25`, `spaltenlage.js:53` und `teilaufgaben-lage.js:24` schreiben `kanbanE.info.<slug>`, `kanbanE.spalten.<slug>` und `kanbanE.teilaufgaben.ausgeblendet`; niemand entfernt sie beim Sitzungsende.
- Ausgeschlossen: Server und Cookie (R00005, ADR-0012) — die Sitzung endet auf dem Server korrekt, `GET /api/wer` antwortet 401; der Befund liegt nur im Browser. Der Kartendiff von #90 ändert `wwwroot` nicht; der Fehler besteht seit I0014.

### Betroffene Komponenten
- `anmeldung.js` (Tor-Aufruf), `board-sicht.js`, `info-bereich.js`, `board-wechsel.js`, `board-anlegen.js`, `navigation.js`, `info-lage.js`, `spaltenlage.js`, `teilaufgaben-lage.js`; neu `sitzungsende.js` ([A00150](../Dokumentation/Architektur/A00150-sitzungsende-der-oberflaeche.md))

## Lösungsvorschlag

### Langfristige Lösung
ADR-0095 Variante A: ein Baustein `sitzungsende.js` mit `registriere(name, verwirf)`, `registriereSpeicher(praefix)` und `beende()`. Jedes Modul mit sitzungsgebundenem Zustand meldet sein `verwirf` beim Laden selbst an; die drei Zugriffsstellen des Browserspeichers melden ihre Präfixe an. `zeigeAnmeldeseite` ruft nur noch `beende()`; die erfolgreiche Anmeldung ruft `beende()` zusätzlich vor dem ersten Zeichnen. Ein `verwirf` entfernt Inhalt (Text, Werte, Attribute mit Inhalt, Kinder, offene Dialoge, Timer, Ströme) — `hidden` allein genügt nie. Ausnahme im Speicher nur `kanbanE.anzeige` (Thema, Gerätewahl ohne Inhalt). Die Lage je Gerät (zugeklappte Spalten, Info-Lage, ausgeblendete Teilaufgaben) geht bei jedem Sitzungsende verloren, auch bei gleichem Konto (PO #301 (1)).

### Alternative Ansätze
- **Lokaler Fix** (fehlende Aufrufe in die Liste von `zeigeAnmeldeseite`, `verberge` und `schliesse` leeren lassen): behebt den Fund, aber das nächste Modul mit Zustand vergisst die Liste wieder still — so entstand der Befund.
- **Neuladen** nach dem Räumen des Speichers (ADR-0095 B): leert die Seite von Bauart wegen, kostet aber Fokus und Ansage „Abgemeldet.“, Testbarkeit ohne Neuladen und den Titelentwurf der Wiederanmeldung; bleibt Rückfall, falls trotz Abtasttest ein zweiter Fund kommt.
- **Wurzel austauschen** (ADR-0095 C): Module halten ihre Knoten seit dem Laden; ersetzte Knoten wären tote Verweise in 27 Dateien.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
Der Abtasttest im Browser ist die Reproduktion und heute rot (UX-Review #90: 17 Funde): `mi` mit „Personal“ und Markern, Positivkontrolle (alle Marker gefunden), Abmelden über „Alle Boards“ mit offener Info, Scan von Seite und Speicher → erwartet 0 Funde. Vor dem Bau gegen den Stand von `karte/301` laufen lassen und die Funde festhalten.

### Code-Extraktion für isoliertes Testing
Das Tor ist eine eigene Operation ohne DOM-Wissen; Modultest im Browser mit einer Seite, die nur `sitzungsende.js` lädt, und einem Fake-Speicher. Die Prüfung der Speicherzugriffe ist eine reine Quelltextprüfung in `KanbanE.BL.Tests/Architektur/`.

### Regressionstests
- Bestehende Browser-Tests R00005 (Abmelden mit Rückkehr, Abmeldefehler) und R00039 (Passwortpflicht) bleiben grün.
- Die Lage-Tests aus ADR-0030 und ADR-0076 (Spalten, Info) bleiben grün, solange sie kein Abmelden dazwischen haben.

## Akzeptanzkriterien

### Reproduktion
- [x] Der Abtasttest ist ohne Fix rot und mit Fix grün. (Browser-E2E: DOM-Sicherheit ist Browser-Eigenes)

### Abtastung (Abnahme-Probe der Karte #301, wörtlich; ergänzt 2026-12-14 nach Angriffsmatrix I0255)
- [x] `mi` mit Personal, `jb` nur mit Entwicklung, getrennte Marker für Aufgabe, Klasse, Spalte und Info. Als `mi` positiv nachweisen, dann über „Alle Boards“ oder direkt vom Board abmelden, je mit offener und geschlossener Info. Ohne Neuladen als `jb` anmelden und den Umschalter öffnen. Ab der Abmeldebestätigung sind in jedem Schritt alle fremden Marker aus dem gesamten DOM verschwunden (versteckte Texte, Werte, Attribute, Vorlagen) und aus dem Browser-Speicher. Entwicklung mit seinen drei Karten bleibt erreichbar. (Browser-E2E)
- [x] Marker-Satz M1–M14 (Ergänzung): zu den Markern oben (M1 Boardtitel, M2 Aufgabe „Marker-Aufgabe-P7“, M3 Herkunft „Marker-Herkunft-P7“, M4 Klasse „Marker-Klasse-P7“, M5 Spalte „Marker-Spalte-P7“, M6 Info „Marker-Info-P7“) kommen auf „Personal“ M7 Kommentar „Marker-Kommentar-P7“, M8 Teilaufgabe „Marker-Teilaufgabe-P7“, M9 Termin „Marker-Termin-P7“, M10 Person „Marker-Person-P7“ mit Recht auf „Personal“, M11 Anwendung mit Remote „Marker-Anwendung-P7“, M12 API-Schlüssel „Marker-Schluessel-P7“ samt seinem einmal angezeigten Wert, M13 ungesendeter Kommentarentwurf „Marker-Entwurf-P7“ und M14 der Slug `personal` als Suchbegriff im Umschalter. Gegeben `mi` ist Administrator von „Personal“ und hat vor dem Ende jede Seite besucht, die einen dieser Marker zeigt (Board, Aufgabenfenster mit allen Reitern, Rechte, Termine, Anwendungen, Schlüssel, „Alle Boards“), und der Scan findet als `mi` jeden der 14 Marker mindestens einmal (Positivkontrolle), wenn die Sitzung endet, dann findet derselbe Scan ab der Abmeldebestätigung bzw. Anmeldeseite, nach Anmeldung als `jb` und nach Öffnen des Umschalters 0 Funde. Der Scan liest ganzes DOM mit versteckten Knoten, `value`/`checked`/`selected` aller Eingaben, alle Attribute, `template.content`, Inhalt jedes `dialog` und der Ansageregionen, `document.title`, `history.state`, `window.name`, `localStorage`, `sessionStorage`, `document.cookie`; Adressleiste und Verlauf sind ausgenommen (Adresse bleibt nach ADR-0012). (Browser-E2E)
- [x] Unbekannter Rest (Ergänzung): Gegeben dieselben Fälle, wenn die Sitzung endet, dann ist die Zahl der nicht leeren Textknoten der Seite höchstens so groß wie auf einer frisch geladenen Anmeldeseite derselben Instanz plus der Ansage („Abgemeldet.“ bzw. „Deine Sitzung ist abgelaufen.“); jeder Überschuss wird mit seinem Text gemeldet und macht den Fall rot. Rechenbeispiel (Zahlen nur zur Lesart, nicht gezählt): frische Anmeldeseite 40 Textknoten, nach dem Ende 41 mit Ansage → grün; 42, der zweite heißt „3 Karten“ → rot. (Browser-E2E)
- [x] Gegeben dieselben Daten, wenn die Sitzung von `mi` mitten im Board mit 401 endet (Info offen und zu) oder der Superadmin ihr Passwort neu setzt, während „Personal“ mit offenem Strom zu sehen ist (Widerruf über den Strom, R00036: alle Sitzungen enden), dann erscheint ohne Handlung von `mi` die Anmeldeseite, und derselbe Scan findet ab der Anmeldeseite, nach Anmeldung als `jb` und nach Öffnen des Umschalters 0 Marker von „Personal“. Zusammen mit dem Kriterium davor sind das 4 Auslöser (Abmelden vom Board, Abmelden über „Alle Boards“, 401, Widerruf) × 2 Infostände = 8 Fälle, jeder mit Positivkontrolle vor dem Ende. (Browser-E2E)
- [x] Gegeben die Abtastung, wenn je einzeln die Anmeldung der Board-Sicht, der Info, des Umschalters, der Navigation oder eines Speicherpräfixes beim Tor entfernt wird oder die Epochenprüfung in `seite.frage` fehlt, dann wird sie rot. (Mutantenprobe, im Bericht des Entwicklers)
- [x] Gegeben `mi` hat sich abgemeldet und `jb` ist angemeldet, wenn `jb` im Browser „Zurück“ wählt, dann findet der Scan 0 Marker von „Personal“. (Browser-E2E)

### Abmelden mit 401 (Ergänzung 2026-12-14)
- [x] Gegeben `mi` hat „Personal“ mit offener Info geöffnet und ihre Sitzung ist auf dem Server beendet, wenn sie abmeldet und das Abmelden mit 401 antwortet, dann ist das ein Sitzungsende durchs Tor (herstellbar über den Abfang des Browsers, der auf das Abmelden 401 antwortet, oder über das Abmelden derselben Sitzung per API vorher; der Abfang trennt den Fall vom Widerruf über den Strom): Anmeldeseite mit „Deine Sitzung ist abgelaufen.“, Scan 0 Funde. Antwortet das Abmelden mit 500, 503, Netzfehler oder Zeitüberschreitung, bleibt „Personal“ mit der Meldung aus R00005 stehen (Scan findet die Marker weiter), und ein zweites Abmelden mit 204 verwirft. (Browser-E2E)

### Spätantworten (Ergänzung 2026-12-14)
- [x] Gegeben `mi` öffnet „Personal“ und die Antwort der Boardlesung (Variante: die Kommentare im Aufgabenfenster) wird im Test zurückgehalten, wenn `mi` sich abmeldet, `jb` sich ohne Neuladen anmeldet und die Antwort erst dann freigegeben wird, dann zeichnet sie nichts, es erscheint keine Fehlermeldung, und der Scan findet 0 Funde; dieselbe Probe mit Freigabe zwischen Ende und Anmeldung ebenso. (Browser-E2E)
- [x] Gegeben eine Frage ist beim Ende unterwegs, wenn `beende()` läuft, dann ist ihr Abbruchsignal ausgelöst, und kehrt ihre Antwort trotzdem zurück (Fake ohne Abbruch), wird sie nie an den Aufrufer gegeben — weder als Inhalt noch als `status: 0`. Mutante „Epochenprüfung entfernt, Abbruch bleibt“ → rot; Mutante „Abbruch entfernt, Epoche bleibt“ → rot. (Modultest im Browser)
- [x] Gegeben ein Strom-Rahmen der früheren Sitzung (z. B. `info.geaendert` mit „Marker-Info-P7“) trifft nach `beende()` ein, dann zeichnet er nichts. (Modultest im Browser)

### Ströme, Timer, Dialoge, Entwürfe (Ergänzung 2026-12-14)
- [x] Gegeben `mi` hat „Personal“ mit offener Info, ein Aufgabenfenster und einen Reiter der Boardeinstellungen mit Strom geöffnet, wenn die Sitzung endet, dann ist die Zahl offener `EventSource` 0, und auch nachdem der Server die alten Verbindungen abbricht, wird bis zur nächsten Anmeldung keine neue erzeugt, und kein Timer steht aus, dessen Rückruf lädt oder zeichnet (Zählung über ersetzte `EventSource`, `setTimeout`, `setInterval` im Test; vor dem Ende ≥ 1 offener Strom als Positivkontrolle). (Browser-E2E)
- [x] Gegeben `mi` hat den Dialog „Duplizieren“ offen bzw. einen Kommentar „Marker-Entwurf-P7“ getippt und nicht gesendet, wenn die Sitzung endet, dann ist kein `dialog` mehr offen, der Entwurf ist verworfen (E5 der Angriffsmatrix, nur der Titelentwurf der Wiederanmeldung bleibt, und nur für `mi`), und ein `beforeunload` danach wird von keinem Wächter aufgehalten — `jb` bekommt beim Neuladen keine Rückfrage zu einem fremden Entwurf. (Browser-E2E)

### Browserspeicher
- [x] Gegeben `mi` hat auf „Personal“ eine Spalte zugeklappt, die Info geöffnet und eine Teilaufgabe ausgeblendet, wenn sie sich abmeldet, dann gibt es keinen Schlüssel `kanbanE.spalten.personal`, `kanbanE.info.personal` oder `kanbanE.teilaufgaben.ausgeblendet` mehr, und `kanbanE.anzeige` (Thema) bleibt. Meldet sich `mi` wieder an, ist die Spalte aufgeklappt (Lage je Gerät verloren, PO #301 (1)). (Browser-E2E, im selben Testfall)
- [x] Gegenliste (Ergänzung): Gegeben im Speicher stehen `kanbanE.info.personal`, `kanbanE.info.x`, `kanbanE.infoX`, `kanbanE.anzeige` und `fremd.x`, wenn `beende()` läuft, dann sind die ersten drei weg und die letzten zwei bleiben — geräumt wird jeder Schlüssel unter `kanbanE.` außer der Ausnahmeliste (heute nur `kanbanE.anzeige`). (Modultest im Browser)
- [x] Gegeben eine Datei der Oberfläche greift auf `localStorage`, `sessionStorage`, `document.cookie`, `indexedDB`, `caches`, `serviceWorker` oder `window.name` zu (auch als `window["localStorage"]` oder `localStorage[…] = …`), wenn sie kein Präfix beim Tor anmeldet und nicht in der Ausnahmeliste mit Grund steht, dann ist die Quelltextprüfung rot; eine neue Datei mit `sessionStorage.setItem` macht sie rot. (Unit, Quelltext)

### Tor
- [x] Gegeben zwei angemeldete Verwerfer A und B, von denen A wirft, wenn das Sitzungsende ausgelöst wird, dann läuft B trotzdem, und die Konsole nennt `sitzungsende.verwirf-fehlgeschlagen A`. (Modultest im Browser)
- [x] Wiederholbar (ersetzt „ein zweites Auslösen hat keine weitere Wirkung“): Gegeben `beende()` lief und danach wurde `kanbanE.info.x` geschrieben und ein Verwerfer hat wieder Inhalt, wenn `beende()` erneut läuft, dann ist beides wieder weg, die Epoche ist um 2 höher als vor dem ersten Aufruf, und es gibt keinen Fehler. Ruft ein Verwerfer selbst `beende()`, entsteht keine Endlosschleife. (Modultest im Browser)

### Unverändert
- [x] Gegeben `mi` hat `#/boards/personal` geöffnet und meldet sich ab, dann erscheinen „Abgemeldet.“ als Ansage und der Fokus wie heute, und nach erneuter Anmeldung kehrt sie zu `#/boards/personal` zurück. (Browser-E2E, bestehende Tests R00005)
- [x] Gegeben das Abmelden endet mit 503, dann bleibt „Personal“ unverändert stehen, bis ein Abmelden mit 204 gelingt. (Browser-E2E, bestehender Test R00005)
- [x] Keine neuen Fehler: alle Tests aller Ebenen grün.

## Implementierungshinweise
- Vertrag eines `verwirf` (ADR-0095 Entscheidung 2): Inhalt entfernen, Modulvariablen auf den Stand nach dem ersten Laden, Ströme (auch `weitere.*` der Reiter in `strom.js:oeffne`) und Timer schließen, offene `dialog` schließen, `beforeunload`-Wächter abmelden; die Funktion ist wiederholbar (jeder Aufruf räumt erneut, ADR-0095 Nachtrag 2026-12-14).
- Epoche und Abbruch (ADR-0095 Nachtrag, A00150): das Tor zählt eine Epoche, die jedes `beende()` erhöht, und hält einen `AbortSignal` je Epoche; `seite.frage` merkt sich die Epoche beim Start, hängt das Signal an den `fetch` und kehrt für eine frühere Epoche nie zurück (wie der Passwortpflicht-Haken); Strom-Rückrufe verwerfen Rahmen früherer Epochen.
- Abmelden (`meldeAb`, `anmeldung.js:663–668`): 204 und 401 sind Sitzungsende, 5xx, Netzfehler und Zeitüberschreitung (`status 0`) nicht.
- Widerruf: meldet der Strom das Ende der Sitzung (Schlussrahmen oder abgewiesene Wiederverbindung), führt er über `zeigeAnmeldeseite` ins Tor, nicht nur zum Hinweis `zeigeZugriffVerloren`.
- Zahl: `zeigeAnmeldeseite` ruft heute 23 Funktionen (`anmeldung.js:20–42`); beim Bau neu zählen und die gezählte Zahl im Bericht nennen.
- Der Gürtel `beende()` nach der Anmeldung läuft **vor** dem ersten Zeichnen und darf den Titelentwurf der Wiederanmeldung (`titelentwurfZurWiederanmeldung`, `anmeldung.js:16,19`) nicht verlieren — `anmeldung.js` hält ihn außerhalb der angemeldeten Verwerfer oder liest ihn vor `beende()`.
- `kanbanE.vorlieben.beendeSitzung` (`anmeldung.js:20`) wird ein angemeldeter Verwerfer wie die übrigen.
- Marker der Tests ohne gemeinsame Teilzeichenkette mit Such- oder Filterbegriffen anderer Proben.
- WBS: I0255 mit B1433–B1444.

## Offene Fragen
- Keine für den Bau. Die Angriffsmatrix des security-reviewer (`Dokumentation/Sicherheit/Angriffsmatrix-I0255.md`) ist eingearbeitet (Ergänzung 2026-12-14).
- Andere offene Tabs desselben Browsers: nicht Teil dieser Anforderung, eigene Folgekarte (PO #301 (2)).

## Warum löst diese Anforderung das Problem? (Pflicht)
Auslöser ist ein zweites Konto, das im selben Tab 17 versteckte Fundstellen eines fremden Boards lesen kann. Ursache ist eine feste Aufrufliste, die zwei Module nur verstecken lässt und drei Module samt Browserspeicher gar nicht kennt. Wenn sich jedes Modul selbst beim Tor anmeldet und sein `verwirf` den Inhalt entfernt statt ihn zu verstecken, dann ist die Seite beim Sitzungsende so leer wie nach dem ersten Laden, und das nächste Konto findet nichts. Der Hebel ist das Tor und nicht die einzelne Stelle, weil der Abtasttest das ganze DOM und den ganzen Speicher liest: Vergisst ein künftiges Modul das Anmelden, wird er rot, ohne dass sein Autor die Liste kennen muss. Die Quelltextprüfung fängt dasselbe für den Browserspeicher.

## Notizen
- Priorität: Hoch (Label `sicherheit`, Muss aus dem UX-Review von #90)
- Betroffene Nutzer: jedes Konto an einem geteilten Browser
- Workaround: nach dem Abmelden die Seite neu laden bzw. den Tab schließen (der Speicher bleibt trotzdem)
- Bezug: R00136:101–106,155–157 (I0090, Zweig `karte/90`); Architektur A00150, ADR-0095 (Vorgeschlagen, wird mit grüner Probe Angenommen); PO-Entscheidungen #301 in `AI-Team/po-entscheidungen.md` Zeilen 526–527
- Herkunft: Befundkarte #301, Bericht `.factory/laeufe/90-ux-reviewer-1.md`, Abschnitt „Muss“

## Ergänzung 2026-12-14 (Angriffsmatrix I0255)

Anlass: Angriffsmatrix I0255 (`Dokumentation/Sicherheit/Angriffsmatrix-I0255.md`, Bericht `.factory/laeufe/301-security-reviewer-1.md`, „Muss-Lücken“ 1–9) und Nachtrag des architekt (A00150, ADR-0095 Nachtrag 2026-12-14, `.factory/laeufe/301-architekt-2.md`). Die Anforderung ist noch nicht gebaut (Status `Neu`); die Kriterien sind deshalb an Ort und Stelle ergänzt, die bisherigen Sätze stehen hier:

- **Tor**: bisher „… und ein zweites Auslösen hat keine weitere Wirkung“; jetzt eigenes Kriterium „Wiederholbar“ — jedes `beende()` räumt erneut (Matrix Zeile 30).
- **Abmelden**: bisher „verworfen wird erst nach der Antwort 204“; jetzt 204 oder 401, 5xx und Netzfehler verwerfen nicht (Matrix Zeile 35, E1). Neues Szenario „Abmelden, wenn die Sitzung schon abgelaufen ist“ und Kriterium „Abmelden mit 401“.
- **Wettlauf**: neues Szenario „Antwort aus der alten Sitzung trifft spät ein“ und Kriterien „Spätantworten“ (Epoche und Abbruch, Mutante je Hälfte; Matrix Zeilen 25–27).
- **Marker**: bisher sechs Marker; jetzt M1–M14 mit Durchgang über die Seiten, die sie zeigen, und der Vergleich der Textknoten gegen eine frische Anmeldeseite (Matrix Zeilen 6–13, „Fehlt“ 8).
- **Auslöser**: bisher 3 × 2 = 6 Fälle; jetzt mit Widerruf über den Strom 4 × 2 = 8 Fälle (Matrix „Abnahme“); dazu „Zurück“ nach dem Ende (Zeile 42).
- **Ströme, Timer, Dialoge, Entwürfe**: neue Kriterien mit Zählung im Test (Zeilen 5, 6, 28, 29); ungesendete Entwürfe gehen verloren (E5).
- **Speicher**: Gegenliste (alles unter `kanbanE.` außer `kanbanE.anzeige`, E2); die Quelltextprüfung erfasst alle Speicherarten statt nur `localStorage.setItem` (Zeile 22).
- **Zahl**: 23 Aufrufe in `zeigeAnmeldeseite` (A00150 nannte 36, berichtigt).
- **Mutantenprobe**: zusätzlich Navigation und Epochenprüfung.
