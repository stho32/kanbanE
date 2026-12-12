# Angriffsmatrix I0090 — Nur Sichtbares, überall: kein Lesekanal der API und der Oberfläche verrät etwas von einem Board, auf das der Aufrufer kein Recht hat

Karte #90 · R00134 · F0103 (B1366–B1374) und F0104 (B1375–B1377) · Zweig karte/90 (Stand 9a90f98b) · Grundlage ADR-0089, A00144, X00002, PO #90 (nicht sichtbar heißt 404; Seitenkanal-Liste geschlossen). Schwester: `Angriffsmatrix-I0089.md` auf karte/89 (Menge, Kontrollpaar, Mutanten) — hier übernommen und verwiesen, nicht wiederholt.

Schutzziel: Wer kein Recht auf ein Board hat, erfährt von ihm nichts — keine Antwort, kein Strom, kein Zähler, kein Kopf, kein Fehlertext, keine Seite im Browser, kein Schlüssel im Browser-Speicher. Die Prüfung selbst (Markerscan plus Differenz) darf nicht grün werden, weil ihre Menge, ihre Welt oder ihre Adresse leer misst.

Akteure (Welt wie R00134):
- A0 ohne Konto
- A1 `jb`: eingeladen auf „Entwicklung“ (E), kein Recht auf „Personal“ (P), mit Sitzung und mit eigenem Key
- A1a Agent: Key von `jb`, mit und ohne Kopf `X-KanbanE-Wer`
- A2 `fr`: kein Recht auf E und P (Fremder)
- A3 `mi`: Administratorin von E und P (Positivkontrolle)
- A4 `jb` mit Recht `bearbeiten` auf P, Entzug mitten im Lauf
- A5 Superadmin (Sitzung / Key)
- W1 = Welt mit P (Marker `zqx7personal` in allen Textfeldern, die P gehören); W2 = dieselben Inhalte ohne P

Linien:
- L1 Unit/Integration im Framework (Metadatum, Startprüfung, Welt-Bauer, Differenzfunktion)
- L2 echtes Programm über den Einstieg (Kestrel, API-Treiber, eigene Test-Datenbank): hier läuft jede Pfad-, Kopf- und Methodenvariante
- L2b Browser gegen dasselbe Programm (Markerscan der Seite)
- L3 vorgelagerter Server: nicht abgedeckt — das Projekt konfiguriert keinen (Kestrel direkt); Pfadzeilen gelten nur für Kestrel

Spalten: M/S = Muss (Sicherheit: Grenze umgangen, Geheimnis offen, oder Probe blind) / Sollte (Härtung, hält nichts auf). „heute“ = nach Code gelesen, kein Build: `rot` = Baustein fehlt, `grün*` = Code antwortet laut Lesung richtig (erste Fahrt bestätigt; Zeile bleibt als Regression), `offen` = nur durch Fahrt zu klären, `LOCH` = Lesung zeigt eine Abweichung.

## Kontrollpaar (muss heute UND danach gelten, sonst misst die Matrix nichts)

- K1: A3 `mi` liest `GET /api/boards/zqx7personal` (Sitzung) → 200, Marker im Rumpf; dieselbe Suche `GET /api/boards?q=zqx7personal` → genau ein Eintrag. (Der Marker ist in der Welt auffindbar.)
- K2: A1 `jb` liest `GET /api/boards/entwicklung` → 200 ohne Marker; Aufgabe `entwicklung#3` → 200 mit einem einzigen Board „Entwicklung“.
- K3 (Gegenprobe des Vergleichs): derselbe Vergleich „P-Adresse gegen `gibt-es-nicht`“ als `mi` muss **ungleich** sein (200 gegen 404) — beweist, dass die Differenzfunktion Unterschiede findet.
- K4 (Gegenprobe der Suche, F0104): Probesicht mit Marker nur in einem versteckten Datenattribut → 1 Fund mit Element und Attribut; ohne Marker → 0.
- Jede Zeile „A1 → 404 gleich“ hat denselben Aufruf mit A3 als Positivkontrolle **mit gültigen Zusatzangaben**: ein Aufruf, der als `mi` schon 400 liefert, beweist nichts.

„Gleich“ heißt: Statuscode, Fehlercode, Rumpf (Byte), alle Antwortköpfe außer `Date` und der Anfragekennung, **je Weg** (die Fehlercodes sind je Weg verschieden: `board.nicht-gefunden` beim Lesen, `board.unbekannt` auf Rechte/Löschfolgen/Nummernkreis — Gleichheit je Weg, nie über Wege).

---

## Teil 1 — Menge: Welche Wege sind abzutasten (der Allquantor)

Quelle der Wahrheit der Menge: alle `GET`-`RouteEndpoint` aus `app.DataSources`; die Wegliste (`GET /api/endpunkte`) ist die Abtastmenge des Tests und wird dagegen abgeglichen (wie I0089 V1–V6). Bestand laut A00144: 35 `MapGet` (die Zählung im Code ist Sache der ersten Fahrt von B1369).

