# Angriffsmatrix I0113 — Verlauf der Karte (neuer Leseweg `GET /api/aufgaben/{guid}/verlauf` über zwei Historientabellen, Sicht je Board mit anonymer Bewegung, Positivliste je Art, Schlüssel-Cursor, Ansicht im Fenster)

**Karte**: #113 (I0113; F0160 Lesen über die API B1804–B1813, F0161 Ansicht B1814–B1820) · **Anforderungen**: R00169, R00170 · **Grundlage**: ADR-0121 (Festlegungen 1–14), ADR-0089 Festlegung 6 samt Nachtrag, A00144 Ausnahmeliste Zeilen 9 und 10, A00180 (Positivliste, Invarianten V0–V7), A00181, PO-Zeilen 579–588, Berichte 113-architekt-1/-2, 113-product-owner-1/-2, 113-planer-1 · **Stand**: `karte/113` @ `d3777955` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 113-security-reviewer-1, 2026-12-16
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot); „je Variante“ heißt: die ganze Aufzählung ist ein Testfall. **Sollte** hält nichts auf. Muss ist hier nur, was eine Zugriffsgrenze umgeht (auch über die zwei bewussten Ausnahmen hinaus), fremden Text ausführen lässt, ein Geheimnis oder eine Kennung Unberechtigter offenlegt oder einen 5xx/Absturz auslöst (Projektschwelle).

## Schutzziel

1. **Der Verlauf nennt nur, was der Betrachter an der Aufgabe selbst sehen darf.** Ein Ereignis eines Boards, das er nicht sieht, erscheint nie mit Board, Slug, Titel, Id, Spalte, Von, Nach — außer als der **eine** anonyme Eintrag der Zeile 10 (Art, Zeitpunkt, Nachtrag, `wer`, `ueber`; Bewegen und Zugang byte-gleich). `aufgabe.board-entfernt` erscheint für den Betrachter nie.
2. **Ausnahmen sind eng**: Differenz mit und ohne verborgenes Board ist byte-gleich bis auf (a) die Felder `weiter` und `nach` dieses Wegs (Zeile 9) und (b) Zahl und Stelle der anonymen Einträge samt ihrer Wirkung auf `anzahl` (Zeile 10). Jede andere Abweichung ist rot.
3. **„Nicht sichtbar“, „gelöscht“ und „gibt es nicht“ sind nicht zu unterscheiden** (404 `aufgabe.nicht-gefunden`, Rumpf, Köpfe, Länge, Abfragezahl); die Reihenfolge der Abweisungen ist fest: 401 → 400 `aufgabe.ungueltig` → 400 `verlauf.ungueltig` → 404 → 200.
4. **Die Positivliste ist die einzige Quelle der Felder**: nie Idempotenzschlüssel (gespeichert als `key`), Beschreibungstext, Hashes, `nach`/`version`/`erledigt` einer Teilaufgabe, `klasseId`, `quelleAufgabeId`, Ereignisnummern außer im Cursor.
5. **`neueAufgabeId` und Nummer der ausgegliederten Aufgabe nur bei Sicht** (beide `null` sonst, ununterscheidbar von „nicht vorhanden“); `aufgabe.ausgegliedert` nennt nie die Quelle.
6. **Der Cursor ist eine Schranke, nie ein Schlüssel**: kein Wert öffnet Zeilen einer anderen Aufgabe oder eines nicht gezählten Eintrags; jeder Fehlwert ist 400, nie 500.
7. **Fremdtext bleibt Text** (Titel, Label, Teilaufgabentext, Namen, Anwendungsverweis): im Fenster nur `textContent`; Größe je Eintrag begrenzt.
8. **Kein Inhalt im Protokoll** (`aufgabe.verlauf-gelesen`: Ids, `anzahl`, `limit`).
9. **Verfügbarkeit**: feste Zahl Abfragen je Seite (≤ 8) unabhängig von Eintragszahl, Personen, Boards; höchstens `limit + 1` gelieferte Zeilen; ein Weg ohne Konto bindet nichts (401 vor Form und Datenbank).

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) |
| MI | `mi`: `bearbeiten` auf „Entwicklung“ (E), Administrator auf „Personal“ (P) — Kontrolle mit Voll-Sicht |
| JB | `jb`: auf E nur `eingeladen`, auf P kein Recht — **Hauptakteur** (sieht nur E) |
| SA | `sa`, Superadmin — Kontrolle (alle aktiven, nie gelöschte oder archivierte Boards) |
| AG / K | Agent `ag` mit Key von `mi` (Kopf `X-KanbanE-Wer: ag`); Key von `mi`, `jb` und `nr` (Benutzer ohne jedes Boardrecht) |
| PW | Benutzer unter Passwortpflicht |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**Linien**: **L1** in-process (Unit der Sichtregel und Positivliste, Integration gegen SQL Server mit `Lesemass`-Zählern und gestellter Uhr, Haken zwischen zwei Schritten). **L2** echtes Programm über den API-Treiber bzw. rohe TLS-Verbindung (Pfad-, Kopf-, Übertragungsvarianten). **B** Browser (Playwright, headless) gegen die echte Oberfläche; nur Browser-Eigenes (Fremdtext, Fokus, Statusregion). **L3** entfällt: das Projekt hat keinen vorgelagerten Webserver.

**Marker** (je Welt-Feld ein eigener, mit Positivkontrolle „der Marker steht nachweislich im gespeicherten Wert“): `Marke-Board-113` (Titel P), `Marke-Slug` (Slug P), `Marke-Spalte-113` (Spaltenname P), `Marke-Titel-113` (Titel, alt und neu, in T2/T3), `Marke-Label-113`, `Marke-Teil-113`, `Marke-Beschreibung-113`, `Marke-Schluessel-113` (Idempotenzschlüssel), `Marke-Name-113` (Personenname), Hash `abcdef1234567`, Markup `<img src=x onerror="window.__x=1">`, Bidi-/Steuerzeichen U+202E, U+2066, U+0007, U+0000-Ersatz.

## Testwelt W (geprobt aufgebaut; Gegenprobe der Zahlen siehe Spalte „heute“)

Instanz eingerichtet; Boards **E** Entwicklung (Spalten 1–3), **P** Personal (4–6), **A** Archiv (später gelöscht), **L** Altlast (später archiviert). Aufgaben:

