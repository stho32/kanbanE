# Angriffsmatrix I0074 — Reservierungen sehen und freigeben: wer ein Board liest, sieht genau dessen lebende Reservierungen, und wer freigibt, löscht nur die Reservierung, die er sah

Karte #74 · R00165 · WBS I0074, F0151 (B1764–B1771), F0152 (B1772–B1776), F0153 (B1777–B1782) · Zweig karte/74 (Stand 8e05ea9e) · Grundlage ADR-0119 (Festlegungen 1–10, Pre-Mortem), A00177, A00178, PO #74 (Zeilen 576–581). Nachbarn lesend: `Dokumentation/Sicherheit/Angriffsmatrix-I0037.md` (Reservieren und Freigeben, Instanz-Kopf), -I0090 (Sichtbarkeit der Lesewege), -I0089 (Welt des Eingeladenen), -I0093 (Superadmin, gelöschte und archivierte Boards).
Ablage: Ziel `Dokumentation/Sicherheit/Angriffsmatrix-I0074.md` (der Director legt ab und committet).

Schutzziel: Jeder Leser eines Boards sieht an der Karte und in der Liste genau die lebenden Reservierungen der Aufgaben dieses Boards — nie die eines Boards, das er nicht sieht, nie eine abgelaufene, nie ein internes Feld. Wer ein Board nicht sieht, bekommt dieselbe Antwort wie für ein unbekanntes. Die Instanz-Kennung (auch fremder) ist Anzeige, kein Ausweis: Besitz bleibt das Paar (Benutzer, Kennung). Ein Mensch, der „Freigeben“ klickt, löscht nur die Reservierung, die er gesehen hat — hat sich der Beginn geändert, bleibt die neue stehen (409). Fremdtext (Name, Titel) wird nie als Markup gezeichnet. Eine Eingabe (`nach`, `limit`, `beginn`) erzeugt nie 500, nie eine Abfrage mit freiem Wert und nie unbegrenzte Arbeit.

Akteure (Welt der Matrix I0037/I0090, `AufgabeLesen.GegebenDieTestweltAsync` plus Agenten):
- A0 ohne Konto
- `mi` Mensch mit `bearbeiten` auf „Entwicklung“ (E), Sitzung und Key „factory“; „Personal“ (P) ist für `mi` unsichtbar
- `jb` auf E nur eingeladen (Sitzung und Key)
- `entw`, `alt` Agenten-Personen (Key von `mi`, Kopf `X-KanbanE-Wer`, Kennung `X-KanbanE-Instanz`); `entw/lauf-7` hält, `alt/lauf-9` ist der Fremde (Besitz = Paar Benutzer + Kennung)
- `sa` Superadmin ohne `BoardRecht`-Zeile (Sitzung und Key)
- Aufgaben: `E#1` Login (nur E) · `E#2` Rechnung (auf E **und** P) · `G1` Gehalt (nur P) · `X` unbekannte Guid
- Marker `zqx7marke` (Kennung, Name, Titel, Cursor, `beginn`) für Protokoll und Markup

Linien: L1 Interactor und Parser im Framework (`GestellteUhr`, `Reservierungshaken`, Zähler der gelesenen Zeilen) · L2 echtes Programm über den Einstieg (Kestrel, eigene Test-Datenbank, API-Treiber, rohe Köpfe) · L3 entfällt (kein vorgelagerter Server). Browser (F0153): Abtastung und verzögert antwortender Fake (B1779/B1780), Fremdtext-Scan.

„heute“ — Stand 8e05ea9e, **geprobt am echten Programm** (L2, eigene Instanz und Test-Datenbank, 2026-12-15 23:05–23:30), außer wo `nach Code` steht: `rot` = Weg oder Schutz fehlt (Beleg in Klammern) · `grün` = Bestand antwortet schon richtig (bleibt als Regression) · `grün*` = nach Code, nicht gefahren · Analogon = derselbe Baustein am Bestand (`GET …/spalten/{id}/karten`, `GET /api/boards/{slug}`, `GET /api/aufgaben/{guid}`), weil der neue Weg noch fehlt (heute `404 weg.unbekannt`, belegt).
M/S: **Muss** nur, was die Sicherheit verletzt (Grenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen) oder den Nutzer schädigt (Datenverlust, falscher Stand, nicht bedienbar, Absturz); alles andere **Sollte**.
„Unverändert“ je Schreibzeile: Zeile `dbo.AufgabeReservierung` (BenutzerId, PersonId, Instanz, Beginn), Historienzeilen der Aufgabe, Meldungen an den Verteiler, `Version`/`GeaendertAm` der Aufgabe vorher/nachher gleich.

## Kontrollpaar (muss heute UND danach gelten, sonst misst die Matrix nichts)

- K1 `mi` (Sitzung) `GET /api/boards/entwicklung/reservierungen` bei zwei lebenden Reservierungen → 200 mit `anzahl` 2, zwei Zeilen, älteste zuerst. **Heute rot** (404 `weg.unbekannt`, belegt), danach 200.
- K2 `mi` (Sitzung) `DELETE …/reservierung?beginn=<unveränderter beginn aus der Antwort>` → 204, Zeile weg, eine Historienzeile `aufgabe.freigegeben`, eine Meldung. Heute 204 (der Parameter wird **ignoriert**, belegt) — K2 allein beweist also keinen Schutz; er gilt zusammen mit D2 (derselbe Aufruf mit altem `beginn` → 409).
- K3 Vorbedingung der Welt, gezählt: `dbo.AufgabeReservierung` leer vor jeder Zeile, `sa` ohne `BoardRecht`-Zeile, `READ_COMMITTED_SNAPSHOT` an (Betrieb), Uhr gestellt.
- K4 Positivkontrolle im selben Lauf: jeder abgewiesene Aufruf geht mit gleichem gültigen Kopf an `mi`/`entw` in frischer Welt mit 200/204 durch — eine Zeile, die schon dem berechtigten Akteur 400/403 gibt, beweist nichts.
- K5 Wegmenge: die Zahl der Wege mit Wirkung `board-lesen` steigt um genau 1 (`GET /api/boards/{slug}/reservierungen`), der Weg `DELETE …/reservierung` bekommt einen Abfrageparameter und keinen neuen Weg; `Wegmetadaten.PruefeWirkungen` bleibt grün.

Zuordnung der 14 Kandidaten des planer: 1→A2–A8, A10 · 2→B2–B4 · 3→B1 · 4→C1–C5 · 5→D5 · 6→D6 · 7→D8 · 8→E1–E5 · 9→D9 · 10→G1–G6 · 11→F1–F3 · 12→I1–I2 · 13→E6 · 14→A9, H1–H3.

---

## A — Sicht und Rechte der Liste (Kandidaten 1, 8, 14)

