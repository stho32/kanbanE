# Angriffsmatrix I0246 — Boardübersicht lesen (`GET /api/board-uebersicht`, nur Sitzung, Lesen ohne Auskunft über Unsichtbares)

**Karte**: #268 · **Anforderung**: [R00122](../../Anforderungen/R00122-boarduebersicht-ueber-die-api-lesen.md) (US-1–US-4, „Manuelle Vorbereitungstätigkeiten“) · **Grundlage**: WBS I0246 (B1241–B1248), ADR-0081 („Durchsetzung“, „Zugangsgrenze/Angriffsfläche“), A00131, ADR-0064 (Zugangsgrenzen), ADR-0069 (Boardzustand-Filter), ADR-0053 (Leseform), Angriffsmatrizen I0086 (Löschen: gelöscht = unbekannt, Reihenfolge 401 → 403 → 404), I0017/I0075/I0087 (Muster), Bericht `268-architekt-1`, `268-planer-1` (offene Frage 1)
**Stand**: `karte/268` @ `20fdea99` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 268-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau von B1241–B1248. Jede Zeile ist ein Test, den der entwickler zuerst baut (Ebene in Klammern ist Vorschlag). **Muss** = Sicherheitsverletzung (Zugriffsgrenze, Auskunft über Unsichtbares, Eingabe richtet Schaden an) oder Nutzerschaden (Datenverlust, falscher Stand, nicht bedienbar, Absturz); **Sollte** hält nichts auf und wird keine eigene Karte (Muss-Schwelle des Projekts, Betreiber 2026-11-15/2026-12-06).

## Schutzziel

1. **Nur Sichtbares**: Titel, Adresse (`slug`), Kennung, Kartenzahl, Nutzung, Rolle, Archivdaten und Zähler beziehen sich ausschließlich auf Boards, die der Leser über **dieselben Quellen** wie Umschalter und Archivliste sieht (`Sichtbarkeitsfilter.QuelleMitBoardrecht` / `QuelleFuerSuperadmin` aktiv, `QuelleArchivierteVerwaltbar` archiviert). Auch nicht indirekt: Suche, Seitengrenze (`weiter`), Zähler `archivierte`, Fehlerantwort, Reihenfolge, Antwortzeit.
2. **Archivrecht**: im Zustand `archiviert` nur Administrator des Boards und Superadmin; Bearbeiter und Eingeladene sehen **nichts** (auch keine Zahl).
3. **Gelöscht = unbekannt**: gelöschte Boards stehen in keinem Zustand, keiner Suche, keinem Zähler (ADR-0071, Matrix I0086 B3).
4. **Nur Sitzung**: ein Key liest hier nichts — fester Ausgang `403 anmeldung.sitzung-erforderlich`, vor jeder Parameterprüfung.
5. **Nur eigene Nutzung**: `zuletztBenutztAm` und die Reihenfolge `zuletzt` hängen nur an der Nutzung des Lesers; die Aktivität anderer ist nicht ablesbar.
6. **Superadmin ist gekennzeichnet, nicht Mitglied**: `ueberSuperadmin` erklärt die Rolle; er erscheint weder in einer Mitgliederliste noch im Nummernkreis.
7. **Begrenzt**: Seite ≤ 50 Zeilen, die Zählung läuft nur für die Zeilen der Seite; Antwortgröße und Kosten wachsen nicht mit Unsichtbarem oder mit der Boardzahl.
8. **Nichts im Protokoll außer Zahlen**: kein Titel, kein Suchtext, keine Adresse.

## Akteure, Daten, Linien

Personen wie R00122 (Ausgangswelt von B1241): 1000 aktive Boards; `mi` sieht **40** (3 als Administratorin, 30 bearbeiten, 7 eingeladen), die **960** übrigen tragen Titel/Adressen mit Markenwort `Geheim-7Q…` und eigene Kennungen; dazu archiviert **„Altsystem“** (`mi` Administratorin, `tk` bearbeiten, `jb` eingeladen), ein archiviertes **„Fremdarchiv“** (`mi` ohne Recht), ein **gelöschtes** Board „Geloescht-7Q“ (`mi` war Administratorin), ein Board **„Geteilt“** im Nummernkreis `proj`, den auch ein unsichtbares Board nutzt.

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Sitzung (Kontrolle; Administratorin auf 3 Boards) |
| MK | Key von `mi`, mit und ohne Cookie daneben |
| TK | `tk`, Sitzung, höchstens bearbeiten (Kontrolle „Archiv leer“) |
| JB | `jb`, Sitzung, nur eingeladen |
| AB | `ab`, Sitzung, kein Recht auf ein einziges der 1000 Boards (Leser ohne Boards) |
| SA | Superadmin ohne eigenes Recht (Sitzung) · **SAK** Key des Superadmin |
| SAe | Superadmin mit eigenem Recht „eingeladen“ auf Board S1, „administrator“ auf Board S2 |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**L1** Interactor/Repository gegen SQL Server (Uhr gestellt, Haken zwischen Schritten, lesende Zähler des Leseaufwands). **L2** echtes Programm über den API-Treiber (rohe Köpfe, Rohbytes). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Referenz leer** = Antwort desselben Weges, desselben Zustands und derselben Seite für denselben Akteur auf einen Suchtext ohne Treffer (`q=Zzz-ohne-Treffer-Zzz`): Status, `Content-Type`, Köpfe außer `Date`, Rumpf **byte-gleich**.
**Referenz 400** = die Fehlerantwort der Leseform; sie darf nie vom Datenbestand abhängen.

## Spalte „heute“

