---
id: R00100
status: Neu
datum: 2026-12-08
---

# R00100: Boardübergreifende Nummernkreise — anlegen, Boards zuordnen, Nummern mit Präfix

## Beschreibung

Der Superadmin legt einen boardübergreifenden Nummernkreis mit einem Präfix an (`NUM`) und stellt Boards darauf um. Neue Aufgaben auf diesen Boards bekommen ihre Nummer fortlaufend aus dem gemeinsamen Kreis und heißen `NUM-1`, `NUM-2`, …; Aufgaben, die schon eine Nummer tragen, behalten sie (`einkauf#1` bleibt `einkauf#1`). Ein Präfix ist eindeutig, wird nie geändert und nie wieder vergeben; ein Board kann auf seinen eigenen Kreis zurück, dessen Zähler dort weiterläuft, wo er stand. Agenten tun das über die API, Menschen im Abschnitt „Nummernkreise“ der Einstellungen der Instanz. Diese Anforderung deckt Karte #25 (I0025) ab, mit den Slices F0040 (API) und F0041 (Maske).

Nicht Teil: Kreis entfernen, Sammelzuordnung, Umstellen durch Boardadministratoren, Anzeige des Kreises in der Board-Info (Fragen 3–6), eine Aufgabe über ihre Nummer finden (Adresse bleibt die GUID, R00042).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 3 („Nummer aus Nummernkreisen“), Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 7 (Tastatur, barrierefrei, 1000 Boards), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 7 (jede Aktion eine Transaktion), 8 (Mengengerüst) und 11 (nie Inhalte im Protokoll).

### Domänenbezug
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

„Präfix“ steht nur als Bestandteil im Eintrag Nummernkreis.

## User Stories

„Eingerichtete Instanz“: Superadmin `sa` und `mi` („Mira Imhof“) wie in R00050; `mi` hat `bearbeiten` auf „Einkauf“ (über die Anwendung gewährt). Die Boards „Einkauf“ (`einkauf`) und „Vertrieb“ (`vertrieb`) legt `sa` über die Anwendung an (I0049), die Aufgaben `einkauf#1` und `einkauf#2` ebenso (I0094). „1000 Boards“ heißt: die genannten und so viele weitere, dass es 1000 sind, keines mit „ein“ oder „ver“ im Titel außer „Einkauf“ und „Vertrieb“ (Testumgebung wie R00013).

### US-1
**Einen gemeinsamen Nummernkreis über die API einrichten**

Als Agent mit der Sitzung des Superadmins möchte ich einen Nummernkreis `NUM` anlegen und „Einkauf“ und „Vertrieb“ darauf stellen, damit Aufgaben beider Boards eine gemeinsame, fortlaufende Nummer tragen, die man in Commits und Texten nennen kann.

**Szenario: Zwei Boards, eine Zählung**
- **Gegeben** die eingerichtete Instanz mit `einkauf#1` und `einkauf#2`
- **Wenn** `sa` `NUM` anlegt, „Einkauf“ und „Vertrieb“ auf `NUM` stellt und auf „Einkauf“, danach auf „Vertrieb“ je eine Aufgabe anlegt
- **Dann** trägt die erste `NUM-1`, die zweite `NUM-2`
- **Und** `einkauf#1` und `einkauf#2` heißen weiter so

**Szenario: Zurück auf den eigenen Kreis**
- **Gegeben** „Einkauf“ steht auf `NUM` und trägt `einkauf#1`, `einkauf#2`, `NUM-1`
- **Wenn** `sa` „Einkauf“ auf den eigenen Kreis zurückstellt und eine Aufgabe anlegt
- **Dann** trägt sie `einkauf#3`, und `NUM-1` bleibt `NUM-1`

### US-2
**Das Präfix bleibt, was es ist**

Als Superadmin möchte ich, dass ein Präfix nie doppelt vergeben und nie geändert wird, damit `NUM-2` in einem alten Commit immer dieselbe Aufgabe meint.