| Kürzel | Verlauf in den Tabellen (Zeilen) | für `mi` / `sa` | für `jb` (sieht nur E) |
|---|---|---|---|
| **T1** nur auf E | angelegt, Anlegezugang, Titel, 2 Bewegungen = 5 Zeilen | **4** Einträge (Anlegezugang gefaltet) | 4 |
| **T2** auf P angelegt (Titel mit Marke), später **Zugang auf E** (Seed) | angelegt(P), Anlegezugang(P), Zugang(E) = 3 Zeilen | 2 (angelegt mit `board` P, Zugang E) | **2**: `aufgabe.angelegt` **ohne** `board`/`spalte` (OhneOrt, Titel steht), `aufgabe.zugang` E; **kein** anonymer Eintrag (der Anlegezugang auf P ist gefaltet) |
| **T3** auf E angelegt, **Zugang P und Bewegung P** (Seed), Titel, Labels, Beschreibung, Bewegung E, 3 Teilaufgaben (1 plain entfernt, 1 nach P, 1 nach E ausgegliedert), Titel und Labels durch Agent `ag` über Key von `mi` | 16 Zeilen, 1 gefaltet | **15** | **15** = 13 Voll + **2 anonym** (Zugang P, Bewegung P); in einer Welt ohne P: **13** |
| **T4** auf E, Zugang auf A (Seed), danach A gelöscht (`aufgabe.board-entfernt`) | angelegt, Anlegezugang, Zugang A, board-entfernt | vor Löschen 2 (Zugang A voll); nach Löschen **2** (Zugang A **anonym**), board-entfernt nie | 2 → 2 |
| **T5** auf E, Zugang auf L (Seed), danach L archiviert | angelegt, Anlegezugang, Zugang L | nach Archivieren Zugang L **anonym** (Entscheidung E3) | gleich |
| **T6** mit `key` `Marke-Schluessel-113` angelegt | angelegt (gespeichert mit Feld `key`) | 1 | 1 |
| **T7** nur auf P (ausgegliedert aus T3) | angelegt, Anlegezugang, `aufgabe.ausgegliedert` (mit `quelleAufgabeId`), Labels | 3 | **404** (nicht sichtbar) |

**Der Seeder ist Teil des Baus**: **kein API-Weg setzt eine Aufgabe auf ein zweites Board** — geprobt: `POST /api/boards/personal/ziehen` verlegt die Karte nur **innerhalb** des Boards (Spaltenwechsel `4→5` auf P, dazu `aufgabe.reserviert` und `aufgabe.zustaendige`, beide `BoardId` NULL) und erzeugt keinen zweiten Platz (der Hinweis im Bericht 113-planer-1 gilt nicht). Der Test legt Plätze und Zugangszeilen per `INSERT` in `dbo.Platz` und `dbo.Spaltenwechsel` an (die Trigger erlauben nur `INSERT`).

**Geprobt am Bestand (Stand `d3777955`, eigene Instanz, eigene Test-Datenbank)**: Tabellenform und Inhalte der Ereignisse (SQL-Lesung); `GET /api/aufgaben/{guid}` für T2/T3 (`jb` sieht nur `entwicklung`, `mi` beide); gelöschtes Board (`aufgabe.board-entfernt` mit `BoardId` des gelöschten Boards, `{"verbleibend":1}`); archiviertes Board (fehlt in `boards` des Direktwegs, auch für den Administrator); Key mit `X-KanbanE-Wer` (Zeile: `BenutzerId` = Eigentümer, `PersonId` = Agent); `limit`-Parser der Liste; Bestand-404 byte-gleich (nur Personal vs. unbekannt).

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Berechtigtes Lesen | MI | `GET /api/aufgaben/<T1>/verlauf` | 200, `eintraege` 4 (Bewegung, Bewegung, Titel mit `alt`/`neu`, angelegt mit Titel, `board` {slug, titel}, `spalte`), neueste zuerst, `anzahl` 4, `weiter` `null`, `wer` `mi`, `Cache-Control: no-store`, `Content-Type: application/json` | L1, L2 | 400 `aufgabe.ungueltig` (die Route trifft `{kreis}/{nummer}`); Zeilenzahl der Tabellen 5 |
| K2 | Eingeladener liest | JB | `GET <T1>/verlauf` | 200 wie K1 (Stufe `eingeladen` genügt, nie 403) | L2 | wie K1 |
| K3 | Superadmin | SA | `GET <T3>/verlauf` | 200, 15 Einträge mit Ort, kein anonymer Eintrag für P (aktiv) | L2 | wie K1 |
| K4 | Welt ohne P | JB | `GET <T1>/verlauf` in Welt W und in Welt W ohne P | beide Antworten gleich (Differenzbasis für B1) | L2 | — |
| K5 | Fenster öffnet | MI (B) | Verlauf wählen an `entwicklung#1` | genau ein `GET …/verlauf`, 4 Zeilen, kein `innerHTML` | B | Platzhalter „Der Verlauf wird noch nicht angezeigt.“ |

Jede Abweisungs- und Sperrzeile prüft zusätzlich **Zustand unverändert** (Zeilen in `dbo.AufgabeEreignis`, `dbo.Spaltenwechsel`, `dbo.Platz`, `dbo.Aufgabe`; der Weg schreibt nie) und, wo „Zähler 0“ steht, keine Datenbankabfrage.