| # | Variante | Akteur | Anfrage | Erwartung (L2) | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| A1 | Kontrolle | `mi` | K1 | 200 | rot (404 `weg.unbekannt`) | Muss | B1768, B1769 |
| A2 | ohne Konto | A0 | `GET …/reservierungen` | 401 `anmeldung.erforderlich` mit `WWW-Authenticate`, nie 404/200 | grün (401, belegt) | Muss | B1769 |
| A3 | eingeladen liest | `jb` Sitzung und Key | wie A1 | 200, dieselbe Liste wie für `mi` (Zeilen byte-gleich bis auf nichts: kein Knopf-Feld, kein Recht-Feld); nichts geschrieben, nichts gemeldet | rot (404) | Muss (Kriterium) | B1768 |
| A4 | Agent über Key | `entw` (Key `mi`, Wer-Kopf) und Key eines anderen Benutzers mit Leserecht | wie A1 | 200 dieselbe Liste; Wirkung `board-lesen` mit `.AuchMitKey()` (ohne den Zusatz: Key → 401 — Mutant) | rot (404) | Muss (Agent liest nach Absturz die eigene Kennung) | B1769 |
| A5 | Board unsichtbar oder unbekannt | `mi` auf P, `jb` auf P, `fr` ohne Recht, jeweils Sitzung **und** Key; Slug `personal`, `gibtsnicht`, `PERSONAL`, `personal/`, `personal%2f` | wie A1 | 404 `board.nicht-gefunden`, Antwort **byte-gleich** (Körper und Köpfe) für unsichtbar und unbekannt; auch für Key; nie 403 | Analogon grün (belegt: `GET /api/boards/{slug}`, 4 Akteure × 4 Schreibweisen `personal`, `gibtsnicht`, `PERSONAL`, `personal%00` (Kestrel 400 leer, für alle gleich); Körper **und** Köpfe gleich); neuer Weg rot (anderer Code `weg.unbekannt`) | Muss (Existenz eines Boards) | B1768 |
| A6 | Pfadvarianten der Route | `jb` auf P gegen unbekanntes Board | `…/reservierungen/` (Schrägstrich), `//`, `/%2e`, `.json`, `/API/BOARDS/…`, `/api/v0/…`, `entwicklung/../personal` | Schrägstrich am Ende = dieselbe Antwort wie ohne; `//`, `.json`, `%2e`, `v0` → 404 `weg.unbekannt` bzw. 400 `pfad.ungueltig`, für P und unbekanntes **gleich**; nie Inhalt von P | Analogon grün (belegt: `/`, `//`, `/%2e`, `/spalten/%31/karten` je P = unbekannt; `/karten/` → 200; `.json`, `%2e`, `%2f` → `weg.unbekannt`; `..` → 400 `pfad.ungueltig`) | Muss (Existenz) / Sollte (Rest) | B1769 |
| A7 | Superadmin ohne Boardrecht, gelöschtes und archiviertes Board | `sa` Sitzung und Key; Board „Altakte“ (gelöscht), „Altsystem“ (archiviert) | wie A1 | `sa` → 200 auf jedem aktiven Board (Durchgriff wie Boardlesen); gelöscht und archiviert → 404 `board.nicht-gefunden` auch für `sa`, byte-gleich zu unbekannt | grün* (nach Code: `FindeSichtbaresAsync` filtert `Boardzustand.Aktiv`, I0093/I0037 C5) | Muss | B1768 |
| A8 | Methode | `mi` | `HEAD`, `POST`, `PUT`, `DELETE`, `OPTIONS`, `POST` mit `X-HTTP-Method-Override: DELETE` auf die Liste | 405 `methode.nicht-erlaubt` (HEAD: 405 leer), nichts geschrieben | Analogon grün (belegt: `…/karten` 405 für alle sechs) | Sollte | B1769 |
| A9 | Aufgabe auf zwei Boards, eines unsichtbar | `mi`, `jb`, `sa` | `E#2` (auf E und P) und `G1` (nur P) je von `entw/lauf-7` reserviert, dann Liste E und Liste P | Liste E (`mi`, `jb`): **eine** Zeile (`E#2`), `anzahl` 1 — `G1` fehlt in Zeilen **und** in `anzahl`; Liste P (`sa`): zwei Zeilen, `anzahl` 2; die Zeile nennt Titel und Nummer wie die Karte des **jeweiligen** Boards; `mi` bekommt für `G1` weiter 404 | Analogon grün (belegt: `jb` liest `E#2` mit Reservierung; `mi` liest/reserviert `G1` → 404, Zeile bleibt 0); Liste rot (Weg fehlt) | **Muss** (`anzahl` als Seitenkanal auf ein Board, das der Leser nicht sieht) | B1766 |
| A10 | `Cache-Control` | `mi` | wie A1 | `Cache-Control: no-store` wie jeder API-Weg (Namen und Kennungen nicht in Zwischenspeichern) | grün* (nach Code `Webanwendung.cs:141`, API `no-store`) | Sollte | B1769 |

## B — Leseform: `limit` und Cursor `nach` (Kandidaten 2, 3)

Regel: ordinal, ASCII-Ziffern, kein Vorzeichen, keine führende Null, nie Kultur; `limit` 1–100 (Vorgabe 50); `nach` nur in der Form von `weiter`. Jede Abweisung 400 **vor der Datenbank**, ohne Echo des Wertes; Reihenfolge Form (400) → Sicht (404) → Liste, die Form hängt nie von Sicht oder Recht ab.