**Szenario: Zweites `NUM` und Änderung**
- **Gegeben** der Kreis `NUM`
- **Wenn** `sa` noch einmal `NUM` anlegen oder `NUM` in `NEU` ändern will
- **Dann** weist kanbanE beides ab („vergeben“ bzw. „nicht änderbar“), und es gibt weiter genau einen Kreis `NUM`

**Szenario: Kein Recht**
- **Gegeben** `mi` mit Sitzung und ein API-Key von `sa`
- **Wenn** `mi` oder der Key einen Kreis anlegen oder „Einkauf“ umstellen will
- **Dann** weist kanbanE ab (kein Recht bzw. Sitzung erforderlich), und nichts ändert sich

### US-3
**Nummernkreise in den Einstellungen pflegen**

Als Superadmin möchte ich in den Einstellungen der Instanz sehen, welche Nummernkreise es gibt und welche Boards daran hängen, und dort Kreise anlegen und Boards zuordnen, damit ich das ohne API erledige und vorher sehe, was die Umstellung bewirkt.

**Szenario: Anlegen und zuordnen**
- **Gegeben** 1000 Boards und der Abschnitt „Nummernkreise“ ohne Kreis („Noch kein Nummernkreis.“)
- **Wenn** `sa` `NUM` anlegt und über die Suche „Einkauf“ zuordnet
- **Dann** stand vor dem Anlegen der Hinweis, dass das Präfix sich nie ändern lässt und nie wieder vergeben wird, vor dem Zuordnen der Hinweis „Vorhandene Aufgaben behalten ihre Nummern; neue Aufgaben auf „Einkauf“ bekommen ab jetzt NUM-n.“
- **Und** die Liste zeigt `NUM` mit einem Board und „nächste: NUM-1“

**Szenario: Falsches Präfix**
- **Gegeben** der Dialog „Nummernkreis anlegen“
- **Wenn** `sa` `num` absendet
- **Dann** steht die Meldung am Feld und wird angesagt, `num` bleibt im Feld, und kein Kreis entsteht

## Funktionale Anforderungen

- Präfix: 2–8 Zeichen `A–Z`, `0–9`, erstes Zeichen ein Buchstabe; Kleinbuchstaben werden abgewiesen, nicht umgedeutet (Frage 1).
- Wege, nur Superadmin mit Sitzung (ADR-0061 Entscheidung 5): `POST /api/nummernkreise` `{"praefix"}` → 201; `GET /api/nummernkreise` → Liste (F0041); `PUT /api/nummernkreise/{praefix}` `{"praefix"}` → 200 bei gleichem, 409 `nummernkreis.praefix-unveraenderlich` bei abweichendem Präfix; `PUT /api/boards/{slug}/nummernkreis` `{"kreis": "NUM"|"eigen"}` → 200 mit Art, Kennung und nächster Nummer.
- Codes: 400 `nummernkreis.praefix-ungueltig`, 409 `nummernkreis.praefix-vergeben`, 404 `nummernkreis.unbekannt`, 404 `board.unbekannt` (auch Board im Papierkorb); ohne Sitzung 401; anderer Benutzer 403 `recht.fehlt`; API-Key 403 `anmeldung.sitzung-erforderlich`; Körper über 16 KiB 413 `anfrage.zu-gross` vor dem Puffern; kein JSON 415 `anfrage.kein-json`.
- Umstellen wirkt auf Aufgaben, deren Anlegen danach beginnt; jede Aufgabe trägt Kreis und Nummer selbst und behält sie, auch auf einem zweiten Board. Zurück auf den eigenen Kreis setzt dessen Zähler nicht zurück (Frage 2).
- Nummern eines Kreises sind über alle seine Boards fortlaufend, nie doppelt, nie wiederverwendet (Rollback nimmt die Nummer mit, ADR-0013).
- Anzeige entsteht beim Lesen, nie gespeichert: eigener Kreis `slug#n`, globaler Kreis `PRAEFIX-n`; jede Nummer in der API trägt `art` (`eigen` | `global`) zusätzlich zu `kreis`, `nummer`, `anzeige`; auch die Board-Antwort nennt die Art ihres Kreises. Die Karte kürzt nur Nummern aus dem eigenen Kreis des Boards auf `#n`.
- Umstellen schreibt ein Ereignis `board.nummernkreis-gesetzt` mit alter und neuer Kreis-Id in die Board-Historie; gleicher Kreis ändert nichts. Anlegen schreibt die Protokollzeile `nummernkreis.angelegt` mit Präfix und Benutzer-Id.
- Kein Kreis wird entfernt (Frage 3); zugeordnet wird je Board einzeln (Frage 4); nur der Superadmin (Frage 5).
- Maske (F0041): Abschnitt „Nummernkreise“ in den Einstellungen der Instanz mit Liste (Präfix in Festschrift, Stand, Zahl der Boards, „nächste: NUM-n“), „Nummernkreis anlegen“, je Kreis „Boards zuordnen“ über die Boardsuche (A00053) und je zugeordnetem Board „auf eigenen Kreis zurück“, je mit Vorab-Hinweis; Zustände leer, lädt, Ladefehler, Fehler am Feld, sendet. Wortlaute nach dem freigegebenen Artboard; bis dahin die Sätze dieser Anforderung.