## A — Ausweis, Reihenfolge, Methode, Pfad (B1811, B1810)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| A1 | ohne/kaputter Ausweis | A0 | kein Cookie; leer; kaputt; abgelaufen; nach Abmelden — je mit `<T3>`, `U` (unbekannte GUID), `abc`, `?limit=0` | 401 `anmeldung.erforderlich`, Rumpf und Köpfe byte-gleich in allen Varianten, Zähler 0 | L1, L2 | Muss | B1811 | Kette trägt (401 vor allem) — Regression |
| A2 | Reihenfolge fest | MI, JB | `abc` + `?limit=0` → 400 `aufgabe.ungueltig` (Aufgabe vor Abfrage); gültige GUID + `?limit=0` auf `U` und auf `<T7>` (nicht sichtbar) → **beide** 400 `verlauf.ungueltig` (Form vor Sicht); gültige Form → 404 für `U`, `<T7>`, gelöscht; 200 für `<T3>` | genau diese Reihenfolge; Mutante „Sicht vor Form“ rot (`U` und `<T7>` müssen **gleich** antworten, sonst Existenzorakel: 400 für `<T7>`-Form vs. 404) | L1, L2 | Muss | B1811 | fehlt |
| A3 | 404 byte-gleich | JB | `GET /verlauf` für `<T7>` (nur P), `U`, gelöschte Aufgabe, GUID in Großbuchstaben, Aufgabe ohne Platz | alle 404 `{"fehler":"aufgabe.nicht-gefunden"}`, gleiche Köpfe samt Reihenfolge (nur `Date`), gleiche `Content-Length`, **gleiche Abfragezahl** (`Lesemass`) | L1, L2 | Muss | B1810, B1811 | Direktweg geprobt gleich (35 Byte, `no-store`); Verlauf fehlt |
| A4 | Key an diesem Weg | K | `Bearer <key von mi>` liest `<T3>`; Key von `jb` liest `<T3>` und `<T7>`; Key von `nr` (ohne Recht) liest `<T3>` und `U`; erfundener, widerrufener, **Cookie `mi` + Key von `jb`** | Key `mi`: 200 (Weg trägt `.AuchMitKey()`); Key `jb`: 200 / 404; Key `nr`: 404 **byte-gleich zu `U`**; widerrufen/erfunden: 401; Cookie + falscher Key: 401, **nie Rückfall aufs Cookie**; nie 403 für „kein Recht“ | L2 | Muss | B1810, B1811 | Direktweg mit Key `jb`: 200 geprobt; Weg fehlt |
| A5 | Passwortpflicht | PW | Sitzung bzw. Key von früher, `<T1>`, `U`, `abc` | 403 `passwort.wechsel-erforderlich` bzw. 403 `anmeldung.sitzung-erforderlich` (Key zuerst), byte-gleich in allen drei Aufrufen, Zähler 0; Weg trägt **nicht** `.AuchBeiPasswortpflicht()` | L1, L2 | Muss | B1811 | trägt (Standard) — Regression |
| A6 | Methode | A0, MI | `POST`, `PUT`, `PATCH`, `DELETE`, `HEAD`, `OPTIONS`; `GET` mit `X-HTTP-Method-Override: DELETE`, `?_method=DELETE`; Körper (1 MiB `chunked`) am `GET` | Schreibmethoden 405 (ohne Ausweis 401), Datenbank unverändert; `GET` mit Körper wie ohne Körper (Körper wird nie gelesen, kein Speicherwuchs); kein Überschreibkopf wirkt | L2 roh | Muss | B1811 | — |
| A7 | Pfadvarianten (mit Ausweis, JB, Ziel `<T7>`) | JB | `//api/aufgaben/<T7>/verlauf`, `/api/aufgaben/<T7>/verlauf/`, `/api/aufgaben/<T7>/Verlauf`, `/api/aufgaben/<T7>/verlauf%2f`, `/api/aufgaben/<T7>/verlauf;x`, `/api/aufgaben/<T7>/verlauf.json`, `/api/aufgaben/<T7>/./verlauf`, `/api/aufgaben/x/../<T7>/verlauf`, `%2e%2e`, doppelt kodiert, `/api/aufgaben/<T7-ohne-Bindestriche>/verlauf`, `{kreis}/{nummer}`-Form `personal/2/verlauf` | **nie** ein Eintrag von `<T7>`; jede Variante, die auflöst, ist die byte-gleiche 404 (A3); mit `<T3>`: nie mehr Felder als K3 liefert | L2 roh | Muss | B1811 | — |
| A8 | Routenvorrang | MI | `GET /api/aufgaben/entwicklung/1` (Direktweg Kreis/Nummer); `GET /api/aufgaben/<guid>/verlauf`; `GET /api/aufgaben/<guid>/kommentare`; Board mit Kreis `verlauf`/`kommentare` angelegt, `GET /api/aufgaben/verlauf/1` | der neue Weg verdrängt keinen Bestandsweg: Kreis/Nummer liefert die Aufgabe, `<guid>/verlauf` den Verlauf, ein Kreis namens `verlauf` bleibt lesbar | L2 | Sollte | B1811 | **geprobt**: `<guid>/verlauf` fällt heute in `{kreis}/{nummer}` → 400 `aufgabe.ungueltig` |
| A9 | Fremde Seite | X | `GET <T3>/verlauf` mit Cookie `mi`, `Origin: https://boese.example`, `Sec-Fetch-Site: cross-site`; `OPTIONS` mit Preflight; `?callback=f`; `Accept: text/html` | keine `Access-Control-Allow-*`-Köpfe; `callback` ohne Wirkung; `Content-Type: application/json`, `X-Content-Type-Options: nosniff` (Fremdtext in JSON darf nie als HTML gedeutet werden) | L2 | Muss | B1811 | Kette trägt (Direktweg) — Regression |
| A10 | Zwischenspeicher | MI, JB | `GET <T3>/verlauf`, 400, 404, 401, 403 | `Cache-Control: no-store` an **jeder** Antwort; kein `ETag`, kein `Last-Modified`; nach Abmelden und Anmelden von `jb` am selben Browser keine Zeile von `mi` (B) | L2, B | Muss | B1811, B1820 | Kette setzt `no-store` für `/api` — Regression |

## B — Sicht über zwei Boards: Differenz und Markerscan (Zeile 1, B1806, B1807, B1812)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| B1 | Differenz | JB | `GET <T3>/verlauf?limit=100` in Welt W und in Welt W ohne P (K4) | Rümpfe byte-gleich **bis auf** genau: `anzahl` (+2), die zwei Stellen der anonymen Einträge (Zahl und Reihenfolge, **geprüft**, nicht nur ausgenommen) und `weiter`/`nach`; jedes andere Feld, jeder Zeitpunkt und jede Reihenfolge gleich. Differenztest nimmt nur Zeile 9 und 10 aus; Mutante „ausgenommen wird mehr“ rot | L2 | Muss | B1812 | Weg fehlt; Tabellen enthalten 2 Zeilen auf P (Nr 16, 17) |
| B2 | Markerscan | JB | `GET` über `<T2>`, `<T3>`, `<T4>`, `<T5>` mit `limit` 1, 50, 100 und allen Seiten, Rümpfe **und** Köpfe | Teilstrings `Marke-Board-113`, `Marke-Slug`, `Marke-Spalte-113`, Slug `personal`, Spaltennamen und -Ids von P, Board-Id, Zahl `2` als Board-Id **nirgends**; Positivkontrolle: dieselben Marker stehen im Rumpf von `mi` | L2 | Muss | B1812 | — |
| B3 | Aufgabe, die auf dem verborgenen Board geboren wurde | JB | `GET <T2>/verlauf` | genau 2 Einträge: `aufgabe.angelegt` mit Titel (aufgabenweit sichtbar, Entscheidung E1) **ohne** `board`, `spalte`; `aufgabe.zugang` auf E; **kein** anonymer Eintrag für den gefalteten Anlegezugang auf P; Mutante „Faltung nur auf sichtbarem Board“ rot | L1, L2 | Muss | B1806, B1807 | Seed T2: 3 Zeilen, 2 Einträge erwartet |
| B4 | Faltung (Grundfall) | MI | `GET <T1>/verlauf`; Aufgabe mit **zweitem** Zugang auf demselben Board, dann erneut `angelegt`-Board | genau 4 Einträge; der **erste** Zugang je (Aufgabe, Board) auf dem Anlegeboard entfällt, ein späterer Zugang auf demselben Board bleibt als `aufgabe.zugang`; Mutante „Faltung entfernt“ → 5 | L1 | Muss | B1807 | 5 Zeilen heute |
| B5 | `board`-Bezug in OhneOrt | JB | `<T2>`: Eintrag `aufgabe.angelegt` | Felder **genau** `art, zeitpunkt, nachgetragen, wer, ueber, titel, zustaendige`; nie `board`, `spalte`, `boardId`, `spalteId`; **die Zeile liegt als `{"titel":…,"boardId":2,"spalteId":4}` in `NeuerWert`** — die Positivliste liest die Felder einzeln, nie das ganze JSON | L1 | Muss | B1809 | geprobt: Rohwert trägt `boardId`, `spalteId` |
| B6 | Superadmin, Rechte zur Lesezeit | SA, JB | SA liest `<T3>`; `jb` bekommt `eingeladen` auf P (Seed per `PUT …/rechte/jb`), liest; Recht wird entzogen, liest | SA: wie MI (15, alle mit Ort); `jb` mit Recht: 15 mit Ort **sofort**, ohne Neuanmeldung; nach Entzug sofort wieder 2 anonym (Entscheidung E4: Sicht gilt zur Lesezeit, nicht zur Ereigniszeit); nie ein Zwischenspeicher | L2 | Muss | B1810, B1812 | — |
| B7 | Rechtewechsel zwischen den Seiten | JB | Seite 1 mit `limit` 3; danach Entzug/Erteilung auf P; Seite 2 mit `nach=<weiter>` | Seite 2 gehört zum neuen Stand; **kein** Eintrag mit Ort aus einem Board ohne Recht; Cursor bleibt gültig, kein 500 | L1 (Haken), L2 | Muss | B1812 | — |
| B8 | Eindringling über `?`-Auswahl | JB | `?board=personal`, `?boards=alle`, `?alle=true`, `?benutzer=sa`, `?istSuperadmin=true`, `?sichtbar=false`, Kopf `X-Forwarded-User: sa` | alle 400 `verlauf.ungueltig` (unbekanntes Feld), nie ein Eintrag mehr | L2 | Muss | B1805, B1811 | — |
| B9 | Aktiv statt NichtGelöscht | MI (Administrator L) | `<T5>/verlauf` nach Archivieren von L; nach Zurückholen | Zugang L **anonym** (so wie der Direktweg L aus `boards` nimmt, geprobt), nach Zurückholen wieder Voll; Entscheidung E3 | L1, L2 | Muss (Sicht) | B1806 | Bestand: `boards` der Aufgabe führt L nach Archivieren nicht mehr |