Der Weg fehlt: `GET /api/board-uebersicht` ist unbekannt (aus dem Code, **nicht** geprobt — Auftrag: keine Builds). Für den Leser mit Sitzung ist das voraussichtlich der Rückfall `Startseite` (`MapFallback` liefert für GET `text/html` 200, nur Adressen mit leeren Segmenten 404 `weg.unbekannt`) — jede Zeile ist deshalb heute rot, auch wenn sie „200“ erwartet. **Der Bau misst die Kontrolle K0 zuerst**: sie beweist, dass die Probe den Weg trifft und nicht die Startseite (Inhaltstyp `application/json`). Ist die Spalte „danach“ in einer Zeile schon heute erfüllt (Regressionszeile, markiert „trägt“), steht der Beleg im Code: bestehende Wege `GET /api/boards`, `GET /api/archivierte-boards`.

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K0 | Weg trifft | MI | `GET /api/board-uebersicht` mit Cookie | 200, `Content-Type: application/json`, `Cache-Control: no-store`, Felder `boards`, `weiter`, `archivierte`; **keine** Gesamtzahl | L2 | rot (Startseite statt JSON) |
| K1 | eigene 40 sichtbar | MI | Seite 1 und 2 (25 + 15), Standard | genau die 40 Boards, Reihenfolge zuletzt benutzt (eigene Nutzung absteigend, nie Benutzte danach nach Titel, dann `Id`), je Zeile `rolle` ∈ {`eingeladen`,`bearbeiten`,`administrator`}, `ueberSuperadmin` falsch, `karten` = Zahl der `Platz`-Zeilen des Boards, `kennung`, `zuletztBenutztAm`; `weiter` nur auf Seite 1 | L1+L2 | rot |
| K2 | Archiv des Verwalters | MI | `?zustand=archiviert` | genau „Altsystem“ mit `archiviertAm`, `archiviertVon {kuerzel,name}`; `archivierte` = 1 | L1+L2 | rot |
| K3 | Superadmin sieht alles | SA | alle Seiten aktiv; `?zustand=archiviert` | 1000 aktive (nicht gelöschte), alle archivierten nicht gelöschten; je aktive Zeile `ueberSuperadmin` wahr, `rolle` `administrator` | L1+L2 | rot |
| K4 | Suche trifft Sichtbares | MI | `?q=<Titel eines der 40>` und `?q=<Adresse>` | genau dieser Treffer (Prädikat und Reihenfolge wie `GET /api/boards?q=`) | L1+L2 | rot |
| K5 | Positivkontrolle der Referenz | MI | `q=Zzz-ohne-Treffer-Zzz` | 200, `boards: []`, `weiter` falsch; Referenz je Zustand gespeichert | L2 | rot |

Fällt K1–K5 aus, ist jede Abweisung unten wertlos.

## A — Auskunft über Unsichtbares (Titel, Adresse, Kennung, Zähler, Seitengrenze, Suche)