## Nicht-funktionale Anforderungen

- Sicherheit: ein neuer Schreibweg nur für den Superadmin mit Sitzung; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0025.md` (security-reviewer, klein): Sitzung, Key und `mi` an allen Wegen, Körpergrenze mit `Content-Length` und chunked, Präfix und Boardtitel als Fremdtext (`textContent`), Boards ohne Recht in der Liste nur für den Superadmin, Seitenkanal Zählerlücken (Nutzer sehen Nummern anderer Boards, nie Inhalte).
- Datenmodell: Board und Aufgabe verweisen per Primärschlüssel auf den Kreis (ADR-0049); das Präfix steht nur an API und Oberfläche.
- Arbeit begrenzt: Anlegen einer Aufgabe kostet weiter genau ein Zähler-Update; die Liste der Boards eines Kreises kommt seitenweise zu 20, die Abfragenzahl ist fest bei 0, 1 und 300 Boards; die Zuordnung zeigt bei 1000 Boards höchstens 20 Treffer. Antwortzeiten (Anlegen p95 unter 300 ms, Leitplanke 12) und die Kosten des Triggers auf der Zählerzeile in der Messung, nicht im Gate.
- Protokoll: nie Titel oder Inhalt einer Aufgabe (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus nach jeder Handlung auf einem sichtbaren Element, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen, Text 4,5:1, Meldungen dem Feld zugeordnet und angesagt; Gestalt aus dem freigegebenen Abschnitt „Nummernkreise“ in D0004.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext) — die Pflege ist kein Hot Path. Alle Kriterien sind heute rot: auf `karte/25` (9ab9ed07) gibt es keinen Weg `/api/nummernkreise` (Suche in `Source/KanbanE.Web` ohne Treffer), `Nummernantwort.Aus` baut immer `kreis#nummer`, und `Boardantwort` setzt die Art fest auf `eigen`.

### Über die API (F0040)