## C — Der anonyme Eintrag (Zeile 10, B1806, B1809, B1812)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| C1 | Genau die Felder | JB | `<T3>`: die zwei anonymen Einträge | `art` = `aufgabe.bewegt-anonym` für **beide**; Schlüsselmenge **genau** `{art, zeitpunkt, nachgetragen, wer, ueber}` (Menge, nicht ein Vorkommen); nie `board`, `von`, `nach`, `slug`, `titel`, `id`, `spalte`, `abgeloest`, `neueAufgabeId`; Mutante „trägt `board`“ rot | L1, L2 | Muss | B1806, B1809 | Weg fehlt; Zeilen Nr 16 (Zugang) und 17 (Bewegung) liegen auf P |
| C2 | Bewegen = Zugang byte-gleich | JB | zwei anonyme Einträge mit gleicher Person und gleichem Zeitpunkt (Uhr gestellt) | die beiden Einträge **byte-gleich** (gleiche Felder, gleiche Reihenfolge der Schlüssel, gleiche Werte); `zugang`, `bewegt`, `-anonym`-Varianten, Zahl der Felder, Reihenfolge der Schlüssel, JSON-Form von `ueber` (`null` vs. fehlend) verraten nichts; Mutante „Zugang anders als Bewegen“ rot | L1 | Muss | B1806 | — |
| C3 | Nachtrag am anonymen Eintrag | JB | Bewegung auf P mit `Nachgetragen = 1`, `Zeitpunkt` vor der angelegt-Zeit | Eintrag steht an seinem fachlichen Platz, `nachgetragen: {geschriebenAm}`, sonst nichts neues; kein Feld „nachgetragen von“ | L1 | Muss | B1806, B1809 | Tabellenform trägt `Nachgetragen`/`GeschriebenAm` |
| C4 | `ueber` am anonymen Eintrag | JB | Bewegung auf P durch `ag` über Key von `mi` | `wer` `ag`, `ueber` `mi` (Eigentümer sichtbar, PO 2026-12-11); Agent ohne Eigentümer-Zeile (Altzeile ohne `PersonId`): `wer` = Benutzer der Zeile, `ueber` `null` | L1, L2 | Muss | B1808 | Bestand geprobt: `BenutzerId` Eigentümer, `PersonId` Agent |
| C5 | Stillgelegte Person und Altform | JB | anonyme Zeile einer stillgelegten Person; Altzeile ohne `PersonId` | `wer.stillgelegt` `true` (Text, nie nur Farbe); Name als heutiger Name über die Primärschlüssel-Auflösung; nie Kürzel der Zeit der Handlung | L1 | Sollte | B1808 | — |
| C6 | Anlegezugang auf verborgenem Board | JB | T2 (auf P angelegt) | **kein** anonymer Eintrag (gefaltet); aber ein **zweiter** Zugang auf P (Seed: eine zweite Zeile mit `VonSpalteId` NULL auf P, nach dem Anlegezugang) → **ein** anonymer Eintrag, `anzahl` +1 | L1 | Muss | B1806, B1807 | — |
| C7 | Zeile 10 nur an diesem Weg und in dieser Form | MI, JB | Strom `GET /api/ereignisse?board=…`, `GET /api/boards/{slug}`, `GET /api/aufgaben`, `GET /api/aufgaben/<T3>`, Kommentare; Differenztest mit Welt ohne P für alle `GET` | **kein** anderer Weg trägt einen anonymen Eintrag oder eine Spaltenzeile von P; Differenztest ist an Weg **und** Feld gebunden (Gegenprobe: dieselbe Abweichung an `GET /api/aufgaben/<T3>` macht ihn rot) | L2 | Muss | B1812 | — |

## D — Strikt weg: `board-entfernt`, gelöschtes Board, Feldänderungen (Zeile 3, PO-2 (a), B1806, B1812)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| D1 | `board-entfernt` nie sichtbar | MI, JB, SA | `<T4>/verlauf` nach Löschen von A | in **keiner** Antwort ein Eintrag der Art `aufgabe.board-entfernt` und **nicht** in `anzahl`; nie `{"verbleibend":…}`, nie ein Feld `board`; Mutante „`board-entfernt` als anonym“ rot | L1, L2 | Muss | B1806, B1812 | geprobt: Zeile `aufgabe.board-entfernt`, `BoardId` 3, `NeuerWert` `{"verbleibend":1}` |
| D2 | Board gelöscht: vorher Titel, nachher anonym (PO-2 (a)) | MI, SA | `<T4>/verlauf` vor und nach `DELETE /api/boards/archiv` | vorher: Zugang A mit `board` {slug, titel}; nachher: **derselbe Eintrag** als anonym (Titel A nirgends mehr, auch für `sa`, auch für den früheren Administrator); `anzahl` **unverändert**, `weiter` und Cursorwerte der übrigen Seiten **unverändert** (Position und `Nr` bleiben); `anzahl` zählt nie `board-entfernt` | L1, L2 | Muss | B1806, B1812 | geprobt: Board gelöscht = für niemanden sichtbar (`GeloeschtAm`); `T4` bleibt über E lesbar |
| D3 | Feldänderungen sind aufgabenweit (Entscheidung E1) | JB | `<T3>`: `aufgabe.titel` (alt `Marke-Titel-113`, neu), `aufgabe.labels`, `aufgabe.beschreibung`, `teilaufgabe.*` | alle **Voll** (kein `BoardId` in der Zeile → `Voll`), mit Marker im Titel (die Aufgabe zeigt Titel und Labels im Direktweg ohnehin); **A00180 „Erster Test“ (`jb` sieht keine Titeländerung) ist mit diesem Schema nicht erfüllbar und muss nach E1 geändert werden**; Mutante „`BoardId` NULL → anonym/verborgen“ rot (Feldänderungen verschwinden oder werden anonym) | L1, L2 | Muss (Test) | B1806, B1812 | **geprobt**: alle Feldereignisse tragen `BoardId = NULL` (Titel, Labels, Beschreibung, Teilaufgaben, Herkunft, Commits, Signal, Zuständige, Reservierung); nur `aufgabe.angelegt` und `aufgabe.board-entfernt` tragen ein Board |
| D4 | Abtastung der Sichtregel | — | Unit, je Art × {ohne Board, sichtbar, verborgen, gelöscht, archiviert} × {SA, nicht} | `Voll | OhneOrt | Anonym | Verborgen` je Zelle wie A00180: `angelegt` verborgen → `OhneOrt`; Spaltenwechsel verborgen → `Anonym`; `board-entfernt` verborgen → `Verborgen`; jede andere Art mit `BoardId` NULL → `Voll`; eine **neue** Art mit Board-Bezug ohne Regel → **Verborgen** (Positivliste, nicht Sperrliste) | L1 | Muss | B1806 | — |