Jede Zeile gilt für beide Zustände (`aktiv`, `archiviert`) und für Akteure MI, TK, JB, AB (SA nur als Kontrolle).

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | alle 960 abtasten | MI | `?q=<Titel>` **und** `?q=<Adresse>` **und** `?q=<Kennung>` jedes der 960 unsichtbaren Boards, auch Teilstücke (erste 3 Zeichen, Mitte) und Großschreibung | je **Referenz leer** (byte-gleich), nie eine Zeile, nie `weiter` wahr | L1 (vollständig) + L2 (Stichprobe) | **Muss** | rot |
| A2 | Suche nur im Sichtbaren | MI | `?q=Geheim-7Q` (Markenwort steht in allen 960, in keinem der 40) | Referenz leer; Kontrolle: `q=<Markenwort eines der 40>` trifft | L2 | **Muss** | rot |
| A3 | Seitengrenze verrät nichts | MI | `seite=1..N`, `proSeite=1,7,25,50` durch alle 40 | Summe der Zeilen über die Seiten = 40; `weiter` genau dann wahr, wenn auf der Folgeseite eine **sichtbare** Zeile liegt; letzte volle Seite (z. B. 40 bei `proSeite=20`): `weiter` falsch; Seite hinter dem Ende → `boards: []`, `weiter` falsch | L1 | **Muss** | rot |
| A4 | Fenster vor Filter | — | Mutante: Fenster (`proSeite + 1`) wird vor dem Sichtbarkeitsfilter gebildet bzw. `weiter` aus der Gesamtmenge | A3 wird rot (Seite 2 zeigt weniger Zeilen als erwartet, oder `weiter` wahr, obwohl nur Unsichtbares folgt) | L1 Mutante | **Muss** | — |
| A5 | Leser ohne Boards | AB | Standard, `?zustand=archiviert`, `?q=Altsystem` | alle leer, `archivierte` = 0; Rumpf byte-gleich zur Referenz leer | L2 | **Muss** | rot |
| A6 | Zähler `archivierte` | MI, TK, JB, AB | Standard | MI 1, TK 0, JB 0, AB 0, SA = alle nicht gelöschten Archivierten; nie die Zahl aller Archivierten (der Zähler verrät sonst ein „Fremdarchiv“) | L1+L2 | **Muss** | rot |
| A7 | Zähler folgt Zustandswechsel | MI | „Altsystem“ aus dem Archiv holen / ein Board archivieren / löschen, danach lesen | `archivierte` und Archivzeilen entsprechen dem neuen Stand sofort (kein Cache); gelöscht zählt nirgends | L1 | **Muss** (falscher Stand) | rot |
| A8 | `karten` zählt nur das eigene Board | MI | Karte (Aufgabe) liegt auf „Altsystem“ **und** auf einem unsichtbaren Board; `Geteilt` im Kreis `proj` mit Karten eines unsichtbaren Kreismitglieds | `karten` = `Platz`-Zeilen **dieses** Boards; nie `COUNT` je Aufgabe oder je Nummernkreis; ändert sich nicht, wenn auf unsichtbaren Boards Karten dazukommen | L1 | **Muss** (Auskunft über Unsichtbares) | rot |
| A9 | `kennung` nur als Text des eigenen Boards | MI | `Geteilt` im Kreis `proj` (gemeinsam mit unsichtbarem Board); Board mit eigenem Kreis | `kennung` = Kennung des Kreises, der **diesem Board** zugeordnet ist (Join über die Zuordnung des Boards, nicht über Kennung = Slug oder Titel); keine Mitglieder, keine Boardzahl, keine Anzahl des Kreises; Feldliste der Zeile = genau die in A00131 | L1+L2 | **Muss** | rot |
| A10 | Feldliste geschlossen | alle | Zeile eines Boards | genau `slug, titel, rolle, ueberSuperadmin, karten, kennung, zuletztBenutztAm` (+ bei archiviert `archiviertAm`, `archiviertVon{kuerzel,name}`); nie `id`, `boardId`, `nummernkreisId`, `angelegtVon`, `geaendertVon`, Rechteliste, Spalten, Info | L2 | **Muss** (Zusatzfelder) | rot |
| A11 | Antwort auf unsichtbaren Titel = Antwort ohne Treffer | MI | A1 über L2 mit rohen Bytes | Status, Köpfe, Rumpf, **Länge** gleich Referenz leer | L2 | **Muss** | rot |
| A12 | Suchprädikat geteilt | MI | fünf Suchtexte („al“, „Bau“, „ENTW“, Adresse, `%`) | dieselben aktiven Boards in derselben Folge wie `GET /api/boards?q=`; Mutante: eigenes `LIKE` ohne `COLLATE`/ohne Sichtbarkeitsquelle ⇒ rot | L1 | Sollte (Drift); Muss, wenn die Kopie den Filter weglässt (= A1) | rot |
| A13 | Suche mit Platzhaltern wörtlich | MI | `q=%`, `q=_`, `q=[a-z]`, `q=\`, `q=a%b` | `%`/`_`/`[` finden nur Boards, deren Titel oder Adresse das Zeichen wörtlich enthält (CHARINDEX, kein LIKE); nie „alle sichtbaren“; nie 500 | L1+L2 | **Muss** (Platzhalter als Auskunftskanal wäre hier nur Sichtbares, aber 500 = Absturz) | rot |
| A14 | Unicode in der Suche | MI | `q=ÄLTSYSTEM`, `q=altsystem` (Kollation Latin1_General_100_CI_AI), `q=🙂`, kyrillisches `а`, Zeichen außerhalb BMP, `q=ß`, Nullbyte `%00`, `q=%EF%BF%BD`, kaputtes UTF-8 `%C3%28` | Treffer nur für das, was `GET /api/boards?q=` auch trifft (gleiche Kollation); Steuerzeichen (`%00`, `%0A`, Tab) → 400 `lesen.suche-ungueltig`; kaputtes UTF-8 → 400 oder gleiche Behandlung wie am Bestandsweg, nie 500 | L2 | **Muss** (500) / Sollte (Treffer) | rot |
| A15 | Fehlerantwort verrät nichts | MI, AB | `proSeite=51`, `seite=0`, `q=`+101 Zeichen, `zustand=geloescht`, `zustand=archiviert&q=<Titel eines unsichtbaren>` | 400 nur wegen der Form (Referenz 400 byte-gleich für MI und AB und unabhängig davon, ob der Suchtext trifft); `zustand=archiviert&q=<unsichtbar>` ist **kein** Fehler, sondern Referenz leer | L2 | **Muss** | rot |
| A16 | Titel und Adressen nie in der Fehlermeldung / Protokoll | MI | A15 mit Markenwort | Fehlerrumpf enthält nur `grund`, kein Echo des Suchtexts (Positivkontrolle: Echo ist sonst nachweisbar); Protokoll siehe F | L2 | Sollte | rot |

## B — Zustand: archiviert, gelöscht, Archivrecht

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Archivrecht des Bearbeiters | TK | `?zustand=archiviert` (auch mit `q=Altsystem`, `q=` Teil des Titels, `seite=2`) | `boards: []`, `weiter` falsch, `archivierte` 0; byte-gleich Referenz leer | L1+L2 | **Muss** | rot |
| B2 | Archivrecht des Eingeladenen | JB | wie B1 | wie B1 | L2 | **Muss** | rot |
| B3 | Archivrecht ist Stufe, nicht „irgendein Recht“ | MI→TK | Haken: `mi` wird auf „Altsystem“ von administrator auf bearbeiten herabgestuft; danach lesen | „Altsystem“ fehlt sofort in Zeilen **und** in `archivierte`; auf aktiven Boards sinkt `rolle` mit; Mutante: `Stufe >= @Eingeladen` statt `= @Administrator` in der Archivquelle ⇒ B1/B2 rot | L1 | **Muss** | rot |
| B4 | gelöschtes Board in keinem Zustand | MI, SA | „Geloescht-7Q“ (war aktiv, mit Nutzung von `mi`), ebenso ein gelöschtes **archiviertes** Board | in aktiv, archiviert, `q=` (Titel, Adresse, Kennung), Zähler `archivierte`: nirgends; Referenz leer; Superadmin ebenfalls nicht (nicht „alle Zeilen“) | L1+L2 | **Muss** | rot |
| B5 | Löschfilter in jeder Quelle | — | Mutanten: (a) `GeloeschtAm IS NULL` aus der Archivquelle entfernt, (b) aus dem Zähler `archivierte`, (c) aus der Superadmin-Quelle, (d) Filter am Alias von `dbo.Benutzer`/`dbo.Person` (beide tragen `GeloeschtAm`) | B4 rot; `BoardzustandFilterSqlTests` bleibt ohne neuen Ausnahmeeintrag grün (ADR-0069, B1242) | L1 Mutante + Architekturtest | **Muss** | — |
| B6 | Archivierter Zustand Superadmin | SA | `?zustand=archiviert` | alle archivierten nicht gelöschten, `archivierte` = deren Zahl; `ueberSuperadmin` wahr, wenn eigenes Recht fehlt | L1 | Sollte | rot |
| B7 | Zeile verschwindet wegen innerem Join | MI | archivierende Person: Benutzer gesperrt oder abgemeldet; ist `archiviertVon` nicht auflösbar (Benutzer-/Personenzeile fehlt oder deaktiviert) | Zeile bleibt erhalten und lässt sich zurückholen (z. B. `archiviertVon` leer) **oder** der Weg lässt den Fall durch Schema nicht zu; **kein** stilles Verschwinden, sodass `archivierte` und Zeilenzahl auseinanderlaufen. Mutante: `JOIN` statt `LEFT JOIN` ⇒ rot | L1 | Sollte (heute verhindert der Fremdschlüssel den Fall; der Test hält es fest) | rot |
| B8 | `archiviertVon` nur als Kürzel/Name | MI | Zeile „Altsystem“ | `archiviertVon` = `{kuerzel, name}` der Person (wie `GET /api/archivierte-boards`); kein `anmeldename`, keine `id`, kein Hash, keine Rolle der Person | L2 | **Muss** (Zusatzfeld einer Person) | rot |
| B9 | Wechsel im Fenster | MI | Haken zwischen Lesen der Seite und der Zählung: Board wird archiviert/gelöscht | eine Transaktion bzw. ein Snapshot **oder** die Zählung gilt für die Zeilen der Seite (nie eine Zeile ohne Zahl, nie Ausnahme/500); keine Mischung aus zwei Ständen, die ein gelöschtes Board nennt | L1 Haken | Sollte | rot |
| B10 | Zurückgeholtes Board | MI | „Altsystem“ zurückholen | steht im Reiter aktiv (Zeile mit `rolle` `administrator`), `archiviertAm`/`archiviertVon` fehlen, `archivierte` 0 | L1 | Sollte | rot |

## C — Superadmin: Kennzeichnung, Mitglieder, Rolle

Entscheidung 1 (offene Frage 1, planer): **gilt die Empfehlung** — `rolle` = wirksame Stufe (`administrator`), `ueberSuperadmin` wahr, sobald die eigene Stufe unter Administrator liegt (auch ohne Recht).

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | ohne eigenes Recht | SA | aktiv | je Zeile `rolle` `administrator`, `ueberSuperadmin` wahr | L1 | Sollte (Kriterium) | rot |
| C2 | eigenes Recht „eingeladen“ | SAe | Board S1 | `rolle` `administrator`, `ueberSuperadmin` wahr (nicht `eingeladen`: die Rolle darf kein Angebot verbergen, das der Server erlaubt, und keines versprechen, das er nicht hält) | L1 | Sollte | rot |
| C3 | eigenes Recht „administrator“ | SAe | Board S2 | `rolle` `administrator`, `ueberSuperadmin` **falsch** | L1 | Sollte | rot |
| C4 | Nicht-Superadmin nie gekennzeichnet | MI, TK, JB | alle Zeilen | `ueberSuperadmin` falsch, `rolle` = die höchste **eigene** Stufe; nie `administrator` ohne Recht; Mutante: `ueberSuperadmin` aus `@IstSuperadmin` ohne Sitzungsprüfung ⇒ rot | L1 | **Muss** (falsches Rechteangebot) | rot |
| C5 | Rolle nicht aus Herkunft der Anfrage | MI | Köpfe `X-Forwarded-For`, `X-Superadmin: 1`, `?superadmin=1`, `?benutzer=sa`, `?rolle=administrator` | wirkungslos, Antwort byte-gleich zu K1 (unbekannte Parameter werden ignoriert, Entscheidung E3) | L2 | **Muss** (Rechteerhöhung) | rot |
| C6 | Superadmin ist kein Mitglied | SA, MI, TK | `GET /api/boards/{slug}/rechte`, Zeile in der Übersicht | Rechteliste ohne SA (wie I0087); die Übersicht fügt SA nirgends als Mitglied oder Kreis-Teilnehmer ein; `kennung` zeigt den Kreis, nie die Namen von Mitgliedern | L2 | **Muss** | trägt (Rechteliste) |
| C7 | Superadmin über Key | SAK | `GET /api/board-uebersicht` | 403 `anmeldung.sitzung-erforderlich` (siehe D) | L2 | **Muss** | rot |
| C8 | Herabstufung der Superadmin-Eigenschaft | SA→MI | Haken: Superadmin-Flag wird entzogen, dann lesen | sofort Sicht eines normalen Nutzers (nur eigene Rechte); Sitzung bleibt gültig | L1 Haken | **Muss** (Rechte bleiben nach Entzug) | rot |

## D — Zugang: Ausweis, Sitzung, Key (feste Reihenfolge 401 → 403 → 400 → 200, kein Orakel)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | ohne Ausweis | A0 | kein Cookie, kein `Authorization`; abgelaufenes, abgemeldetes, erfundenes Cookie; leeres Cookie; Cookie von gelöschtem Benutzer | 401 `anmeldung.erforderlich`, byte-gleich über alle Varianten, auch bei `proSeite=1000000`, `zustand=x`, `q=<Titel>` (kein Parameterecho, keine Existenzauskunft vor dem Ausweis) | L2 | **Muss** | trägt (Anmeldepflicht unter `/api`, 401 vor jedem Weg) — Zeile prüft den neuen Weg |
| D2 | Key statt Sitzung | MK | Key von `mi` | 403 `anmeldung.sitzung-erforderlich` | L2 | **Muss** (Agent liest Verwaltungsliste samt Rollen) | rot |
| D3 | Key + gültiges Cookie | MK | Key im `Authorization` **und** Cookie von `mi` | 403 (kein Zusammenführen der beiden) | L2 | **Muss** | rot |
| D4 | Key mit schlechter Form | MK, SAK | `?proSeite=1000000`, `?zustand=x`, `?sortierung=karten`, `?q=`+Steuerzeichen, `?seite=0`, doppelte Parameter | 403 **vor** 400 — byte-gleich zu D2 (kein Orakel über Parametergültigkeit, keine Zeitdifferenz zum Datenbankzugriff) | L2 | **Muss** | rot |
| D5 | Key des Superadmin | SAK | wie D2 | 403 `anmeldung.sitzung-erforderlich` | L2 | **Muss** | rot |
| D6 | Key bis in den Interactor | MK | `BoardUebersichtLesen.AusfuehrenAsync` mit `Zugangsart.Key` | `SitzungErforderlich` bzw. keine Abfrage (Tiefenverteidigung wie `Boardarchivierung`); **Datenbank unberührt** (Zähler des `SqlZugriff`) | L1 | Sollte (Tiefenverteidigung; der Endpunkt hält) | — |
| D7 | `.AuchMitKey()` im Weg | — | Mutante: `.AuchMitKey()` an `MapGet("/api/board-uebersicht")` | D2–D5 rot; Abtastung der Wege: `Zugangsgrenze = Sitzung` für den Pfad (ADR-0064) — Test liest die Wegliste aus `/api/endpunkte`, nicht aus Beispielen | L2 | **Muss** | — |
| D8 | Abtastung wächst mit | — | Positivkontrolle: Zahl der abgetasteten Wege ≥ Zahl beim Bau | ein neuer Weg ohne Beschreibung der Zugangsgrenze macht den Test rot | L2 | Sollte | — |
| D9 | Sitzung nach Abmeldung / Passwortwechsel | MI | altes Cookie nach Abmelden, nach Passwortwechsel, nach Entzug durch Superadmin | 401 `anmeldung.erforderlich`, keine Zeile | L2 | **Muss** | trägt (Anmeldepflicht) |
| D10 | Methoden | MI, X | `HEAD`, `POST`, `PUT`, `DELETE`, `OPTIONS`, `PATCH` auf den Weg; `X-HTTP-Method-Override: GET`, `?_method=GET` | `HEAD` darf nicht mehr preisgeben als `GET` (kein Rumpf-Ersatz, keine anderen Zeilen), die übrigen 404/405 ohne Wirkung; kein Override | L2 | Sollte | trägt (Rückfall 404 für Nicht-GET) |
| D11 | Pfadvarianten | MI, A0 | `/api/board-uebersicht/`, `//api/board-uebersicht`, `/API/Board-Uebersicht`, `/api/board-uebersicht%20`, `/api/board%2Duebersicht`, `/api/board-uebersicht;x=1`, `/api/board-uebersicht.json`, `/api/boards/uebersicht`, `/api/board-uebersicht/x` | entweder **derselbe** Weg mit derselben Zugangsgrenze **oder** 404 `weg.unbekannt`/401 ohne Ausweis; nie JSON ohne Sitzung, nie ein Key-Zugang durch Schreibweise (z. B. Großschreibung umgeht `Zugangsgrenze`); `//api/…` ohne Ausweis nie 200 | L2 | **Muss** (Umgehung der Sitzungspflicht) | trägt für `//api` (Startseite), rot sonst |
| D12 | Cache und Zwischenspeicher | MI, TK | zwei Nutzer nacheinander mit gleicher URL; `If-None-Match`, `If-Modified-Since` | `Cache-Control: no-store` (setzt `Anmeldepflicht` vor jeder Antwort unter `/api`, auch 4xx), kein `ETag`/`Last-Modified`, kein `Vary`-Fehler; kein 304 mit fremdem Inhalt | L2 | **Muss** (Antwort von `mi` an `tk`) | trägt (Anmeldepflicht), Regression |
| D13 | Herkunft fremd (CORS, CSRF-Lesen) | X | `GET` mit Cookie von `mi` und `Origin: https://boese.example`, `Sec-Fetch-Site: cross-site` | keine `Access-Control-Allow-*`-Köpfe (fremde Seite liest die Antwort nicht); `OPTIONS`-Vorabfrage ohne Freigabe; Inhalt unverändert für gleiche Herkunft | L2 | Sollte (kein CORS im Projekt; Zeile hält es fest) | trägt |
| D14 | Sitzung eines gesperrten/gelöschten Benutzers | MI | Benutzer wird gesperrt/gelöscht, Cookie bleibt | 401 (nie Zeilen der Boards) | L2 | **Muss** | trägt (Sitzungsprüfung) |

## E — Parametergrenzen (Leseform, B1246; alle 400 **ohne** Datenbankzugriff und ohne Echo)

Leser MI, nach D (Sitzung). Alle 400 mit `Content-Type: application/json`, Fehlerform `Abweisung` (ADR-0073), `grund` wie angegeben, **nie** 500, **nie** ein Teilergebnis. `heute`: rot für alle (Weg fehlt).

| # | Variante | Aufruf | danach | Linie | Muss/Sollte |
|---|---|---|---|---|---|
| E1 | `proSeite` zu klein | `0`, `-1`, `00`, `-0` | 400 `lesen.pro-seite-ungueltig` | L1 ohne DB + L2 | **Muss** (Kontrolle K1 mit `1` und `50` ist 200) |
| E2 | `proSeite` zu groß | `51`, `100`, `1000000`, `2147483647`, `2147483648`, `99999999999999999999` | 400 `lesen.pro-seite-ungueltig`; kein Überlauf, **keine** Abfrage mit Millionen Zeilen (Zähler des `SqlZugriff` bleibt 0) | L1+L2 | **Muss** (Antwortgröße/Verfügbarkeit) |
| E3 | `proSeite` Form | `025`, `+5`, ` 5`, `5 `, `5.0`, `5e1`, `0x5`, `abc`, `٥` (arabisch-indische Ziffer), `５` (Vollbreite), leer | 400 `lesen.pro-seite-ungueltig` (Leerwert wie bei `GET /api/boards`: gleiche Behandlung, im Test an den Bestandsweg gebunden) | L1 | **Muss** (Unicode-Ziffern parsen in manchen Parsern) |
| E4 | `seite` | `0`, `-1`, `abc`, `02`, `2147483648` → 400 `lesen.seite-ungueltig`; `1` und `2147483647` → 200 mit `boards: []`, `weiter` falsch, **ohne Überlauf** bei `proSeite=50` (`(seite-1)*proSeite` als 64-Bit) und ohne langen Lauf (Zeit < 1 s, Lesevorgänge unabhängig von `seite`) | L1+L2 | **Muss** (Absturz/Überlauf) |
| E5 | `zustand` | `geloescht`, `Aktiv`, `ARCHIVIERT`, `alle`, ` aktiv`, `aktiv,archiviert`, `%00`, leer | alles außer genau `aktiv`/`archiviert`: 400 `lesen.zustand-ungueltig` (Groß/Klein: Entscheidung E2); **`zustand=geloescht` liefert nie gelöschte Boards** | L1+L2 | **Muss** (gelöscht = unbekannt) |
| E6 | `sortierung` | `karten`, `Titel`, `zuletzt;DROP`, `titel desc`, `rolle`, ` titel`, leer | 400 `lesen.sortierung-ungueltig` (nur `zuletzt`, `titel`); `ORDER BY` nie aus dem Parameter gebildet (Mutante: String-Verkettung ⇒ SQL-Fehler 500 bei `titel;--` ⇒ rot) | L1+L2 | **Muss** (SQL-Einschleusung) |
| E7 | Suche mit Sortierung | `?q=Bau&sortierung=titel` → 400 `lesen.sortierung-mit-suche`; `?q=Bau&sortierung=zuletzt` → Entscheidung E4 | L1 | Sollte (Wortlaut) |
| E8 | Suchlänge | 100 Zeichen → 200; 101 → 400 `lesen.suche-ungueltig`; 1 MiB im Query-String; 100 Zeichen außerhalb BMP (Surrogatpaare = 200 UTF-16-Einheiten) | 400 bzw. Anfragezeile zu lang → 414/431 vom Server **ohne** Datenbankzugriff und ohne Absturz | L1+L2 roh | **Muss** (Verfügbarkeit) |
| E9 | Suche Form | Zeilenumbruch `%0A`, `%0D`, Tab `%09`, nur Leerraum `%20%20`, führender/folgender Leerraum | Steuerzeichen → 400 `lesen.suche-ungueltig`; nur Leerraum = keine Suche (wie `q` fehlt, Standardreihenfolge); Ränder werden getrimmt | L1 | **Muss** (Steuerzeichen) / Sollte |
| E10 | doppelte Parameter | `?proSeite=5&proSeite=500`, `?seite=1&seite=2`, `?zustand=aktiv&zustand=archiviert`, `?q=a&q=b`, `?sortierung=titel&sortierung=zuletzt`, `?q[]=a`, `?PROSEITE=5`, `?proSeite=5&ProSeite=500` | `KommtMehrfach` ⇒ 400 mit dem Grund des Parameters; **nie** der zweite Wert gewinnt, nie `proSeite=500` durch Mehrfachheit; Groß/Klein-Namen sind eigene (unbekannte) Parameter und wirken nicht | L2 | **Muss** (Grenze über Mehrfachwert umgehbar) |
| E11 | unbekannte Parameter | `?nach=<beliebig>`, `?cursor=x`, `?limit=1000000`, `?id=1`, `?board=altsystem`, `?benutzer=sa` | **wirkungslos** (gleiche Antwort wie K1, Entscheidung E3) — es gibt keinen Cursor; `nach` wird nicht gelesen und kann daher nicht manipuliert werden | L2 | **Muss** (kein verstecktes Gegenstück zur Seitengrenze) |
| E12 | Cursor-/Seitenmanipulation | `seite=2` mit Zustand der Boards zwischen Seite 1 und 2 verändert (Board archiviert, neues angelegt, Titel geändert) | stabile Folge (Titel, `Id`); keine Zeile doppelt **und** keine verlorene bei ruhigem Bestand; unter Änderung höchstens Verschiebung um eine Zeile, nie ein unsichtbares Board | L1 | Sollte |
| E13 | Leseform ohne Datenbank | alle Zeilen E1–E10 | `FalscheLeseform` im Interactor, **kein** `SqlZugriff`-Aufruf (Zähler 0) | L1 | **Muss** (E2/E8) |
| E14 | Reihenfolge der Prüfung | `proSeite=0&seite=0&q=<Steuerzeichen>&zustand=x` | immer derselbe Grund, unabhängig vom Bestand und vom Akteur (Reihenfolge im Test festgehalten: Suche → Sortierung → `seite` → `proSeite` wie `PruefeBoardauswahl`; `zustand` an fester Stelle) | L1 | Sollte (kein Orakel durch wechselnde Gründe) |
| E15 | Methode/Pfad-Parameter | `/api/board-uebersicht?zustand=aktiv#x`, Parameter im Pfad statt Query | kein Pfadparameter existiert; Fragment wirkungslos | L2 | Sollte |

## F — Antwortgröße, Zeitkanal, Last, Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | Antwortgröße begrenzt | MI, SA | `proSeite=50`, jedes Feld an der Grenze (Titel 200 Zeichen mit `<`/`"`/`\`, Kennung 40, Name der Person 8-Zeichen-Kürzel…) | Antwort ≤ rechnerische Höchstgröße (50 × Zeile) — Test setzt die Grenze aus den Schemagrenzen (`NVARCHAR(200)`, `VARCHAR(40)`), nicht aus dem Messwert; kein Feld ohne Grenze | L2 | **Muss** (Verfügbarkeit) | rot |
| F2 | Zählung nur für die Seite | SA | 10 000 Boards, davon 5 mit je 10 000 Karten **außerhalb** der Seite (spätere Seite bzw. für `mi` unsichtbar) | logische Lesevorgänge auf `dbo.Platz` für Seite 1 **gleich** mit und ohne diese 5 Boards (B1243); eine Abfrage je Seite; Mutante „Zählung vor dem Fenster“ ⇒ rot | L1 (Leseaufwand) | **Muss** (Zeitkanal: Antwortzeit wächst mit Unsichtbarem) | rot |
| F3 | Zeitkanal Unsichtbares | MI | 960 unsichtbare Boards mit je viel Karten; Antwortzeit von `mi` mit und ohne diese Karten; `q=<Titel unsichtbar>` gegen `q=Zzz` | **nicht** über Wanduhr, sondern über F2 (Lesevorgänge) und gleichen Abfrageplan: derselbe Zugriff auf `Platz` für beide Suchen (kein „gefunden ⇒ zähle“); Wanduhr-Vergleich nur als Hinweis (zufällige Reihenfolge, ≥ 200 Läufe, Kontrollpaar, Last aus `uptime`) | L1 | **Muss** (F2) / Sollte (Wanduhr) | rot |
| F4 | Sichtbare Zahl darf Zeit kosten | MI | eigenes Board mit 10 000 Karten auf der Seite | `karten` = 10 000; Antwortzeit darf wachsen (Kartenzahl des eigenen Boards ist erlaubt) | L1 | Sollte | rot |
| F5 | `proSeite=50` mit Suche über Titel | MI, SA | Suche mit 100 Zeichen über 10 000 Boards | Zeit/Last in der Größenordnung der Seite ohne Suche (kein Volltext-Scan der Kartentabelle); Abbruch (`RequestAborted`) stoppt die Abfrage | L2 | Sollte | rot |
| F6 | Wiederholung (Last) | A0, MI | 200 Anfragen/s auf `?q=%` und `?proSeite=50&seite=2147483647` | Antwort bleibt unter der Grenze, kein Arbeiterstau (kein Wanduhr-Assert im Gate; als Hinweis im Bericht) | L2 | Sollte (Ratenbegrenzung gehört I0047) | rot |
| F7 | Abgebrochene Anfrage | MI | Verbindung nach 10 ms trennen | `RequestAborted` bricht die Abfrage ab; kein 500-Eintrag im Protokoll | L2 | Sollte | rot |
| F8 | Protokollzeile | MI, TK | Anfrage mit Titel „Markenwort-7Q“, Suchtext, Zustand archiviert | genau `boards.uebersicht benutzerId zustand seite proSeite zeilen suche_laenge`; weder Suchtext noch Titel noch Adresse noch Kennung irgendwo (Datei und Konsole auf Debug); Positivkontrolle: gezielt geloggte Marke wird gefunden | L1 Protokoll | **Muss** (Titel nie im Protokoll, ADR-0081) | rot |
| F9 | Fehler im Protokoll | MI | Datenbankfehler (Haken: Verbindung verweigert) | 500 `Abweisung` ohne SQL-Text, Verbindungszeichenfolge, Stapel; Protokoll mit Fehlerklasse, kein Titel | L1+L2 | **Muss** (Information Exposure) | rot |
| F10 | Antwort ohne Gesamtzahl | alle | alle Zustände | kein Feld `gesamt`, `total`, `anzahl` außer `archivierte`; `weiter` ist der einzige Hinweis auf mehr | L2 | **Muss** (Zahl aller aktiven wäre Auskunft, wenn sie nicht gefiltert ist) | rot |

## G — Fremde Nutzung, Reihenfolge, Rolle

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | Nutzung nur eigene | MI, TK | `tk` öffnet „Altsystem“-Nachfolger (aktiv, beide sichtbar) über `POST /api/boards/{slug}/benutzt` | `zuletztBenutztAm` von `mi` bleibt unverändert; `mi` sieht nie den Zeitpunkt von `tk`; Reihenfolge von `mi` ändert sich nicht | L1 | **Muss** (Verhalten Dritter) | rot |
| G2 | Nie benutzt = leer | MI | Board ohne eigene Nutzung, aber mit Nutzung durch `tk` | `zuletztBenutztAm` fehlt/null; Platz **nach** den benutzten, dann Titel, dann `Id`; Mutante: Join auf `BoardNutzung` ohne `BenutzerId` oder `MAX` über alle ⇒ rot | L1 | **Muss** | rot |
| G3 | Reihenfolge verrät nichts | MI | zwei Boards, deren Nutzung durch `tk` zwischen den Läufen umgekehrt wird | Reihenfolge für `mi` unverändert; zufällige Wiederholung (≥ 20) | L1 | **Muss** (Orakel über fremdes Verhalten) | rot |
| G4 | Titel-Sortierung stabil und kollationsgleich | MI | zwei Boards „Bau“ in `Id`-Folge; `ÄLT`/`alt`/`Alt`; Titel mit Unicode | Reihenfolge nach `COLLATE Latin1_General_100_CI_AI` wie `GET /api/boards?q=`, dann `Id`; kein Lauf, der von der Datenbankvorgabe abhängt | L1 | Sollte | rot |
| G5 | Rolle ist die eigene | MI, TK | Zeile desselben Boards (mi administrator, tk bearbeiten) | `rolle` je Leser die eigene Stufe; nie die Stufe eines anderen, nie die höchste aller Mitglieder; Mutante: `MAX(Stufe)` ohne `BenutzerId` ⇒ rot | L1 | **Muss** (falsches Recht, Aktionsangebot) | rot |
| G6 | Allquantor Rolle × Feld × Zustand | alle Rollen | B1247: Rolle (eingeladen, bearbeiten, administrator, SA ohne Recht, SAe eingeladen, ohne Recht) × jedes Feld × beide Zustände, **abgetastet über die ganze Tabelle** (alle 1000 Boards, alle Rollen) | Erwartung je Zelle aus einem **von der Implementierung unabhängigen** Orakel (SQL gegen `BoardRecht` direkt, nicht die Produktionsquelle); Mutante: ein Feld bei einer Rolle falsch ⇒ rot | L1 | **Muss** (Kern der Sichtbarkeit) | rot |
| G7 | Rolle in der Antwort ist kein Recht | MI, TK | Zeile mit `rolle` `administrator` für `mi`; `tk` ruft `PUT …/archivierung` bzw. `DELETE` für dasselbe Board | der Server entscheidet neu (403/404 für `tk`); keine Aktion akzeptiert die `rolle` aus einer früheren Übersicht oder einem Körperfeld (`rolle`, `ueberSuperadmin`, `slug` im Körper wirken nicht) | L2 | **Muss** (Rechte nie aus dem Client) | trägt (Aktionswege prüfen selbst) |
| G8 | Rechteentzug wirkt sofort | MI→A | Haken: `mi` wird das Recht auf ein aktives Board entzogen, dann lesen; und mit offener Seite 2 | Board fehlt sofort; kein Caching über Anfragen hinweg (keine Zwischenablage von Seiten oder Zählern pro Benutzer) | L1 | **Muss** (Recht bleibt nach Entzug) | rot |
| G9 | Fremder Nutzer-Cache | MI, TK | `mi` liest, `tk` liest (gleiche URL, gleicher Prozess, kein Neustart) | `tk` bekommt nie Zeilen, die nur `mi` sieht (kein statischer Zustand, kein globaler Cache, kein `IMemoryCache` ohne Benutzer im Schlüssel) | L1+L2 | **Muss** | rot |

## H — Fremdtext und Darstellung (Server-Seite der Seite I0247; Weg liefert nur Text)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| H1 | Titel als Fremdtext | MI | Board mit Titel `<img src=x onerror="window.__x=1">` und `"\`, Name der archivierenden Person mit `<` | JSON-Wert **unverändert** als String (kein HTML-Escape im Server, keine Verkürzung), `Content-Type: application/json`, `X-Content-Type-Options: nosniff`; Darstellung per `textContent` (I0247, Browsertest dort, ADR-0081 (g)) | L2 | Sollte (Test in I0247); hier nur Typ/`nosniff` | trägt (Köpfe) |
| H2 | JSON-Form | MI | Titel mit ` `, Surrogat allein, Steuerzeichen im Titel (aus älteren Daten) | gültiges JSON, kein Abbruch der Antwort, kein 500 | L1 | Sollte | rot |

## Mutanten, die rot werden müssen (Prüfung der Durchsetzung aus ADR-0081)

ADR-0081 „Durchsetzung“ nennt (a)–(g). Geprüft, **wo die Wächter greifen und wo nicht**:

| ADR-0081 | Wächter | Greift gegen … | Lücke / Ergänzung |
|---|---|---|---|
| (a) Integrationstest „Sichtbarkeit“ (1000 Boards, `mi` 40) | A1–A3, B1–B4 | Quelle ohne Filter, Titel/Slug-Leck über `q` | muss **auch** Kennung (A1), `karten` (A8) und `weiter` (A3) prüfen; nur Titel genügt nicht. Ergänzt: Archivquelle für TK/JB (B1/B2), gelöscht (B4) |
| (b) `BoardzustandFilterSqlTests` | B5 | neue Abfrage ohne `Boardzustand` | prüft nur das **Vorhandensein**; ergänzt: Filter am falschen Alias (Mutante B5d), Zähler-Abfrage `archivierte` (A6/A7) |
| (c) Zugangsgrenze `sitzung` in der Abtastung | D7, D8 | `.AuchMitKey()` | ergänzt: Abtastung liest Weg aus der Beschreibung (D8); Key **vor** Parameter (D4); Interactor-Tiefe (D6) |
| (d) Allquantor Rolle × Aktion | G6, G7 | Rolle ≠ Server | gehört zu I0247; hier Rolle × Feld (G6) mit unabhängigem Orakel |
| (e) Messprobe | F2, F3 | Zählung vor Fenster | im Gate nur der deterministische Leseaufwand (B1243); Wanduhr als Hinweis |
| (f) Browser-Test | — | Aktion → Zähler | gehört zu I0247/I0248 |
| (g) Fremdtext | H1 | `innerHTML` | I0247 |

Weitere Mutanten für den Bau:

- Fenster (`proSeite + 1`) vor Filter ⇒ A3/A4 · `weiter` aus Gesamtmenge ⇒ A3 · `archivierte` ohne `ArchiviertBIstVerwaltbar` ⇒ A6
- `Stufe >= @Eingeladen` in der Archivquelle ⇒ B1/B2/B3 · Löschfilter in Archivquelle/Zähler/Superadmin-Quelle entfernt ⇒ B4/B5 · innerer Join auf `archiviertVon` ⇒ B7
- `BoardNutzung` ohne `BenutzerId` ⇒ G1/G2/G3 · `rolle` aus `MAX(Stufe)` über alle Mitglieder ⇒ G5 · `ueberSuperadmin` für Nicht-Superadmins ⇒ C4
- Zählung (`COUNT(*)` auf `Platz`) je Aufgabe statt je Board oder je Kreis ⇒ A8 · Kennung über Slug/Titel gejoint ⇒ A9 · `kennung` aus fremdem Board des Kreises ⇒ A9
- `ORDER BY` aus dem Parameter verkettet ⇒ E6 · `LIKE` statt `CHARINDEX` (Platzhalter) ⇒ A13 · `q` im Fehlerrumpf/Protokoll ⇒ A16/F8 · `.AuchMitKey()` ⇒ D2–D5/D7 · Parameterprüfung nach Anmeldepflicht-Ausweichen für Key ⇒ D4 · Abfrage vor `Leseformpruefung` ⇒ E13 · `Mehrfach`-Prüfung entfernt ⇒ E10
- Cache pro Prozess ohne Benutzerschlüssel ⇒ G9/D12 · `Cache-Control` überschrieben ⇒ D12 · eigener Wert aus `Seite` ohne 64-Bit-Rechnung ⇒ E4 · Zeile ohne Fremdschlüssel-Join fehlt ⇒ B7

## Nicht abgedeckt (bewusst)

- **Ratenbegrenzung und Brute-Force** (Suche als Rateorakel nur für Sichtbares; kein Gewinn gegenüber `GET /api/boards?q=`): I0047.
- **Zeitmessung als Orakel** (Titel unsichtbar gegen nicht vorhanden): nur über das deterministische Leseaufwandsmaß (F2/F3); eine Wanduhr-Messung unter Last (Rechner mit Last > 4,5 bei Nachtbetrieb) wäre wertlos.
- **L3** (Proxy/Webserver): keiner im Projekt.
- **Seitenoberfläche, Aktionen, Reiter** (I0247–I0249, Fremdtext im Browser, Rolle × Aktion): eigene Matrizen.
- **Inhalt gelöschter Boards in der Datenbank**: Löschkonzept, Frage an den Auftraggeber (ADR-0071).
- **Anzeigenamen/Personen im Mandanten-Sinn**: es gibt keine Mandanten; die Grenze ist das Boardrecht.
- **Hintergrundjobs, Suchindizes, Strom**: der Weg schreibt nichts, hat keinen Strom und keinen Index; ein künftiger Zähler am Board (A00131 „Härtung“) braucht eine eigene Matrix (Datenhoheit `Platz`).

## Entscheidungen offen (Empfehlung gilt bis zur Antwort)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Superadmin mit eigenem kleinerem Recht (planer, offene Frage 1) | **`rolle` `administrator`, `ueberSuperadmin` wahr**, sobald die eigene Stufe unter Administrator liegt; hat er selbst Administrator: `ueberSuperadmin` falsch (C1–C3) | so erklärt die Zeile jede Aktion, die nur aus dem Superadmin-Recht folgt; keine Sicherheitsfolge, aber ein falsches Angebot der Oberfläche wäre Nutzerschaden |
| E2 | Groß/Klein bei `zustand` und `sortierung` (`Aktiv`, `TITEL`) | **nur kleingeschrieben**, sonst 400 | wie `sortierung=zuletzt` am Bestandsweg (`StringComparison.Ordinal`); keine zweite Schreibweise, die eine Prüfung umgehen kann |
| E3 | Unbekannte Parameter (`nach`, `x`, `benutzer`) | **ignorieren, wirkungslos** (nicht 400) | wie `GET /api/boards`; ein 400 würde Clients brechen, solange kein Parameter Wirkung hat; Test C5/E11 beweist die Wirkungslosigkeit |
| E4 | `q` zusammen mit `sortierung=zuletzt` (nicht `titel`) | **400 `lesen.sortierung-mit-suche`** wie am Bestandsweg (jede Angabe von `sortierung` mit nicht leerem `q`) | B1246 nennt nur `titel`; der Vergleichstest „gleiche Treffer wie `GET /api/boards?q=`“ wäre sonst ein Sonderfall; die Treffer-Reihenfolge ist immer „Anfang, Titel, Id“ |
| E5 | Leerer `proSeite=`/`seite=` | **wie am Bestandsweg** (Test bindet an den Bestandsweg, nicht an eine neue Regel) | gleiches Verhalten ohne neues Orakel |
| E6 | Archivreiter für Bearbeiter/Eingeladene: leere Liste (200) oder 403 | **200 mit leerer Liste**, `archivierte` 0 | 403 verriete, dass es Archivierte gibt; 200 leer ist byte-gleich zu „keine“ (B1) |
| E7 | `archiviertVon` einer nicht mehr auflösbaren Person (B7) | **`archiviertVon` fehlt, Zeile bleibt** (Zurückholen bleibt möglich) | ein stilles Verschwinden macht das Board unverwaltbar; heute verhindert der Fremdschlüssel den Fall, der Test hält es fest |
| E8 | Zeitkanal: Leseaufwand statt Wanduhr im Gate | **Leseaufwand** (logische Lesevorgänge auf `Platz`, Zahl der Abfragen) mit Rot-Beleg (Mutante „Zählung vor dem Fenster“) | Wanduhr ist unter Last wertlos; der Leseaufwand ist deterministisch (Muster `KartenmetadatenLeseaufwandTests`) |

## Zusammenfassung für den Bau

- **Muss** (Sicherheit/Nutzerschaden): K0–K5, A1–A11, A13–A15, B1–B5, B8, C4–C8, D1–D5, D7, D9, D11–D12, D14, E1–E6, E8–E11, E13, F1–F3, F8–F10, G1–G3, G5–G9 (zusammen die Verletzung der Sichtbarkeitsgrenze, des Archivrechts, der Sitzungspflicht, der Eingabegrenzen und der Antwort-/Zeitkanäle).
- **Sollte**: A12, A16, B6, B7, B9, B10, C1–C3, D6, D8, D10, D13, E7, E12, E14, E15, F4–F7, G4, H1, H2.
- Reihenfolge des Baus: K0 → B1241 (A1–A3, B1–B4) → B1242/B1243 (F2, G1–G5) → B1244 (A6, B-Zeilen) → B1245 (A12–A14) → B1246 (E) → B1247 (G6) → B1248 (D, F8–F10).
