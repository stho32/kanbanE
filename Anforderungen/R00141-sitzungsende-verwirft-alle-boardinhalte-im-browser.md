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

Erwartet: Bei jedem Sitzungsende (Abmelden, Ablauf, 401) verwirft die Oberfläche Boardinhalt, Info, Auswahl, Übersicht und die boardbezogenen Speicherschlüssel, bevor das Anmeldeformular erscheint. R00005 sagt das schon: „Das Abmelden verwirft den Zustand der Seite“ (Funktionale Anforderungen) und „sieht … die Anmeldeseite und keine Daten“ (Kriterium Abmelden). Gebaut wurde nur das Verstecken.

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
- **Dann** bleibt „Personal“ unverändert stehen und die Meldung aus R00005 („Abmelden hat nicht geklappt. …“) erscheint — verworfen wird erst nach der Antwort 204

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
- [ ] Der Abtasttest ist ohne Fix rot und mit Fix grün. (Browser-E2E: DOM-Sicherheit ist Browser-Eigenes)

### Abtastung (Abnahme-Probe der Karte #301, wörtlich)
- [ ] `mi` mit Personal, `jb` nur mit Entwicklung, getrennte Marker für Aufgabe, Klasse, Spalte und Info. Als `mi` positiv nachweisen, dann über „Alle Boards“ oder direkt vom Board abmelden, je mit offener und geschlossener Info. Ohne Neuladen als `jb` anmelden und den Umschalter öffnen. Ab der Abmeldebestätigung sind in jedem Schritt alle fremden Marker aus dem gesamten DOM verschwunden (versteckte Texte, Werte, Attribute, Vorlagen) und aus dem Browser-Speicher. Entwicklung mit seinen drei Karten bleibt erreichbar. (Browser-E2E)
- [ ] Gegeben dieselben Daten, wenn die Sitzung von `mi` mitten im Board mit 401 endet (Info offen und zu), dann findet derselbe Scan ab der Anmeldeseite, nach Anmeldung als `jb` und nach Öffnen des Umschalters 0 Marker von „Personal“. Zusammen mit dem Kriterium davor sind das 3 Auslöser × 2 Infostände = 6 Fälle, jeder mit Positivkontrolle vor dem Ende. (Browser-E2E)
- [ ] Gegeben die Abtastung, wenn je einzeln die Anmeldung der Board-Sicht, der Info, des Umschalters oder eines Speicherpräfixes beim Tor entfernt wird, dann wird sie rot. (Mutantenprobe, im Bericht des Entwicklers)

### Browserspeicher
- [ ] Gegeben `mi` hat auf „Personal“ eine Spalte zugeklappt, die Info geöffnet und eine Teilaufgabe ausgeblendet, wenn sie sich abmeldet, dann gibt es keinen Schlüssel `kanbanE.spalten.personal`, `kanbanE.info.personal` oder `kanbanE.teilaufgaben.ausgeblendet` mehr, und `kanbanE.anzeige` (Thema) bleibt. Meldet sich `mi` wieder an, ist die Spalte aufgeklappt (Lage je Gerät verloren, PO #301 (1)). (Browser-E2E, im selben Testfall)
- [ ] Gegeben eine Datei der Oberfläche schreibt in den Browserspeicher, wenn sie kein Präfix beim Tor anmeldet und nicht in der Ausnahmeliste mit Grund steht, dann ist die Quelltextprüfung rot. (Unit, Quelltext)

### Tor
- [ ] Gegeben zwei angemeldete Verwerfer A und B, von denen A wirft, wenn das Sitzungsende ausgelöst wird, dann läuft B trotzdem, die Konsole nennt `sitzungsende.verwirf-fehlgeschlagen A`, und ein zweites Auslösen hat keine weitere Wirkung. (Modultest im Browser)

### Unverändert
- [ ] Gegeben `mi` hat `#/boards/personal` geöffnet und meldet sich ab, dann erscheinen „Abgemeldet.“ als Ansage und der Fokus wie heute, und nach erneuter Anmeldung kehrt sie zu `#/boards/personal` zurück. (Browser-E2E, bestehende Tests R00005)
- [ ] Gegeben das Abmelden endet mit 503, dann bleibt „Personal“ unverändert stehen, bis ein Abmelden mit 204 gelingt. (Browser-E2E, bestehender Test R00005)
- [ ] Keine neuen Fehler: alle Tests aller Ebenen grün.

## Implementierungshinweise
- Vertrag eines `verwirf` (ADR-0095 Entscheidung 2): Inhalt entfernen, Modulvariablen auf den Stand nach dem ersten Laden, Ströme und Timer schließen; die Funktion ist idempotent.
- Der Gürtel `beende()` nach der Anmeldung läuft **vor** dem ersten Zeichnen und darf den Titelentwurf der Wiederanmeldung (`titelentwurfZurWiederanmeldung`, `anmeldung.js:16,19`) nicht verlieren — `anmeldung.js` hält ihn außerhalb der angemeldeten Verwerfer oder liest ihn vor `beende()`.
- `kanbanE.vorlieben.beendeSitzung` (`anmeldung.js:20`) wird ein angemeldeter Verwerfer wie die übrigen.
- Marker der Tests ohne gemeinsame Teilzeichenkette mit Such- oder Filterbegriffen anderer Proben.
- WBS: I0255 mit B1433–B1441.

## Offene Fragen
- Keine für den Bau. Die Angriffsmatrix des security-reviewer (Label `sicherheit`) steht noch aus; was sie ergänzt, kommt als Kriterium dazu, bevor gebaut wird.
- Andere offene Tabs desselben Browsers: nicht Teil dieser Anforderung, eigene Folgekarte (PO #301 (2)).

## Warum löst diese Anforderung das Problem? (Pflicht)
Auslöser ist ein zweites Konto, das im selben Tab 17 versteckte Fundstellen eines fremden Boards lesen kann. Ursache ist eine feste Aufrufliste, die zwei Module nur verstecken lässt und drei Module samt Browserspeicher gar nicht kennt. Wenn sich jedes Modul selbst beim Tor anmeldet und sein `verwirf` den Inhalt entfernt statt ihn zu verstecken, dann ist die Seite beim Sitzungsende so leer wie nach dem ersten Laden, und das nächste Konto findet nichts. Der Hebel ist das Tor und nicht die einzelne Stelle, weil der Abtasttest das ganze DOM und den ganzen Speicher liest: Vergisst ein künftiges Modul das Anmelden, wird er rot, ohne dass sein Autor die Liste kennen muss. Die Quelltextprüfung fängt dasselbe für den Browserspeicher.

## Notizen
- Priorität: Hoch (Label `sicherheit`, Muss aus dem UX-Review von #90)
- Betroffene Nutzer: jedes Konto an einem geteilten Browser
- Workaround: nach dem Abmelden die Seite neu laden bzw. den Tab schließen (der Speicher bleibt trotzdem)
- Bezug: R00136:101–106,155–157 (I0090, Zweig `karte/90`); Architektur A00150, ADR-0095 (Vorgeschlagen, wird mit grüner Probe Angenommen); PO-Entscheidungen #301 in `AI-Team/po-entscheidungen.md` Zeilen 526–527
- Herkunft: Befundkarte #301, Bericht `.factory/laeufe/90-ux-reviewer-1.md`, Abschnitt „Muss“