## E — `anzahl` und Cursor (Zeile 4, B1805, B1807)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| E1 | Ein Prädikat für Zählung und Seite | JB | `<T3>` mit `limit=1..100` über alle Seiten | `anzahl` = Summe der Einträge über alle Seiten = **15**; zählt die 2 anonymen, nie `Verborgen`, nie den gefalteten Zugang; Mutanten „Prädikat nur in der Seite“ (`anzahl` 16/17) und „nur in `anzahl`“ rot | L1, L2 | Muss | B1807 | Tabelle: 16 Zeilen, 1 gefaltet |
| E2 | `weiter` und Nachbar | JB | `limit` so, dass der **(limit+1)-te** Treffer ein verborgener oder gefalteter wäre (Welt mit `board-entfernt` oder gefaltetem Zugang am Ende der Folge) | `weiter` ist `null`, wenn kein **gezählter** Eintrag mehr folgt (kein Phantom-Weiter mit leerer Folgeseite); die `limit+1`-Probe trägt dasselbe Prädikat; Mutante „Probe ohne Prädikat“ rot | L1 | Muss | B1807 | — |
| E3 | Gleichstand und Lückenlosigkeit | MI | `limit=1`, durch alle Seiten, in T3 gleiche `Zeitpunkt`-Paare (Nr 8/9, 13/14, 16/17) | Folge = die eine Vollfolge `Zeitpunkt DESC, Nr DESC`, **ohne Doppelte und Lücken**; Mutanten „Schranke nur `Zeitpunkt <`“ (verliert Gleichstand) und „Sortierung ohne `Nr`“ rot | L1 | Muss | B1807 | — |
| E4 | Cursor aus fremder Aufgabe | MI, JB | `nach=<weiter von T3>` gegen `<T1>`; `nach` aus `<T7>` (unsichtbar) gegen `<T3>` | nur Schranke im Pfad **dieser** Aufgabe: Einträge von `<T1>` unterhalb der Schranke, nie Zeilen von `<T3>`/`<T7>`; bei Schranke ohne Treffer: leere Liste, `anzahl` unverändert (die Gesamtzahl, nicht die Restzahl — Entscheidung E5), `weiter` `null`; kein Fehler, der zwischen vorhanden und nicht vorhanden unterscheidet | L1, L2 | Muss | B1807, B1811 | — |
| E5 | Cursor aus der Zukunft/Vergangenheit/Null | MI | `nach=3155378975999999999.9223372036854775807` (Maximum), `nach=1.1`, `nach=0.0`, `nach=<Ticks+1>.<Nr>`, Zeitpunkt in der Zukunft | gültig, wenn Form stimmt: erste Seite bzw. leer; **nie 500**; keine Zeile einer anderen Aufgabe | L1, L2 | Muss | B1805, B1807 | — |
| E6 | Form von `nach` | MI | `nach=` leer; ohne Punkt; `1.`; `.1`; `1.1.1`; `+1.1`; `-1.1`; `1.-1`; `01.1`; `1.01`; 20 Stellen links oder rechts (`99999999999999999999.1`); `9999999999999999999.1` (19 Stellen, über dem größten gültigen `Ticks` → würde `DateTimeOffset` sprengen); Nicht-ASCII-Ziffern (`٥.١`, `５.１`); Leerraum `%20`, Tab, `%00`; `1.1` doppelt; Groß-/Kleinschreibung `Nach=`; `1e3.1`; `0x1.1`; 2 000 Zeichen | **je 400 `verlauf.ungueltig`**, **nie 500**, nie 200 mit Rest; kanonisch: führende Nullen abgewiesen (wie `limit` im Bestand, Entscheidung E6); Rumpf und Köpfe byte-gleich zwischen `<T3>` und `U` | L1, L2 | Muss | B1805, B1811 | `limit`-Parser der Liste geprobt strikt (s. u.) |
| E7 | Form von `limit` | MI | `limit=0`, `1`, `100`, `101`, `-1`, `+5`, `05`, `005`, `5.0`, `5e1`, `0x32`, `٥`, `５`, `%205`, `5%20`, leer, `abc`, 20 Stellen, `limit=5&limit=6`, `Limit=5`, `LIMIT=5`, unbekanntes `x=1`, `limit=5&nach=1.1&nach=2.2` | 1 und 100 gültig (200), Vorgabe 50; alle übrigen **400 `verlauf.ungueltig`** (ein Code für alle, auch für doppelte und unbekannte Felder; Bestand der Liste trennt `lesen.limit-ungueltig` von `lesen.filter-ungueltig` — hier ein Code, Entscheidung E6); `limit=101` darf nie 200 sein (Größe) | L1, L2 | Muss (101, Doppelte) / Sollte (Rest) | B1805 | **geprobt Bestand** (`GET /api/aufgaben`): `0 -1 +5 05 005 5.0 5e1 0x32 %D9%A5 %EF%BC%95 %205 5%20 leer abc 20 Stellen` → 400 `lesen.limit-ungueltig`; doppelt/`Limit`/`LIMIT`/unbekannt → 400 `lesen.filter-ungueltig`; `101` → **200** (Cap der Liste ist höher) |
| E8 | Antwort nie größer als `limit` | MI | `limit=100` an einer Aufgabe mit 10 000 Ereignissen (Testbestand); `limit=1` | gelieferte Zeilen **≤ limit + 1** (`Lesemass`), `eintraege` ≤ `limit`, Antwort ≤ ≈ 0,5 MB; Zähler `Abfragen` gleich bei 1, 50, 100 Einträgen (≤ 8) | L1 | Muss (Verfügbarkeit) | B1804, B1807 | — |
| E9 | Bei 10 000 Ereignissen | MI | Messung B1804, erste Seite und Seite 100 | Bericht: logische Lesezugriffe und Dauer; über 50 ms oder 5 000 logische Lesezugriffe → Reserve-Index (Migration) vor dem Weitergehen; **kein Assert im Gate**; Zähler (nicht Wanduhr) bleibt Gate | L1 | Sollte | B1804 | — |

## F — Mutanten (jeder muss mindestens eine Zeile rot machen; jeder Wächter einzeln)

