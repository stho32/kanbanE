# ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board je Benutzer, Adresse `#/board/<slug>`

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (WBS I0050 Board ansehen; Vision Leitplanken 1, 3, 7, 12; Auftrag Abschnitt Board; Vorgänger F20)
**Erprobt durch**: Probe gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbank `kanbanE_Test_arch50_<guid>` (gelöscht), Programm unter `gemeinsam/scratchpad/arch-50/probe/` der Factory-Ablage; Ergebnisse im Abschnitt „Erprobt“
**Ergänzt durch ADR-0031**: die Konsequenz „Isolationsstufe der Datenbank unverändert“ gilt nicht mehr — die Datenbank liest mit `READ_COMMITTED_SNAPSHOT`; die Entscheidung selbst gilt unverändert

## Kontext

I0050 ist die erste Sicht auf ein Board und der Weg, auf dem jede spätere Karten-Interaction (I0094, Bewegen, Filter, Berichte der Sicht) ihre Daten bekommt. Belege:

- „Das zuletzt benutzte Board wird je Benutzer gemerkt“ (Auftrag, Board → Grundlagen); Anzeige-Vorlieben liegen je Benutzer in der Datenbank „wie das zuletzt benutzte Board“ (F20, Antwort des Betreibers 2026-11-28); der Umschalter zeigt „die zuletzt benutzten“ Boards (I0051).
- Jede Anmeldung bekommt eine neue Sitzung ([ADR-0012](0012-anmelden-und-abmelden.md)): „wenn er sich neu anmeldet“ (I0050) kann also nicht an der Sitzung hängen.
- Abnahme I0050: Spalten in Reihenfolge, je Spalte die Karten in Board-Reihenfolge, die Zahl der Karten im Kopf. Mengengerüst: eine Abschlussspalte mit 10 000 Karten, Board in unter 1 s bedienbar, API p95 < 300 ms (Leitplanke 12); Listen kommen seitenweise (Auftrag, API).
- Karten gibt es erst mit I0094; I0050 zeigt leere Spalten, soll aber ohne Umbau Karten bekommen (Auftrag der Karte).
- Adresse: WBS B0089 und [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) Punkt 8 nennen `#/board/<slug>`, I0099 `#/board/<slug>/aufgabe/<guid>`; R00005 und seine User Story US-2 sowie der Browser-Test zu I0014 benutzen `#/boards/entwicklung` als Beispieladresse.
- Nicht sichtbares Board: 404, sichtbar aber zu geringe Stufe: 403 (PO-Entscheidung #49, `AI-Team/po-entscheidungen.md`).

Qualitätsszenarien, die den Schnitt treiben:

1. **Antwortzeit** — Board mit einer Spalte von 10 000 Karten: der erste Aufruf liefert Kopf und die ersten Karten, p95 < 300 ms; jede Folgeseite ebenso, auch tief in der Spalte.
2. **Sichtbarkeit** — ein Benutzer ohne Recht erhält für ein vorhandenes und ein nicht vorhandenes Board dieselbe Antwort (404, gleicher Rumpf).
3. **Wiederaufnahme** — `mi` arbeitet zuletzt auf „Entwicklung“, meldet sich ab, in einem anderen Browser neu an: `#/` öffnet „Entwicklung“.
4. **Wachstum ohne Umbau** — I0094 fügt Kartenfelder hinzu; kein Feld, kein Weg und keine Tabelle der Lese-API wird dafür geändert, nur ergänzt.

## Optionen

### Entscheidung 1: Wo wird das zuletzt benutzte Board gemerkt?

**A: Tabelle `BoardNutzung (BenutzerId, BoardId, ZuletztAm)`, eine Zeile je Benutzer und Board.** Vorteile: gilt in jedem Browser und nach jeder Anmeldung; liefert zugleich die Reihenfolge „zuletzt benutzte“ für I0051; eine verlorene Sichtbarkeit (Recht entzogen, archiviert) fällt in der Abfrage von selbst heraus, das nächstjüngere sichtbare Board tritt an. Nachteil: eine Tabelle und ein Schreibweg mehr.
**B: Spalte `Benutzer.ZuletztBoardId`.** Vorteil: keine neue Tabelle. Nachteil: nur ein Board — I0051 braucht mehrere; bei entzogenem Recht gibt es keinen Ersatz; `Benutzer` müsste Boards kennen (Datenhoheit verletzt).
**C: Browser-Speicher (`localStorage`).** Vorteil: kein Server-Weg. Nachteil: gilt nur im selben Browser, geht mit gelöschtem Speicher verloren, ist für Agenten unsichtbar, und widerspricht F20 (Betreiber: je Benutzer in der Datenbank).
**D: In der Sitzung.** Vorteil: schon vorhanden. Nachteil: jede Anmeldung beginnt eine neue Sitzung (ADR-0012) — das Szenario „neu anmelden“ ist damit nicht erfüllbar.

### Entscheidung 2: Form der Lese-API für Spalten und Karten

**A: Kopf mit Zahl und erster Seite je Spalte in einer Antwort, weitere Seiten über einen Spalten-Weg mit Schlüssel-Cursor (Keyset).** Vorteile: ein Aufruf öffnet das Board; die Last hängt nicht von der Spaltengröße ab; ein Cursor bleibt gültig, wenn Karten wandern.
**B: Nur Kopf und Zahlen; die Karten jeder Spalte in eigenen Aufrufen.** Vorteil: jede Spalte lädt unabhängig. Nachteil: n + 1 Aufrufe und sichtbares Nachspringen beim Öffnen.
**C: Alles in einer Antwort (wie kanbanD).** Vorteil: am einfachsten. Nachteil: 10 000 Karten sind rund 1,9 MB allein für Titel und Klasse (Probe, Schätzung), die Karte trägt später mehr — verletzt „unter 1 s“ auf einem LAN-Tablet.
**D: Seitenzahl und `OFFSET`.** Vorteil: vertraut. Nachteil: tiefe Seiten werden langsam (Probe), und eine Karte, die zwischen zwei Aufrufen die Seite wechselt, erscheint doppelt oder fehlt.

### Entscheidung 3: Zahl der Karten im Kopf

**A: Bei jedem Lesen zählen** (`COUNT` über den Index der Spalte). **B: Zählerspalte in `Spalte`**, mit jeder Bewegung fortgeschrieben. **C: Zwischenspeicher im Prozess.** B und C erzeugen einen zweiten Stand neben den Plätzen (Drift nach Fehlern, Archivieren, Löschen, Mehrfachbewegung bis 5000) und verlangen, dass jeder Schreibweg der Karten ihn pflegt.

### Entscheidung 4: Adresse der Boardsicht

**A: `#/board/<slug>`** (und darunter `…/aufgabe/<guid>`). **B: `#/boards/<slug>`.** **C: beide, eine als Alias.** A ist die Form von WBS, ADR-0013, A00006 und kanbanD; B nur die Beispieladresse in R00005. C verdoppelt jede Route und jeden Test ohne Nutzer, die alte Links hätten (Neubau, noch nichts ausgeliefert).

### Entscheidung 5: Wie wird „benutzt“ gemerkt?

**A: Ausdrücklicher Aufruf `POST /api/boards/{slug}/benutzt` der Oberfläche (204, ohne Körper).** **B: Nebenwirkung im `GET /api/boards/{slug}`.** B schreibt bei jedem Lesen, auch bei Agenten mit dem Key des Benutzers, Zwischenspeichern und Vorabrufen; ein GET mit Wirkung bricht die Erwartung an den Weg. **C: `PUT` mit Körper.** Nur Slug im Körper statt im Pfad — ein Körper, der gelesen und begrenzt werden müsste, für nichts.

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A, 5 A.**

1. **Zuletzt benutzt.** `dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm DATETIMEOFFSET)`, Schlüssel `(BenutzerId, BoardId)`, Index `(BenutzerId, ZuletztAm DESC) INCLUDE (BoardId)`. Besitzer ist das Topic `Boards` (Unterordner `Boards/Nutzung/`). Gemerkt wird mit einem Upsert unter `UPDLOCK, SERIALIZABLE` in einer Transaktion (eine Zeile je Benutzer und Board, nie zwei). Es ist **Bedienzustand, kein Fachereignis**: kein Eintrag in `BoardEreignis`, kein Strom-Ereignis; die Ausnahme von „jede schreibende Aktion hinterlässt ein Ereignis“ (ADR-0014) gilt ausdrücklich nur für Bedienzustand je Benutzer (auch die Vorlieben aus F20). Aufgerufen wird sie von der Oberfläche, wenn ein Board erfolgreich angezeigt wurde (auch beim Neuladen einer Adresse); schlägt der Aufruf fehl, bleibt die Ansicht stehen, die Zeile steht im Protokoll.
2. **Start.** `GET /api/boards?sortierung=zuletzt&proSeite=1` liefert das zuletzt benutzte **sichtbare** Board (Sichtbarkeit nach [A00015](../Architektur/A00015-rechte.md)); leer heißt „Kein Board“ (Umschalter aus I0049). Das ist dieselbe Sammlung, die I0051 um `q` und Seiten erweitert; I0050 baut nur `sortierung` (`zuletzt`), `proSeite` (1–100, Vorgabe 40) und `seite` (ab 1). Antwort `{boards: [{slug, titel}], weiter: <bool>}`; Felder kommen nur dazu.
3. **Board lesen.** `GET /api/boards/{slug}?kartenProSpalte=50` → 200:
   `{slug, titel, recht, spalten: [{id, name, abschluss, anzahl, karten: [...], weiter}]}`. Spalten in Reihenfolge ohne entfernte; `abschluss` ist wahr für die abgeleitete Abschlussspalte (ADR-0013); `anzahl` ist die Zahl **aller** Karten der Spalte, unabhängig von der Seite; `karten` sind die ersten `kartenProSpalte` (0–200, Vorgabe 50; 0 = nur Kopf) in Board-Reihenfolge; `weiter` ist ein undurchsichtiger Cursor-Text oder `null`. Heute ist `karten` immer leer und `anzahl` 0.
4. **Weitere Seiten.** `GET /api/boards/{slug}/spalten/{id}/karten?nach=<cursor>&limit=50` → `{anzahl, karten, weiter}` (`limit` 1–200). Der Cursor kodiert den Reihenfolgeschlüssel der letzten gelieferten Karte (Keyset, `Position > nach`); er bleibt gültig, wenn die Karte inzwischen weggezogen ist. Ein nicht lesbarer Cursor oder ein Wert außerhalb der Spanne ist 400 mit `{fehler}`; eine Spalte, die nicht zum Board gehört oder entfernt ist, 404. Dieser Weg dient auch dem Nachladen nach einem Ereignis.
5. **Board-Reihenfolge** heißt: `Position` aufsteigend innerhalb einer Spalte; `Position` ist je `(Board, Spalte)` eindeutig (Schlüssel des Index), ein `BIGINT` mit Lücken. **Die API gibt `Position` nie heraus** — die Reihenfolge ist die Reihenfolge im Feld `karten`, die Fortsetzung der Cursor. Grund: `BIGINT` verträgt JavaScript nicht über 2^53 (Regel in zwei Sprachen); der Cursor ist Text. Wie Positionen beim Einfügen vergeben und bei Platzmangel neu geordnet werden, entscheiden die Bewegen-Slices; eindeutig und aufsteigend lesbar bleibt Bedingung.
6. **Platz.** `dbo.Platz (BoardId, SpalteId, Position BIGINT, AufgabeId UNIQUEIDENTIFIER)`, geclusterter Schlüssel `(BoardId, SpalteId, Position)`, `UNIQUE (BoardId, AufgabeId)`; Besitzer und alleiniger Schreiber ist `Boards` („ein Board besitzt je Spalte die Aufgaben in Reihenfolge“, Auftrag); die Aufgaben-Interactions rufen `Boards.Platzieren(tx, …)` wie `Nummernkreise.Naechste(tx, …)`. Die Tabelle entsteht mit I0050 (Migration), **ohne Fremdschlüssel auf `Aufgabe`** — den ergänzt die Migration von I0094. Karten, die I0050 nur in Tests einfügt, tragen nur `{aufgabe: <guid>}`; I0094 ergänzt Titel, Klasse, Signal usw. als weitere Felder derselben Elemente und liest sie per Join auf `Aufgabe` im Lese-Repository von `Boards` (nur lesender Zugriff auf eine fremde Tabelle, geschrieben wird sie dort nie).
7. **Zahl im Kopf** wird beim Lesen gezählt (3 A). Eine Zählerspalte ist erst dann zu erwägen, wenn das Zählen am Messbestand p95 > 50 ms braucht.
8. **Rechte.** Lesen verlangt mindestens „eingeladen“; 401 vor 404. Ein Board ohne Recht des Benutzers und ein nicht vorhandenes Board (auch ein Slug, der der Prüfregel `^[a-z0-9-]{1,40}$` nicht genügt) liefern **dieselbe** Antwort `404 {fehler: "board.nicht-gefunden"}`; der Superadmin sieht alle. 403 gibt es hier nicht, weil es unterhalb von „eingeladen“ keine Stufe gibt. Der Sichtbarkeitshelfer von `Rechte` ist der einzige Filter auch für die Sammlung; `benutzt` prüft dasselbe (nicht sichtbar → 404, nichts wird geschrieben).
9. **Merken.** `POST /api/boards/{slug}/benutzt` → 204, kein Körper. Wirkung nur für den angemeldeten Benutzer der **Sitzung**; sobald es Keys gibt (I0028), antwortet der Weg auf einen Key mit 403 (ein Agent verstellt nicht das Gedächtnis seines Benutzers) — Prüfpunkt in I0028.
10. **Adresse.** Die Oberfläche kennt `#/` (Start: zuletzt benutztes Board oder „Kein Board“), `#/board/<slug>`, später `#/board/<slug>/aufgabe/<guid>` und `#/aufgaben/aufgabe/<guid>` (I0099). `#/boards/<slug>` ist **keine** Route. Eine unbekannte Adresse bleibt in der Adresszeile stehen und zeigt eine Meldung „Seite nicht gefunden“ in der Seite, ohne umzuschreiben — so gilt die Rückkehr zur zuletzt geöffneten Adresse aus I0014 unabhängig vom Inhalt der Adresse. R00005 und US-2 nennen `#/boards/entwicklung` als **Beispiel einer beliebigen Adresse**; beide Dokumente bleiben (nach Erstellung nie geändert), die Konstante im Browser-Test zu I0014 wird beim nächsten Berühren auf `#/board/entwicklung` gestellt.
11. **Körpergrenze** (Gelerntes „Body-Grenze vor dem Bau“): kein neuer Weg liest einen Anfragekörper. `GET` hat keinen; `POST …/benutzt` setzt `MaxRequestBodySize = 0` vor jedem Lesen. Erwartung: ein Körper mit `Content-Length` > 0 wird mit 413 `anfrage.zu-gross` abgewiesen, ein chunked-Körper ebenso oder bleibt ungelesen; in keinem Fall wird er gepuffert. Grenzprobe fürs Gate: `Content-Length: 1` und ein chunked-Körper von 1 MiB gegen `…/benutzt`, beide mit der erwarteten Antwort, der Prozessspeicher wächst nicht um die Körpergröße. Kein pauschales Limit für andere Wege.
12. **Live (nur Richtung, gebaut mit I0070/I0071, [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md)).** Die Sicht verbindet **zuerst** den Strom und lädt dann das Board. Ein Ereignis zu einer Spalte löst das Nachladen von Kopf und erster Seite dieser Spalte über den Weg aus Punkt 4 aus (eine idempotente Neulese, kein Einsetzen des Ereignisinhalts); damit braucht es keinen „Stand“ im Lesen. Ein Stand wäre unzuverlässig: die Werte von `SEQUENCE dbo.EreignisNr` folgen der Vergabe, nicht dem Commit. Die Spalte `anzahl` ist damit nach jedem Ereignis wieder die gezählte. Das Merken (Punkt 1) erzeugt kein Ereignis; ein zweites offenes Fenster desselben Benutzers sieht die neue Reihenfolge der „zuletzt benutzten“ beim Öffnen des Umschalters.
13. **Oberfläche.** Mengengerüst-Richtung: die Sicht zeichnet nur geladene Karten, lädt die nächste Seite beim Heranscrollen und hält DOM-Karten je Spalte unter einer festen Obergrenze (Entladen weit entfernter Seiten); die Zahl im Kopf ist unabhängig davon.

Bewusst in Kauf genommen:
- **Kopf und Seiten sind getrennte Lesevorgänge** (Isolationsstufe der Datenbank unverändert, ADR-0002): in einem Wimpernschlag kann `anzahl` eine Karte mehr oder weniger zählen, als `karten` zeigt. Das Nachladen nach dem Ereignis stellt den Stand her; ein Konsistenzstempel wäre teurer als die Abweichung.
- **`Platz` ohne Schreibweg bis I0094** — eine Tabelle, die nur Tests füllen, ist Vorwegnahme. Sie kostet eine Migration, bringt aber den Index und die Abfragen unter eine echte Prüfung vor der ersten Karte; ist die Gestalt falsch (z. B. `UNIQUE (BoardId, AufgabeId)`), ändert I0094 sie in einer Migration, bevor Daten existieren.
- **Zwei Anfragen beim Start** (Sammlung, dann Board). Gemessen sind beide im einstelligen Millisekundenbereich; ein Endpunkt, der beides tut, würde den Slug der Sammlung vorwegnehmen.
- **Der Cursor ist nicht signiert.** Er enthält nur den Reihenfolgeschlüssel; wer ihn fälscht, sieht nur, was er ohnehin sehen darf (Sichtbarkeit wird je Aufruf geprüft).

## Erprobt

Probe gegen die lokale SQL-Server-Instanz (Kollation aus ADR-0002), Wegwerf-Datenbank, danach gelöscht. Bestand: 1000 Boards, 3000 Spalten, 99 910 Plätze, 100 000 Aufgaben, 1565 Rechtezeilen; Board 1 mit 10 000 Karten in der Abschlussspalte; Rechnerlast 3 bis 4. Je Abfrage 40 Läufe nach einem Vorlauf, Verbindung geöffnet je Lauf (Pool). Rohausgabe: `gemeinsam/scratchpad/arch-50/probe-ausgabe.txt`.

| Abfrage | Zeilen | p50 | p95 |
|---|---|---|---|
| Q1 Spalten mit `COUNT` je Spalte (10 000 in einer) | 3 | 8,4 ms | 10,7 ms |
| Q2 erste Seite je Spalte (`CROSS APPLY TOP`) mit Join auf `Aufgabe` | 51 | 2,4 ms | 7,8 ms |
| Q3 Folgeseite per Keyset, tief in der Spalte (nach Karte 9 900) | 51 | 1,0 ms | 4,4 ms |
| Q4 dieselbe Seite per `OFFSET 9900` (Gegenprobe) | 51 | 46,5 ms | 91,7 ms |
| Q5 ganze Spalte, 10 000 Karten (Gegenprobe) | 10 000 | 56,6 ms | 68,0 ms |
| Q6 zuletzt benutztes sichtbares Board, 1000 Boards, rund 80 sichtbar | 1 | 0,3 ms | 4,2 ms |

- Keyset hält die Folgeseite bei 1 ms, `OFFSET` ist 45 mal langsamer und wächst mit der Tiefe; Zählen kostet am Messbestand rund 8 ms.
- Q5 ist in der Datenbank schnell; das Hindernis ist die Nutzlast (rund 1,9 MB für Titel, Klasse, Kennung — geschätzt, nicht gemessen) und das Zeichnen von 10 000 Karten, nicht die Abfrage. Das ist der Grund für Seiten.
- Q7 Wettlauf beim Merken: 20 parallele Erstbenutzungen derselben Zeile, einmal als ungesichertes `UPDATE`-dann-`INSERT`, einmal mit `UPDLOCK, SERIALIZABLE`: beide ohne Fehler (20 ok, 0 Doppelschlüssel). Das ungesicherte Verfahren hat die Lücke in diesem Lauf **nicht** gezeigt, ist aber dieselbe Prüfen-dann-Handeln-Form und bleibt nicht gewählt; gewählt ist das gesicherte.
- **Grenze der Probe:** ein Lauf auf der Entwicklungsinstanz; nur Datenbankzeiten, keine HTTP-, JSON- und Oberflächenzeit. Die Abnahme der Antwortzeit ist ein Test am erzeugten Bestand mit Zähler (Zeilen je Abfrage ≤ `limit` + 1), die Wanduhr dient der Beobachtung.

## Konsequenzen

**Positiv:**
- Das Board öffnet mit zwei kleinen Anfragen, die Last hängt nicht an der Spaltengröße.
- Karten kommen mit I0094 ohne Änderung an Weg, Cursor, Tabelle und Index; die Elemente wachsen nur um Felder.
- „Zuletzt benutzt“ liefert nebenbei die Liste für den Umschalter (I0051) und überlebt Anmeldung, Browserwechsel und entzogene Rechte.

**Negativ / Inkauf zu nehmen:** siehe oben (getrennte Lesevorgänge, Platz ohne Schreiber, zwei Anfragen, unsignierter Cursor).

**Durchsetzung (Makro):**
- Integrationstest gegen SQL Server mit 10 000 Plätzen in einer Spalte (von Hand eingefügt): `anzahl` = 10 000, die erste Seite hat 50 Karten in `Position`-Reihenfolge und einen Cursor, die Folge über alle Cursor liefert alle 10 000 genau einmal; eine Karte, die zwischen zwei Seiten aus der Spalte verschwindet, erzeugt weder Doppel noch Abbruch. Zähler: Zeilen, die die Datenbank je Seitenaufruf liefert, ≤ `limit` + 1, nie die Spaltengröße.
- Grenzproben nach Spanne: `kartenProSpalte` 0, 200, 201 und −1; `limit` 0, 1, 200, 201; `proSeite` 0, 1, 100, 101; Cursor leer, nicht lesbar, aus einer anderen Spalte.
- Sichtbarkeit: Benutzer ohne Recht → 404 mit gleichem Rumpf wie bei nicht vorhandenem Slug (Vergleich beider Antworten Byte für Byte); Superadmin sieht; Test je neuer Route auf den Sichtbarkeitshelfer (ADR-0007); Zeile in `BoardNutzung` entsteht für ein nicht sichtbares Board nicht.
- Wiederaufnahme: Anmelden, Board A benutzen, abmelden, neu anmelden → die Sammlung nennt A; Recht an A entziehen → nennt das nächstjüngere sichtbare Board, bei keinem leer.
- Merken: 20 parallele Aufrufe → eine Zeile, 20 × 204 (Zählung der Zeilen).
- Browser (Hot Path: Anmelden → Board öffnet): `#/` führt zu `#/board/entwicklung`; Neuladen an `#/board/entwicklung` zeigt dasselbe; `#/board/gibtsnicht` zeigt „Board nicht gefunden“ ohne Umschreiben; eine unbekannte Adresse bleibt stehen. Der Rest über Integrationstests gegen die Integration.
- Architekturtest R4 ([A00008](../Architektur/A00008-einheitstests.md)): schreibende Anweisungen (`INSERT`, `UPDATE`, `DELETE`, `MERGE`) nur auf Tabellen des eigenen Topics; lesende Joins auf `Aufgabe` im Lese-Repository von `Boards` sind erlaubt und müssen den Test nicht verletzen.
- Körpergrenze: Probe aus Punkt 11.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| eine Abschlussspalte mit vielen tausend Karten die Oberfläche langsam macht, obwohl die API schnell ist | DOM-Karten je Spalte, Zeit bis bedienbar im Browser-Test mit 10 000 | Seiten, feste DOM-Obergrenze, Entladen weit entfernter Seiten (Punkt 13); Test am Messbestand |
| `anzahl` und `karten` auseinanderlaufen und der Kopf „7“ zeigt, aber 8 Karten stehen | Test „Zahl = Karten nach Bewegen“ rot | Nachladen von Kopf und erster Seite nach jedem Ereignis (Punkt 12); Zählung bei jedem Lesen, kein zweiter Stand |
| die Sichtbarkeit beim Merken oder in der Sammlung vergessen wird und ein fremdes Board als „zuletzt“ erscheint | Test je Route auf den Helfer rot | `benutzt` und Sammlung gehen durch denselben Helfer wie das Lesen; Sammlung filtert in der Abfrage, nicht danach |
| `Platz` für Mehrfachbewegung, Archivieren oder Duplizieren die falsche Gestalt hat | I0094 oder I0084 braucht eine Spalte oder Schlüsseländerung | die Tabelle trägt noch keine Daten bis I0094; Änderung per Migration ohne Datenumzug |
| die Reihenfolgeschlüssel eines Boards bei vielen Einfügungen oben keine Lücke mehr haben und Neuordnen 10 000 Zeilen schreibt | Dauer von „Karte nach oben“ in der Abschlussspalte | Entscheidung der Bewegen-Slices (Punkt 5); die Lese-API hängt nicht an der Vergabe |
| Agenten das „zuletzt benutzt“ ihres Benutzers verstellen | Zeile in `BoardNutzung` mit Key-Zugriff | 403 für Keys beim Weg `benutzt` (Punkt 9), Prüfpunkt in I0028 |

## Offene Fragen (mit Empfehlung)

- **Muss I0050 `Platz` schon bauen?** Sonst bleibt „je Spalte die Karten in Board-Reihenfolge“ bis I0094 unprüfbar. Empfehlung: ja, mit Tests, die Plätze von Hand einfügen; wollen Planer oder Director I0050 schlank halten, wandern Tabelle, Weg aus Punkt 4 und die zwei Kartenkriterien nach I0094 und `anzahl` ist bis dahin 0 (dann bleibt die Form der Antwort gleich).
- **Wie viele Karten je Spalte beim Öffnen?** Empfehlung 50; ein Wert für die Handy-Sicht (I0073) und für die Spalten-Obergrenze im DOM ergibt sich aus dem ersten Messen im Browser.
- **Darf ein Zeitstempel „zuletzt benutzt“ im Umschalter sichtbar sein?** Nicht nötig; Empfehlung nein, nur die Reihenfolge (I0051).

## Quellen / Bezuege

- Vision Leitplanken 1, 3, 7, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Board → Grundlagen, Spaltenkopf, API: seitenweise); Vorgänger F20 (`Dokumentation/Vorgaenger/kanband/offene-fragen.md`); WBS I0049, I0050, I0051, I0070, I0071, I0094, I0099, B0089; PO-Entscheidung #49 (404/403) in `AI-Team/po-entscheidungen.md`; `AI-Team/architekt.md` (Body-Grenze vor dem Bau)
- Verwandt: [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md); Modell [A00024](../Architektur/A00024-boards.md), [A00028](../Architektur/A00028-board-ansehen.md), [A00029](../Architektur/A00029-boardnutzung.md), [A00030](../Architektur/A00030-board-sicht-der-oberflaeche.md), [A00015](../Architektur/A00015-rechte.md), [A00003](../Architektur/A00003-host-und-api.md), [A00006](../Architektur/A00006-eingebettete-oberflaeche.md)