| # | Variante | Akteur | Anfrage | Erwartung | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| B1 | `limit` | `mi` | fehlt → 50; `1`, `100` → 200; `0`, `101`, `200`, `201`, `-1`, `+5`, `1e3`, `1.0`, `0x10`, `05`, leer, `?limit` ohne Wert, `5%20`, `%E2%80%8B5` (Nullbreite), `%D9%A3` (arabisch-indische 3), `9999999999999999999`, `NaN`, `5;6`, `%00`, `5&limit=6`, `LIMIT=5&limit=6` (Name in anderer Schreibweise = mehrfach) | `lesen.limit-ungueltig` (400) für alle außer 1–100 und fehlend; **101 und 200 sind ungültig** (der Bestand erlaubt 200: Obergrenze nicht erben); `LIMIT=5` allein gilt wie `limit=5` | Analogon grün bis auf die Grenze (belegt: alle 400 außer 101–200 → 200; `?LIMIT=5` 200; `limit=5&LIMIT=6` 400; roher Leerraum `limit= 5` → Kestrel 400 leer); Weg: rot | Sollte (kein Schaden), aber Obergrenze 101–200 = Last ⇒ Muss, wenn `limit=200` 200 Zeilen liest | B1767 |
| B2 | Cursor kaputt | `mi` | `nach=` leer, `!!`, abgeschnitten, Plus statt Minus, `=`-Padding, SQL-Zeichen roh (`'`, `;`, `--`) und prozentkodiert, `1.0'; DROP TABLE x;--` base64url-verpackt, zweimal (`nach=…&nach=…`), `NACH=…&nach=…`, 5 000 Zeichen, 70 000 Zeichen, Beginn-Ticks über 19 Stellen oder negativ, AufgabeId nicht kanonisch (Großbuchstaben, ohne Bindestriche, `{…}`, 31/33 Stellen), Trennzeichen doppelt | `lesen.cursor-ungueltig` (400); 70 000 Zeichen → 414 von Kestrel (kein Echo); nie 500, nie eine Datenbankausnahme, nie ein Wert als Text in SQL (`rg "nach|Cursor" ` im Repository: nur `@Parameter`) | Analogon grün (belegt: 10 von 14 Formen 400, 70 000 → 414, 3 gültige Formen → 200); „negativ“ und „Position 0“ gelten dort als gültige Form (200 leer) — für die Liste ist eine **gültige Form mit beliebigem Wert** erlaubt, wenn sie nur Zeilen dieses Boards nach dieser Position liefert | Muss (500 oder freier SQL-Wert), sonst Sollte | B1767 |
| B3 | Cursor eines anderen Boards oder einer fremden Aufgabe | `mi` | Cursor aus der Liste von E an `P` (für `sa`) und umgekehrt; Cursor mit AufgabeId einer Aufgabe, die `mi` nicht sieht (`G1`) | 200: nur Zeilen **dieses** Boards mit Position nach dem Cursor; keine Zeile des anderen Boards, `anzahl` unabhängig vom Cursor, **keine** unterschiedliche Antwort, ob die AufgabeId im Cursor existiert oder sichtbar ist | rot (Weg fehlt); Entscheidung E1 | Muss (Existenz/Zeile eines fremden Boards) | B1766, B1767 |
| B4 | Cursor rundläuft, Gleichstand und Wandel | `mi` | drei Reservierungen mit **identischem** `Beginn` (Tick gleich, in der Test-Datenbank gesetzt), `limit=1` über drei Seiten; zwischen Seite 1 und 2 wird die Zeile aus Seite 1 freigegeben, eine neue kommt hinzu | jede Zeile genau einmal, keine Lücke, keine Doppelte, Reihenfolge (`Beginn`, dann `AufgabeId` in der Ordnung der **Datenbank**: `uniqueidentifier` sortiert in SQL Server anders als `Guid.CompareTo` — der Vergleich im Cursor steht in SQL, nicht in C#); `weiter` fehlt auf der letzten Seite; nach Freigeben/Neu kein Fehler | rot (Weg fehlt) | Sollte (Anzeige) | B1766, B1767 |
| B5 | Form vor Sicht | `jb`, `mi` auf P, `fr` | `limit=0` und `nach=!!` an `personal`, `gibtsnicht`, `entwicklung` | 400 mit **gleichem** Körper für alle drei Boards (die Form verrät nichts über Existenz); danach erst 404/200 | grün* (nach Code `KartenSeiteLesen.cs:20–27`: Form vor Sicht; für die Liste neu festzuhalten) | Muss (Existenz) | B1767, B1768 |
| B6 | `limit+1` und `weiter` | `mi` | 30 Reservierungen, `limit=10`: 3 Seiten | `weiter` auf Seite 1 und 2, **fehlt** auf Seite 3; `limit=30` → kein `weiter`; `limit=29` → `weiter` (Mutant `TOP(limit)` statt `limit+1`: letzte Zeile fehlt oder `weiter` fehlt) | rot (Weg fehlt) | Sollte | B1766 |

## C — Last und Sperren (Kandidat 4)

| # | Variante | Akteur | Anfrage | Erwartung | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| C1 | gelesene Zeilen der Liste | `mi` | Board mit 10 000 Plätzen, 5 000 **abgelaufene** und 1, 10, 30 lebende Reservierungen; Zähler der gelesenen Zeilen von `dbo.AufgabeReservierung` (Plan: `ActualRowsRead`) | ≤ k × (`limit`+1) mit k klein und fest, **unabhängig** von den abgelaufenen und nicht reservierten Zeilen; Zähler bei 1, 10, 30 gleich bis auf die Lebenden | **rot (belegt, Plan): 5 030 gelesen für 30 Treffer** — es gibt nur den Schlüssel `PK(AufgabeId)`, das Prädikat auf `Beginn` kann nicht suchen; abgelaufene Zeilen werden nie gelöscht, die Arbeit wächst mit jeder je reservierten Aufgabe. Ein Index `(Beginn, AufgabeId)` **allein** ändert es nicht (Plan bleibt Scan, 5 030, weil `@Jetzt` ein Parameter ist und der Optimierer ~30 % der Zeilen schätzt); erst `INCLUDE (PersonId, Instanz)` (Seek, 30 gelesen) oder `WITH (FORCESEEK)` (Seek 30 + 30 Schlüsselsuchen) | Sollte (Verfügbarkeit mit Konto, wächst unbegrenzt; Kriterium von R00165 ist wörtlich rot) — Entscheidung E3 | B1766 |
| C2 | `COUNT` | `mi` | wie C1, nur `anzahl` | nur lebende Reservierungen des Boards (Platz-Join), gleiche Grenze wie C1 | rot (belegt: Scan 5 030; mit Index Seek 30) | Sollte | B1766 |
| C3 | Karte: Datenbankaufrufe | `mi` | Boardsicht und Kartenseite mit 0 und mit 3 Reservierungen | gleiche Zahl der Datenbankaufrufe; `LEFT JOIN … FORCESEEK` wie `Fortschritt`, kein zweiter Aufruf je Karte | rot (Schloss fehlt) | Sollte | B1764 |
| C4 | viele Aufrufe | `jb`, `entw` | 200 gleichzeitige `GET …/reservierungen?limit=100` bei 30 lebenden | alle 200, kein 5xx, kein Anstieg des Speichers über die Antwortgröße (≤ 101 Zeilen je Antwort); Antwortzeit nur als grober Schrankenwert, nie als Gate | rot (Weg fehlt) | Sollte | B1769 |
| C5 | Lesen blockiert nie | `mi` | Haken `NachDemGesperrtenLesen` hält die Reservierungszeile (`UPDLOCK, HOLDLOCK`) offen; währenddessen Boardsicht, Kartenseite, Liste und Aufgaben-Lesen | alle antworten **ohne zu warten** (ADR-0031, kein `HOLDLOCK`/`UPDLOCK`/`READCOMMITTEDLOCK` im Lesen) | grün* (nach Code: Board-Lesen ohne Reservierungsjoin; für Karte und Liste neu) | **Muss** (Nutzerschaden: das Board hängt, solange jemand freigibt) | B1764, B1766 |
| C6 | Körper an GET | `mi` | `GET …/reservierungen` mit `Content-Length: 5` und Körper, mit angekündigtem, nie gesendetem Körper | wie die übrigen Lesewege: Körper wird nicht gelesen, keine wartende Verbindung über die Kestrel-Grenze hinaus | grün* (nach Code: Lesewege lesen keinen Körper) | Sollte | B1769 |

## D — `beginn` am `DELETE` (Kandidaten 5, 6, 7, 9)

Reihenfolge der Abweisungen (Entscheidung E4): Aufgabenkennung → Körper → Kopf `X-KanbanE-Instanz` → **Form von `beginn`** (alles vor der Datenbank, byte-gleich für sichtbare, unsichtbare und unbekannte Aufgaben, nie ein Echo) → in der Datenbank: sichtbar (404) → Recht (403) → Entscheidung (`OhneSchloss` 204 / `Vergeben` 409 / `Loesen`) → **erst jetzt** Vergleich des `beginn` (409 `reservierung.geaendert`) → Löschen.

| # | Variante | Akteur | Anfrage | Erwartung (L2) | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| D1 | Kontrolle: unverändert | `mi` Sitzung | `entw/lauf-7` hält `E#1`, `mi` liest `beginn`, sendet ihn unverändert (URL-kodiert) | 204, Zeile weg, eine Historienzeile, eine Meldung | grün (204, belegt) — beweist ohne D2 nichts | Muss | B1774 |
| D2 | **Veralterung durch Übernahme** | `mi` | `entw/lauf-7` hält, `mi` liest `beginn`=b1; Reservierung läuft ab (Test-Datenbank: Beginn − 25 h), `alt/lauf-8` übernimmt (neuer Beginn b2); `mi` sendet `DELETE ?beginn=b1` | 409 `reservierung.geaendert`; Zeile unverändert (`alt`, `lauf-8`, b2), keine Historie, keine Meldung | **rot (belegt): 204, Zeile danach 0 — die frische Reservierung von `alt/lauf-8` ist gelöscht** | **Muss** (Datenverlust/falscher Stand: der Mensch löscht, was er nicht sah) | B1773, B1774 |
| D3 | Veralterung durch Verlängerung | `mi` | wie D2, aber dieselbe Instanz `entw/lauf-7` verlängert (Beginn springt vor); alter `beginn` → 409; neu gelesener → 204 | 409 mit altem, 204 mit neuem; die verlängerte Zeile bleibt bei 409 | rot (204 mit altem, durch Ignorieren) | Muss | B1773 |
| D4 | Beginn läuft nur vorwärts | `mi` | Verlängerung mit älterem „Jetzt“ lässt den Beginn stehen (`CASE r.Beginn > @Jetzt`) | der Beginn ist die Identität (A00154): unverändert ⇒ derselbe Stand, 204 ist richtig; festhalten, kein 409 | grün* (nach Code `ReservierungRepository.cs:30`) | Sollte | B1773 |
| D5 | Form von `beginn` | `mi`; für Vergleich auch `entw` und `jb` | gültig: `…22:09:47Z`, `…47.5Z`, `…47.1234567Z`, dieselben mit `+00:00`, `+02:00`, `-05:30` (Zeitpunkt, nicht Zeichenkette), `0001-01-01T00:00:00Z`, `9999-12-31T23:59:59.9999999Z` (gültig, passt nicht → 409, nie 500); **ungültig** (400 `beginn.ungueltig`): leer, `kaputt`, nur Datum, nur Jahr, **ohne Versatz** (`…47`), **8+ Nachkommastellen** (`…47.52324551Z`), `…47.Z`, `z` klein, Leerzeichen statt `T`, Leerraum am Rand, `\0` am Ende, `%00` mittendrin, `,` statt `.`, `+0000`/`+00` ohne Doppelpunkt, `-00:00`, `+14:01`, `0001-01-01T00:00:00+14:00` (UTC vor dem Minimum — nie Ausnahme), `24:00:00`, `23:59:60`, Kulturformen (`15.12.2026 22:09:47 +00:00`, `12/15/2026 …`, `Dec 15 2026 …`), arabisch-indische Ziffern, zwei Werte durch Komma/Semikolon, ein roher `+` ohne Kodierung (wird zu Leerzeichen: `…47 00:00`), 5 000 Zeichen (400), 70 000 (414), `beginn=a&beginn=b`, `beginn=a&BEGINN=b`, `beginn=a&%62eginn=b` (Name in anderer Schreibweise = mehrfach) | gültig → entscheidet D2/D8; ungültig → **400 `beginn.ungueltig` vor der Datenbank**, Körper `{"fehler":"beginn.ungueltig"}` ohne Wert, für sichtbare, unsichtbare (`G1`) und unbekannte Aufgabe **byte-gleich**, Zeile unverändert, Protokoll ohne Wert; kein 500 | **rot (belegt): alle acht probierten ungültigen Werte → 204 (Parameter ignoriert, Reservierung gelöscht); `?beginn=kaputt` auf `G1` → 404 statt 400** | **Muss** für „ungültig wird wie fehlend gelesen“ (unbedingtes Löschen = D2) und für jede Ausnahme (500); sonst Sollte | B1772, B1774 |
| D6 | **Orakel und Reihenfolge der Grenze** | `alt/lauf-9` (fremder Agent), `jb` | `DELETE` auf die von `entw/lauf-7` gehaltene Aufgabe mit richtigem, falschem, fehlendem `beginn`; mit gültiger Form | fremder Agent: **immer 409 `reservierung.vergeben`**, auch mit **richtigem** `beginn`, Zeile unverändert, nie `geaendert`, nie 204; `jb`: 403 `recht.fehlt` für alle gültigen Formen; ungültige Form → 400 vor beidem | grün (belegt: `alt/lauf-9` → 409 `vergeben` für richtig, falsch, ungültig, fehlend; `jb` Sitzung und Key → 403) | **Muss** (richtiger `beginn` ersetzt nie das Recht: Mutant „Vergleich vor Entscheidung“ löst die Reservierung eines Fremden) | B1773 |
| D7 | frei oder abgelaufen, beliebiger `beginn` | `mi` | `E#1` nie reserviert / abgelaufen (Beginn − 24 h genau) / Beginn − 24 h + 1 Tick; jeweils `beginn` gültig und beliebig | nie reserviert und abgelaufen → **204 ohne Wirkung** (der Mensch wollte „frei“, es ist frei), nie 409; lebend (+1 Tick) mit fremdem `beginn` → 409; Kontrollpaar Grenze | grün* für 204 (nach Code `Reservierungsentscheidung.cs:13`); 409-Teil rot | Muss (falscher Stand: 409 auf einer freien Karte sperrt „Freigeben“ nie auflösbar) | B1773 |
| D8 | **Rundlauf des Beginns** | `mi` | Beginn in der Test-Datenbank mit 0, 1, 6 und 7 Nachkommastellen (z. B. `…47`, `.5`, `.523245`, `.5232455`), 1 Tick (`.0000001`); `beginn` aus **jeder** Leseantwort (Aufgabe, Karte, Liste) unverändert zurück; dieselben Zeitpunkte mit `Z`, `+00:00`, `+02:00` geschrieben; ±1 Tick | 204 für alle gleichen Zeitpunkte, 409 `reservierung.geaendert` für ±1 Tick; Karte, Liste und Aufgaben-Lesen schreiben `beginn` **byte-gleich** | Form belegt: der Server schreibt `2026-12-15T22:09:47.5232455+00:00` (7), `…47.714622+00:00` (6, Nullen **abgeschnitten**), `…47+00:00` (0), `Z` nie; alle durch `TryParseExact` mit `…ss.FFFFFFFK` rundlaufend, durch Format `"O"` **nicht** (verlangt genau 7); Weg: Parameter ignoriert → rot | **Muss** (Rundlauf entscheidet, ob die Bedienung 409 auf sich selbst zeigt oder die falsche Reservierung löscht) | B1772, B1775 |
| D9 | **Wettlauf Freigeben gegen Reservieren/Übernehmen/Verlängern** | `mi`, `alt`, `entw` | (a) Haken `NachDemGesperrtenLesen`: Übernahme zwischen Lesen und Freigeben des Menschen; (b) Übernahmeversuch **am** Haken: wartet, entscheidet danach; (c) 8 × DELETE und 8 × POST gleichzeitig, 6 Runden; (d) Doppelklick: zwei DELETE desselben `beginn` gleichzeitig; (e) zwei Menschen (`mi`, `sa`) gleichzeitig | (a) 409 `geaendert`, neue Reservierung bleibt; (b) kein 500, kein Verklemmen (kein Deadlockopfer 1205 nach außen), Freigeben zuerst ⇒ Übernahme findet frei (200, `Neu`); (c) nur 204/200/409; (d) beide 2xx (zweiter `OhneSchloss`) oder zweiter 409 bei frischer Fremdreservierung, **genau eine** Historienzeile `aufgabe.freigegeben` und eine Meldung; (e) wie (d); Ziehen (#38) später über denselben Haken | (c) grün (belegt: DEL 204 × 24, POST 200 × 12 und 409 × 12, **kein 500**); Bestandstest „zwei Freigaben und eine Übernahme“ (`AufgabeFreigebenTests`) grün*; (a), (b) rot (kein `beginn`) | Muss (a), (b); Sollte (c)–(e) als Regression | B1773 |
| D10 | Reihenfolge der Abweisungen | `mi` | `?beginn=kaputt` zusammen mit Körper (`Content-Length: 5`, `16385`, chunked), mit `X-KanbanE-Instanz: lauf 7`, mit ungültiger Aufgabenkennung | Körper → 400 `anfrage.ungueltig` / 413 mit `Connection: close` (Bestand unverändert); ungültige Kennung der Aufgabe → 400 `aufgabe.ungueltig`; ungültiger Instanzkopf → 400 `instanz.ungueltig`; erst dann `beginn.ungueltig` | grün* (Bestand: I0037 Matrix G/H; die neue Prüfung steht **nach** Körper und Kopf, damit Schließen der Verbindung und Tröpfeln unverändert bleiben) | Muss (Verfügbarkeit: Reihenfolge nicht umkehren) | B1774 |
| D11 | `beginn` an anderen Wegen | `mi`, `entw` | `POST …/reservierung?beginn=kaputt`, `GET /api/aufgaben/{g}?beginn=x`, `DELETE` mit `beginn` und Körper | `POST` und Lesewege ignorieren den Parameter wie heute (200); keine Wirkung auf Reservieren | grün* (nach Code: nur der DELETE liest ihn) | Sollte | B1774 |
| D12 | Agent ohne `beginn` | `entw/lauf-7` | `DELETE` der eigenen Reservierung ohne Parameter, ohne Kennung, mit falscher Kennung | wie I0037: eigene → 204, ohne Kennung 409 `vergeben`, falsche 409; **Agenten ändern ihren Aufruf nicht** | grün (belegt: eigene 204; `alt` ohne Kennung 409) | Muss (Bestand nicht brechen) | B1774 |

## E — Rechtegrenze und Anfragefälschung (Kandidaten 8, 13)

| # | Variante | Akteur | Anfrage | Erwartung | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| E1 | eingeladen gibt frei | `jb` Sitzung und Key | `DELETE …/reservierung` mit und ohne `beginn`, gültig und ungültig | gültige Form: 403 `recht.fehlt`, Zeile unverändert; ungültige Form: 400 vor Sicht und Recht; der Knopf fehlt in der Oberfläche (Bedienung, kein Schutz) | grün (belegt: 403 Sitzung und Key; mit `beginn` ignoriert) | Muss | B1774, B1780 |
| E2 | fremder Agent | `alt/lauf-9` | wie D6 | 409 `vergeben` | grün (belegt) | Muss | B1773 |
| E3 | Superadmin ohne Boardrecht | `sa` Sitzung/Key | `DELETE` auf `G1` (nur P) und `E#1`, mit gültigem und altem `beginn` | gültiger → 204; alter → 409 `geaendert` (der Durchgriff umgeht den Vergleich **nicht**) | 204 grün (belegt für `E#1`); alter `beginn` rot | Muss | B1773 |
| E4 | ohne oder mit totem Ausweis | A0, abgelaufene Sitzung, widerrufener Key | `DELETE ?beginn=…`, `GET …/reservierungen` | 401 `anmeldung.erforderlich`, Zeile unverändert, kein 404 | grün (belegt: A0 401) | Muss | B1769, B1774 |
| E5 | Mensch mit `bearbeiten` nur über ein anderes Board | `mi` | `E#2` (auf E und P), `G1` (nur P) | `E#2` → 204 (Recht über E genügt); `G1` → 404 `aufgabe.nicht-gefunden`, byte-gleich zu unbekannt, Zeile unverändert | grün (belegt: `E#2` 204; `G1` 404 = unbekannt = `?beginn=kaputt`-404) | Muss | B1774 |
| E6 | Anfragefälschung | `mi` Sitzung | `DELETE …?beginn=…` mit `Origin: https://fremd.example`, `Origin: null`, `Sec-Fetch-Site: cross-site`, ohne Origin, eigener Origin | fremd und `null` → 403 `herkunft.unzulaessig`, Zeile **unverändert**; eigener und ohne Origin (Nicht-Browser) → wie heute; der Parameter ändert die Prüfung nicht | grün (belegt: fremd 403 und `null` 403 mit Zeile da; ohne/eigen 204); Cookie `SameSite=Lax` (nach Code); keine CORS-Konfiguration, also kein `Access-Control-Allow-Origin` auf der Liste (nach Code) | Muss | B1774 |

## F — Protokoll (Kandidat 11)

| # | Variante | Akteur | Anfrage | Erwartung | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| F1 | Marker nie im Wortlaut | `mi`, `entw` | Kennung `zqx7marke`, `beginn=zqx7beginn`, `nach=zqx7cursor`, Name/Titel mit `zqx7marke`; Konsole **und** Datei | 0 Treffer in beiden; Zeilen: `reservierungen.gelesen benutzerId boardId zeilen`, `aufgabe.freigegeben aufgabeId benutzerId ergebnis=geaendert`, `lesen.abgewiesen grund=…` ohne Wert; Kennung nur als Länge | grün (belegt: 0 Treffer in 475 Konsolenzeilen für Kennung und `beginn`; `instanzLaenge=6`); neue Zeilen rot | Muss (Benutzereingabe im Log) | B1768, B1774 |
| F2 | Anzahl der Zeilen | `mi` | Liste mit `limit=100` | `zeilen` = gelieferte Zeilen, **kein** Name, Titel oder Kürzel im Log | rot (Weg fehlt) | Sollte | B1768 |
| F3 | Abweisungen werden gezählt | `mi` | jede Abweisung aus B, D | genau eine Zeile `…abgewiesen grund=<fester Text>`, ohne Anfrage-Query | grün* (nach Code: Anfrage-Query wird nicht protokolliert) | Sollte | B1767, B1774 |

## G — Fremdtext in der Oberfläche (Kandidat 10)

Fremdtext ist: Person-Name (frei), Titel (frei, 200 Codepunkte), Kennung der Instanz (nur `A–Z a–z 0–9 . _ -`, bis 64), Kürzel (DB-Prüfung `a–z 0–9`, bis 8), Nummernkreis-Kennung. Kürzel und Instanz tragen kein Markup, Name und Titel schon.

| # | Variante | Akteur | Beispiel | Erwartung (Browser, Abtastung des DOM nach der Anzeige) | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| G1 | Name mit Markup im Schloss | `mi`, `jb` | Person-Name `<img src=x onerror=…>` / `<b>x</b>` / `"><script>` | als Text in Tooltip und `aria-label`; **kein** neuer Knoten (`img`, `script`, `b`) in Karte oder Fenster, keine Ausführung (kein Ereignis `error`) | rot (Schloss fehlt); Titel in der Karte grün (Bestand `textContent`) | **Muss** (XSS, Eingabe von außen) | B1778 |
| G2 | Titel mit Markup in der Liste | `mi` | Titel `</td><svg onload=…>` | Zeile und Link zeigen Text; Zugänglicher Name „Reservierung an #{Nummer} freigeben“ trägt **keinen** Titel | rot | Muss | B1779 |
| G3 | Attribut-Ausbruch | `mi` | Name mit `"`, `'`, `\`, `&quot;`, `javascript:`, `onmouseover=` | `title` und `aria-label` über `setAttribute`/`textContent`, nie über Zusammenbau von HTML; kein Handler an einem Knoten | rot | Muss | B1778 |
| G4 | sehr lang | `mi`, Handy 320 px | Name 400 Zeichen, Titel 200 Codepunkte, Kennung 64 Zeichen ohne Leerstelle | Kürzung **visuell** (Ellipse), kein Umbruch der Zeile, kein waagerechtes Rollen; zugänglicher Name vollständig und unverkürzt; Ziele ≥ 44 px | rot | Sollte | B1778, B1779 |
| G5 | Zielort des Links | `mi` | Nummernkreis-Kennung oder Titel mit `javascript:`/`//fremd.example` | Ziel nur aus `aufgabe` (Guid) und festem Präfix `#/board/{slug}/aufgabe/`, nie aus Name, Titel oder `nummer.anzeige` | rot | Muss | B1779 |
| G6 | Steuerzeichen | `mi` | Name/Titel mit U+202E (Rechts-nach-links-Überschreibung), U+2066, Nullbreite, Tabulator | als Text ohne die Reihenfolge der **Nachbarzeilen** zu ändern (Isolation des Fremdtexts, `unicode-bidi: isolate`) | rot | Sollte | B1778, B1779 |
| G7 | Fehlertexte | `mi` | Antwort `409 geaendert` mit eingeschleustem Text; Server-Fehler mit Markup im Körper | Meldungen kommen aus **festen** Wortlauten des PO, nie aus dem Körper der Antwort | rot | Sollte | B1780 |
| G8 | Abtastung statt Beispiele | Test | alle Stellen, an denen `reservierung.*` oder `person.*` ins DOM geht (Karte, Zugang, Fenster, Ansage, Tooltip, Dokumenttitel) | Scan: Seite mit Markern in Name, Titel und Kennung; 0 neue Elemente, 0 Handler, Marker nur als Text — Allquantor über die **Stellen**, nicht über Beispiele; Mutant `innerHTML` an einer Stelle ⇒ rot | rot | Muss | B1778–B1782 |

## H — Schloss an der Karte (Kandidat 14)

| # | Variante | Akteur | Anfrage | Erwartung | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| H1 | Feldliste | `mi`, `jb` | Boardsicht, Kartenseite, Liste, Aufgaben-Lesen | `reservierung` ist **genau** `{person:{kuerzel,name}, instanz, beginn, laeuftAb}`; kein `benutzer`, `benutzerId`, `personId`, `anmeldename`, `aufgabeId` (Liste: `aufgabe` ist die Karten-Guid, kein Feld mehr); gegen eine feste Liste erlaubter Felder gehalten | Aufgaben-Lesen grün (belegt: genau diese Felder); Karte und Liste rot | Muss (internes Feld/Anmeldename = Geheimnis) | B1764, B1765, B1766 |
| H2 | abgelaufen = nie reserviert | `mi`, `jb` | Reservierung mit Beginn − 24 h (genau), − 24 h + 1 Tick; Kontrollpaar | genau 24 h: in allen vier Lesepfaden **byte-gleich** zu einer nie reservierten Aufgabe (`null`); + 1 Tick: lebend in allen vier; keine Spur „war reserviert“ | Aufgaben-Lesen grün* (Bestand `Reservierungssicht.Lebend`); Karte/Liste rot | Muss (Wahrheit der Sperre) | B1770 |
| H3 | Heutiges Kürzel, Name | `mi`, `jb` | Person `entw` wird zu `entw2` umbenannt | Karte, Liste und Aufgaben-Lesen zeigen das heutige Kürzel (kein gespeicherter Wert) | Aufgaben-Lesen grün* (Join auf `Person`); Karte/Liste rot | Sollte | B1764 |
| H4 | Karte auf zwei Boards | `mi`, `jb` | `E#2` auf E und P, reserviert | Karte auf E trägt das Schloss; **kein** Feld nennt das andere Board (Slug, Titel, Zahl der Boards); `jb` (nur E) sieht dasselbe; die Kennung der Reservierung steht auf beiden Karten gleich (eine Aufgabe, eine Sperre) | Aufgaben-Lesen grün (belegt: `jb` liest `E#2` mit Reservierung); Karte rot | Muss (kein Hinweis auf das unsichtbare Board) | B1764 |
| H5 | gelöschtes oder archiviertes Board | `sa`, `mi` | Aufgabe nur auf archiviertem Board, reserviert | Liste dieses Boards 404; Aufgabe für jeden, auch `sa`, 404; die Sperre wird nicht gelöst | grün* (Bestand `AufgabeReservierenTests.C5`) | Muss | B1768 |

## I — Instanz-Kennung ist kein Ausweis (Kandidat 12)

| # | Variante | Akteur | Anfrage | Erwartung | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| I1 | Kennung eines Fremden benutzen | Agent mit **anderem** Benutzer (Key des `sa`/`admin`), der `lauf-7` aus der Liste liest | `POST` und `DELETE …/reservierung` mit `X-KanbanE-Instanz: lauf-7` auf die von `entw/lauf-7` (Benutzer `mi`) gehaltene Aufgabe | 409 `reservierung.vergeben` für beide; Besitz = Paar (Benutzer, Kennung) | grün* (nach Code: `Reservierungsentscheidung.cs:20` und `ReservierungRepository.cs:37` vergleichen `BenutzerId` **und** `Instanz`; Bestandstest I0037 B) | Muss | B1773 |
| I2 | Kennung als Berechtigung | Code | `rg "\.Instanz\b"` über `KanbanE.BL` und `KanbanE.Web` ohne Tests | die Kennung kommt nur im Paar vor (Reservierung, Historie, Anzeige); kein Zweig, der Rechte, Sicht oder Rolle aus ihr ableitet; neue Zweige in `BoardReservierungenLesen` und der Oberfläche dürfen die Kennung nur **anzeigen** | grün (belegt am Code: Fundstellen nur in `ReservierungRepository`, `AufgabeReservieren`, `AufgabenleseRepository`, `EreignisRepository` = Anzeige/Historie/Paar) | Muss | B1768 |

---

## Mutanten (jeder Wächter einzeln abschalten, die Suite muss rot werden; danach `git checkout` + `touch` und Neubau)

| # | Mutant | wird rot durch |
|---|---|---|
| M1 | Sichtprüfung der Liste weg | A5 (unsichtbares Board liefert 200) |
| M2 | unsichtbar antwortet anders als unbekannt (403, anderer Code, anderer Körper oder Kopf) | A5, A6, B5 |
| M3 | `anzahl` ohne Platz-Filter des Boards | A9 (`G1` zählt auf E) |
| M4 | Frist der Liste/Karte selbst gerechnet (`>=`, 25 h, `SYSDATETIMEOFFSET()`) statt `Reservierungssicht.Lebend` | H2, Grep-Test B1764 |
| M5 | `limit`: Obergrenze 200 geerbt, 0 erlaubt, Mehrfach ignoriert | B1 |
| M6 | Cursor ungeprüft oder als Text in SQL | B2 (500 oder Datenbankfehler) |
| M7 | `TOP(limit)` statt `limit+1` | B6 |
| M8 | Sortierung ohne `AufgabeId` | B4 |
| M9 | `Ungueltig` wie `KeinBeginn` gelesen (ungültig löscht unbedingt) | D5, D2 |
| M10 | Vergleich des `beginn` weg (B1773) | D2, D3, D9 (a) |
| M11 | Vergleich **vor** der Entscheidung (richtiger `beginn` löst Fremdes) | D6, E2, I1 |
| M12 | Vergleich auch bei `OhneSchloss` (409 auf freier Karte) | D7 |
| M13 | lockerer Parser (`DateTimeOffset.TryParse`: Ortszeit ohne Versatz, 8+ Stellen, Rand-Leerraum, `\0`, Komma, Kultur) | D5 |
| M14 | Parser mit Format `"O"` (genau 7 Stellen) | D8 (Rundlauf 0/1/6 Stellen) |
| M15 | Vergleich auf `Ticks` mit Versatz oder auf Sekunden | D8 (`+02:00`, ±1 Tick) |
| M16 | Vergleich vor dem gesperrten Lesen (außerhalb der Sperre) | D9 (a), (b) |
| M17 | `HOLDLOCK`/`UPDLOCK`/`READCOMMITTEDLOCK` im Lesen von Karte oder Liste | C5 |
| M18 | Weg ohne `.AuchMitKey()` oder mit Schreibwirkung | A4, A3, K5 |
| M19 | `reservierung` mit zusätzlichem inneren Feld | H1 |
| M20 | `innerHTML`/String-HTML an einer Stelle der Oberfläche | G1–G3, G8 |
| M21 | Recht der Freigabe nur im Knopf, nicht im Server (Prüfung in `AufgabeFreigeben` weg) | E1 (`jb` → 403) |
| M22 | Besitz nur nach Kennung (ohne Benutzer) | I1 |
| M23 | Oberfläche sendet `beginn` neu formatiert statt die Zeichenkette der Antwort | D8 (Browser-Test mit 6 Stellen) |
| M24 | `beginn` roh ohne Kodierung im URL (rohes `+`) | D5 (400, nie stilles Löschen), Browser-Test B1780 |
| M25 | Reihenfolge Form vor Körper und Kopf umgekehrt | D10 |

## Entscheidungen (offen → mit Empfehlung, gilt ohne Antwort)

- **E1 Cursor an das Board binden?** Empfehlung: **nein**; der Cursor ist `(Beginn, AufgabeId)` in kanonischer Form ohne Board; er wirkt nur als Position innerhalb der Abfrage `WHERE Platz.BoardId = @Board`, ein fremder Cursor liefert nie fremde Zeilen und sagt nichts über Existenz (B3). Begründung: ein Cursor ist frei fälschbar, Bindung wäre keine Kontrolle, nur Mehraufwand; die Kontrolle ist der Filter in der Abfrage.
- **E2 `beginn`: eine strenge Form, nicht `TryParse`.** Belegt (Parser-Probe 2026-12-15): `DateTimeOffset.TryParse` nimmt **ohne Versatz** (Ortszeit des Servers), **8+ Nachkommastellen** (gleich dem 7-stelligen), Rand-Leerraum, Leerzeichen statt `T`, `z` klein, ein NUL am Ende, Komma als Dezimaltrenner und Kulturformen (`15.12.2026 …` nur mit `de-DE`) an; `TryParseExact` mit `yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK` nimmt ohne Versatz, `.Z`, `+0000` und `-00:00` an; `"O"` verlangt genau 7 Stellen und verwirft die Antworten des Servers mit 0–6 Stellen. Empfehlung: ordinale Prüfung `^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|[+-][0-9]{2}:[0-9]{2})$` (**ASCII-Ziffern**, nicht `\d`; ohne `-00:00`), danach `TryParseExact` mit Invariant, `DateTimeStyles.None` und **Vergleich als Zeitpunkt** (`UtcTicks`); andere Versätze angenommen (Planer-Entscheidung 3), `0001`/`9999` am Rand ohne Ausnahme (Probe: Bereichsgrenzen), alles andere 400.
- **E3 Index jetzt statt „nach Messung“.** Die Messung der Abnahme fällt am natürlichen Entwurf **durch** (5 030 gelesene Zeilen für 30 Treffer, belegt), und ein nackter Index ändert den Plan nicht (Parameter-Schätzung). Empfehlung: in B1766 gleich die idempotente Migration `IX_AufgabeReservierung_Beginn (Beginn, AufgabeId) INCLUDE (PersonId, Instanz)` (Nummer gegen `main` und alle `karte/*`, nicht vor 0056) **oder** `WITH (FORCESEEK)` auf `r` wie beim Fortschritt, jeweils mit dem Zähler aus C1 als Test; `COUNT` mit demselben Index (belegt: Seek 30 statt Scan 5 030). Zeilenzähler: `ActualRowsRead` des Plans, nicht `SET STATISTICS IO` allein.
- **E4 Reihenfolge der Form-Abweisungen**: Aufgabenkennung → Körper → Instanzkopf → `beginn` (alles vor der Datenbank); `beginn` darf den Körperpfad (413, `Connection: close`) nicht überholen (D10).
- **E5 Orakel (Kandidat 6)**: Die Reihenfolge `Vergeben` vor `geaendert` bleibt, weil der Vertrag „fremder Agent bekommt immer `vergeben`“ einfach ist und Mutant M11 sonst fremde Reservierungen löst; **als Geheimnis** ist `beginn` keines: jeder Leser sieht ihn in Liste und Karte (ADR-0099 Festlegung 9). Kein Befund, nur Vertrag.
- **E6 Sichtbarkeit der Kennungen und Namen (Kandidat 12)**: bestätigt — Kennung, Person (Kürzel, Name), Beginn und Ablauf sehen alle Leser des Boards (eingeladen, Agenten fremder Benutzer mit Leserecht), das ist gewollt (ADR-0099 Festlegung 9, PO #74 (1)); die Kennung dient **nirgends** als Berechtigung (I1, I2: nur im Paar mit `BenutzerId`). Ein Hinweis für die Datenschutzfragen: die Liste zeigt Namen an alle Leser eines Boards (kein Mandantenübergriff; Sammelkarte „Ohne Mensch nicht lösbar“, falls der Betreiber es dort führt).
- **E7 `-00:00`**: Empfehlung ungültig (kein Wert, den der Server schreibt); wer es akzeptieren will, nimmt es in B1772 auf — keine Sicherheitsfrage.

## Lücken in R00165 und den Bubbles (für den planer, jeweils Sollte, keine Karte)

1. **Fremder Agent mit richtigem `beginn`** (D6/M11): R00165 nennt nur „falschen Beginn ⇒ `vergeben`“. Ein Kriterium „richtiger Beginn eines Fremden ⇒ 409 `vergeben`, Reservierung bleibt“ fehlt; ohne es überlebt Mutant M11 (Vergleich vor Entscheidung löst die Reservierung eines Fremden).
2. **`anzahl` und Zweitboard** (A9/M3): die Kriterien nennen kein Board mit zwei Boards der Aufgabe und keine Reservierung auf einer nur dort sichtbaren Aufgabe; ohne sie überlebt Mutant „COUNT ohne Platzfilter“ (eine Zahl über ein Board, das der Leser nicht sieht).
3. **Strenge Form von `beginn`** (D5/E2): R00165 nennt `gestern` und „zweimal“; B1772 nennt ohne Versatz und 8+ Stellen. Die Probe zeigt, dass `DateTimeOffset.TryParse` genau diese beiden annimmt (und Ortszeit, Leerraum, NUL, Komma, Kulturformen); dazu gehört ein Test je Zeile von D5 und Mutant M13.
4. **Rohes `+` im URL** (D5, M24): `+00:00` unkodiert wird zu Leerzeichen und ergibt 400 — gut; der Browser muss `encodeURIComponent` nehmen (B1780), sonst scheitert jede Freigabe mit 400. Browser-Test mit einem `beginn` mit Versatz.
5. **Obergrenze 100** (B1): der Bestand der Karten-Seiten erlaubt 200; das Erben der Grenze fällt nur mit einem Test auf `limit=101` und `limit=200` auf.
6. **Zeilenzähler und Index** (C1, E3): das Kriterium „höchstens 51 Zeilen“ ist am natürlichen Entwurf rot; B1766 sagt „Index nur nach durchgefallener Messung“ — sie fällt durch. Empfehlung E3.
7. **Cursor eines anderen Boards** (B3): kein Kriterium; Probe aus B3 ist eine Zeile im Akzeptanztest B1771.
8. **Muss-Zeilen, die der Entwickler als Test zuerst baut**: A9, B3, C5, D2, D3, D5 (ungültig ⇒ nicht unbedingt), D6, D8, D9 (a)/(b), D10, G1–G3, G5, G8, H1, H2, H4; alles andere ist Sollte.

## Nicht abgedeckt

- **L3** vorgelagerter Server: das Projekt konfiguriert keinen (Kestrel direkt, TLS), die Zeilen mit Pfad-, Kopf- und Übertragungsvarianten laufen in L2.
- **HTTP/2** der neuen Parameter: dieselbe Kestrel-Zerlegung wie bei I0037 (`Angriffsmatrix-I0037.md`, Abschnitt A, Messung vom 2026-12-14); die Zeilen D5, D10 laufen einmal zusätzlich mit `curl --http2`, wenn der Treiber es trägt.
- **Ziehen (#38) gegen Freigeben**: erst prüfbar, wo beide auf `main` liegen (ADR-0119 Festlegung 5, Vorschlag 3); die Zeile ist D9 (a) mit dem Haken von #38.
- **Raten auf die Existenz von Aufgaben** über Zeitunterschiede der Antwort (404 vs. 409): Antwortzeiten nur mit zufälliger Reihenfolge, vielen Wiederholungen und Kontrollpaar; unter der Lastgrenze der Fabrik nicht gefahren — Hinweis, kein Befund (die Aufgaben-Guids sind unerratbar, A5/E5 gleichen Körper und Köpfe).
- **Aufräumen abgelaufener Zeilen** (wachsen unbegrenzt, C1) und **Sammelweg „alle freigeben“**: nicht Teil von I0074 (PO #74 (4)).
- **Browser-Eigenes jenseits Fremdtext** (Fokus, Tastatur, Kontrast, 320 px): Sache von ux-reviewer und B1779–B1782.