- [x] **K1** Gegeben `einkauf#1`, `einkauf#2` und das Board „Vertrieb“, wenn `sa` `NUM` anlegt, „Einkauf“ und „Vertrieb“ auf `NUM` stellt und auf „Einkauf“, danach auf „Vertrieb“ je eine Aufgabe anlegt, dann tragen sie `NUM-1` und `NUM-2` mit Art `global` in Anlegeantwort, Leseantwort und Karte, `einkauf#1` und `einkauf#2` bleiben mit Art `eigen`, die Board-Antwort von „Einkauf“ nennt den Kreis `NUM` mit Art `global` und nächster Nummer 3, und die Historie von „Einkauf“ hat genau ein `board.nummernkreis-gesetzt`. Stellt `sa` danach „Einkauf“ auf den eigenen Kreis zurück, trägt die nächste Aufgabe dort `einkauf#3`. Rechenbeispiel: Zähler `NUM` 0 → 1 (Einkauf) → 2 (Vertrieb); Zähler `einkauf` bleibt 2, solange „Einkauf“ auf `NUM` steht, und gibt nach der Rückkehr 3. (Akzeptanztest über den API-Treiber; die Karte zusätzlich im Browser) Belege: `NummernkreiseApiTests.K1_Wenn_sa_NUM_anlegt_…` (Anlegeantwort, Karte, Board-Antwort mit Art `global` und nächster Nummer 3, ein Ereignis, Rückkehr `einkauf#3`, Zähler `NUM` = 2) und `K1_Die_Karte_auf_Einkauf_zeigt_NUM_1_…` (Browser).
- [x] **K2** Gegeben der Kreis `NUM`, wenn `sa` noch einmal `NUM` anlegt, `num`, `N`, `1AB`, `NUM-1` und 9 Zeichen anlegen will und `NUM` in `NEU` ändern will, dann antwortet kanbanE 409 `nummernkreis.praefix-vergeben`, je 400 `nummernkreis.praefix-ungueltig` und 409 `nummernkreis.praefix-unveraenderlich`, und es gibt weiter genau einen Kreis `NUM`; `NUM` in `NUM` antwortet 200 ohne Änderung, `XY` 404 `nummernkreis.unbekannt`; 20 gleichzeitige Anlegungen von `ABC` ergeben genau einen Kreis und 19 × 409. Grenzwerte als Positivkontrolle: `A1` (2 Zeichen) und `AB12CD34` (8 Zeichen) gelingen. (Akzeptanztest; Gleichzeitigkeit als Integrationstest gegen SQL Server) Belege: `NummernkreiseApiTests.K2_*` (Form, Vergeben, Unveränderlich, gleich, unbekannt, A1/AB12CD34, 20 × ABC über die API) und `NummernkreisAnlegenTests.Wenn_20_Clients_gleichzeitig_ABC_anlegen_…` gegen SQL Server.
- [x] **K3** Gegeben `mi` mit Sitzung, ein API-Key von `sa` und kein Anmelden, wenn jeder davon einen Kreis anlegen, `NUM` ändern und „Einkauf“ umstellen will, dann antwortet kanbanE `mi` 403 `recht.fehlt`, dem Key 403 `anmeldung.sitzung-erforderlich`, ohne Anmeldung 401, und nichts ändert sich; ein Körper mit 16 384 Byte wird gelesen (Antwort nach Inhalt), mit 16 385 Byte per `Content-Length` und als chunked 1 MiB antwortet er 413 `anfrage.zu-gross`, ein Körper ohne JSON 415 `anfrage.kein-json`; ein unbekanntes Board `xy` umstellen → 404 `board.unbekannt`, ein Board im Papierkorb ebenso (Papierkorb über die Testumgebung, solange I0086 Board löschen fehlt; Integrationstest). Positivkontrolle: derselbe Aufruf von `sa` mit Sitzung gelingt. (Akzeptanztest über den API-Treiber) Belege: `NummernkreiseApiTests.K3_*` (mi, Key, ohne Anmeldung an allen vier Wegen mit Positivkontrolle; 16 384 Byte gelesen, 16 385 und 1 MiB chunked 413, 415; Recht vor Form und Existenz byte-gleich) und `BoardNummernkreisSetzenTests` (Papierkorb).
- [x] **K4** Gegeben `NUM` mit den Boards „A“ bis „E“, wenn 50 Aufgaben gleichzeitig auf diese fünf Boards angelegt werden und jede zehnte zurückgerollt wird, dann tragen die 45 bestehenden die Nummern `NUM-1` bis `NUM-45` ohne Doppel und ohne Lücke; eine Aufgabe, die auch auf „Vertrieb“ liegt, behält ihre Nummer, wenn „Vertrieb“ umgestellt wird; das Präfix lässt sich auch mit direktem SQL nicht ändern, der Zähler schon. (Integrationstest gegen SQL Server) Belege: `NummernUeberBoardsTests.Wenn_50_Aufgaben_gleichzeitig_auf_5_Boards_…` (NUM-1 bis NUM-45, ein Zählerschritt je Aufgabe), `…Wenn_eine_Aufgabe_auch_auf_einem_zweiten_Board_liegt_…` und `NummernkreisMigrationTests` (Präfix per SQL nicht änderbar, Zähler schon).