| M | Wächter | Mutation | rot an |
|---|---|---|---|
| M1 | `Verlaufssicht.Beurteile`, Anonym | der anonyme Eintrag trägt `board`, `slug`, `von`, `nach`, `spalte` oder `boardId` | B2, C1, C2 |
| M2 | `Beurteile`, Anonym/Voll | Feldänderung (`BoardId` NULL) wird anonym oder verborgen | D3, B1 (Differenz) |
| M3 | Anonym, Bewegen/Zugang | Zugang anders als Bewegen (andere Art, ein Feld mehr, andere Schlüsselreihenfolge) | C2 |
| M4 | SQL-Prädikat | Prädikat in `anzahl` vergessen / abweichend | E1, B1 |
| M5 | Seite, `limit+1`-Probe | Probe ohne Prädikat (Phantom-`weiter`) | E2 |
| M6 | Positivliste | Art roh (Rohwert von `AlterWert`/`NeuerWert`) | I1, I2, I3 |
| M7 | Faltung | Anlegezugang nicht gefaltet; auf verborgenem Board gefaltet nicht → anonymer Eintrag | B3, B4, C6 |
| M8 | `board-entfernt` | als anonym statt verborgen; in `anzahl` | D1, D2 |
| M9 | Ausgliedern | `neueAufgabeId` ohne Sichtprüfung; Sichtprüfung je Eintrag (N+1) | G1, G3 |
| M10 | Cursor | Schranke nur `Zeitpunkt <`; Sortierung ohne `Nr`; Cursor aus fremder Aufgabe als Schlüssel | E3, E4 |
| M11 | Form vor Sicht | Sicht vor Form (oder Form vor 401) | A1, A2 |
| M12 | Sicht der Aufgabe | gelöscht/ohne Platz unterscheidbar von unbekannt | A3 |
| M13 | `IstSuperadmin` | Superadmin sieht gelöschte oder archivierte Boards mit Ort; oder gar nichts | B6, D2 |
| M14 | `Aktiv` ↔ `NichtGeloescht` | archivierte Boards als sichtbar | B9 |
| M15 | `wer`/`ueber` | `wer` = Benutzer der Zeile statt Person; `ueber` fehlt | C4, H1 |
| M16 | `limit`-Obergrenze | Obergrenze 100 entfernt oder `limit` ignoriert | E7, E8 |
| M17 | Protokoll | Titel oder Name im Log | K1 |
| M18 | Anzeige | `innerHTML` statt `textContent` | J1, J2 |
| M19 | `no-store` | Kopf entfällt | A10 |
| M20 | Cursorparser | `DateTimeOffset`-Überlauf unbehandelt → 500 | E5, E6 |

## G — Ausgliedern (Zeile 6 und PO-2 (b), B1808, B1809)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| G1 | Neue Aufgabe nicht sichtbar | JB | `<T3>/verlauf`, Eintrag der Teilaufgabe, die nach P ausgegliedert wurde | Art `teilaufgabe.ausgegliedert`, `text` (≤ 500), **`neueAufgabeId` `null` und `nummer` `null`**; in der Antwort nirgends `<T7>`, `personal#2`, `c4bf…`; Rumpf byte-gleich zu dem einer Welt, in der die neue Aufgabe gelöscht wurde (Feld `null` in beiden); `GET /api/aufgaben/<T7>` für `jb` bleibt 404 | L1, L2 | Muss | B1808, B1809 | **geprobt**: gespeichert als `teilaufgabe.entfernt` mit `neueAufgabeId` im **`AlterWert`** (`{"teilaufgabeId","text","erledigt","version","nach","neueAufgabeId"}`) |
| G2 | Neue Aufgabe sichtbar | JB, MI | Teilaufgabe, die nach E ausgegliedert wurde | `neueAufgabeId` = Guid und `nummer` (Anzeige `entwicklung#2`) gesetzt; derselbe Eintrag für `mi` | L1, L2 | Muss | B1808 | — |
| G3 | Sichtprüfung ist eine Abfrage je Seite | MI | Seite mit 1, 10, 50 ausgegliederten Teilaufgaben | `Lesemass.Abfragen` gleich (≤ 8); **eine** Sichtabfrage über alle `neueAufgabeId` der Seite; Mutante „je Eintrag“ rot | L1 | Muss | B1808 | — |
| G4 | Später gelöscht, archiviert, ohne Board | JB | neue Aufgabe nachträglich gelöscht (I0112), archiviert (I0111), vom letzten sichtbaren Board genommen | `neueAufgabeId`/`nummer` `null` (nicht von „nicht vorhanden“ zu unterscheiden); archiviert **mit** Sicht → Guid (wie Direktweg, ADR-0117) | L1 | Muss | B1808 | — |
| G5 | Reine Entfernung | JB, MI | Teilaufgabe nur entfernt (`teilaufgabe.entfernt` ohne `neueAufgabeId`), Teilaufgabe verschoben, wiederhergestellt | Art `teilaufgabe.entfernt`/`.verschoben`/`.wiederhergestellt` mit **nur** `text` (und alt/neu bei `.text`); **nie** `nach`, `version`, `erledigt`, `teilaufgabeId` roh; die Art `teilaufgabe.entfernt` mit `neueAufgabeId` im Rohwert wird zu `teilaufgabe.ausgegliedert`, die ohne bleibt `entfernt` | L1 | Muss | B1809 | geprobt: plain-Entfernung hat kein `neueAufgabeId` (Nr 22) |
| G6 | Die neue Aufgabe | MI (und JB mit Sicht auf die neue Aufgabe) | `<T7>/verlauf` | `aufgabe.ausgegliedert` mit **keinem** Feld; nie `quelleAufgabeId`, `teilaufgabeId`, Titel, Nummer, Guid der Quelle; Labels der neuen Aufgabe (`aufgabe.labels`, vom Ausgliedern geerbt) sind Voll | L1, L2 | Muss | B1809 | **geprobt**: `NeuerWert` `{"quelleAufgabeId":…,"teilaufgabeId":…}` — roh nie ausgeben |
| G7 | Nummer nur unter Sichtprüfung (PO-2 (b)) | — | Positivliste | die **Aufgabennummer als eigenes Feld** neben `neueAufgabeId` (A00180 muss erweitert werden; **Folge für den Bau**: Eintrag in A00180 Positivliste und `Verlaufsdarstellung`, im Bubble B1808/B1809 aufnehmen), beide `null` ohne Sichtrecht, beide gesetzt mit | L1 | Sollte (Bubble) | B1808, B1809 | — |

## H — Key und `ueber` (Zeile 7, B1808, B1810)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| H1 | Agent über Key | AG | `ag` ändert Titel und Labels von T3 mit Key von `mi` und Kopf `X-KanbanE-Wer: ag`; `mi` liest | beide Einträge `wer` `ag`, `ueber` `mi` (Kürzel und Name, nur diese Felder); der Eintrag ohne Kopf: `wer` `mi`, `ueber` `null` | L2 | Muss | B1808, B1810 | **geprobt**: `BenutzerId` 2 (`mi`), `PersonId` 4 (`ag`) in den Zeilen Nr 45/46 |
| H2 | Nie mehr als der Eigentümer | AG | Key von `jb` mit `X-KanbanE-Wer: ag` liest `<T3>`, `<T7>`; Key von `nr` | `jb`-Key: nur Sichtbares von `jb` (2 anonym, `<T7>` 404); `ag` selbst hat keine eigene Sicht (die Sicht bleibt die des Eigentümers); Key `nr` 404 byte-gleich zu `U` | L2 | Muss | B1810 | Direktweg ebenso (Eigentümersicht) |
| H3 | `ueber` nie leaken | JB | `<T3>` mit Agent-Einträgen auf P (anonym) | `ueber` des anonymen Eintrags nennt nur `{kuerzel, name}` des Eigentümers (instanzweit sichtbar, Zeile 3 der Ausnahmeliste); nie die Key-Id, den Key-Namen oder `X-KanbanE-Wer`-Rohwert | L2 | Muss | B1809 | — |
| H4 | Eingeladener | JB | liest | nur Sichtbares (B-Zeilen); nie 403 | L2 | Muss | B1810 | Direktweg `eingeladen` 200 geprobt |

