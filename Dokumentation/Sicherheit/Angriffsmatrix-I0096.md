# Angriffsmatrix I0096 — Mehrere Aufgaben aus einer Liste (`POST /api/aufgaben/mehrere`, Vorschau, Schlüssel und Schnelleingabe je Zeile, Listenform im Dialog)

**Karte**: #96 (F0162, R00171) · Folgekarten #317 (F0163 Schlüssel), #318 (F0164 Schnelleingabe), #319 (F0165 Vorschau), #320 (F0166 Dialog) · **Grundlage**: ADR-0122, A00182, R00171, B1822–B1843, PO #96 (1)–(5), Rahmen A00152, Schlüssel A00155 (I0039), Schnelleingabe A00159 (I0095), Matrizen I0036 (Sammelrahmen), I0039 (Schlüssel), I0095 (Schnelleingabe) nur gelesen
**Stand**: `karte/96` @ `d772c6b4` = Code von `main` plus Planung, **vor dem Bau**; Weg und Vorschau gibt es noch nicht · **Verfasst**: security-reviewer, Lauf 96-security-reviewer-1, 2026-12-16
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile ist ein Test, den der entwickler zuerst baut und einmal rot sieht; „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle. **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte). Muss nur: Zugriffsgrenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen, Datenverlust oder falscher Stand, Programm nicht bedienbar — erreichbar über die API oder im normalen Betrieb (Schwelle des Projekts, Betreiber 2026-11-15/2026-12-06).

## Schutzziele

1. **Kein zweiter, lockererer Schreibweg**: je Zeile fällt dieselbe Entscheidung wie am Einzelweg `POST /api/aufgaben` (Sichtbarkeit → Recht → Inhalt). Die wahrscheinlichsten Lücken sind Dinge, die die Mengenform anders liest: Kollation, Doppelfelder, Massenzuweisung, Spalte eines fremden Boards, `zeitpunkt`.
2. **Kein Orakel**: „gibt es nicht“ und „darfst du nicht“ antworten Byte für Byte gleich, vor jedem Wert der Liste; Treffer, Fehler und Neuanlage am Schlüssel verraten erst nach dem Recht etwas; die Vorschau verrät nichts über Personen und Klassen ohne Recht.
3. **Alles oder nichts**: eine Zeile, ein Haken oder ein Rollback hinterlässt nichts — keine Aufgabe, keinen Platz, keine Historienzeile, keine Nummer, keine Meldung.
4. **Arbeit begrenzt, bevor sie beginnt**: 5000 Einträge und 8 MiB werden gezählt und begrenzt vor Puffern, JSON-Dokument und Datenbank; Zählung und spätere Lesung sehen dasselbe Feld; Arbeit je Aufruf ≤ k × Eingabe.
5. **Die Instanz bleibt bedienbar**: ein 5000er-Aufruf hält Board, Plätze und Nummernkreis nur kurz; Verklemmungen enden in einer Wiederholung, danach 409, nie in 500.
6. **Meldung und Protokoll ohne Inhalt**: eine Zahl je Board nach dem Commit, kein Titel, kein Schlüssel, keine Kennung im Strom und im Log.

## Akteure, Linien, Marke

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| SA | Superadmin (Sitzung) |
| AD | Administrator von „Entwicklung“ (E), Administrator von „Personal“ (P) (`ad`) |
| BE | Bearbeiterin `mi` auf E |
| EI | Eingeladener `jb` auf E (nur sehen) |
| KE | angemeldet, ohne Recht auf E (`ka`; sieht E nicht) |
| FR | Bearbeiter `gi` nur auf P (zweites Board; sieht E nicht) |
| PW | Benutzer mit offener Passwortpflicht |
| K(x) | Key des Benutzers x (Rechte des Eigentümers, ADR-0064) · **KW(x, p)** Key mit `X-KanbanE-Wer: p` (ADR-0072; `entw` = Agent) |

**Fixture „Welt“** (Marke `Zebrafink-<n>` in **jedem** Textfeld, ≥ 12 Zeichen): Boards **E** Entwicklung (Spalten 1–3, eigener Kreis), **P** Personal (Spalten 4–6), **AR** archiviert, **GL** gelöscht, `gibt-es-nicht`, **G1/G2** zwei Boards mit **einem globalen** Kreis (A00109), Board mit Slug `mehrere`; Klassen: `bug` auf E, `kl-p` **nur** als Boardklasse von P; Personen: `jb` aktiv, `pk` stillgelegt, Agent `entw`; Karten mit Schlüssel `k4` auf P und auf E (verschiedene Karten); ≥ 5200 Karten auf E für Mengenproben.

**Linien**: **L1** Interactor und Repository gegen echte Test-Datenbank (Äquivalenz, Zähler, Haken `Sammelhaken`, `sys.dm_tran_locks`); **L2** das echte Programm, rohe Anfragen (Rohsocket: `Content-Length` ohne Körper, chunked, Tröpfeln; HTTP/1.1 **und** HTTP/2); **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt, Kestrel direkt).
**Byte-gleich** = Status, Körper und alle Kopfzeilen außer `Date` (und Anfragekennung). **Referenzbytes** (heute am Einzelweg geprobt, 10 Varianten): **R404** = `404 {"fehler":"board.nicht-gefunden"}` (Prüfsumme über Status, Körper, Köpfe `bab17494`; gleich für KE, FR, unbekanntes Board, gültigen und ungültigen Titel, mit und ohne `key`, Key, Key+Wer); **R403** = `403 {"fehler":"recht.fehlt"}` (`a7914a20`; gleich für EI mit gültigem Titel, 201-Zeichen-Titel, `key: "   "`, Key, Key+Wer).
**Zähler** = Zeilenzahl von `dbo.Aufgabe`, `dbo.Platz`, `dbo.AufgabeZustaendige`, Feld- und Herkunftstabellen, Historie, `dbo.AufgabeSchluessel`, `Letzte` des Kreises, Zahl der Strommeldungen. „unverändert“ = alle gleich vor und nach dem Aufruf.
**Markerscan**: Marke in Antwortkörper, -köpfen, Logdatei, Konsole, Strommeldung; **Positivkontrolle**: die Marke wird gefunden, wenn sie gezielt in einen sichtbaren Titel geschrieben wird.
**Abtastung statt Beispiel**: wo „je Variante“ oder „Allquantor“ steht, läuft die ganze Aufzählung.

**„heute“** = `karte/96` @ `d772c6b4` gebaut in eigener Kopie, eigene Test-Datenbank, freier Port, HTTPS mit eigener CA, 2026-12-16. Kernbefund: `POST /api/aufgaben/mehrere` → **405 `methode.nicht-erlaubt`, `Allow: GET, PATCH`** (Pfad matcht heute `/api/aufgaben/{guid}`); ohne Ausweis 401. Jede Zeile, die den neuen Weg erreicht, ist heute rot. Gemessen: `GET /api/endpunkte` **18 134 B** (Grenze 24 576, Schwelle 22 118), `?format=voll` **44 171 B** (Grenze 49 152, Meldeschwelle 46 000), `openapi.json` 287 959 B. Wo die Zelle „Bestand“ nennt, ist der heutige Stand des **Einzelwegs** bzw. des **Sammelwegs `PATCH /api/aufgaben`** (derselbe Rahmen) geprobt und als Maßstab oder Regression gemeint; „gelesen“ nennt Datei:Zeile.

## Zuordnung der Zeilen S1–S12 aus ADR-0122 und der weiteren Kandidaten

| ADR / Kandidat | Zeilen dieser Matrix | Karte · Feature |
|---|---|---|
| S1 Recht vor Wert, byte-gleich | A1–A8, B1–B9 | #96 · F0162 |
| S2 Superadmin, Key, `X-KanbanE-Wer` | B4–B7, A6 | #96 · F0162 |
| S3 Zählung vor Datenbank, 8 MiB, chunked, langsam | C1–C4, D4 | #96 · F0162 |
| S4 doppelter Schlüssel | J1 | #317 · F0163 |
| S5 Wettlauf, Haken | J4, J5 | #317 · F0163 |
| S6 Nummern, Rollback, Plätze | F1–F7 (Treffer: J2) | #96 · F0162 (Treffer #317) |
| S7 Unicode je Zeile | D5, D6 (Rohtext K1) | #96 · F0162 (Rohtext #318) |
| S8 Schnelleingabe | K1–K4 | #318 · F0164 |
| S9 Meldung | G1–G5 (nur Treffer J2) | #96 · F0162 (#317) |
| S10 Protokoll | H1–H4 | #96 · F0162 |
| S11 Vorschau | L1–L7 | #319 · F0165 |
| S12 Speicher, Antwortzeit | C5, B9, L7, I1–I3 | #96 · F0162 |
| Kandidat Rechte/Key byte-gleich | B1–B7 | #96 |
| Kandidat Rahmen 5000/8 MiB, Browser = Server | C1–C3, M3 | #96, #320 |
| Kandidat Schlüssel-Orakel, Wettlauf | J3, J4 | #317 |
| Kandidat Meldung ohne Fremdes | G1, G2 | #96 |
| Kandidat Fremdtext je Zeile | M1, M2, H2 | #319, #320 |
| Kandidat Nummernreservierung bei Rollback | F3, F5 | #96 |

**Zusätzliche Zeilen** (nicht in S1–S12, aus dem Bestand und dem Code abgeleitet): Spalte eines fremden Boards (D6), Massenzuweisung und `zeitpunkt` (D1, D2), Kollation/Mengenform (E1–E4), JSON-Injektion in die Mengenform (E1), Herkunftsprüfung/CSRF (A5, A6), Board-Zustand während des Aufrufs (I2), Arbeit über fremden Text bei der Schnelleingabe (K2), Squatting der Fensterkennung (M4), Orphan-Schlüssel (J5).

## Kontrollpaar (zuerst grün — beweist, dass die Proben nicht alles abweisen)