### In den Einstellungen der Instanz (F0041)

- [x] **K5** Gegeben 1000 Boards und der Abschnitt „Nummernkreise“ ohne Kreis, wenn `sa` per Tastatur `NUM` anlegt, über die Suche „ein“ „Einkauf“ zuordnet und danach „Einkauf“ auf den eigenen Kreis zurückstellt, dann steht zuerst „Noch kein Nummernkreis.“, vor dem Absenden der Hinweis, dass das Präfix nie geändert und nie wieder vergeben wird, die Suche zeigt höchstens 20 Treffer (nie 1000), vor jeder Bestätigung der Hinweis, dass vorhandene Aufgaben ihre Nummern behalten, je Handlung geht genau eine Anfrage an den Server, die Liste zeigt `NUM` mit 1 Board und „nächste: NUM-1“, danach mit 0 Boards, und der Fokus steht nach jeder Handlung sichtbar auf einem Element des Abschnitts. (Browser) Beleg: `NummernkreiseImBrowserTests.K5_Wenn_sa_per_Tastatur_NUM_anlegt_…` (1000 Boards, eine Anfrage je Handlung, Fokus im Abschnitt).
- [x] **K6** Gegeben der Abschnitt „Nummernkreise“ und ein Server, der 2 s braucht, wenn `sa` `num` absendet, `NUM` zweimal schnell absendet, `NUM` ein zweites Mal anlegt und die Liste nicht geladen werden kann, dann steht die Meldung zum ungültigen Präfix am Feld und wird angesagt, es geht genau ein `POST`, die Meldung „vergeben“ steht am Feld, und der Ladefehler zeigt „Erneut versuchen“; ein Board mit dem Titel `<img src=x onerror="window.__x=1">` steht als Text in der Liste, `window.__x` bleibt ungesetzt; 360 und 320 px ohne waagerechtes Scrollen, hell und dunkel. (Browser) Belege: `NummernkreiseImBrowserTests.K6_*` (num abgewiesen, ein POST, vergeben, Ladefehler, Fremdtext, unbestätigter Ausgang; hell, dunkel, 360 und 320 px).

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0061, A00109, A00024, A00025:

- Topic `Nummernkreise`: `Source/KanbanE.BL/Nummernkreise/` (Präfix, Anzeige, `GlobalenAnlegen`, `LiesGlobale`, Interactor Anlegen); Migration unter `Source/KanbanE.BL/Migrationen/` (nächste freie Nummer beim Merge).
- Topic `Boards`: `Source/KanbanE.BL/Boards/Nummernkreiszuordnung/` (Umstellen, Lesen der Kreisliste mit Boards); Leser in `Boards/Ansicht/`, `Boards/Platzierung/`, `Aufgaben/`, `Aufgaben/Lesen/`, `Aufgaben/Ausgliedern/` tragen die Art.
- Host: `Source/KanbanE.Web/Nummernkreise/` (Wege nach Muster `Anwendungsregister/Remoteendpunkt`), `Nummernantwort.cs`, `Boards/Boardantwort.cs`.
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/nummernkreise.js` (+ `.css`) am Rahmen der Einstellungen; `board-sicht.js` (`nummerAlsText` nach Art).
- Tests: `Source/KanbanE.BL.Tests/Nummernkreise/`, `Source/KanbanE.BL.IntegrationTests/Nummernkreise/` und `…/Boards/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Nummernkreise/` und `Testfaelle/Oberflaeche/`.
- Wireframe: [D0004](../Dokumentation/Wireframes/D0004.dc.html), Abschnitt „Nummernkreise“ — fehlt noch (gestalter, Freigabe product-owner), vor dem Bau von F0041.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0025.md` — fehlt noch (security-reviewer), vor dem Bau.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0040: B0976–B0983, F0041: B0984–B0988); welche Bubbles es beim Bauen werden, entscheidet der entwickler. F0040 ist ohne Artboard baubar.