| # | Variante | Akteur | Prüfung | erwartet | L | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| M1 | GET-Weg ohne Wirkungsangabe | — | Start mit Probeweg `app.MapGet("/api/probe", …)` | `StartVerweigertException`, Meldung nennt `GET /api/probe`; mit Wirkung startet es | L1/L2 | Muss | B1367/B1368 | rot (Ausnahme für `GET` in der Startprüfung, R00133) |
| M2 | Weg ohne Methodenmetadatum (`Map`, `MapFallback` mit Muster unter `/api`) | — | Start | verweigert wie M1 (zählt als Weg jeder Methode); Fangweg und Startseite-Rückfall nur nach **Identität** (Marker-Metadatum), nicht nach Muster | L1 | Muss | B1368 | rot; siehe I0089 V2/V3 (Abhängigkeit) |
| M3 | Menge DataSources = Menge Wegliste: zwei GET mit gleichem Pfad nach Normalisierung (`{slug}`/`{board}`, `{id:int}`) fallen im OpenAPI-Dokument zu einem Eintrag zusammen | — | Zahl `GET` in DataSources gleich Zahl lesender Einträge der Wegliste (35 = 7 board + 2 aufgabe + 3 sichtbare + 6 instanz + 9 offen + 2 eigen + 6 anonym) | gleich; sonst rot mit dem Namen | L1/L2 | Muss | B1369 | rot (kein Abgleich). Der Test zählt aus `app.DataSources`, nicht aus der Prosa von A00144/R00134 (Bestand laut A00144: 35) |
| M4 | Untergrenze: Beschreibung nennt < 9 Board-/Aufgabenwege, < 3 Mengenwege oder weniger Wege mit Wirkung als lesende Wege | — | Test mit leerer/gekürzter Beschreibung | Test scheitert (nicht leer-grün) | L1 | Muss | B1369 | rot |
| M5 | Pfadregel der Gegenprobe: Weg mit `{slug}`/`{guid}`/Board-Abfrage trägt `offen`/`eigen`/`anonym`/`instanz` | — | Probeweg `GET /api/x/{slug}` mit `offen` | Test rot mit Namen; die Pfadregel verweigert nur zusätzlich, gibt nie frei (Gegenprobe, nicht Quelle) | L1 | Muss | B1369 | rot |
| M6 | Falsch deklarierte Wirkung (Boardweg als `offen`) darf die Abtastung nicht blenden | A1 | Differenz und Markerscan über **alle** GET, **nicht** nach Wirkung gefiltert | Probeweg mit `offen`, der den Titel von P ausgibt, scheitert mit Weg und Fundstelle (Kriterium 7) | L2 | Muss | B1373 | rot (Probeweg fehlt) |
| M7 | Menge der Wege mit `offen`/`eigen`/`anonym` = genau die feste Liste (A00144: 9 + 2 + 6), je mit Grund | — | zusätzlicher Weg → rot mit Namen; Eintrag entfernt → rot | gleich | L1 | Muss | B1369 | rot |
| M8 | Wege aus den Zweigen karte/77–82 (Klassen/Anwendungen je Board, Termine, Berichte, Transkripte) | — | beim Merge: Wirkung `board`/`sichtbare`; stehen in der Welt mit Marker | Start verweigert, wenn die Wirkung fehlt; Test rot, wenn ein Textfeld ohne Marker bleibt | L1/L2 | Muss (Merge-Hinweis) | B1366/B1373 | latent: heute keiner der Wege auf diesem Zweig |
| M9 | GET, der nicht über `Map*` entsteht (Middleware, die selbst antwortet) | — | `app.Use`-Lambdas in `KanbanE.Web` lesen | keine liefert Boardinhalt | L1 | Sollte | — | grün* (Zugang, Sperren, Protokoll) |
| M10 | Zweiter Eingang desselben Inhalts: Beschreibungsseite und Dokument (`GET /api/endpunkte*`, anonym) | A0 | Markerscan beider | kein Marker, keine boardbezogene Beschreibung (statisch aus dem Code gebaut) | L2 | Sollte | B1373 | grün* |

## Teil 2 — Adressen: dieselbe Antwort wie für nicht vorhanden (je Weg, 9 Wege board/aufgabe)

Wege: `GET /api/boards/{slug}` · `…/spalten/{id}/karten` · `…/info` · `…/transkripte` · `…/rechte` (Mindeststufe administrator) · `…/loeschfolgen` (administrator) · `GET /api/ereignisse?board=` · `GET /api/aufgaben/{guid}` · `…/kommentare`. Adressenpaare: P gegen `gibt-es-nicht`; Guid einer Aufgabe nur auf P gegen frische Guid; **Kreisadresse `<kreis>#<nr>`** gegen unbekannte Nummer.

