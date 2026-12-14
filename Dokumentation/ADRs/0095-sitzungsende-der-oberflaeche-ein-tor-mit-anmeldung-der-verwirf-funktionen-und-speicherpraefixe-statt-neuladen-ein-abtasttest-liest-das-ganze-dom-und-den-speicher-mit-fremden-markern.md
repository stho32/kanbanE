# ADR-0095: Sitzungsende der Oberfläche — ein Tor mit Anmeldung der Verwirf-Funktionen und Speicherpräfixe statt Neuladen, ein Abtasttest liest das ganze DOM und den Speicher mit fremden Markern

**Status**: Vorgeschlagen — bis die Probe (Abtasttest rot gegen den heutigen Stand, grün nach dem Bau) und die Fragen 1 und 2 an den product-owner beantwortet sind
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #301, Lauf 301-architekt-1)
**Kontext-Anforderung**: — (Befund Muss aus dem UX-Review von #90; Bezug R00136:101–106,155–157, I0090)
**Erprobt durch**: — (Bestand am Quelltext von `karte/301` = `main` 74e1d225 gelesen; nichts gebaut)
**Ergänzt**: ADR-0012 (Abmelden: serverseitig und Cookie sind erledigt, die Oberfläche war offen), ADR-0030 und ADR-0076 (Lage je Betrachter im Browserspeicher wird beim Sitzungsende verworfen), ADR-0093 (`navigation.board` ist Zustand des Sitzungsendes)

## Kontext

Beim Sitzungsende verwirft die Oberfläche den Zustand nur teilweise. `zeigeAnmeldeseite` (`anmeldung.js:20–42`) ruft 23 Aufrufe (`verwirf` und `verberge`), aber `boardsicht.verberge` versteckt die Board-Sicht nur (`bahnen` bleibt gefüllt), `infoBereich.schliesse` versteckt nur, Boardwechsel und Board-Anlegen stehen nicht in der Liste, `navigation.board` und der Browserspeicher bleiben. Ein zweites Konto im selben Tab findet 17 Marker eines fremden Boards im versteckten DOM. Karte #301 verlangt: ab der Abmeldebestätigung kein fremder Marker mehr im gesamten DOM (Text, Werte, Attribute, Vorlagen) und im Browserspeicher.

Gelesen: alle Wege zum Anmeldeformular laufen durch `anmeldung.zeigeAnmeldeseite` (27 Dateien, 49 Aufrufe: Abmelden, `zeigeSitzungAbgelaufen`, 401 in jedem Modul). Es gibt also schon **ein** Tor; was fehlt, ist seine Vollständigkeit und deren Beweis. Eine bestehende Entscheidung zu Sitzungsende oder Seitenzustand der Oberfläche gibt es nicht (ADR-0012 regelt Server und Cookie; ADR-0030/0076 legen Lage im `localStorage` ab, ohne ein Ende zu nennen).

Qualitätsszenarien:

1. **Vertraulichkeit** — nach dem Sitzungsende (Abmelden, Ablauf, 401) trägt keine Stelle des Browsers einen Inhalt des vorigen Kontos. Maß: Scan von `outerHTML`, allen `value`, allen Attributen, `template.content`, `localStorage`, `sessionStorage` mit je einem Marker für Aufgabe, Klasse, Spalte, Info, Boardtitel, Herkunft: **0 Treffer**, in jedem der Fälle {Abmelden vom Board, über „Alle Boards“, 401 mitten im Board} × {Info offen, zu}.
2. **Änderbar** — ein neues Modul mit Zustand vergisst das Verwerfen nicht still. Maß: der Abtasttest wird rot, ohne dass der Autor die Liste kennt.
3. **Bedienbar** — Abmelden bleibt ohne Flackern, Fokus und Ansage („abgemeldet“) wie heute; Rückkehr zur zuletzt geöffneten Adresse bleibt (ADR-0012).

## Optionen

Datenhoheit: der Zustand gehört dem angemeldeten Konto; der Browser ist ein geteiltes Gerät. Entscheidend ist, **wo** der Reset sitzt und **wie** man seine Vollständigkeit beweist.

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Ein Tor `sitzungsende.js`**: Module melden `verwirf` und Speicherpräfixe an; `zeigeAnmeldeseite` ruft nur `beende()`; Abtasttest als Wächter | bleibt im Muster des Bestands (23 Aufrufe in `zeigeAnmeldeseite`), kein Neuladen, in-process testbar (Fake-Speicher), neue Module melden sich selbst an; Fokus, Ansage, Adresse bleiben | **Vollständigkeit hängt an der Disziplin je Modul** — ein vergessenes oder nur `hidden` setzendes `verwirf` leckt (so entstand der Befund); der Test fängt nur, was seine Marker erreichen |
| B | **Neuladen** (`location.reload()` nach Räumen des Speichers) | leert DOM und Modulvariablen **von Bauart wegen**, kein Modul kann etwas vergessen | Abmeldemeldung, Fokus und Ansage müssen über das Neuladen getragen werden (zusätzlicher Speicher oder Adressmarke); nicht in-process testbar, jeder bestehende Browsertest müsste das Neuladen abwarten; sichtbares Flackern; `titelentwurf` der Wiederanmeldung ginge verloren; und der Speicher muss trotzdem von Hand geräumt werden |
| C | **Wurzel austauschen**: sitzungsgebundene Bereiche der `index.html` als Klon einer Urvorlage ersetzen | leert DOM von Bauart wegen, ohne Neuladen | Module halten ihre Knoten seit dem Laden (`getElementById` in 27 Dateien); ersetzte Knoten wären tote Referenzen — Umbau aller Module für denselben Gewinn wie B |
| D | A plus B als Gürtel (Räumen **und** Neuladen) | doppelte Sicherheit | trägt alle Kosten von B und macht A überflüssig, ohne dessen Lücke zu beweisen |

Pre-Mortem der Wahl A (je Früh-Indikator, Gegenmaßnahme steht im Entwurf):

1. *Vergessenes Modul*: ein neues Modul hält Inhalt und meldet kein `verwirf`. Früh: der Abtasttest scannt das **ganze** DOM, nicht die Modulliste; ein Marker, der aus dem Modul in eine beliebige Stelle gelangt, wird gefunden — vorausgesetzt, der Marker erreicht die Stelle (Positivkontrolle: vor dem Abmelden findet derselbe Scan alle Marker). Zusatz: Mutantenprobe je Modul „Registrierung entfernt → Test rot“ für Boardsicht, Info, Umschalter.
2. *`verwirf` setzt nur `hidden`* (der Fehler von heute). Früh: Vertrag im Baustein — ein `verwirf` leert Text, Werte und Kinder der eigenen Knoten; der Scan liest versteckte Knoten ausdrücklich mit.
3. *Zustand in einer Variablen, nicht im DOM* (`navigation.board`, `boards` im Wechsel): der DOM-Scan sieht ihn nicht, ein späteres Zeichnen zeigt ihn. Früh: Nach der Anmeldung als `jb` öffnet der Test Umschalter, Menü „Mehr“ und Einrichten und scannt erneut (Probe der Karte, Schritt „Umschalter öffnen“).
4. *Neuer Speicherschlüssel ohne Präfixanmeldung*. Früh: Strukturtest über den Quelltext — jede Datei in `wwwroot` mit `localStorage.setItem` steht auf der Liste der Zugriffsstellen mit angemeldetem Präfix oder in der Ausnahmeliste mit Grund (nur `kanbanE.anzeige`).
5. *Ein `verwirf` wirft* und lässt den Rest stehen. Früh: das Tor fängt je Aufruf, meldet den Namen und fährt fort; Test mit einem absichtlich werfenden `verwirf`.
6. *Zweiter Fund trotz Test* (A trägt nicht): Auslöser für den Wechsel auf B; der Umbau ist eine Stelle (`beende()` ruft nach dem Räumen `location.reload()`), die Registry bleibt.

## Entscheidung

1. **Ein Tor, eine Vorgabe (Variante A).** Neuer Baustein `wwwroot/sitzungsende.js` ([A00150](../Architektur/A00150-sitzungsende-der-oberflaeche.md)): `registriere(name, verwirf)`, `registriereSpeicher(praefix)`, `beende()`. `anmeldung.zeigeAnmeldeseite` ruft `beende()` statt der Aufrufliste; die 49 Aufrufstellen ändern sich nicht. Auslöser sind alle Wege dorthin (Abmelden 204, Ablauf, 401); zusätzlich ruft die erfolgreiche Anmeldung `beende()` vor dem Zeichnen (idempotenter Gürtel).
2. **Vertrag eines `verwirf`.** Es entfernt Inhalt (Text, `value`, Attribute mit Inhalt, Kinder, offene Dialoge, Timer, Zuhörer des Boards) und setzt Modulvariablen auf den Zustand nach dem ersten Laden; `hidden` allein genügt nie. Zu ergänzen: `boardsicht.verberge` leert `bahnen`, Titelzeile, Chips, Meldungen; `infoBereich.schliesse` leert Ausgabe, Feld, Editor, Stand und Zeitangaben; der Boardwechsel (Liste, Suchfeld, `board-aktuell` zurück auf „Kein Board“); Board-Anlegen und -Duplizieren; `navigation.board` wird `null`.
3. **Browserspeicher.** Die drei Zugriffsstellen (`info-lage.js`, `spaltenlage.js`, `teilaufgaben-lage.js`) melden ihre Präfixe an; das Tor entfernt alle passenden Schlüssel und leert `sessionStorage`. `kanbanE.anzeige` (Thema) bleibt — Gerätewahl, kein Inhalt, Ausnahmeliste im Tor mit Grund. Die Lage geht damit beim Sitzungsende verloren (Frage 1).
4. **Kein Neuladen**, aber ausdrücklich als Rückfall benannt (Pre-Mortem 6).
5. **Durchsetzung.** (a) Abtasttest im Browser, Allquantor über Auslöser × Infostand: Marker je Quelle in `mi`s Personal, `jb` sieht nur Entwicklung; Positivkontrolle vor dem Ende; Scan nach dem Ende **und** nach Anmeldung als `jb` mit geöffnetem Umschalter; Entwicklung mit drei Karten bleibt erreichbar; (b) Strukturtest Speicherzugriffe gegen Präfixliste; (c) Modultest des Tors (werfendes `verwirf`, Idempotenz, Reihenfolge, Fake-Speicher); (d) Mutantenprobe je Modul (Registrierung entfernt → rot).

## Nachtrag 2026-12-14 (Lauf 301-architekt-2, aus der Angriffsmatrix I0255)

Zahlen und Entscheidungen zu den Funden der Matrix `Dokumentation/Sicherheit/Angriffsmatrix-I0255.md`; sie ändern Entscheidung 1 bis 5 nicht, sie schärfen sie.

- **Zahl**: `zeigeAnmeldeseite` ruft heute **23** Funktionen (`anmeldung.js:20–42`), nicht 36; überall oben berichtigt.
- **E2 Speicherpräfixe**: Präfixe **mit Punkt** (`kanbanE.info.`, `kanbanE.spalten.`, `kanbanE.teilaufgaben.`) **plus Gegenliste**: das Tor räumt jeden `localStorage`-Schlüssel unter `kanbanE.` außer der Ausnahmeliste (heute `kanbanE.anzeige`). Grund: ein vergessener Eintrag wird „zu viel gelöscht“ statt „Leck“; die Wahl des PO ohne Punkt (`kanbanE.info*`) träfe `kanbanE.informationen…` und ist nur eine Schreibweise desselben Willens. Fremde Schlüssel anderer Anwendungen auf demselben Ursprung bleiben (nur `kanbanE.`). Probe: Schlüssel `kanbanE.info.personal`, `kanbanE.info.x`, `kanbanE.infoX`, `kanbanE.anzeige`, `fremd.x` — die ersten drei weg, die letzten zwei bleiben. Die Strukturprüfung (Entscheidung 5b) bleibt: neuer Schlüssel ohne Anmeldung und ohne Ausnahme ist rot, auch wenn die Gegenliste ihn räumen würde.
- **E1 Abmelden mit 401**: ein 401 auf `DELETE /api/sitzung` ist ein Sitzungsende (Server hat die Sitzung beendet) und läuft durchs Tor mit „Deine Sitzung ist abgelaufen.“. **5xx, Netzfehler und Zeitüberschreitung verwerfen nicht**: die Sitzung kann weiter bestehen, die Seite bleibt mit Fehlermeldung, Abmelden bleibt wiederholbar.
- **Wettlauf**: das Tor führt einen Sitzungszähler (**Epoche**), den jedes `beende()` erhöht, und einen gemeinsamen `AbortSignal` je Epoche. `seite.frage` merkt sich die Epoche beim Start, hängt das Signal an den `fetch` und prüft sie nach dem Lesen: eine Antwort aus früherer Epoche kehrt nie zurück (kein `status: 0`, das würde eine Fehlermeldung zeichnen). Strom-Rückrufe verwerfen Rahmen früherer Epochen. Abbruch allein genügt nicht (eine schon gelesene Antwort ist nicht mehr abbrechbar), die Epoche allein nicht (offene Verbindungen liefen weiter): beides, ein Gürtel zum Hosenträger. Schwäche: nie zurückkehrende Aufrufer bleiben als hängende Promises bis zum Seitenende — harmlos, so macht es der Passwortpflicht-Haken heute schon. Probe: Antwort von `mi` trifft nach dem Ende und nach der Anmeldung von `jb` ein, Scan 0 Funde; Gegenprobe Epoche entfernt, Abbruch bleibt → rot, und umgekehrt.
- **Ströme und Timer**: sie gehören zu dem, was `verwirf` schließt (Vertrag Entscheidung 2): `EventSource` (auch die `weitere.*` der Reiter, kein Wiederverbinden nach dem Ende), Timer (`setTimeout`/`setInterval`). Probe: `EventSource` im Test ersetzt, offene Instanzen nach `beende()` = 0.
- **`beende()` wiederholbar** statt „zweites ohne Wirkung“: jeder Aufruf räumt erneut (Epoche, Abbruch, `verwirf`, Speicher). Das ersetzt „idempotent“ in Entscheidung 1 und im ersten Test (dort: zweiter Aufruf räumt ein zwischenzeitlich geschriebenes `kanbanE.info.x` erneut).

## Konsequenzen

- **Gewonnen**: die Sicherheitsgrenze im Browser ist ein Ort mit einem Beweis statt 23 Aufrufen ohne; neue Module melden sich selbst an; Fokus, Ansage und Adresse bleiben unverändert.
- **Akzeptierte Schwäche 1**: Vollständigkeit bleibt an Registrierung und Scan-Reichweite hängen — Variante B würde sie von Bauart wegen liefern, kostet aber Tragen der Abmeldemeldung, Testbarkeit und Flackern. Der Wechsel auf B ist bei einem zweiten Fund vorgesehen.
- **Akzeptierte Schwäche 2**: Lage je Gerät (zugeklappte Spalten, Infobreite, ausgeblendete Teilaufgaben) geht bei jedem Abmelden und Ablauf verloren, auch bei demselben Konto.
- **Akzeptierte Schwäche 3**: andere Tabs desselben Browsers erfahren das Sitzungsende nicht (kein Signal zwischen Tabs); bis zur nächsten Anfrage zeigt ein alter Tab seinen Inhalt. Nicht Teil von #301 (Frage 2).
- **Nicht betroffen**: Server und Cookie (ADR-0012), Strom (schließt schon), Adresse.
- **Erster Test**: Modultest `sitzungsende`: zwei angemeldete `verwirf` und ein Präfix; `beende()` ruft beide (zuletzt angemeldet zuerst), ein werfendes bricht nicht ab (Name in der Konsole), Schlüssel `kanbanE.info.x` weg, `kanbanE.anzeige` bleibt, zweiter Aufruf räumt ein dazwischen geschriebenes `kanbanE.info.x` erneut. Danach der Abtasttest der Karte (Browser, Playwright des Bestands).
- **Betrieb**: keine Konfiguration, keine Migration, kein neuer Server-Weg; Fehlerpfad Konsole `sitzungsende.verwirf-fehlgeschlagen <name>`.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Geht die Lage je Gerät (zugeklappte Spalten, Info-Lage, ausgeblendete Teilaufgaben) bei **jedem** Sitzungsende verloren, auch bei Ablauf und gleichem Konto? Empfehlung: ja — die Karte verlangt Verwerfen, und ein Schlüssel mit Slug verrät dem Nachfolger fremde Boards; ein Merken je Konto bräuchte eigene Ablage (nicht Teil von #301).
2. Soll ein Konto- oder Sitzungswechsel in einem Tab die anderen Tabs desselben Browsers räumen (Signal ohne Inhalt über `BroadcastChannel`/`storage`)? Empfehlung: ja, aber als eigene Karte nach #301; #301 deckt den einen Tab.

## Quellen / Bezüge

- [A00150 Sitzungsende der Oberfläche](../Architektur/A00150-sitzungsende-der-oberflaeche.md), [A00030](../Architektur/A00030-board-sicht-der-oberflaeche.md), [A00148](../Architektur/A00148-hauptnavigation-der-oberflaeche.md), [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md)
- [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0030](0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), [ADR-0076](0076-spalte-zusammenklappen-betrachterzustand-je-geraet-und-board-nach-spalten-id-im-browserspeicher-hinter-einer-zugriffsstelle-ein-schalter-im-spaltenkopf-der-streifen-ist-der-aufklapper-kein-ablageziel.md)
- Code: `wwwroot/anmeldung.js:18–45,689,722–728`, `board-sicht.js:70–84,1791–1810`, `info-bereich.js:93–103`, `info-lage.js`, `spaltenlage.js`, `teilaufgaben-lage.js`, `navigation.js:45`; Befund `.factory/laeufe/90-ux-reviewer-1.md` (Muss)