| # | Variante | Akteur | Aufruf | danach (L1 = L2) | heute |
|---|---|---|---|---|---|
| K1 | drei Zeilen | BE | `POST /api/aufgaben/mehrere {"board":"entwicklung","aufgaben":["A","B","C"]}`, Kreis bei 0, „Alt“ in Spalte 1 | 201 `{board, spalte{id,name}, aufgaben:[{id,nummer,titel,neu:true}×3]}`, Nummern 1, 2, 3 in Zeilenfolge, `Cache-Control: no-store`; Spalte von oben A, B, C, Alt; eine Meldung `aufgaben.angelegt` Zahl 3 | 405 |
| K2 | dasselbe mit Key | K(BE) | K1 mit `Authorization: Bearer …` | wie K1 | 405 |
| K3 | mit Wer-Kopf | KW(BE, entw) | K1 mit `X-KanbanE-Wer: entw` | wie K1; **alle** Historienzeilen tragen Benutzer `mi` **und** Person `entw`; Rechte unverändert die von `mi` | 405 |
| K4 | Superadmin | SA | K1 | 201 (Durchgriff wie am Einzelweg) | 405 |
| K5 | genau 5000 | BE | 5000 gültige Einträge, je `titel` | 201, Nummern 1–5000 | 405 |
| K6 | der Einzelweg lebt | BE, EI, KE | `POST /api/aufgaben` | 201 / R403 / R404 (unverändert) | **trägt** (geprobt, Nummern 1–200 lückenlos bei 20×10 gleichzeitigen Aufrufen, 0×409/500) |
| K7 | der Sammelweg lebt | BE | `PATCH /api/aufgaben`: 413, chunked 413, Tröpfeln 408, 5001 ⇒ `sammel.zu-gross` | wie heute | **trägt** (geprobt, siehe C3, C4) |

## A — Tür: Zugang, Methode, Pfad, Herkunft, Reihenfolge der Abweisungen