1. **Nummernkreis über die API** (F0040)
   - 1.1 Präfix und Anzeige (B0976); Migration CHECK und Trigger (B0977) — parallel baubar
   - 1.2 Globalen Kreis anlegen (B0978); Anzeige nach Art in allen Lesern (B0979, parallel zu 1.2)
   - 1.3 Board umstellen (B0980); Nummern über die Boards eines Kreises (B0981)
   - 1.4 Wege (B0982); Testfälle K1–K4 (B0983)
2. **Maske** (F0041, nach F0040 und dem freigegebenen Artboard)
   - 2.1 Kreise mit ihren Boards lesen (B0984, ohne Artboard baubar)
   - 2.2 Abschnitt lesend (B0985); Anlegen im Dialog (B0986); Zuordnen und Zurückstellen (B0987)
   - 2.3 Testfälle K5–K6 (B0988)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** vier neue Wege (siehe Funktionale Anforderungen); alle Leser einer Nummer; der Rahmen der Einstellungen der Instanz (Navigation „Nummernkreise“ besteht schon im Artboard).

- `Praefix` (Wertobjekt, rein) — `static Praefixergebnis Pruefe(string roh)`.
- `Nummernanzeige` (rein) — `static string Aus(Nummernkreisart art, string kennung, long nummer)`; einzige Bauform.
- `NummernkreisAnlegen` (Integration) — `AusfuehrenAsync(AngemeldeterBenutzer, string praefix, ct)` → `Angelegt`, `PraefixUngueltig`, `PraefixVergeben`, `KeinRecht`.
- `BoardNummernkreisSetzen` (Integration) — `AusfuehrenAsync(AngemeldeterBenutzer, string slug, Kreiswahl wahl, ct)` → `Gesetzt`, `Unveraendert`, `BoardUnbekannt`, `KreisUnbekannt`, `KeinRecht`.
- `Instanzrecht.DarfNummernkreisePflegen(benutzer)` (rein) — Superadmin und Sitzung.

### Änderungen an bestehenden Klassen

- `NummernkreisRepository`: `GlobalenAnlegen`, `LiesGlobale`; Vergabe unverändert.
- `Nummernantwort`: `Art` additiv, `Aus(art, kreis, nummer)`.
- `Kartennummer`, `Anlageort`, `AngelegteAufgabe`, `AufgabenleseRepository.LiesKopf`, `Boardantwort`: Art mitlesen.
- `board-sicht.js` `nummerAlsText`: kürzt nur bei Art `eigen` und Kreis gleich Slug.

## Tests

Nach Skill `test-pyramide`: Unit für Präfix und Anzeige; Integration gegen SQL Server für Migration (CHECK, Trigger, Vergabe mit `OUTPUT INTO` unverändert), Anlegen mit Gleichzeitigkeit, Umstellen mit Ereignis und Transaktion (Haken), Vergabe über fünf Boards mit Rollback, Kreisliste mit Zähler der Abfragen; Akzeptanz über den API-Treiber für K1–K3; Browser für die Karte (K1) und K5–K6.

## Abhängigkeiten