## I — Positivliste und Marker (Zeile 9, B1809)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| I1 | Idempotenzschlüssel | MI, JB | `<T6>/verlauf` | `aufgabe.angelegt` ohne `schluessel`/`key`; Marker `Marke-Schluessel-113` im Rumpf **nirgends**; **gespeichert unter dem Namen `key`** (nicht `schluessel`): Abtasttest liest die Rohzeile mit dem lesenden Parser und sucht jeden Marker, nicht nur den Feldnamen aus A00180 | L1, L2 | Muss | B1809 | **geprobt**: `NeuerWert` `…,"boardId":1,"spalteId":1,"key":"Marke-Schluessel-113"` |
| I2 | Beschreibung | JB | `<T3>` | `aufgabe.beschreibung` nur `laenge` (Zeichen; 0 = entfernt, 20 000 = Obergrenze); **nie** der Text `Marke-Beschreibung-113`; die gelesene Zeile enthält den Text nie (`LEN` in SQL, `NVARCHAR(MAX)` je Zeile nicht gelesen — Zähler Bytes/Zeile) | L1 | Muss | B1809 | **geprobt**: `NeuerWert` = voller Text |
| I3 | Commits | JB | Aufgabe mit Commits `abcdef1234567`, Hash 64 Zeichen, 500 Verweise | nur `anzahl`; nie Hash, nie `anwendungId` | L1 | Muss | B1809 | — |
| I4 | Abtastung je Art | — | Unit: jede Art der Positivliste mit Markerwerten in **jedem** Feld des Rohwerts | der Eintrag trägt **genau** die Grundfelder und die Felder seiner Zeile (Menge, nicht Teilmenge); `aufgabe.klasse`: `{schluessel}` (Rohwert `{"klasseId":n}` wird aufgelöst, nie `klasseId`, nie Bezeichnung/Farbe einer Klasse eines verborgenen Boards); `aufgabe.herkunft`: `anwendung` heutiges Kürzel, `verweis`; `aufgabe.reserviert`: `instanz`, `person`, `abgeloest`; unbekannte Art → nur Grundfelder, **nie der Artname roh in der Oberfläche** (J3) | L1 | Muss | B1809 | — |
| I5 | Architekturtest | — | jede Art, die ein Schreiber in `AufgabeEreignis` schreibt (Konstanten und `AufgabeFeldAnhaengenAsync`-Aufrufe, `teilaufgabe.*`), hat eine Zeile oder steht in der Liste „bewusst bloß“; Mutante: neue Art ohne Zeile → rot | L1 | Muss | B1809 | Arten heute: angelegt, titel, klasse, labels, faellig, beschreibung, herkunft, commits, signal, zustaendige, reserviert, freigegeben, teilaufgabe.*, ausgegliedert, board-entfernt |
| I6 | Altform und Neuform | MI | Ereignis mit Kürzel/`zustaendige` (Altform) und Ids (Neuform) desselben Vorgangs; abgelöstes Kürzel; stillgelegte Person | gleicher Eintrag (V5); Kürzel stehen als **heutiges** Kürzel über den Primärschlüssel; stillgelegt als Text; nie das gespeicherte alte Kürzel als Fremdschlüssel | L1 | Sollte | B1808 | — |
| I7 | Fremdtext im Rohwert ist Text | MI | Titel `Marke-Titel-113 <b>x</b>`, Labels mit Anführungszeichen, `<` im Speicherformat | Rücklese über den echten Parser liefert den Klartext; keine doppelte Kodierung; Markup bleibt Zeichenkette | L1 | Muss | B1809 | geprobt: Speicherform maskiert `<` als `<` |

## J — Fremdtext und Anzeige (Zeile 10, B1814, B1815, B1819, B1820)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| J1 | Markup | MI (B) | Titel, Labels, Teilaufgabentext, Personenname, Boardtitel mit `<img src=x onerror="window.__x=1">`, `<b>`, `"` | im Fenster **nur Text**: `window.__x` bleibt `undefined`, im DOM kein `<img>`/`<b>` aus Fremdtext, Markerscan der Seite; Mutante `innerHTML` rot | B | Muss | B1814, B1815, B1820 | Platzhalter heute |
| J2 | Steuer- und Bidi-Zeichen | MI (B) | Titel mit U+202E, U+2066, U+0007, Nullzeichen-Ersatz; Name mit Umkehrzeichen | Anzeige nur `textContent`; Umkehrzeichen verdecken **nie** das Kürzel oder den Satzrest der Zeile (Isolation `bdi`/`unicode-bidi`, Kürzel getrennt); Steuerzeichen führen nicht zu Zeilenumbruch im Satz „Beschreibung geändert (n Zeichen).“ | B | Sollte | B1814, B1819 | — |
| J3 | Unbekannte Art | MI (B) | Eintrag mit Art ohne Zeile | Satz „Aufgabe geändert.“, **nie** der Artname oder Rohwerte; leere Werte: „kein Wert“ | B | Sollte | B1814 | — |
| J4 | Größe je Eintrag | MI | Titel 200 Zeichen alt/neu, 20 Labels × 50, Teilaufgabentext 500, Anwendungsverweis | Antwort je Eintrag nach oben begrenzt; Fenster bricht lange Texte um (360 px kein waagerechtes Scrollen); Obergrenze 100 Einträge ≈ 0,5 MB | L1, B | Sollte | B1807, B1819 | — |
| J5 | Adresse/Link | MI (B) | Aufgabenverweis `#<n>` im Satz, nur bei `neueAufgabeId` | Verweis wird aus einer **Kennung der Form 8-4-4-4-12** (ASCII-Hex) gebaut, nie aus Rohtext; `javascript:`-Schema ausgeschlossen | B | Muss | B1814 | — |
| J6 | Nach Abmelden/Entzug | MI (B) | Abmelden bzw. Entzug des Rechts, Zurück-Taste, Neuladen | im Fenster, Speicher und Cache steht nichts vom Verlauf; Live-Neulesen ohne Recht → 404 → „Der Verlauf konnte nicht geladen werden.“, nie alte Zeilen | B | Muss | B1818, B1820 | — |