Rangfolge am neuen Weg (A00152, ADR-0098 Entscheidung 4, ADR-0122 Entscheidung 3): **401 → 403 Passwortpflicht → Wer-Kopf (403/400) → Herkunft 403 → 415 → 413 → UTF-8/JSON-Tür → Zählung (`sammel.*`) → strenge Wurzel → Recht (404, 403) → Form aller Zeilen → `sammel.doppelt` → (Transaktion) → Nachschlag → Zeilen**. Je Paar „Fehler X und gleichzeitig Fehler Y“ gewinnt der frühere; kein späterer Fehler ist beobachtbar.

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| A1 | Kein oder kaputter Ausweis | A0 | gültiger und fehlerhafter Körper (je mit Marke): kein Kopf · `Bearer` ohne Wert · erfundener oder widerrufener Key · `Basic` · zwei `Authorization` · abgelaufene Sitzung; zusätzlich `Content-Length` 8 MiB + 1 ohne Körper | je 401 `anmeldung.erforderlich`, byte-gleich zu `GET /api/boards` und zum Einzelweg; der Körper wird **nicht gelesen** (8 MiB + 1 ohne Ausweis ⇒ 401, nicht 413) | **Muss** | 401 (geprobt: A0, falscher Key am Einzelweg) | #96 · B1827, B1828 |
| A2 | Passwortpflicht | PW | gültig und mit Formfehler, Sitzung und Key | 403 `passwort.wechsel-erforderlich`, byte-gleich über alle Varianten; nichts geschrieben (Mutant M19: `.AuchBeiPasswortpflicht()` gesetzt) | **Muss** | 405 (Einzelweg trägt: gelesen ADR-0122 Nr. 1) | #96 · B1828 |
| A3 | Methoden | BE, K(BE) | `GET/PUT/PATCH/DELETE/HEAD/OPTIONS` auf `/api/aufgaben/mehrere`; `POST` mit `X-HTTP-Method-Override: PATCH` und `?_method=PATCH` | `POST` legt an; die übrigen Methoden schreiben **nie** (405 `methode.nicht-erlaubt`, `Allow: POST`, oder der Weg `/{guid}` mit 400 `aufgabe.ungueltig`); Override-Kopf und -Parameter ohne Wirkung | Sollte | `POST` 405 mit `Allow: GET, PATCH`; `GET`/`PATCH /api/aufgaben/mehrere` ⇒ 400 `aufgabe.ungueltig` (geprobt); Override ohne Wirkung am Einzelweg (geprobt) | #96 · B1828 |
| A4 | Pfadformen | BE | `/api/aufgaben/mehrere/` · `/API/Aufgaben/Mehrere` · `//api/aufgaben/mehrere` · `/api/aufgaben/mehrere.json` · `%6dehrere` · `;x=1` · `/./mehrere` · `?board=entwicklung&aufgaben=…`; Board mit Slug `mehrere` (Kontrolle: `GET /api/aufgaben/mehrere/1` liest dessen Karte #1, `POST /api/aufgaben/mehrere` legt weiter als Liste an) | jede Form trifft **entweder** denselben Weg mit derselben Wirkung **oder** 404/405/400 — nie einen zweiten Eingang ohne die Regeln; Felder nie aus der Abfragezeichenfolge | Sollte | heute alle 405 (`//` ⇒ 404, `/./` ⇒ 400 `pfad.ungueltig`), geprobt | #96 · B1828 |
| A5 | Inhaltstyp | BE | `Content-Type` fehlt · `text/plain` · `application/xml` · `application/json; charset=latin1` · Kontrolle `application/json;charset=utf-8` | falsch: 415 `anfrage.kein-json` **vor** 413 und vor jedem Lesen (kein Formular-CSRF); Kontrolle 201 | **Muss** | Einzelweg `text/plain` ⇒ 415 (geprobt); 405 am neuen Weg | #96 · B1828 |
| A6 | Herkunft (CSRF) | BE (Sitzungscookie) | `Origin: https://fremd.example` · `Sec-Fetch-Site: cross-site` · Kontrolle `Origin` = eigene Adresse; gleiches für die Vorschau | fremd ⇒ 403 `herkunft.unzulaessig`, Körper nicht gelesen, nichts geschrieben; Kontrolle 201 | **Muss** | Einzelweg: 403 / 403 / 201 (geprobt); neuer Weg 405 | #96 · B1828 · #319 · B1838 |
| A7 | Reihenfolge je Paar | A0, BE, KE, EI | 401 + 415 · 415 + 413 · 413 + KE · Wurzel unbekanntes Feld + KE · gültige Wurzel + 5001 Zeilen + KE · KE + ungültige Zeile · EI + ungültige Zeile · Formfehler Zeile 3 + `sammel.doppelt` Zeile 5 | der frühere gewinnt: 401 · 415 · 413 · 400 `anfrage.ungueltig` (hängt nur vom eigenen Körper ab, **Entscheidung E3**) · 400 `sammel.zu-gross` · R404 · R403 · 400 Formfehler `eintrag: 2` | **Muss** (die Paare mit KE/EI), Sollte (übrige) | 405 | #96 · B1827 |
| A8 | Wer-Kopf-Fehler | K(BE), K(KE) | `X-KanbanE-Wer: nobody` · `ka` (Mensch) · fremder Agent · `entw, nobody` (doppelt) · leer; jeweils mit gültigem und ungültigem Körper | `403 wer.unbekannt` / `403 wer.keine-vertretung` / `400 wer.ungueltig`, byte-gleich zum Einzelweg, **vor** Board-Recht und Körper; leer ⇒ wie ohne Kopf | **Muss** | Einzelweg: 403 `wer.unbekannt`, 403 `wer.keine-vertretung`, 400 `wer.ungueltig`, leer 201 (geprobt) | #96 · B1828 |

## B — Rechte, Key, Wer (S1, S2; Kandidat „byte-gleich zum Einzelweg“)

„Wert“ = jeder Wert hinter `board`: Kopf (`spalte`, `zustaendige`, `schnelleingabe`) und Zeilen (Titel, Felder, Schlüssel, Form des Eintrags). Das Recht steht davor; die Zeilen werden bei Abweisung **nicht** geprüft (Zähler der Zerlegungen und Nachschläge 0).

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| B1 | Ohne Sicht, jede Zeilenvariante | KE, FR | Liste mit gültigen Zeilen · erste Zeile `titel` 201 Zeichen · Eintrag `42` · Eintrag mit `key` oder `zeitpunkt` · `klasse` unbekannt · stillgelegte Person · 5000 Zeilen mit Fehler in der letzten · Kopf `spalte: 999` · Kopf `zustaendige: ["nobody"]` | **R404 byte-gleich** in allen Varianten und gleich dem Einzelweg auf dasselbe Board; Zähler unverändert; kein Eintrag wird geprüft | **Muss** | Einzelweg: R404 für 6 Varianten (geprobt); neuer Weg 405 | #96 · B1827 |
| B2 | Sicht ohne Bearbeiten | EI | dieselben Varianten wie B1 | **R403 byte-gleich** in allen Varianten; Zähler unverändert | **Muss** | Einzelweg: R403 (geprobt) | #96 · B1827 |
| B3 | Ein Board je Aufruf | BE, FR | Eintrag mit `board`, `spalte`, `boards`; Kopf `board` als Array `["entwicklung","personal"]`, als Zahl, `null`, fehlt (`board.fehlt`); FR sendet Liste an E mit Einträgen, die `"board":"personal"` nennen | 400 `anfrage.ungueltig` bzw. `board.fehlt` (Wurzel, ohne `eintrag`) oder 400 mit `eintrag` für das Feld im Eintrag; es entsteht **nichts auf P** und nichts auf E; Kontrolle: FR darf eine reine Liste auf P (201) | **Muss** | 405 | #96 · B1823, B1827 |
| B4 | Board unbekannt, archiviert, gelöscht, Schreibweise | BE, SA | `gibt-es-nicht` · AR · GL · `ENTWICKLUNG` · ` entwicklung` · `entwicklung%00` · Slug mit Steuerzeichen | 404 `board.nicht-gefunden` byte-gleich zu R404 (unbekanntes Board = unsichtbares Board); SA: **dieselbe Antwort wie am Einzelweg** auf dasselbe Board (Differenztest, nicht eine feste Zahl); nichts auf AR und GL | **Muss** | 405; Einzelweg `gibtsnicht` ⇒ R404 (geprobt); SA und AR/GL am Einzelweg: nicht geprobt (Differenztest gegen den Stand beim Bau) | #96 · B1827, B1830 |
| B5 | Key und Wer | K(BE), KW(BE, entw), K(KE), KW(KE, entw), K(EI), KW(EI, entw), KW(BE, nobody), KW(BE, ka), KW(KE, mi) | K1 mit jedem | K(BE) ≡ Sitzung BE (byte-gleich); KW(BE, entw) 201 mit den Rechten **von `mi`** (nicht denen von `entw`, die keine hat); K(KE) und KW(KE, entw) ⇒ R404; K(EI), KW(EI, entw) ⇒ R403; `wer.*` wie A8; ein Key darf nie mehr als sein Benutzer (Leitplanke 6): kein Rechtezuwachs durch Wer, keiner durch den Key | **Muss** | Einzelweg: K(BE) 201, KW(BE, entw) 201 (Historie nicht eingesehen), K(KE) R404, KW(KE, entw) R404, KW(EI, entw) R403 (geprobt); neuer Weg 405 | #96 · B1828 |
| B6 | Allquantor Wirkung | je Akteur × {E, P, AR, GL, unbekannt} × {Sitzung, Key} | K1 | Differenztest zum Einzelweg: dieselbe Antwort (Status, Körper, Köpfe) je Zelle der Abtastung; ein Weg mit falscher Wirkung (Lesen statt Bearbeiten, Mutant M18) macht EI zum Anleger ⇒ rot | **Muss** | 405 | #96 · B1827, B1828 |
| B7 | Superadmin-Durchgriff | SA | K1 auf E, P, auf AR und GL; als Key | wie der Einzelweg (Durchgriff nach ADR-0091, soweit der Einzelweg ihn gewährt); Antwort ≡ Einzelweg je Zelle | **Muss** | 405 | #96 · B1830 |
| B8 | Antwort ohne Überfluss | BE | K1, und mit 5000 Zeilen | Antwortkörper nur `board`, `spalte{id,name}`, `aufgaben[{id,nummer,titel,neu}]`; keine Zuständigen, Versionen, Ersteller, Datenbank-Kennungen (Allow-Liste der Felder, Rücklesen aus dem JSON); `Cache-Control: no-store`, `X-Content-Type-Options: nosniff`, `Content-Type: application/json; charset=utf-8` | Sollte | Köpfe am Einzelweg geprobt (no-store, nosniff, CSP) | #96 · B1828 |
| B9 | Antwortzeit unabhängig von Sichtbarkeit | KE | je 150 Aufrufe in zufälliger Reihenfolge: Board unsichtbar · unbekannt · unsichtbar mit Schlüsseln; gleiche Last; Kontrollpaar: BE auf E | Mediane ohne erkennbaren Unterschied (nur mit Wiederholungen, Zufall, Kontrollpaar werten; kein Wanduhr-Assert im Gate) | Sollte | Einzelweg: Median 4,95 / 4,90 / 4,84 ms, p90 6,5 / 6,4 / 6,3 ms (150 je, zufällig, Last 1,8) | #96 · Messung |
| B10 | Rechtsentzug oder Archivierung zwischen Tür und Transaktion | BE | Haken `NachDerTuer`: AD entzieht `mi` das Recht bzw. archiviert E; danach läuft die Liste weiter | die Liste endet vollständig mit 404/403 und legt nichts an, oder sie ist vor dem Entzug vollständig durch; **nie** Aufgaben auf einem archivierten oder gelöschten Board, nie ein Teil | **Muss** für Archiv/Löschen (falscher Stand), Sollte für Rechtsentzug (Fenster Millisekunden, Einzelweg gleich) | 405 | #96 · B1827 |

## C — Rahmen: Zählung, Größe, Übertragung, Speicher (S3, S12)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| C1 | Zählung 4999 / 5000 / 5001 / 0 | BE | 4999, 5000 gültige; 5001; `[]`; 2 000 000 Elemente `[0,0,0…]` (≈ 8 MiB) | 5000 ⇒ 201 Nummern 1–5000; 5001 ⇒ 400 `sammel.zu-gross` **ohne** `eintrag`, **0 Datenbankaufrufe** (Zähler), 0 Meldungen, Kreis unverändert; `[]` ⇒ 400 `sammel.leer`; die 2 Mio. ⇒ `sammel.zu-gross` ohne ein Objekt zu bauen; Mutanten M2 (Grenze 4999/5001, Zählung nach der Datenbank) rot | **Muss** | `PATCH`: 5001 ⇒ `sammel.zu-gross`, `[]` ⇒ `sammel.leer` (geprobt); `Sammelgrenze.cs:8-10`, `Sammelzaehlung.cs` gelesen | #96 · B1823, B1827 |
| C2 | Zählung = Lesung | BE | `aufgaben` doppelt · `Aufgaben`/`AUFGABEN` · `aufgaben` · `aufgaben` mit 1 und `Aufgaben` mit 6000 (und umgekehrt) · unbekanntes Feld mit Tiefenbombe **vor** `aufgaben` · `aufgaben` als Objekt/Zahl · Eintrag als Objekt mit Array in `titel` (zählt nur Tiefe 1) | nie 201 mit mehr als 5000 Zeilen; Doppel- und Fremdschreibweise ⇒ 400 `anfrage.ungueltig`; die Zählung liest **dasselbe Feld** wie die Lesung (ein Parameter `feld`, nie zwei Namen); Mutant M5 rot | **Muss** | `PATCH`: 9 Varianten geprobt, jede ⇒ 400 (`anfrage.ungueltig` oder `sammel.zu-gross`), nie 200 | #96 · B1823 |
| C3 | Körpergröße vor dem Puffern | BE | `Content-Length` 8 MiB + 1 **ohne** Körper · chunked 9 MiB · 8 MiB genau · `Content-Length` und `Transfer-Encoding` zugleich · zwei `Content-Length` · negativ · 8 MiB + 1 mit Key; HTTP/1.1 und HTTP/2 | 413 `anfrage.zu-gross` sofort (ohne zu lesen, mit `Connection: close` bei HTTP/1.1); 8 MiB genau wird gelesen; widersprüchliche Längen ⇒ 400 von Kestrel, Verbindung zu; **keine zweite Zahl**: `8 MiB` und `5000` stehen nur in `Sammelgrenze` (Architekturtest); Mutant M3 rot | **Muss** | `PATCH` geprobt: CL 8 MiB + 1 ⇒ 413 in 0,0 s; chunked 9 MiB ⇒ 413 in 0,0 s; 8 MiB ohne Körper wartet | #96 · B1828 |
| C4 | Langsamer Körper | BE | Tröpfeln 1 B/s bei `Content-Length` 100 000 (HTTP/1.1 und HTTP/2); knapp über der Mindestrate (70 KiB/s) bis 8 MiB; Abbruch mitten im Körper; Abbruch nach dem Körper, vor der Antwort | 408 `anfrage.zu-langsam` nach der Karenz (≈ 12 s), Puffer frei; knapp über der Rate bleibt bis zur Lesefrist (Karenz + Länge/64 KiB/s) und endet danach; Abbruch ⇒ nichts geschrieben, keine Fehlerzeile; die Mindestrate gilt für den **neuen** Adapter (nicht durch das Heben der gemeinsamen Hilfen verloren, Mutant M4 je Protokoll) | **Muss** | `PATCH` geprobt: 408 `anfrage.zu-langsam` nach 12,0 s unter HTTP/1.1 **und** HTTP/2 (curl `--limit-rate 1000`, 100 KB) | #96 · B1828 |
| C5 | Speicher bei vielen 8-MiB-Körpern | BE (Sitzung/Key, ein Konto genügt) | 40 gleichzeitige Verbindungen, je 7,5 MiB gesendet und gehalten | Speicherbedarf je gehaltenem Körper ≤ 1,3 × Körper (kein zweiter Puffer vor dem Ende des Lesens); nach Schließen frei; Obergrenze ist die Mindestrate (höchstens ≈ 130 s je Körper); **Hinweis** an I0047: die Schranke je Key zählt Aufrufe, nicht Zeilen/Bytes (Entscheidung E8) | Sollte | `PATCH` geprobt: RSS 334 MiB → 717 MiB bei 40 × 7,5 MiB (≈ 9,6 MiB je Körper, 1,28 ×); bleibt nach Schließen (GC) | #96 · Messung B1828 |
| C6 | Arbeit ≤ k × Eingabe | BE | Anweisungen je Aufruf bei 1, 10, 1000, 5000 Zeilen (mit V2: konstant in der Scheibe 1000); Zeilen in Nebentabellen ≤ Σ je Zeile (Labels, Herkunft, Zuständige ≤ Grenze **des Einzelwegs**, eine Konstante); Antwortgröße ≤ 1,5 MB bei 5000 | Zähler am einzigen Schreibort; Wanduhr (5 s) nur als gepaarte Messung, nicht im Gate; Mutant „Scheibe 5000“ rot | Sollte | Einzelweg: Labels ≤ 20 ok, 30 ⇒ `labels.ungueltig`; Herkunft 100 ⇒ `herkunft.zu-viele`; Zuständige 200 gleiche ok (geprobt) | #96 · B1822, B1825 |
| C7 | Beschreibung | — | `GET /api/endpunkte`, `?format=voll`, `openapi.json` vorher/nachher | Kurzform ≤ 24 576 B (Wächterschwelle 22 118), Vollform ≤ 49 152 B; Zusammenfassung ≤ 170 Zeichen; der Weg nennt `sammel.zu-gross`, `sammel.leer`, `eintrag`; Grenzen **nie anheben**. **Luft**: Vollform 44 171 B heute, +1,0–1,5 KiB durch F0162 ⇒ ≈ 45,7 KiB, **knapp unter** der Meldeschwelle 46 000; F0165 (Vorschau) überschreitet sie sehr wahrscheinlich ⇒ Meldung des entwicklers, keine Anhebung | Sollte | 18 134 / 44 171 B (geprobt) | #96 · B1828; #319 · B1838 |

## D — Form, Massenzuweisung, JSON-Tür, Unicode (S7)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| D1 | Unbekannte Felder der Wurzel | BE | `zeitpunkt` · `beschreibung` · `id` · `nummer` · `version` · `erstellt` · `ersteller` · `platz` · `key` und `schnelleingabe` (**bis F0163/F0164 unbekannt**) · `__proto__` · Groß/Klein `Board` | 400 `anfrage.ungueltig` ohne `eintrag`, nichts entsteht; besonders **`zeitpunkt`**: sonst könnte ein Bearbeiter ohne Nachtragsrecht rückdatieren (Zugriffsgrenze); der neue Weg darf **nicht** die Eingabeklasse des Einzelwegs wiederverwenden | **Muss** | 405. **Bestand**: der Einzelweg **ignoriert** unbekannte Felder still (`zebrafinkfeld` ⇒ 201) und kennt `zeitpunkt` als eigenes Recht (`Aufgabenendpunkt.cs:268-270`); `PATCH` ist streng (Wurzelfeld ⇒ 400) | #96 · B1823 |
| D2 | Massenzuweisung im Eintrag | BE | Eintrag-Objekt mit `board`, `spalte`, `id`, `nummer`, `zeitpunkt`, `beschreibung`, `version`, `platz`; Groß/Klein (`Titel`, `TITEL`); Feld doppelt (`titel` zweimal); `"title"` (Schreibfehler) | 400 `anfrage.ungueltig` mit `eintrag`; **nichts** auf einem anderen Board; ein Eintrag mit eigenem `board` wäre Anlegen ohne Recht (Mutant M6 rot) | **Muss** | 405. **Bestand**: Einzelweg Doppelfeld **last-wins** (`titel` T1/T2 ⇒ „T2“, `board` doppelt ⇒ das zweite entscheidet über das Recht; Groß/Klein `Board` wird ignoriert); `PATCH`-Rahmen: Doppelfeld ⇒ 400 `anfrage.ungueltig` mit `eintrag`, `Aufgabe` groß ⇒ `aufgabe.ungueltig` (geprobt) | #96 · B1823 |
| D3 | Form des Eintrags | BE | `null` · `42` · `true` · `[]` · `["A"]` · `{}` · `""` · `"   "` · Objekt ohne `titel` · `titel` als Zahl/Array/Objekt/`null` an Index 0, n/2, n−1 | je 400 mit `eintrag` des **kleinsten** fehlerhaften Index (Nicht-Text/Objekt ⇒ `anfrage.ungueltig`, leerer Text ⇒ `titel.ungueltig`, Entscheidung E2); **kein Eintrag wird still übersprungen oder umgedeutet** (Zählung = Zeilen = Aufgaben); nie 500 | **Muss** (nie still übersprungen), Sollte (Code) | `PATCH`: `null`, `42`, `"x"`, `[]` ⇒ 400 `anfrage.ungueltig` + `eintrag: 0`, `{}` ⇒ `aufgabe.ungueltig` (geprobt); Einzelweg `titel: 42` ⇒ `titel.ungueltig`, `"   "` ⇒ `titel.ungueltig` (geprobt) | #96 · B1823 |
| D4 | JSON-Tür | BE | BOM · UTF-16 · ungültiges UTF-8 (`\xff\xfe`) · Kommentar · Komma am Ende · `NaN` · `1e999` · 400-stellige Zahl · zwei Wurzeln · Wurzel `[]` · leerer Körper · Tiefe 70 und 100 000 (im Eintrag und in einem unbekannten Feld vor `aufgaben`) · Escape `\ud800` allein im Titel | 400 `anfrage.ungueltig` ohne `eintrag` (die Zahl-Fälle in einem unbekannten Feld: zuerst Zählung ⇒ `sammel.leer`/`anfrage.ungueltig`, nie 200); nie 500, nie Stapelüberlauf | **Muss** (Absturz) | `PATCH` geprobt: 19 Varianten alle 400, Tiefe 100 000 ⇒ 400 ohne Absturz; Einzelweg `\ud800` ⇒ 400 `anfrage.ungueltig` | #96 · B1823 |
| D5 | Unicode im Titel (S7) | BE | Titel mit LF · CRLF · U+2028 · U+0085 · NUL · TAB · Bidi U+202E (RLO) · ZWJ U+200D · NFD (`Müller`) · 200 und 201 Codepunkte (BMP) · 200 und 201 Codepunkte astral (😀) · nur Leerzeichen | Steuerzeichen/Zeilenumbrüche/Bidi/NUL ⇒ 400 `titel.ungueltig` + `eintrag`; ZWJ ok; NFD wird NFC gespeichert; 200 ok, 201 ⇒ 400 — **in Codepunkten**, nicht in UTF-16-Einheiten oder Bytes (`LEN`, `string.Length`); die Mengenform ruft **dieselbe** Titelregel (eine Regel, kein zweiter Wert); Zeilen mit denselben Zeichen als **Rohtext** der Schnelleingabe: 2000 ok, 2001 ⇒ `schnelleingabe.zu-lang` (K1) | **Muss** | Einzelweg geprobt: LF, CRLF, U+2028, U+0085, NUL, TAB, RLO ⇒ 400 `titel.ungueltig`; ZWJ ⇒ 201; NFD ⇒ 201; 200 BMP/astral ⇒ 201, 201 ⇒ 400; `"   "` ⇒ 400 | #96 · B1823, B1830 |
| D6 | Spalte eines anderen Boards und Wurzelwerte | BE | Kopf `spalte`: 4 (Spalte von P) · 999 · −1 · `"2"` · `2.0` · 3 (Abschlussspalte von E, Kontrolle) · weggelassen | 4, 999, −1, `"2"`, `2.0` ⇒ 400 `spalte.ungueltig` **ohne** `eintrag`, **byte-gleich untereinander** (keine Auskunft, ob Spalte 4 existiert), nichts angelegt; 3 ⇒ 201 (wie Einzelweg); weggelassen ⇒ erste Spalte; die Spalte wird gegen **dieses Board** geprüft, nicht nur gegen die Existenz (Mutant M8: Karten in der Spalte eines Boards, das der Aufrufer nicht bearbeiten darf) | **Muss** | 405. **Einzelweg geprobt**: 4 / 999 / −1 / `"2"` / `2.0` ⇒ `spalte.ungueltig` (gleich), 2 und 3 ⇒ 201 | #96 · B1824 |

## E — Gleich dem Einzelweg: Mengenform, Kollation, Duplikate (B1824, B1825, B1830)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| E1 | Injektion in die Mengenform | BE | Titel (und Klasse, Label, Herkunft, Kürzel, später Schlüssel) mit `"` · `\` · `'` · `}` `]` `,` · `a","x":1}` · `'; DROP TABLE dbo.Aufgabe;--` · `[{"a":1}]` · `\u0000` als Text · `%_[]^` · `${x}{{y}}`, je als Zeile 1 und als Zeile 2 von 3 | wörtlich gespeichert (Rücklesen über `GET` = Eingabe, NFC); **keine** zusätzliche Zeile in einer Tabelle, **keine** Veränderung der Nachbarzeilen (Zeile n+1 hat ihren eigenen Titel und ihre Felder), kein 500; die Mengenform baut JSON/SQL **nicht** per Zeichenkettenverkettung (nur Parameter, `OPENJSON` über einen Parameter; grep nach `+`/Interpolation in den geänderten Dateien: 0 Treffer) | **Muss** | Einzelweg geprobt: alle 7 Titel ⇒ 201 wörtlich; neuer Weg 405 | #96 · B1825 |
| E2 | Kollation und Identität der Nachschlagewerte | BE | `zustaendige`: `JB` · `Jb` · `jb ` · `ｊｂ` (Fullwidth) · `jb`+U+0301 · `jb`; `klasse`: `BUG` · ` bug` · `bug`; Anwendung `KD`; Schlüssel `K4` gegen `k4`; Labels `UI` und `ui` | je **dasselbe** wie am Einzelweg: `JB`, `Jb`, `jb `, `ｊｂ`, `jb`+U+0301 ⇒ 400 `zustaendige.unbekannt` + `eintrag`; nur `jb` ok; Schlüssel binär (`K4` ≠ `k4`); die Mengenabfrage vergleicht **binär/ordinal wie der Einzelweg**, nicht in der Spaltenkollation (Mutant M9: `CI_AS` fände `jb` für `JB`/`ｊｂ`) | Sollte | **Spaltenkollation `SQL_Latin1_General_CP1_CI_AS`** für `Person.Kuerzel` (und `Aufgabe.Titel`), `Latin1_General_100_BIN2` für `Klasse.Schluessel` (geprobt, `sys.columns`) und für `AufgabeSchluessel.Schluessel` (gelesen `SchluesselRepository.cs:8`). Einzelweg: `JB`, `Jb`, `jb `, `ｊｂ`, `jb`+U+0301 ⇒ `zustaendige.unbekannt`; `K4` ⇒ neu 201 (geprobt) | #96 · B1824 |
| E3 | Duplikate je Zeile | BE | `zustaendige: ["jb","jb"]` · `labels: ["ui","ui"]` · `["UI","ui"]` · `herkunft` doppelt · Kopf-`zustaendige` mit Duplikat und Eintrag, der es ersetzt | gleiche Antwort wie der Einzelweg (201 bzw. derselbe Fehler); **nie 500** durch eine PK-Verletzung im Mengen-Insert; kein Teilzustand | Sollte | Einzelweg: `["jb","jb"]` ⇒ 201, `["ui","ui"]` ⇒ 201, `["UI","ui"]` ⇒ 201; `herkunft` doppelt ⇒ `herkunft.anwendung-unbekannt` (Anwendung nicht eingerichtet) | #96 · B1825, B1830 |
| E4 | Klasse und Anwendung anderer Boards | BE | `klasse: "kl-p"` (nur auf P) auf E · erfundene Klasse `kl-zzz` · Anwendung nur auf P | 400 `klasse.unbekannt` + `eintrag`, **byte-gleich** zwischen `kl-p` und `kl-zzz` (keine Auskunft über Klassen anderer Boards, ADR-0089); Nachschlag je Art **eine** Abfrage, begrenzt auf **dieses** Board | **Muss** | nicht geprobt (Boardklassen am Testbestand nicht angelegt); Differenztest gegen den Einzelweg beim Bau | #96 · B1824 |
| E5 | Äquivalenz zum Einzelweg | BE, EI, SA, K(x) | Abtastung über die **Liste der Felder** von `Aufgabenanfrage` und `Anlagefelder`: Titel, jedes Feld einzeln und alle zusammen, Zuständige als Kopf, überschrieben, leer, Klasse unbekannt, stillgelegt, Eingeladener, Superadmin, mit und ohne Key/Wer | Liste mit einem Eintrag ≡ `POST /api/aufgaben` (Status, Code, Zustand, Zeilen in `Ereignis` mit Benutzer **und** Person, Nummer); N Einträge ≡ N Einzelaufrufe in Zeilenfolge bis auf die **erklärten Unterschiede**: Platzfolge (erste Zeile oben), unbekannte/doppelte Felder 400 statt ignoriert/last-wins, Kopf-Vorbelegung, Meldung je Board; ein neues Feld ohne Testzeile ist rot | Sollte (die Rechte-Zellen sind B1–B7: Muss) | 405 | #96 · B1830 |
| E6 | `key` und `schnelleingabe` bis zu ihren Karten | BE | Eintrag mit `key`; Kopf mit `schnelleingabe: true` (bis F0163/F0164) | 400 `anfrage.ungueltig`, nichts entsteht — **nie still ignoriert**: sonst glaubt ein Agent, wiederholungssicher zu sein, und legt beim Wiederholen alles doppelt an (Dubletten = falscher Stand) | **Muss** | 405. **Bestand**: der Einzelweg kennt `key` und `schnelleingabe`; die Liste ruft sie erst mit F0163/F0164 | #96 · B1823 |
| E7 | Fremdtext in der Antwort | BE | Titel `<b>probe</b>`, `<img src=x onerror=alert(1)>`, `"><script>` | Antwort-`titel` wörtlich (JSON-kodiert), `Content-Type: application/json`, `nosniff`; nichts davon wird anderswo als HTML ausgeliefert (siehe M1) | Sollte | Einzelweg gibt Titel wörtlich (geprobt: `${x}{{y}}`, `[{"a":1}]`) | #96 · B1828 |

## F — Alles oder nichts, Nummern, Plätze (S6; Kandidat „Nummernreservierung bei Rollback“)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| F1 | Eine Zeile ungültig | BE | je Fehlerart an Index 0, n/2, n−1, 4999: `titel.ungueltig` · `klasse.unbekannt` · `labels.ungueltig` · `faellig.ungueltig` · `herkunft.*` · `zustaendige.unbekannt` · Zeile 3 mit 201 Zeichen bei `["A","B",…]` | 400 mit **Code des Einzelwegs** und `eintrag`; Zähler unverändert (Aufgaben, Plätze, Zuständige, Felder, Historie, Zugang, `Letzte` des Kreises, Meldungen); die nächste Anlage bekommt `Letzte + 1` (kein verbrauchter Platz in der Nummer) | **Muss** | Einzelweg: Fehlerfälle verbrauchen keine Nummer (Nummern 4,5,6,7,8 ohne Lücke zwischen 400ern, geprobt) | #96 · B1824, B1827 |
| F2 | Kleinster Index gewinnt | BE | Formfehler an Zeile 3 **und** Zustandsfehler (stillgelegt, F0164) an Zeile 1; zwei Formfehler (Zeile 2 und 7) | Form aller Zeilen zuerst: `eintrag: 2` (Formfehler Zeile 3) vor dem Zustandsfehler; zwei Formfehler ⇒ der kleinere Index; in der Probe festgeschrieben (Entscheidung E4) | Sollte | 405 | #96 · B1823 |
| F3 | Haken: Fehler mitten im Schreiben | BE | Haken `Sammelhaken` wirft **nach dem ersten Schreibblock** · **nach der Reservierung** (`NachDerReservierung`) · **vor dem Commit** · in der zweiten Scheibe (1500 Zeilen) · Datenbankfehler im letzten Block | 500 `server.fehler` (Fehlerprotokoll: nur Art der Ausnahme, kein Wert); **nichts steht** (alle Zähler wie vor dem Aufruf), `Letzte` des Kreises zurück, 0 Meldungen, Sperren frei (ein zweiter Anleger kommt sofort durch); Mutant M11 (Commit je Block) rot | **Muss** | `Sammelhaken` am Rahmen vorhanden (gelesen `Sammelhaken.cs`); Fehlerprotokoll `Fehlerprotokoll.cs:35-41` gelesen | #96 · B1825, B1826, B1827 |
| F4 | Nummern | BE, 20 Clients | Kreis bei 7, 3 neue ⇒ 8, 9, 10; 20 gleichzeitige Listen × 10 Zeilen auf E; Rollback; Treffer (später) | 8, 9, 10 in Zeilenfolge aus **einer** Anweisung `Letzte = Letzte + N` (Zähler); Rollback ⇒ `Letzte` wieder 7; 200 gleichzeitige: 200 **verschiedene** Nummern 1–200, jede Liste zusammenhängend in Zeilenfolge; Mutanten M13: Nummer je Zeile, Reservierung nicht zuletzt, Nummern rückwärts | **Muss** (Dublette), Sollte (Lücke, Zusammenhang) | Einzelweg: 20 × 10 gleichzeitig ⇒ 200 × 201, Nummern 1–200 ohne Dublette und Lücke, 0 × 409/500 (geprobt, Maßstab); neuer Weg 405 | #96 · B1826 |
| F5 | Globaler Kreis und Wartezeit | BE | Liste auf G1 **gleichzeitig** Einzelanlage auf G2 (gleicher globaler Kreis); während eines 5000er-Aufrufs ein Einzelanleger desselben Kreises und desselben Boards | Nummern über beide Boards disjunkt (**Dublette = Muss**), lückenlos; die Reservierung ist die **letzte** Anweisung vor dem Commit (Anweisungsfolge der Ablaufverfolgung), der Kreis ist nur bis zum Commit gesperrt; der Einzelanleger wartet höchstens bis zum Commit, nicht über die Schreibblöcke (Pre-Mortem 2; Messung als Reihenfolge am Haken, nicht Wanduhr) | **Muss** (Dublette im globalen Kreis), Sollte (Wartezeit) | 405 | #96 · B1826, B1827 |
| F6 | Plätze | BE | 1, 10, 1000, 5000 Zeilen; zwei gleichzeitige Listen auf demselben Board; Kopf ohne `spalte`; Kopf `spalte` 2 | die erste Zeile **ganz oben**, jede weitere darunter, alle über den bisherigen Karten; die Plätze einer Liste liegen als Block in Zeilenfolge, zwei Listen **mischen sich nie** (Plätze aus einem Bereich, nicht aus N Einzelziehungen unter Wettlauf); `PlatzOben` ist `BIGINT`, Schritt −1024 (kein Überlauf) | Sollte | Einzelweg: neue Karte oben (ADR-0016); `0006_aufgabe.sql:42` `AS BIGINT … INCREMENT BY -1024 CACHE 50` gelesen | #96 · B1822 (c), B1825 |
| F7 | Wiederholung ohne `key` | BE | dieselbe Liste zweimal | 201 zweimal, 2N Karten — **dokumentierte Folge** (bis F0163), kein Fehler; die Beschreibung des Wegs sagt, dass Wiederholen ohne `key` doppelt anlegt | Sollte | 405 | #96 · B1828 |

## G — Meldung und Verlauf (S9; Kandidat „ohne Fremdes“)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| G1 | Genau eine Meldung, nur Zahl | BE; Abonnent EI | K1 (3 Zeilen), 5000 Zeilen, abgewiesen, Rollback, Haken | **eine** Meldung `aufgaben.angelegt` je Board **nach** dem Commit mit **nur** `{id, art, board, zeit, zahl}` — kein `aufgabe`, keine GUID, keine Nummer, kein Titel, kein Aufrufer; `zahl` = neue Aufgaben; 0 bei Abweisung, Rollback, Haken; Abonnent bleibt nach 5000 Zeilen **offen** (Kanal 32 läuft nicht über); `Strommeldung` kennt die Art mit `[Zahl]` (sonst wird sie nicht ausgeliefert); Mutanten M12: vor dem Commit, je Aufgabe, mit Kennung | **Muss** | `aufgaben.angelegt` fehlt in `Strommeldung.cs:20-26` (Register der Arten); **Proxy**: `PATCH` 1 Aufgabe ⇒ EI erhält `{"id":490,"art":"aufgaben.geaendert","board":"entwicklung","zeit":…,"zahl":1}` (geprobt) | #96 · B1827, B1829 |
| G2 | Empfänger | EI, BE, KE, FR | Abonnenten auf E (EI, BE), auf E als KE, auf P als FR; Liste auf E, dann auf P | EI und BE bekommen genau eine; KE: Abo selbst 404 `board.nicht-gefunden` (R404); FR (Abo auf P) bekommt **nichts** von E; Liste auf P ⇒ FR bekommt genau eine, EI nichts | **Muss** | Proxy geprobt: KE ⇒ 404, FR auf P ⇒ nichts, EI auf E ⇒ `aufgabe.angelegt` und `aufgaben.geaendert` | #96 · B1829 |
| G3 | Nur Treffer, gemischt (F0163) | BE | alle Zeilen Treffer; gemischt | alle Treffer ⇒ 200, **0 Meldungen**; gemischt ⇒ eine Meldung mit der Zahl der **neuen** | **Muss** | — | #317 · B1833 |
| G4 | Historie je Aufgabe | BE, KW(BE, entw) | 3 und 5000 Zeilen | je Aufgabe die Zeilen des Einzelwegs (`aufgabe.angelegt`, Zugang) mit Benutzer **und** handelnder Person (Key mit Wer); der Verlauf zeigt EI nur, was der Einzelweg zeigt | Sollte | 405 | #96 · B1825, B1830 |
| G5 | `strom.js` | EI (Browser, Modultest) | Meldung `aufgaben.angelegt` des **offenen** Boards; eines anderen Boards; mit `zahl: "<img src=x onerror=alert(1)>"`, `-1`, 1e9, zusätzlichen Feldern | offenes Board ⇒ Nachlesen wie `aufgaben.geaendert`; anderes ⇒ nichts; `zahl` wird nie als HTML benutzt (`strom.js:89` ruft die Nachleseaktion ohne die Daten) | Sollte | `strom.js:89` `hoere("aufgaben.geaendert", () => beiAufgabenmenge())` gelesen | #96 · B1829 |

## H — Protokoll (S10)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| H1 | Markenwort im Log | BE | `Zebrafink` im Titel, im Schlüssel (später), Kürzel, Label, Herkunft, Klasse, als unbekannter Feldname und -wert; angelegt **und** je Abweisungsart (zu groß, Doppelfeld, Formfehler, `sammel.doppelt`, Rollback) | **0 Treffer** in Logdatei, Konsole, Antwort-Köpfen, Strommeldung; Positivkontrolle: Marke im Titel auffindbar über `GET`; die Zeile `sammel.geschrieben art=anlegen eintraege=N neu=M benutzerId=…` und `sammel.abgewiesen grund=… eintrag=…` stehen im Log | **Muss** | Einzelweg und `PATCH` geprobt: 0 Treffer bei 1156 Logzeilen (Titel, Schlüssel, unbekanntes Feld, Wurzelfeld); Zeilen `aufgabe.abgewiesen`, `sammel.abgewiesen` ohne Werte | #96 · B1827, B1828 |
| H2 | Fehlerkörper und Log nennen keinen Zeileninhalt | BE | Formfehler an Zeile n | Körper `{"fehler":code,"eintrag":n}`, Log `eintrag=n` — nie Titel oder Feldwert (Zeilennummer statt Zeileninhalt) | **Muss** | `PATCH`: `{"fehler":"aufgabe.nicht-gefunden","eintrag":0}` (geprobt) | #96 · B1828 |
| H3 | Ausnahme mit Wert in der Meldung | BE | Mengen-Insert mit PK-/UQ-Verletzung, deren SQL-Meldung den Wert nennt (`duplicate key value is (Zebrafink…)`) | 500 `server.fehler` ohne Stapel/SQL/Pfad; Log nur Art der Ausnahme und SQL-Nummer, **nie** `ex.Message`; der Adapter fängt und protokolliert sie nicht selbst | **Muss** | `Fehlerprotokoll.cs:35-41` gelesen: nur Pfad und Ausnahmeart; `SchluesselRepository` fängt Verletzung ohne Wert (`NenntSchluessel`) | #96 · B1827 |
| H4 | Lange Transaktion | BE | 5000 Zeilen über der Schwelle 1000 ms | Zeile mit Dauer, ohne Wert | Sollte | — | #96 · B1827 |

## I — Nebenläufigkeit, Sperren, Instanz bedienbar (S12; Pre-Mortem 2, 4)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| I1 | Sperrfolge und Verklemmung | BE, AD | Liste ∥ Liste (gleiches Board), Liste ∥ Einzelweg, Liste ∥ `PATCH`-Sammel, Liste ∥ Bewegen, Liste ∥ Spalte entfernen, je 100 Wiederholungen, zufällige Reihenfolge | 0 × 500; höchstens eine Wiederholung je Aufruf; 409 `sammel.konflikt` nur nach zwei Verlusten; nichts Teilweises; Sperrfolge Board → Personen/Anwendungen aufsteigend → (Schlüssel aufsteigend) → Schreiben → Kreis zuletzt | Sollte | `AufgabenGesammeltAendern.cs:70-91` gelesen (einmal wiederholen, dann `Konflikt`) | #96 · B1827 |
| I2 | Board-Zustand während der Liste | BE, AD | Haken zwischen Recht und Transaktion bzw. nach der Board-Sperre: AD archiviert E, löscht E, entfernt die Zielspalte | die Liste gewinnt vollständig **vor** dem Zug oder scheitert vollständig (404 `board.nicht-gefunden`, `spalte.ungueltig`); **nie** Karten auf archiviertem/gelöschtem Board, nie in einer entfernten Spalte; Mutant „Board-Sperre `HOLDLOCK` fehlt“ rot | **Muss** | 405 | #96 · B1827 |
| I3 | Instanz bleibt bedienbar | BE | während 5000 Zeilen läuft: `GET /api/boards/entwicklung`, Einzelanlage, `POST /api/sitzung` | Lesen blockiert nicht (RCSI); Einzelanlage wartet nur bis zum Commit; Anmeldung unberührt; Protokoll zeigt die lange Transaktion (H4) | Sollte | 405; Muster aus I0184 | #96 · Messung |

## J — F0163 Schlüssel je Zeile (S4, S5, Treffer; Kandidat „Orakel“) — Karte #317

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| J1 | Doppelter Schlüssel in der Liste | BE | `k1`, `k2`, `k1` · `k1` und ` k1 ` (getrimmt) · `é` und `e`+U+0301 (NFC gleich) · `K4` und `k4` (verschieden!) · Länge 128 und 129 · `"   "` · `null` · `42`/`true`/`[]` | `k1,k2,k1` ⇒ 400 `sammel.doppelt` `eintrag: 2` **vor jeder Datenbank** (Zähler 0), nichts entsteht; getrimmt und NFC **gleich** ⇒ ebenso; `K4` ≠ `k4` ⇒ zwei neue Zeilen; 129 und `"   "` ⇒ `key.ungueltig` + `eintrag`; `null` ⇒ wie ohne `key`; Nicht-Text ⇒ `key.ungueltig` (**Entscheidung E9**: Tür 400 für alle); sonst ginge der Titel der zweiten Zeile **still verloren** (Mutante M20 rot) | **Muss** | Einzelweg geprobt: ` k4 ` ⇒ Treffer (200), `K4` ⇒ neu (201), `é`/`e`+U+0301 ⇒ gleich (201 dann 200), 129 ⇒ `key.ungueltig`, `"   "` ⇒ `key.ungueltig`, `null` ⇒ 201 | #317 · B1831 |
| J2 | Treffer | BE | Zeile mit vorhandenem Schlüssel; alle Treffer; gemischt; dieselbe Liste zweimal | `neu: false`, **gespeicherter** Stand (Titel der vorhandenen Karte, nicht der gesendete), keine Nummer, nichts geschrieben, keine Historie, keine Meldung; alle Treffer ⇒ 200; gemischt ⇒ 201, Nummern nur für neue in Zeilenfolge; Wiederholung ⇒ 201 dann 200, dieselben GUIDs, Kreis +N nicht +2N | **Muss** | Einzelweg: `k4` zweimal ⇒ 201 dann 200 mit gespeichertem Titel „K“ (geprobt) | #317 · B1833 |
| J3 | Orakel: Treffer, frei, ungültig nur nach dem Recht | KE, FR, EI, A0, Board unbekannt/AR/GL | Schlüssel {vorhanden, frei, ungültig `"   "`, fehlt, Typ 42} auf E mit jeder Rolle; Schlüssel, den es nur auf P gibt, auf E | R404/R403 **byte-gleich** über alle fünf Schlüsselvarianten; ein Schlüssel von P ist auf E **neu** (kein Treffer, keine Spur); die Treffer-Antwort nennt nur `id`, `nummer`, `titel`, `neu`; das Board ist je Aufruf fest | **Muss** | Einzelweg geprobt: KE mit `k4` und `frei` ⇒ R404 byte-gleich; EI mit `"   "` ⇒ R403 | #317 · B1832 |
| J4 | Wettlauf, gegenläufig | BE ×2 | zwei Listen mit 200 gemeinsamen Schlüsseln in gegenläufiger Reihenfolge, 100 Wiederholungen, zufällige Reihenfolge, Last ≤ 4,5; **deterministisch**: Haken `ZwischenSucheUndEinfuegen`, Liste B legt dieselben Schlüssel an und committet | 0 × 500; höchstens eine Wiederholung je Aufruf; 409 `sammel.konflikt` nur nach zwei Verlusten; je Schlüssel genau eine Karte; im Haken-Fall rollt A **ganz** zurück, läuft genau einmal von vorn, jetzt Treffer, Kreis nur um B's Zahl, der Verlierer verbraucht keine Nummer; Schlüssel aufsteigend binär (`CompareOrdinal`, nicht Kultur: `a`, `B`, `é`, `Z`, Surrogate) — Mutanten M21 | Sollte | `SchluesselRepository` fängt UQ ohne Wert (`:70-80` gelesen) | #317 · B1832–B1834 |
| J5 | Schlüssel einer Karte, die das Board verlassen hat | BE | Schlüsselzeile bleibt, Karte archiviert/gelöscht (ab I0111/F0119) oder Board archiviert und wieder aktiv | nie dauerhaft 409 oder 500 für den Schlüssel; Verhalten festgelegt (Treffer oder neu) | Sollte | **latent**: `AufgabeSchluessel` hat Fremdschlüssel nur auf `Board` und `Aufgabe`, **keinen** Verweis auf `Platz`, kein `ON DELETE CASCADE` (`0049_aufgabe_schluessel.sql:18-21`); `LiesKarte` joint `Platz` und aktives Board (`SchluesselRepository.cs:16-27`) ⇒ verwaister Schlüssel = „kein Treffer“, dann UQ-Verletzung = „Wettlauf“ ⇒ dauerhaft 409. Heute nicht erreichbar (Karten verlassen kein Board) — Hinweis an I0111 | #317 · B1833; I0111 |
| J6 | Zähler | BE | 1 und 5000 Zeilen mit Schlüsseln | 2 Anweisungen (Mengensuche, Mengen-Insert) unabhängig von der Zahl | Sollte | — | #317 · B1832 |

## K — F0164 Schnelleingabe je Zeile (S8) — Karte #318

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| K1 | Fehler und Text je Zeile | BE | `schnelleingabe: true`: `Login @jb class:bug` · `Login @pk` (stillgelegt) in Zeile n · `Mail an hans@firma.de @jbb` · `@jb` allein (leerer Resttitel) · `@x` unbekannt · Rohtext 2000 und 2001 Codepunkte (BMP, astral) · Kopf-`zustaendige` mit eigenem `@` in der Zeile | stillgelegt ⇒ 400 `zustaendige.stillgelegt` mit `eintrag: n`, nichts angelegt, der Körper nennt nur das Kürzel der Zeile n; unbekanntes `@x`, `@jbb`, `hans@firma.de` bleiben **Text**; leerer Rest ⇒ `titel.ungueltig` + `eintrag`; 2001 ⇒ `schnelleingabe.zu-lang` + `eintrag` **vor** jeder Auflösung; ein `@` in der Zeile ersetzt die Kopf-Zuständigen als Ganzes; ohne Flag bleibt jeder Titel wörtlich | Sollte | Einzelweg kennt `schnelleingabe` (`Aufgabeneingabe`); neuer Weg 405 | #318 · B1836 |
| K2 | Auflösung gescopt und begrenzt | BE, KE | 1 und 5000 Zeilen; `class:kl-p` (nur P) auf E; `@JB`, `@Jb`, `@ｊｂ`; 5000 Zeilen × 2000 Codepunkte mit je lauter verschiedenen Wörtern (`@a1 @a2 …` ≈ 8 MiB) | **höchstens 3 Abfragen** (Personen, Klassen, Anwendungen) bei 1 und 5000 Zeilen (Zähler); Klassen/Anwendungen **dieses** Boards nur, `class:kl-p` ⇒ wie eine erfundene Klasse (byte-gleich, **Muss**); Personen/Kürzel wie am Einzelweg (E2); Arbeit ≤ k × Eingabe: die Wörter werden dedupliziert, Wörter länger als das längste Kürzel/Klassenkürzel werden **nicht** gesucht, die Zahl gesuchter Werte ist durch Bytes/3 begrenzt, die 8-MiB-Probe endet in Sekunden, nicht quadratisch (Suche über fremden Text: **beide** Seiten begrenzt und gezählt) | **Muss** (Scope der Klassen), Sollte (Arbeit) | 405 | #318 · B1835 |
| K3 | Äquivalenz | BE | jede Zeile ≡ Einzelweg mit `schnelleingabe: true` (Titel, Zuständige, Klasse, Fälligkeit, Labels, Herkunft) | gleiche Felder, gleiche Fehler; die Schlüsselwörter der Schnelleingabe stehen **nur** im Baustein A00159 (Architekturprüfung) | Sollte | — | #318 · B1836 |
| K4 | Typ des Flags | BE | `schnelleingabe`: `"true"`, `1`, `null`, im Eintrag statt im Kopf | 400 `anfrage.ungueltig` (Typ) bzw. unbekanntes Feld im Eintrag; `null` ⇒ aus | Sollte | — | #318 · B1836 |

## L — F0165 Vorschau einer Liste (S11) — Karte #319

`POST /api/aufgaben/mehrere/vorschau`: nur Sitzung, Wirkung `BoardBearbeiten`, dieselben Grenzen (ADR-0122 Entscheidung 7).

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| L1 | Recht vor Wert, byte-gleich | KE, FR, EI, A0, PW | Vorschau mit gültiger Liste und mit Fehlern in jeder Zeile auf E | KE, FR, unbekanntes Board ⇒ **R404**, EI ⇒ **R403** — **byte-gleich** zu `POST /api/aufgaben/mehrere` auf dasselbe Board; A0 ⇒ 401; PW ⇒ 403 `passwort.wechsel-erforderlich`; ohne Recht **kein** Aufruf der Zerlegung, der Auflösung oder der Datenbank (Zähler 0) — ein Eingeladener bekäme sonst Auskunft über Personen und Klassen | **Muss** | `POST …/vorschau` ⇒ 405 `Allow: GET` (Pfad matcht `/api/aufgaben/{kreis}/{nummer}`), geprobt | #319 · B1837, B1838 |
| L2 | Keine Auskunft | BE | Zeilen mit `@pk`, `@nobody`, `class:kl-p`, `class:kl-zzz`, Anwendungen, Schlüssel (nach F0163) | nur die Codes, die die **Anlage** dieser Zeile dem Aufrufer mit `bearbeiten` ebenfalls nennt; keine Liste von Personen/Klassen/Anwendungen; `kl-p` ≡ `kl-zzz` byte-gleich; Treffer-Status eines Schlüssels nur wie die Anlage ihn nennt; Fehler je Zeile ≤ eine kleine feste Zahl, **Antwortgröße ≤ k × Körper** bei 5000 Zeilen | **Muss** | — | #319 · B1837 |
| L3 | Nur Sitzung | K(BE), KW(BE, entw), K(KE) | K1 gegen die Vorschau | 401/403 byte-gleich unabhängig vom Board (kein Orakel über einen Key); **Entscheidung E5** | **Muss** | 405 | #319 · B1838 |
| L4 | Trockenlauf schreibt nichts | BE | Vorschau gültiger und fehlerhafter Listen, 1 und 5000 Zeilen | Zeilenzahlen **aller** Tabellen gleich; `Letzte` des Kreises gleich; **`PlatzOben.current_value` gleich** (keine Folge gezogen); keine Historie, keine Meldung, kein Schlüssel eingetragen; 0 Schreib-Anweisungen im Ablaufprotokoll | **Muss** | — | #319 · B1837 |
| L5 | Grenzen wie die Anlage | BE | 5001 ⇒ `sammel.zu-gross` ohne Datenbank; 8 MiB + 1 ⇒ 413 vor dem Puffern; Tröpfeln ⇒ 408; 40 parallele 8-MiB-Körper | wie C1–C5; **kein eigener Schutz im Browser** (Entprellen ist kein Schutz); Hinweis an I0047 | **Muss** (Rahmen), Sollte (Speicher) | — | #319 · B1838 |
| L6 | Vorschau ≡ Anlage | BE | Fallbuch von B1830 und F0164 | je fehlerfreier Liste Resttitel und Felder gleich der angelegten Aufgabe; je fehlerhafter Liste ist der **Fehler der Anlage** (kleinster Index) unter den Fehlern der Vorschau an derselben Zeile | Sollte | — | #319 · B1839 |
| L7 | Antwortzeit | KE | je 150 in zufälliger Reihenfolge: Board unsichtbar · unbekannt · sichtbar-ohne-Recht, Kontrollpaar BE | kein erkennbarer Unterschied (nur mit Wiederholungen, Zufall, Kontrollpaar) | Sollte | — | #319 · Messung |

## M — F0166 Listenform im Dialog (Fremdtext, Regel in zwei Sprachen, Fensterkennung) — Karte #320

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute | Karte · Bubble |
|---|---|---|---|---|---|---|---|
| M1 | Fremdtext nur als Text | BE (Browser, Modul + E2E Hot Path) | Zeilen `<img src=x onerror=…>` · `<b>x</b>` · `"><script>` · `javascript:alert(1)` · Titel mit Marke; auch ein **Treffer-Titel eines anderen Bearbeiters** in der Antwort; Fehlersatz, Vorschau je Zeile, Statuszeile, Ergebnis | alles erscheint wörtlich als Text (`textContent`); der DOM enthält **kein** Element aus dem Text (Zählung der Kinder/Attribute mit Positivkontrolle: der Text ist sichtbar); `grep`: kein `innerHTML` mit Fremdtext in den geänderten Dateien | **Muss** | `aufgabe-neu.js` Sätze gelesen (PO-Bericht); — | #320 · B1842, B1843 |
| M2 | Zeilennummer ↔ `eintrag` | BE | leere Zeilen, `-`, `*`, `•`, `1.`, `- [ ]`, CR/LF/CRLF/U+2028 | Feldzeile (1-basiert, leere Zeilen mitgezählt) ⇔ `eintrag` (0-basiert, ohne leere Zeilen), Tabelle in beide Richtungen; der Fehler der API nennt nie Zeileninhalt | Sollte | — | #320 · B1840 |
| M3 | Regel in zwei Sprachen | BE | 4999 / 5000 / 5001 nichtleere Zeilen im Browser und gegen den Server; Körper nahe 8 MiB mit 3-Byte-Zeichen; Zeilen mit 200 und 201 Codepunkten (astral: JS `length` zählt UTF-16-Einheiten, der Server Codepunkte) | beide Seiten sagen dasselbe (Browser sperrt bei 5001, Server 400 `sammel.zu-gross`); der größte und der kleinste zulässige Wert **beider** Seiten wird gegengeprobt; Bytes werden als UTF-8-Bytes gezählt, Zeichen als Codepunkte | Sollte | — | #320 · B1840 |
| M4 | Fensterkennung und Schlüssel je Zeile | BE | `key: dialog:<Fensterkennung>:<Zeile>`: Liste [A,B] unbestätigt gesendet, Zeile 2 in „C“ ändern, „Erneut versuchen“; Neuladen; Erfolg, dann neue Liste; Abbruch **nach** und **vor** dem Commit | die Kennung bleibt bei unveränderter Liste, ist **neu** nach jeder Änderung nach einem Sendeversuch und nach Erfolg (sonst wird „C“ als Treffer von „B“ **still nicht angelegt** = Datenverlust); nach Abbruch vor/nach dem Commit legt „Erneut versuchen“ genau N Karten an; die Kennung stammt aus `crypto.randomUUID()` (≥ 122 Bit, nicht `Math.random`/Zeit) — ein anderer Bearbeiter kann einen Schlüssel `dialog:…` nicht im Voraus belegen; Länge ≤ 128 | **Muss** (Kennung neu bei Änderung), Sollte (Zufall) | — | #320 · B1843 |
| M5 | Treffer mit abweichendem Titel | BE | Treffer, dessen gespeicherter Titel von der Zeile abweicht | **Entscheidung E6**: nicht bauen (Kennung 122 Bit genügt); Ergebnissatz bleibt PO #96 (5) | Sollte | — | #320 · B1843 |

## N — Mutanten (je Wächter einzeln abschalten, die Suite muss rot werden; danach `git checkout` + `touch` und Neubau)

| # | Wächter | Mutant | wird rot in |
|---|---|---|---|
| M1 | Recht vor Form | Form aller Zeilen vor dem Recht | A7, B1, B2, J3, L1 |
| M2 | Zählung | Grenze 4999/5001; Zählung nach der Datenbank; Zählung nach dem Puffern | C1, A7 |
| M3 | Körpergrenze | 8 MiB + 1 erst nach dem Lesen; zweite Zahl im Adapter | C3, Architekturtest |
| M4 | Mindestrate und Lesefrist | beim Heben der Hilfen entfernt (HTTP/1.1 **und** HTTP/2 einzeln) | C4 |
| M5 | Zählung = Lesung | Zählung nimmt anderen Feldnamen als die Lesung | C2 |
| M6 | strenge Wurzel und Eintrag | unbekannte Felder still ignoriert; `board` im Eintrag gelesen; Doppelfeld last-wins | D1, D2, B3, E6 |
| M7 | `zeitpunkt` | Eingabeklasse des Einzelwegs wiederverwendet | D1 |
| M8 | Spalte gegen das Board | Spalte nur auf Existenz geprüft | D6 |
| M9 | Nachschlag binär | Spaltenkollation `CI_AS` statt Ordinal | E2, K2 |
| M10 | Parameter | JSON/SQL der Mengenform per Verkettung | E1 |
| M11 | Eine Transaktion | Commit je Block | F3 |
| M12 | Meldung | vor dem Commit; je Aufgabe; mit Kennung; an alle Boards | G1, G2 |
| M13 | Nummern | je Zeile statt Reservierung; Reservierung nicht zuletzt; Rückwärtsfolge; Treffer verbraucht eine | F4, F5, J2 |
| M14 | Plätze | Rückwärts; N Einzelziehungen statt Bereich | F6 |
| M15 | Wer-Kopf | ignoriert (Historie ohne Person) oder Recht der Person statt des Eigentümers | B5, A8, G4 |
| M16 | Superadmin-Durchgriff | fehlt oder zu weit (archiviertes/gelöschtes Board) | B4, B7 |
| M17 | Protokoll | nennt Titel/Schlüssel/`ex.Message` | H1, H3 |
| M18 | Wirkung | `Lesen` statt `Bearbeiten` | B2, B6 |
| M19 | Passwortpflicht | `.AuchBeiPasswortpflicht()` gesetzt | A2 |
| M20 | `sammel.doppelt` | Normalisierung (Trimmen, NFC) weggelassen; Prüfung nach der Datenbank | J1 |
| M21 | Schlüsselfolge | nicht sortiert; Kultursortierung; Wiederholung unbegrenzt | J4 |
| M22 | Treffer vor Recht | Schlüsselsuche vor der Rechteprüfung | J3 |
| M23 | Schnelleingabe | Auflösung je Zeile (N Abfragen); Klassen ohne Board-Bezug | K2 |
| M24 | Vorschau | schreibt (Folge gezogen, Schlüssel eingetragen); Recht nach der Zerlegung; Key zugelassen | L1, L3, L4 |
| M25 | Herkunft | Prüfung fehlt am neuen Weg | A6 |
| M26 | Board-Zustand | `HOLDLOCK`/Aktivprüfung in der Transaktion fehlt | I2, B10 |
| M27 | Fensterkennung | bleibt nach Änderung gleich; `Math.random` | M4 |
| M28 | Fremdtext | `innerHTML` statt `textContent` | M1 |

## Entscheidungen offen — mit Empfehlung (keine hält den Bau auf)

- **E1 Doppelte Felder und Schreibweisen** (Wurzel, Eintrag): Einzelweg liest heute **last-wins**, der Sammelweg lehnt mit 400 ab. Empfehlung: **400 `anfrage.ungueltig`** (wie der Rahmen), weil Recht und Schreiben nur dasselbe Dokument sehen dürfen. Alternative last-wins nur mit Test „Recht und Schreiben lesen dasselbe `board`“.
- **E2 Code für einen Eintrag, der weder Text noch Objekt ist**: Empfehlung `anfrage.ungueltig` + `eintrag` (wie der Sammelweg heute: geprobt für `null`, `42`, `"x"`, `[]`); `{}` ohne `titel` ⇒ `titel.ungueltig`. Entspricht R00171 (5).
- **E3 Reihenfolge Wurzelform vor Recht**: Empfehlung wie ADR — Zählung und strenge Wurzel (unbekannte Felder, Typ von `board`) vor dem Recht, weil sie nur vom eigenen Körper abhängen; **jeder** Wert (Kopf-`spalte`, `zustaendige`, Zeilen) nach dem Recht. Probe: KE + unbekanntes Wurzelfeld ⇒ 400; KE + ungültige Zeile ⇒ R404.
- **E4 Form vor Zustand**: ein Formfehler irgendeiner Zeile geht dem Zustandsfehler (stillgelegt, unbekannt) einer früheren Zeile vor. Empfehlung: so lassen und in der Probe (F2) festschreiben.
- **E5 Vorschau nur Sitzung** (Key 401/403 byte-gleich): Empfehlung wie ADR (weniger Orakel über Keys, Agenten brauchen keine Vorschau).
- **E6 Treffer mit abweichendem Titel im Dialog**: Empfehlung nicht bauen; die 122-Bit-Kennung macht Vorbelegung unmöglich (M4).
- **E7 Superadmin auf archiviertem/gelöschtem Board**: Empfehlung Äquivalenz zum Einzelweg (Differenztest B4/B7), keine eigene Regel.
- **E8 Schranke je Key** (I0047) zählt Aufrufe, nicht Zeilen/Bytes: Empfehlung nur Hinweis an I0047, keine Änderung in #96 (Speicher: C5, Sollte).
- **E9 `key` falschen Typs** (`42`, `true`, `[]`): Empfehlung 400 `key.ungueltig` aus der Tür für alle (Berechtigte wie Fremde), nie 404-Unterschied; am Einzelweg heute für Fremde 404 (Recht zuerst) — gleiche Regel wie I0039 E2.
- **E10 Maß-Proben (a), (b), (c)**: sie sind Messungen, keine Sicherheitsentscheidung; die Zeilen F3, F4, F6, J4 gelten für V1 **und** V2.

## Nicht abgedeckt (bewusst, mit Grund)

- **L3 Proxy/Webserver**: keiner im Projekt (Kestrel direkt).
- **Wanduhr-Ziele** (5 s für 5000 Zeilen, 10 s Vision 12): Messung des Baus, im Gate nur Zähler.
- **`beschreibung` je Eintrag** (I0256), **archivierte Karte zurückholen** (I0111/F0119), **mehrere Boards je Aufruf**, **Anhänge**, **Teilaufgaben**: nicht Teil des Wegs.
- **Schranke je Key** (I0047): nur Hinweis, keine eigene Probe.
- **HTTP/3**, TLS-Einstellungen, DSGVO-Fragen zu Titeln: nicht Teil der Karte.
- **Browser-Darstellung** (Barrierefreiheit, Pixel): Sache des ux-reviewers (#320).

## Abnahme-Proben für den Bau (Reihenfolge, „einmal rot sehen“) — je Bubble

| Bubble | Zeilen, die zuerst als Test entstehen |
|---|---|
| B1822 Maß-Proben | F6 (c: Plätze 1, 10, 1000, zwei gleichzeitige Listen), F4/C6 (a: Zeit und Anweisungen V1); Ergebnis nennt der entwickler |
| B1823 Listenanfrage prüfen (rein) | C1, C2, D1–D4, E6, B3 (Formseite), F2 |
| B1824 auflösen und zusammenführen | D6, E2, E4, F1, K-Anteile (Nachschlag je Art eine Abfrage) |
| B1825 Aufgaben mengenweise schreiben | E1, E3, F3, F6, C6, G4 |
| B1826 Nummern aus einer Reservierung | F4, F5, F3 (nach der Reservierung) |
| B1827 Interactor | A7, B1, B2, B6, B10, I1, I2, G1, H1, H3, F1, F3 |
| B1828 Weg | A1–A6, A8, B4, B5, B8, C3, C4, C5, C7, G1 (Strom), H1, H2 |
| B1829 Board folgt neuen Aufgaben | G1, G2, G5 |
| B1830 Gleich dem Einzelweg | E5, B4, B7, D5 (Abtastung), G4 |
| #317 B1831–B1834 | J1–J6, G3 |
| #318 B1835, B1836 | K1–K4, D5 (Rohtext) |
| #319 B1837–B1839 | L1–L7 |
| #320 B1840–B1843 | M1–M5 |

**Muss-Zeilen (Zusammenfassung)**: A1, A2, A5, A6, A7 (KE/EI-Paare), A8, B1–B7, B10 (Archiv/Löschen), C1–C4, D1–D6, E1, E4, E6, F1, F3, F4 (Dublette), F5 (Dublette), G1, G2, G3, H1–H3, I2, J1–J3, K2 (Klassen-Scope), L1–L5, M1, M4. Alles andere **Sollte**.

**Wartezeit und Reste dieses Laufs**: siehe Bericht.