| # | Variante | Akteur | Aufruf | erwartet (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S1 | Adresse von P je Weg, Sitzung | A1 | je Weg, gültige Zusatzangaben | 404 gleich der Antwort für die nicht vorhandene Adresse (Status, Code, Rumpf, Köpfe); nie 403 `recht.fehlt` | Muss | B1370 | grün* (alle Interactors entscheiden Sichtbarkeit als erste Abfrage: `BoardAnsehen:21`, `KartenSeiteLesen:29`, `BoardInfoLesen`, `BoardTranskriptLesen`, `RechteLesen:14`, `Boardloeschzugang`, `AufgabeLesen:50`, `KommentareLesen`) |
| S2 | wie S1, Key | A1a | Bearer-Key, Wege mit `.AuchMitKey()` | 404 gleich | Muss | B1370 | grün* |
| S3 | Key an Weg nur mit Sitzung (`…/rechte`, `…/loeschfolgen`) | A1a | beide Adressen | 403 `anmeldung.sitzung-erforderlich` für **beide** (Prüfung vor Auflösung des Slugs) | Muss | B1370 | grün* (`Anmeldepflicht.PruefeFreigabeUndPasswortpflicht`, Weg ohne `.AuchMitKey()`) |
| S4 | Validierung vor Sichtbarkeit: ungültige Zusatzangabe an P | A1 | `…/karten?limit=0`, `?nach=müll`, Spalte `999999`, Spalte `abc`, `?kartenProSpalte=9999`, `?q=zqx7personal` | die Antwort, die dieselbe Anfrage an `gibt-es-nicht` bekommt (400 mit gleichem Code **oder** 404 — nie 400 hier und 404 dort). Heute prüft die Form **vor** der Sichtbarkeit und unabhängig vom Board (`KartenSeiteLesen:16-23`, `BoardAnsehen:14-18`) → beide 400 gleich | Muss | B1370 | grün* (Gleichheit hängt nur an der Form; Fahrt bestätigt) |
| S5 | Spalte von P unter dem Slug von E (Elternobjekt vertauscht) | A1 | `GET /api/boards/entwicklung/spalten/{id-einer-Spalte-von-P}/karten` | 404 gleich der Antwort für eine nicht vorhandene Spaltennummer (`LiesSeiteAsync(board.Id, spalteId)` → null → `board.nicht-gefunden`) | Muss | B1370 | grün* |
| S6 | Aufgabe nur auf P: Guid | A1 | `GET /api/aufgaben/{guid}`, `…/kommentare` | 404 `aufgabe.nicht-gefunden` gleich frischer Guid (Plätze leer → `KeineSichtbareAufgabe`) | Muss | B1370 | grün* |
| S7 | Aufgabe nur auf P: **Kreisadresse** `<kreis-von-P>#1` gegen `<kreis>#999` | A1 | **Achtung Form:** die Adresse ist `slug#nr` (`EigeneAufgabenadresse`, `#` Pflicht), **nicht** `ZQX-1`. `ZQX-1`/`ZQX-999` haben kein `#` und kein Guid-Format → beide 400 `aufgabe.ungueltig`: gleich, aber die Probe misst nichts (blind). Kontrolle: `mi` liest `<kreis>#1` → 200 | Muss (Probe blind) | B1370 | LOCH in der Probenformulierung (R00134 US-2 nennt `ZQX-1`); Verhalten grün* |
| S8 | Aufgabe nur auf P, Kreis global (Kreis läuft über E und P) | A1 | `<globaler-kreis>#<nr-der-Aufgabe-von-P>` | 404 wie nicht vorhandene Nummer; Lücken der Nummern sind die feste Ausnahme (PO #90 Frage 2) | Muss | B1370 | grün* |
| S9 | Aufgabe auf E und P (`entwicklung#3`) | A1 | `GET /api/aufgaben/{guid}` und `…/kommentare` | 200; `boards` nennt nur E (Slug, Titel, Spalte); Rückverweis/Herkunft nennt P nicht; **kein** Marker | Muss | B1370/B1373 | grün* (`LiesSichtbareDerAufgabeAsync`; Quelle nur bei sichtbarem Platz, `AufgabeLesen:68-90`) |
| S10 | Schreibweisen der Adresse | A1 | `/api/boards/ZQX7PERSONAL`, `…/zqx7personal/` (Schrägstrich), `%7a%71%78…` (kodiert), `zqx7personal%00`, `zqx7personal;x=1`, `%2e%2e`, 4000 Zeichen, Unicode-Variante, gültiger Slug mit Leerzeichen | je Variante dieselbe Antwort wie die gleich geformte Adresse für `gibt-es-nicht`; nie 500, nie 2xx | Muss | B1370 | grün* für Kestrel (Punktsegmentsperre `Pfad/Punktsegmentsperre.cs`, `Boardslug.KannEinSlugSein`); Fahrt bestätigt |
| S11 | Methoden und Köpfe | A1 | `HEAD`/`OPTIONS` auf die P-Adresse und die Nichtadresse; `If-None-Match: *`, `If-Modified-Since`, `Range: bytes=0-1`, `Accept: text/event-stream`, `Accept-Encoding`, `Accept-Language` | `HEAD`/`OPTIONS` → 405 vom Fangweg, gleich für beide; bedingte Köpfe ändern nichts (kein `ETag`/`Last-Modified` an Boardwegen: nur `…/kuerzel-folgen` setzt `ETag`) | Sollte | B1370 | grün* |
| S12 | Köpfe als Orakel: `Content-Length`, `Content-Type`, `Cache-Control`, `Vary`, `Set-Cookie`, `Server`, `Strict-…` | A1 | P-Adresse gegen Nichtadresse, je Weg | gleiche Köpfe (Rumpf konstant `{"fehler":"…"}`, `Cache-Control: no-store` setzt `Anmeldepflicht` für **jede** Antwort unter `/api`); `Retry-After` nur bei 503 | Muss | B1370 | grün* (`Fehlerantwort` ist ein Feld; kein Weg setzt an der 404 einen Zusatzkopf) |
| S13 | Gleichheit vollständig, nicht nur Status | A1 | alle S1/S2/S6-Zeilen als Bytevergleich von Rumpf und Köpfen, mit Ausnahmen `Date` und Anfragekennung | gleich | Muss | B1370 | grün* |
| S14 | Fehlertext/Protokoll: 500 durch Eingabe | A1 | Adresse mit ungültigem UTF-8, doppelt kodiert, `\u0000`, überlang | 400/404 gleich; nie 500; Rumpf nennt weder Adresse noch Ausnahme | Muss | B1370 | offen (Fehlerprotokoll `Fehlerprotokoll.cs`: Fahrt) |
| S15 | Fremder A2 (kein Recht auf E und P) | A2 | alle Wege mit Adresse E | 404 gleich der für nicht vorhandene Adresse | Muss | B1370 | grün* |
| S16 | Ohne Konto | A0 | alle Wege der 9 | 401 `anmeldung.erforderlich`, gleich für P und Nichtadresse; kein Weg ohne Konto außer der anonymen Liste | Muss | B1370 | grün* |
| S17 | Zeitorakel: Antwortzeit P gegen Nichtadresse | A1 | je 200 Wiederholungen, zufällige Reihenfolge, nur bei `uptime` < 2 | kein stabiler Unterschied. **Hinweis:** `slug#nr` hat heute zwei Abfragen für „nur auf P“ gegenüber einer für „unbekannte Nummer“ (`AufgabeLesen:35-58`: `LiesKennungAsync` null → Ende, sonst `LiesSichtbareDerAufgabeAsync`) | Sollte | B1370 | grün* für Guid und Slug (eine Abfrage); offen für `slug#nr` |

## Teil 3 — Mengen, Zähler, Seitenmerkmale, Suche (3 Wege `sichtbare`)

Wege: `GET /api/boards` (Liste, `q`, `sortierung=zuletzt`, `seite`, `proSeite`), `GET /api/board-uebersicht`, `GET /api/archivierte-boards`. Die Antworten tragen nach Code **`boards`, `weiter`, `archivierte`** (Liste), `boards[].karten`, `archivierte` (Übersicht) — **kein Feld `gesamt`/`eintraege`** (Boardauswahlantwort.cs:6, Uebersichtsantwort.cs:8). Der Test zieht die Felder aus dem Antwortdokument, nicht aus der Prosa des Kriteriums; ein Test, der `gesamt` liest, wäre leer-grün.

| # | Variante | Akteur | Aufruf | erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| Z1 | Suche nach dem Marker | A1 | `GET /api/boards?q=zqx7personal` | `boards` leer, `weiter` false, `archivierte` wie W2; als A3 genau ein Eintrag (K1) | Muss | B1371 | grün* (`QuelleMitBoardrecht`, `BoardsuchRepository.cs:32-33`) |
| Z2 | Teilwort, Groß/Klein, Akzente, Slug-Teil | A1 | `q=zqx`, `q=QX7`, `q=ZQX7PERSONAL`, `q=zqx7pérsonal` (CI/AI-Collation) | leer | Muss | B1371 | grün* (Treffer prüft nur Titel und Slug **innerhalb** der Sichtbarkeitsquelle) |
| Z3 | Suche in Textfeldern von P (Beschreibung, Kommentar, Label) | A1 | `q=<Wort aus einer Aufgabe von P>` | leer (die Suche kennt nur Titel und Slug von Boards) | Muss | B1371 | grün* |
| Z4 | Seitenmerkmale: jede Seitengröße, `seite` hinter dem Ende, `weiter`, Reihenfolge, Sortierung `zuletzt` und Titel | A1 | `proSeite` = 1, 2, 40, 100; `seite` = 1…n+1; Rechenbeispiel: W1 hat 2 Boards, `jb` sieht 1 → `boards` Länge 1, `weiter` false in beiden Welten; mit `proSeite=1`: `weiter` false (nicht true!) | Zähler und `weiter` gleich W2; Position der Einträge gleich | Muss | B1371 | grün* (`FETCH NEXT @Fenster` über die sichtbare Quelle) |
| Z5 | Fenster-Orakel: `proSeite+1` Zeilen werden gelesen, **bevor** gefiltert wird? | A1 | `proSeite=1` mit P als erstem Titel (alphabetisch vor E) | wie W2: ein Eintrag E, `weiter` false | Muss | B1371 | grün* (Sichtbarkeit in der `WITH sichtbar`-Quelle, vor dem Fenster) |
| Z6 | „Zuletzt benutzt“ | A1 | `sortierung=zuletzt` | nur eigene Nutzungen sichtbarer Boards (`BoardnutzungRepository.cs:29`); nach Entzug (A4): P verschwindet aus „zuletzt“ sofort | Muss | B1371/B1377 | grün* |
| Z7 | Übersicht: Rolle, `karten`, `archivierte`, Nummernkreis-Kennung | A1 | jede Seitengröße/Sortierung/Zustand `aktiv` | `karten` je E zählt nur Plätze von E (`entwicklung#3` zählt auf E, in beiden Welten gleich); keine Zeile von P; `archivierte` wie W2 | Muss | B1371 | grün* (`BoarduebersichtRepository.cs:82-84`, `BoardarchivAnzahlRepository`) |
| Z8 | Archiv | A1 | `GET /api/archivierte-boards`; Übersicht `zustand=archiviert` | `jb` ist nur eingeladen → leer, `archivierte` 0; archiviertes Board von P nie erwähnt; als A3 enthalten | Muss | B1371 | grün* (`QuelleArchivierteVerwaltbar` verlangt Administrator) |
| Z9 | Archivzähler im Übersichts-Kopf bei Superadmin/Administrator | A3 | `archivierte` zählt nur verwaltbare | Positivkontrolle | Muss | B1371 | grün* |
| Z10 | Ungültige Form an Mengenweg | A1 | `seite=0`, `proSeite=999`, `q` zu lang, `q` mit Steuerzeichen, `sortierung` + `q` | 400 gleich in W1 und W2 (Form unabhängig von der Welt) | Sollte | B1371 | grün* |
| Z11 | **Löschfolgen als Zähler** | A3e: Administrator von E ohne Recht auf P | `GET /api/boards/entwicklung/loeschfolgen` | `nurHier` zählt Aufgaben, die nach dem Löschen auf **keinem** Board liegen: `PlatzRepository.ZaehleLoeschfolgen` (`PlatzRepository.cs:19-33`) prüft `rest` über **alle** nicht gelöschten Boards, auch unsichtbare. `entwicklung#3` liegt auf E und P → `nurHier` ist in W1 **um 1 kleiner** als in W2. Der Administrator von E erfährt: „mindestens eine meiner Aufgaben liegt auch auf einem Board, das ich nicht sehe“ | Muss, bis E3 entschieden | B1371 | **LOCH** (heute belegt; die Differenz-Probe wird hier rot, ohne feste Ausnahme) |
| Z12 | Nummernkreise, Kürzelfolgen, Benutzerverlauf | A1 | `GET /api/nummernkreise` (nennt Titel **aller** Boards), `…/kuerzel-folgen`, `…/verlauf` | 403 `recht.fehlt` mit Sitzung; mit Key 403 `anmeldung.sitzung-erforderlich`; als A5 Superadmin 200 (Positivkontrolle). Nummernkreise-Liste enthält P nur für Superadmin | Muss | B1371 | grün* (`Instanzrecht` vor dem Lesen) |
| Z13 | `GET /api/personen`, `/api/benutzer-suche`: Personen, die nur auf P Rechte haben | A1 | Liste/Suche | Verzeichnis der Instanz, kein Boardbezug (feste Ausnahme PO #90, `offen`); die Antwort nennt **keine** Boards je Person (nur Superadmin mit Sitzung bekommt Angaben zu verwaisten Boards bei Löschung) | Muss (Verhalten wie entschieden) | B1373 | grün* |

## Teil 4 — Ereignisstrom (SSE) und Entzug

| # | Variante | Akteur | Aufruf | erwartet | L | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| T1 | Strom von P öffnen | A1 | `GET /api/ereignisse?board=zqx7personal` (Sitzung, Key) | 404 `board.nicht-gefunden` gleich `board=gibt-es-nicht`; **kein** `text/event-stream`, kein Platz belegt (`Stromplaetze.Belege` erst nach Sichtbarkeit) | L2 | Muss | B1372 | grün* (`EreignisstromEndpunkt.cs:41-47`) |
| T2 | Formfehler zuerst | A1 | `board=`, doppeltes `board`, `board[]=` | 400 `board.ungueltig` — hängt nur an der Form, nicht am Board → gleich für P und Nichtadresse | L2 | Muss | B1372 | grün* |
| T3 | Strom von E offen, `mi` arbeitet auf P (Aufgabe nur auf P anlegen, kommentieren, Recht ändern, Board umbenennen/archivieren) | A1 | Strom von E 10 s halten | keine Zeile, **auch nicht** `: herzschlag` mit Inhalt, `board.umbenannt`, `recht.*` von P; Ereignisse werden pro Board verteilt (`Ereignisverteiler.Abonniere(boardId)`) | L2 | Muss | B1372 | grün* |
| T4 | Positivkontrolle: `mi` legt auf E eine Aufgabe an | A1 | derselbe Strom | genau **eine** Zeile `aufgabe.angelegt` mit Kennungen, ohne Titel | L2 | Muss | B1372 | grün* |
| T5 | **Aufgabe auf E und P (`entwicklung#3`) von P aus ändern** | A1 | `mi` bewegt/kommentiert `entwicklung#3` über P; Strom E | „Meldungen gehen an jedes nicht gelöschte Board der Aufgabe, unabhängig davon, wer schreibt“ (`PlatzRepository.cs:238`): E bekommt `aufgabe.bewegt` mit `spalte` und `vonSpalte` — die **Spaltennummer von P** (Strommeldung.cs:57). Das Ereignis selbst ist gewollt (die Aufgabe ändert sich auch für E, ADR-0048 8-A); die fremde Spaltennummer verrät nur eine Zahl | L2 | Sollte (Zahl ohne Inhalt, gleiche Klasse wie die Ereignisnummer) | B1372 | offen (Fahrt); Spaltennummern kommen aus einer globalen Folge |
| T6 | Ereignisnummer `data.id` und globale Aufgabennummer | A1 | Lücken im Strom | feste Ausnahmeliste (PO #90): kein Inhalt, nur Schreibaktivität anderswo | L2 | Sollte (bekannter Seitenkanal) | B1373 | akzeptiert |
| T7 | Entzug mitten im Lauf | A4 | `jb` hat Strom von P offen (Recht `bearbeiten`); `mi` entzieht (`DELETE …/rechte/jb`) | `zugriff.beendet` als Schlussrahmen **spätestens 1 s** nach der Antwort auf den Entzug (ereignisgenau: `recht.entzogen` löst `PruefeHerzschlagAsync` aus, nicht erst der Herzschlag); der nächste `GET /api/boards/zqx7personal` → 404 wie nicht vorhanden; Neuaufbau des Stroms → 404; ohne Neuanmeldung | L2 | Muss | B1372 | grün* (`VerlangtSichtbarkeitspruefung`, `EreignisstromEndpunkt.cs`; 1-s-Budget aus ADR-0046) |
| T8 | Herabstufung `bearbeiten` → `eingeladen` | A4 | wie T7 mit `PUT …/rechte/jb eingeladen` | Strom bleibt (Sehen bleibt), Schreibwege 403 | L2 | Sollte | B1372 | grün* |
| T9 | Entzug während Öffnen (Prüfen-dann-Handeln) | A4 | `mi` entzieht zwischen erster Sichtbarkeitsprüfung und Abonnieren | Strom endet sofort oder wird nicht gebaut (zweite Prüfung nach dem Abonnieren: `BoardstromAbonnieren.cs:19-34`) | L1 | Muss | B1372 | grün* |
| T10 | Schlussrahmen verrät Grund | A4 | `zugriff.beendet` für Entzug, Archivierung, Löschung | für Archivierung/Löschung ohne Grund (`ohneGrund`), für Entzug mit dem Grund, den A4 kennen darf; nie Titel/Slug fremder Boards | L2 | Sollte | B1372 | grün* |
| T11 | Stromplätze als Orakel | A1 | 3 Ströme auf E offen halten, dann P und Nichtadresse | beide 404 (Sichtbarkeit vor `Belege`); danach vierter Strom auf E → 503 `strom.zu-viele` unabhängig von P | L2 | Sollte | B1372 | grün* |
| T12 | Zeit bis zur ersten Antwort | A1 | Öffnen P gegen Nichtadresse | kein stabiler Unterschied (nur `uptime` < 2) | L2 | Sollte | B1372 | nicht gemessen |
| T13 | Key widerrufen während Strom | Agent | `DELETE /api/wer/keys/{id}` | Strom endet kurz danach (I0031); Zeile als Regression | L2 | Sollte | B1372 | grün* |

## Teil 5 — Markerscan über alle GET und Differenz (der Allquantor an der Ausgabe)

Welt-Bauer: zwei Welten; **Feldliste mit Besitzer** (E1): jedes Textfeld, das P **gehört**, trägt den Marker; Felder einer Aufgabe, die auf E und P liegt, gehören der Aufgabe und sind für beide Boards sichtbar (ADR-0048 8-A) und tragen **keinen** Marker. Ein Feld ohne Marker macht den Test mit seinem Namen rot.

| # | Variante | Akteur | Prüfung | erwartet | L | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| F1 | Markerscan aller GET mit gültigen Zielen aus E | A1 (Sitzung und Key) | Rumpf **und** Köpfe jedes GET, unabhängig von der Wirkung | kein Marker (Teilstring, ohne Beachtung Groß/Klein, auch in Schlüsselnamen, URL-kodiert, Unicode-normalisiert `NFC/NFD`, Base64-Teile entfallen) | L2 | Muss | B1373 | rot (Test fehlt); Code: kein Fund bekannt |
| F2 | Differenz W1/W2 je Weg | A1 | Rumpf gleich bis auf Ausnahmeliste (Zeitstempel, Guids, Anfragekennung, Ereignisnummer, Nummer in globalem Kreis) | gleich; **`nurHier` der Löschfolgen steht heute nicht in der Liste** (Z11) | L2 | Muss | B1373 | rot (+ LOCH Z11) |
| F3 | Positivkontrolle des Scans | A3 | derselbe Scan als `mi` | Marker mindestens einmal je Weg mit Board-Inhalt; ein Scan ohne einen Fund als `mi` ist blind | L2 | Muss | B1373 | rot |
| F4 | Welt-Probe: der Scan findet einen Marker, den man einpflanzt | — | Probeweg mit Wirkung `offen`, der den Titel von P ausgibt | Test scheitert mit Weg und Fundstelle (Kriterium 7) | L2 | Muss | B1373 | rot |
| F5 | Gemeinsame Aufgabe | A1 | `entwicklung#3` Rumpf | 200, `boards` = nur E, Kommentare/Herkunft/Teilaufgaben/Labels **dieser** Aufgabe sichtbar (8-A), nie Marker (E1) | L2 | Muss | B1373 | grün* |
| F6 | Wählbare Klassen | A1 | `GET /api/aufgaben/{guid}` Feld `klassen` (`Waehlbar`) | heute: Instanzvorgabe (`AufgabenleseRepository.cs:78-84`, kein Boardbezug) → kein Leck. **Nach Merge karte/77** („Klassen dieser Boards“) muss die Abfrage auf **sichtbare** Boards der Aufgabe filtern; die Welt trägt eine Klasse nur auf P mit Marker | L2 | Muss (Merge-Hinweis, latent) | B1373 | latent grün*; erste Fahrt nach Merge karte/77 |
| F7 | Transkripte, Anwendungen je Board, Termine, Berichte (karte/78–82) | A1 | wie F6 | kein Marker; nur sichtbare Boards | L2 | Muss (Merge-Hinweis) | B1373 | latent |
| F8 | Instanzweite Verzeichnisse | A1 | `/api/signale`, `/api/klassen`, `/api/anwendungen`, `/api/git-remotes`, `/api/transkripte/vorgabe`, `/api/personen*`, `/api/benutzer-suche` | kein Boardbezug; **in der Welt tragen diese Daten keinen Marker** (E1), sonst scheitert der Test an der festen Ausnahme statt an einem Leck | L2 | Muss | B1373 | grün* |
| F9 | Eigene Daten | A1 | `GET /api/wer`, `/api/wer/keys` | nur eigene Zeilen; nie `boardIds` fremder Boards | L2 | Muss | B1373 | grün* |
| F10 | Rechteliste von E als Administrator | A3e | `GET /api/boards/entwicklung/rechte` | nennt Personen mit Recht auf E; **nie** deren Rechte auf P | L2 | Muss | B1373 | grün* |
| F11 | Anonyme Wege | A0 | `/api/instanz`, `/api/zertifikat`, `/api/endpunkte*`, `/`+Dateien | kein Boardinhalt; Dateien statisch (`Cache-Control: public, max-age=3600`) | L2 | Muss | B1373 | grün* |
| F12 | Protokoll/Antwortzeile | — | Serilog-Zeilen für P: nie Slug oder Titel im Wortlaut für A1 (`board.nicht-gefunden weg=…`) | gilt für den Betreiber, nicht für den Aufrufer | L1 | Sollte | — | grün* (Hinweis in `BoardInfoEndpunkt.cs:WeiseAb`) |

## Teil 6 — Oberfläche (F0104, Browser, L2b)

Die Oberfläche ist keine Kontrolle, aber Kriterium. Abtaster: `innerText` aller Elemente (auch nicht sichtbarer: `hidden`, `display:none`, geschlossene Popover), `document.title`, `title`, `aria-label`, `aria-describedby`, `placeholder`, `alt`, `value`, **alle** `data-*` und `id`/`class`, `href`, die gesamte URL samt Hash, `localStorage` **und** `sessionStorage` (Schlüssel und Werte), Cookies, `indexedDB`-Namen, `caches`-Namen, das DOM von `<template>`.

| # | Variante | Akteur | Sicht | erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| U1 | Umschalter, Suche nach dem Marker | A1 | `#/boards` (Popover offen), Suchfeld `zqx7personal` | 0 Funde; Suchergebnis „keine Treffer“ ohne Marker im Hinweis (kein Echo des Suchtextes in `innerText`, `value` nur im Eingabefeld selbst — der **eingetippte** Marker ist Eingabe des Nutzers und zählt nicht) | Muss | B1376 | offen (Echo des Suchtextes prüfen) |
| U2 | Boardübersicht, Archiv, Board E, Aufgabenfenster `entwicklung#3` (alle Abschnitte) | A1 | je Sicht | 0 Funde im Text, Titel, Hilfstext, Wert, `data-*`; Aufgabenfenster nennt nur E | Muss | B1376 | grün* (gelesen) |
| U3 | Direkte Adresse von P und der Aufgabe von P | A1 | `#/boards/zqx7personal`, `#/aufgaben/<guid>` | dieselbe Seite, dieselbe Überschrift, derselbe Hinweis wie `#/boards/gibt-es-nicht` („Board nicht gefunden“, „Unter dieser Adresse gibt es kein Board, das du sehen kannst.“: `board-sicht.js:1654`). **Der Marker steht in der Adresszeile (Hash), den der Nutzer selbst eingetippt hat**: Die Suche nimmt Hash und `document.title`/`history` aus; die Seite **echot den Slug nicht** | Muss | B1376 | grün* (Texte fest, kein Echo; Fahrt bestätigt) |
| U4 | Aufgabenadresse `#/aufgaben/<kreis>#<nr>` | A1 | `<kreis-von-P>#1` gegen `<kreis>#999` | gleiche Seite („Aufgabe nicht gefunden“) | Muss | B1376 | grün* |
| U5 | Gegenprobe | A3 | dieselben Sichten ohne die beiden Adressen | Marker in jeder Sicht mindestens einmal (sonst ist der Abtaster blind); Ergebnis nennt 8 Sichten, je Sicht Zahl gelesener Elemente > 0 | Muss | B1375/B1376 | rot (Abtaster fehlt) |
| U6 | **Browser-Speicher** | A1 | nach den Sichten U1–U4 | kein Schlüssel `kanbanE.info.<slug>` / `kanbanE.spalten.<slug>` für P (`info-lage.js:31`, `spaltenlage.js:59` legen je Slug einen Schlüssel an, **nur** für geladene Boards; die Adresse von P lädt nichts) → 0 Funde; Schlüssel `kanbanE.teilaufgaben.ausgeblendet` trägt Guids, keine Slugs | Muss | B1376 | grün* für A1; Fahrt bestätigt |
| U7 | Entzug bei offener Sicht | A4 | `jb` hat P offen und den Umschalter einmal geöffnet; `mi` entzieht | ohne Neuladen: Hinweis „Zugriff verloren“ (`board-rechte.js:237`, `board-sicht.js:1669`), P fehlt im Umschalter, im sichtbaren Teil 0 Marker; nächste Navigation zu P → „Board nicht gefunden“ | Muss | B1377 | offen (Fahrt: Umschalter-Liste wird nach Entzug neu gelesen? `board-wechsel.js`) |
| U8 | **Speicher nach Entzug** | A4 | wie U7, danach `localStorage` | `kanbanE.info.zqx7personal` und `kanbanE.spalten.zqx7personal` stehen weiter im Speicher, den das Konto vorher legitim geschrieben hat; im selben Browserprofil sieht ein Nachfolger-Konto (Abmelden, anderes Konto) den Slug von P. Nicht die Grenze der Karte (Kriterium 1 meint `jb` ohne früheres Recht; Kriterium Entzug nennt nur den sichtbaren Teil) | Sollte | B1377 | LOCH (Sollte): `zugriff.beendet`/404 löscht die Schlüssel nicht |
| U9 | Aktive Inhalte | A1 | Seiten, `<script>`-Daten, `<noscript>`, `<link rel=…>`, `meta` | kein Marker; keine eingebettete Boardliste in `index.html` (Startseite statisch) | Muss | B1376 | grün* |
| U10 | Browser-Zurück, Verlauf, `history.state`, Tab-Titel | A1 | nach U1–U4 | kein Marker im `history.state` und im `document.title` (`seite.js:175-181` setzt den Titel nur aus `ansicht`) | Sollte | B1376 | grün* |
| U11 | Marker in `Cache`/Service Worker | A1 | `caches.keys()`, `navigator.serviceWorker` | keiner vorhanden | Sollte | B1376 | grün* (grep ohne Treffer) |
| U12 | Probesicht des Abtasters | — | K4 | 1 Fund mit Element und Attribut; ohne Marker 0 | Muss | B1375 | rot |

## Teil 7 — Fehlerpfade des Testbaus (die Matrix beweist sich selbst, B1374)

| # | Mutation | Erwartet |
|---|---|---|
| X1 | `Sichtbarkeitsfilter.QuelleMitBoardrecht` ohne `r.BenutzerId`-Bedingung (je Fundstelle in A00144 einzeln: `BoardsuchRepository`, `BoarduebersichtRepository`, `BoardarchivAnzahlRepository`, `ArchivierteBoardsRepository`, `BoardnutzungRepository`) | Z1/Z4/Z7/Z8 rot, Name des Wegs in der Meldung |
| X2 | `RechteRepository.FindeSichtbaresAsync` liefert jedes Board (`BoardAnsehen`, `KartenSeiteLesen`, `BoardInfoLesen`, `BoardTranskriptLesen`, `RechteLesen`, `Boardloeschzugang`, `BoardstromAbonnieren`) — **je Interactor einzeln** | S1/S2 rot, Weg benannt (kein Sammelrot) |
| X3 | `PlatzRepository.LiesSichtbareDerAufgabeAsync` ohne Sichtbarkeitsbedingung | S6/S9/F5 rot |
| X4 | `MitSichtbarerQuelleAsync` liefert die Quelle immer | S9 rot (Rückverweis auf P) |
| X5 | „nicht sichtbar“ antwortet 403 `recht.fehlt` statt 404 | S1 rot |
| X6 | Sichtbarkeit nach der Form-Prüfung entfernt: Form zuerst, Board danach, aber `BoardUnbekannt` an Stelle von `NichtGefunden` für P | S4/S13 rot (Rumpf ungleich) |
| X7 | Strom: `Abonniere` für P ohne Sichtbarkeit; `PruefeHerzschlagAsync` abgeschaltet | T1/T7 rot |
| X8 | `ZaehleLoeschfolgen` nur über sichtbare Boards (oder Ausnahme gestrichen) | Z11/F2 wechseln die Farbe: beweist, dass die Differenz den Zähler misst |
| X9 | Welt-Bauer lässt ein Feld ohne Marker | Test rot mit Feldnamen |
| X10 | Wirkung eines Boardwegs auf `offen` | M5/M7 rot |
| X11 | Abtaster liest `textContent` statt Attribute und Speicher | U12/K4 rot |
| X12 | Marker nur im Rumpf, nicht in Köpfen gescannt | F1 rot, wenn ein Probeweg den Marker in `X-Titel` schreibt |
| X13 | `localStorage` nach Entzug löschen (Härtung) | U8 wechselt die Farbe |

Rückgängig je Mutante: `git checkout` + `touch`, erzwungener Neubau (I0089 B1363).

---

## Entscheidungen

E1 (Welt-Regel, keine Produktfrage): Marker nur in Feldern, die P gehören. Felder einer Aufgabe auf E und P (`entwicklung#3`: Titel, Beschreibung, Kommentare, Herkunft, Labels, Teilaufgaben, Zuständige) gehören der Aufgabe und sind laut ADR-0048 8-A für beide Boards sichtbar; sie tragen **keinen** Marker, und eine Positivzeile hält fest, dass `jb` sie sieht. Die Instanzverzeichnisse (Personen, Klassen, Signale, Anwendungen, Remotes) tragen ebenfalls keinen Marker. Der Wortlaut „Kommentare, Teilaufgaben, Herkunftsverweis in jedem Textfeld von Personal“ in R00134 gilt für Aufgaben nur auf P. Empfehlung: ja; Grund: sonst scheitert der Test an einer bewussten Regel statt an einem Leck, und der Entwickler entschärft ihn.

E2 (Probenform, keine Produktfrage): Kreisadresse ist `<kreis>#<nr>`. `ZQX-1`/`ZQX-999` aus US-2 sind kein gültiges Format und antworten 400 für beide — die Probe wäre blind. Empfehlung: Test nimmt `<kreis>#<nr>` (Kreis = Slug des Nummernkreises) und Guid; `ZQX-1` bleibt als Zusatzzeile „Formfehler gleich“ (Sollte).

E3 (**Produktfrage an den product-owner**): Löschfolgen eines Boards (`GET /api/boards/{slug}/loeschfolgen`, nur Administrator) zählen `nurHier` über **alle** nicht gelöschten Boards. Hat `entwicklung#3` auch einen Platz auf P, ist `nurHier` in W1 um 1 kleiner als in W2: der Administrator von E erfährt, dass es noch ein Board gibt, das er nicht sieht, auf dem seine Aufgabe liegt (nicht welches, nicht wie viele Boards). Optionen: (a) bekannter Seitenkanal in die feste Liste (Wortlaut „Löschfolgen: `nurHier` zählt Aufgaben auf unsichtbaren Boards“, 4. Zeile der Ausnahmen), (b) `nurHier` nur über sichtbare Boards — dann stimmt die Warnung nicht („wird auf keinem Board mehr liegen“ ist falsch: sie überlebt auf P), (c) Warnung neu formulieren („x Aufgaben liegen nur auf diesem Board; y weitere auch auf Boards, die du nicht siehst“ ist ebenfalls ein Orakel). Empfehlung (a): die Warnung stimmt, der Preis ist die Existenz mindestens eines weiteren Boards für den Administrator eines Boards, auf dem die Aufgabe liegt; keine Namen, keine Inhalte. Gilt ohne Antwort. Nach (a) ist Z11 grün*, ohne (a) ein Muss.

E4 (Produktfrage, gebündelt mit E3): `spalte`/`vonSpalte` im Strom von E für eine Aktion auf der gemeinsamen Aufgabe über P tragen die Spaltennummer von P (T5). Empfehlung: Sollte, in die feste Liste „Spaltennummer eines fremden Boards bei gemeinsamer Aufgabe“ (Zahl ohne Inhalt, wie die Ereignisnummer); keine Änderung am Strom. Alternative, falls der PO ablehnt: Feld weglassen, wenn die Spalte nicht zum Board des Stroms gehört (eine Abfrage je Meldung).

E5 (Sollte, kein PO): Browser-Speicher nach Entzug/404 aufräumen (U8, X13): Schlüssel `kanbanE.*.<slug>` bei `zugriff.beendet` und bei 404 des Boards löschen. Empfehlung: ja, klein; hält die Karte nicht auf.

E6 (Reihenfolge, Director): #89 vor #90 (`Wegwirkung`, Startprüfung, Wegliste, feste Liste, Matrix-Menge-Zeilen V1–V6 aus I0089). Baut #90 zuerst, legt es den Mechanismus an, und #89 erweitert ihn. M1–M7 hängen an der Karte, die zuerst gemergt wird.

E7 (Zeitorakel, Sollte): `slug#nr` hat für „nur auf P“ zwei Abfragen gegen eine für „unbekannte Nummer“ (S17). Empfehlung: nicht in dieser Karte; die Härtung bleibt Sollte, weil die Antwortzeit in der Größenordnung einer indizierten Abfrage liegt und der Angreifer die Adresse `kreis#nr` erraten muss.

Offene Produktfragen an den product-owner: E3 und E4 (beide mit Empfehlung; ohne Antwort gilt die Empfehlung).

## Nicht abgedeckt

- L3 (Proxy/Webserver): nicht konfiguriert; Pfadzeilen (S10) gelten nur für Kestrel.
- Zeitorakel (S17, T12) und Lastzeilen: nur als Sollte, nur bei `uptime` < 2, mit Kontrollpaar und Zufallsreihenfolge.
- Schreibwege und Rechte an Aufgaben auf mehreren Boards beim Ändern/Löschen: I0089/I0091.
- Verdeckte Verweise im Verlauf und bei „wartet auf“: I0092 (R00134 „Nicht Umfang“).
- Ausnahmen der festen Liste (PO #90 Frage 2): Ereignisnummer, Nummer in globalem Kreis, instanzweite Verzeichnisse — nur festgehalten, nicht gefordert.
- Superadmin sieht alles: gewollt (Instanzrecht); die Zeilen Z12/F10 halten es als Positivkontrolle fest.
- Sitzungsfixierung, Cookie-Attribute, CORS: andere Grenze.
- Langsames Tröpfeln/große Körper: keine neuen körperlesenden Wege; die Karte öffnet keinen.