## K — Protokoll und Verfügbarkeit (Zeile 11, B1810)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| K1 | Kein Inhalt im Protokoll | MI, JB | je ein Aufruf mit allen Markern in Welt, danach Suche in Log-Ordner und `Console` | Zeile `aufgabe.verlauf-gelesen` mit Aufgaben-Id, Benutzer-Id, `anzahl`, `limit`, `zugang`; **kein** Marker (Titel, Name, Boardtitel, Anwendungsverweis); Positivkontrolle: der Marker steht im Rumpf der Antwort; abgewiesene Aufrufe (400, 404) protokollieren **nur** Ids und Grund, nie `nach`/`limit` roh als Text | L2 | Muss | B1810 | geprobt: Direktweg-Zeile `aufgabe.gelesen` trägt nur Ids und `abfragen=8`, keinen Marker im Log |
| K2 | Kein Weg ohne Konto bindet Last | A0 | 1 000 Aufrufe `GET …/verlauf` ohne Ausweis, mit `?nach=` 2 000 Zeichen, langsames Tröpfeln einer Anfrage mit Körper | 401 vor Form und Datenbank, **Zähler 0**, Speicher und Worker stabil; ein Körper am `GET` wird nicht gelesen | L2 | Muss | B1811 | Kette trägt — Regression |
| K3 | Angemeldeter | JB | 200 Aufrufe in Folge, `limit=100` | feste Zahl Abfragen; kein Speicherwuchs je Aufruf; keine NVARCHAR(MAX)-Lesung der Beschreibung | L1 | Sollte | B1804, B1807 | — |
| K4 | Gelöschte Aufgabe | MI | `<T>` endgültig gelöscht (I0112) | 404 byte-gleich zu `U`; Ereignisse bleiben in der Tabelle (Berichte, Superadmin über die Datenbank) | L1 | Muss | B1810 | — |
| K5 | Beschreibung der Endpunkte | A0 | `GET /api/endpunkte` (Kurz) und `?format=voll` vor/nach | Größe nach dem Bau gemeldet (Erwartung: Zuwachs ≈ 120 B Kurz, ≈ 930 B Voll gegenüber dem eigenen Vorher-Stand); Grenzen 24 576/49 152 B nie angehoben; der Weg trägt `wirkung` `aufgabe`, `zugangsgrenze` `auch-key`, keine Mindeststufe | L2 | Sollte | B1811 | geprobt am Bestand `d3777955`: Kurz 18 134 B, Voll 44 171 B (die ADR nennt 13 029/37 472 für einen älteren Stand; der Bau misst vorher gegen den eigenen Stand, Voll darf nach dem Weg 49 152 B nicht überschreiten, Abstand heute 4 981 B) |

## L — Zeit, Wiederholung, Nachtrag (B1807, B1818)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| L1 | Nachtrag zwischen zwei Seiten | MI | Seite 1 (`limit` 3), dann Nachtrag mit `Zeitpunkt` vor der Schranke, Seite 2 mit `weiter` | der Nachtrag erscheint **nicht** doppelt und die Folge hat keinen Fehler; Eintrag liegt an seinem fachlichen Platz und fehlt in der bereits gelesenen Folge (Hinweis, Live-Neulesen holt ihn: B1818); `anzahl` steigt um 1 | L1 (Haken) | Sollte | B1807, B1818 | — |
| L2 | Gleichzeitiger Schreibzugriff | MI | Schreiben während der Lesung (Haken zwischen Zählung und Seite) | Zählung und Seite kommen aus **einer** Abfrage/Momentaufnahme (RCSI) — nie `anzahl` ≠ gelieferter Menge einer Seite ohne `weiter` | L1 (Haken) | Sollte | B1807 | — |
| L3 | Dieselbe Anfrage zweimal | MI | zwei `GET` mit gleichem `nach` | byte-gleich (bei unverändertem Stand), der Weg schreibt nie | L2 | Muss | B1811 | — |
| L4 | Live liest nur die erste Seite | MI (B) | Strommeldung `aufgabe.bewegt/geaendert/angelegt` bei offenem Verlauf; drei Meldungen während einer Lesung | genau eine weitere Lesung der ersten Seite; Meldung einer **anderen** Aufgabe: keine Lesung; nach Verlust des Rechts: 404 und Fehlertext | B | Sollte | B1818 | — |

## Entscheidungen und offene Fragen (mit Empfehlung; keine hält den Bau auf)

| # | Frage | Empfehlung | Folge für den Bau |
|---|---|---|---|
| E1 | **Feldänderungen tragen kein Board** (`BoardId` NULL, geprobt): „jede Feldänderung mit Board des verborgenen Boards erscheint nicht“ (Auftrag, ADR-0121 Festlegung 4, A00180 Erster Test) trifft **keine einzige Zeile**. Soll der Verlauf Titel/Label/Teilaufgaben-Änderungen aus der Zeit zeigen, in der die Aufgabe nur auf dem verborgenen Board lag (auch `aufgabe.angelegt` mit Titel)? | **Ja, aufgabenweit sichtbar** (Voll): die Aufgabe ist ein Objekt, wer sie sieht, sieht ihre Spur; Orte (Board, Spalte) bleiben geschützt. Die Alternative (Zeitscheibe je Platz) braucht ein Schema und ist keine Karte dieser Größe. A00180 „Erster Test“ ändern: `jb` sieht die Titeländerung. **Frage 1 an den product-owner** (Auftrag nennt „Bewegungen“, nicht Feldwerte; PO #113 Frage 1 sagt „jede Feldänderung des verborgenen Boards bleibt strikt weg“ — ein Satz, der mit dem Schema leerläuft) | D3, B3; A00180/ADR-0121 Wortlaut nachziehen |
| E2 | `aufgabe.board-entfernt` schreibt heute nur `BoardLoeschen` (geprobt). Früher sichtbare Bewegungen werden für jeden anonym (Superadmin eingeschlossen) | **gewollt** (PO-2 2026-12-16, bestätigt) | D1, D2 |
| E3 | Archiviertes Board = nicht sichtbar? | **ja, wie der Direktweg** (geprobt: `boards` der Aufgabe führt es nicht mehr); Zurückholen macht Einträge wieder Voll. `Aktiv` ist das Sichtprädikat auch hier | B9 |
| E4 | Sicht zur Lesezeit, nicht zur Ereigniszeit (Erteilen/Entziehen wirkt rückwirkend auf die ganze Spur) | **ja** (jeder Lesezugriff prüft frisch; ein Zeitscheiben-Recht gibt es nicht) | B6, B7 |
| E5 | `anzahl` bei `nach`: Gesamtzahl der gezählten Einträge oder Restzahl ab Schranke? | **Gesamtzahl** (gleich auf jeder Seite; ein Prädikat); steht in R00169 | E4, E1 |
| E6 | Ein Fehlercode `verlauf.ungueltig` auch für doppelte, unbekannte und anders geschriebene Felder und für führende Nullen im Cursor | **ja** (Bestand trennt `lesen.limit-ungueltig`/`lesen.filter-ungueltig`; ADR-0121 Festlegung 1 nennt einen Code) | E6, E7 |
| E7 | Seeder: kein API-Weg für ein zweites Board (`ziehen` verlegt nur im Board) | Testseeder per `INSERT` (Platz und Spaltenwechsel), dokumentiert im Treiber | Testwelt B1812, B1813 |
| E8 | Nummer der ausgegliederten Aufgabe als Feld (PO-2 (b)) | **ja**, beide `null` ohne Sicht | G1, G7 |

**Nicht abgedeckt**: L3 (kein vorgelagerter Webserver im Projekt); Last- und Wanduhr-Proben (nur Zähler als Gate, Messung B1804 im Bericht); Spalten-Id und Termin-Id (keine neuen Wege); `ETag`/Bedingte Anfragen (Weg trägt `no-store`); Board-Folge von I0043 (bekommt dieselbe Sichtfunktion mit eigener Matrix); Kommentare und Fortschritt (nicht im Verlauf, PO Frage 5).