- Abhängig von: R00006 (I0049 Board anlegen, eigener Kreis), R00009 (I0094 Aufgabe anlegen, Vergabeort), R00013 (I0051 Boardsuche), R00030–R00032 (Rahmen der Einstellungen der Instanz, D0004), R00044 (I0196, Verweise per Primärschlüssel) — alle grün.
- Blockiert: Aufgabe über ihre Nummer finden und Nummern in Texten verlinken (noch ohne Knoten).

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung (WBS „Offene Fragen“, ADR-0061).

- **product-owner** (1): Präfixform 2–8 Zeichen `A–Z0–9`, mit Buchstabe beginnend? Empfehlung: ja.
- **product-owner** (2): Zurück auf den eigenen Kreis erlaubt? Empfehlung: ja, der Zähler läuft weiter.
- **product-owner** (3): Ungenutzter Kreis entfernbar? Empfehlung: nein in dieser Karte.
- **product-owner** (4): Sammelzuordnung? Empfehlung: nein.
- **product-owner** (5): Darf ein Boardadministrator umstellen? Empfehlung: nein.
- **product-owner** (6): Kreis des Boards lesend in der Board-Info (ADR-0061 Entscheidung 8)? Empfehlung: nicht in dieser Karte.
- **product-owner** (mit dem Artboard): Wortlaute der Hinweise und Meldungen.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute zählt jedes Board für sich (`einkauf#3`, `vertrieb#3`), und wer ein Vorhaben über mehrere Boards führt, kann Aufgaben nicht mit einer gemeinsamen Nummer nennen. Wenn der Superadmin einen Kreis `NUM` anlegt und Boards darauf stellt, dann zieht jedes neue Anlegen dieser Boards aus derselben Zählerzeile, was zu einer lückenlosen Folge `NUM-1, NUM-2, …` über alle Boards führt. Weil das Präfix nie geändert und nie wieder vergeben wird und jede Aufgabe ihre Nummer selbst trägt, bleibt `NUM-2` in Commits und Texten gültig, auch wenn Boards umgestellt, umbenannt oder gelöscht werden. Der Hebel sitzt an der Zuordnung des Boards und an der Anzeige beim Lesen, nicht an der Vergabe: der Vergabeort bleibt unverändert, also entsteht kein neuer Mechanismus mit neuen Fehlern.

## Missing-Docs

- Glossar: „Präfix“ als eigener Eintrag (heute nur Bestandteil von D00005).

## Notizen

**Verworfene Alternativen** (ADR-0061, Optionen je Entscheidung): Zuordnungstabelle mit Gültigkeit und Kreis→Boards (zweite Wahrheit, Zyklus); `SEQUENCE` (Lücken bei Rollback) und Nummernblöcke je Board (nicht fortlaufend über Boards); Anzeige als gespeicherte Spalte (Kopie, widerspricht ADR-0049); änderbares Präfix (Nummern in Texten liefen ins Leere).

**Schnitt:** zwei Slices nach Schnittstellen wie R00096 — F0040 liefert den ganzen Wert für Agenten und ist ohne Artboard baubar; F0041 braucht F0040 und das Artboard. Ein Schnitt nach Regeln (erst ohne Präfixprüfung) wurde verworfen: ohne feste Präfixe wäre schon der erste Kreis unsicher.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** Präfix mit 2 und 8 Zeichen als Positivkontrolle aufgenommen (K2); `NUM` in `NUM` → 200 unverändert aufgenommen (K2); Körper genau 16 384 Byte als Positivkontrolle aufgenommen (K3); Board im Papierkorb aufgenommen (K3, als Integrationstest, weil es noch keinen Weg zum Löschen gibt); Umstellen auf den schon gesetzten Kreis → unverändert ohne Ereignis (B0980), kein eigenes Kriterium; Umstellen während eines laufenden Anlegens — die ältere Reihenfolge ist zulässig (ADR-0061 Entscheidung 2), kein Kriterium.
