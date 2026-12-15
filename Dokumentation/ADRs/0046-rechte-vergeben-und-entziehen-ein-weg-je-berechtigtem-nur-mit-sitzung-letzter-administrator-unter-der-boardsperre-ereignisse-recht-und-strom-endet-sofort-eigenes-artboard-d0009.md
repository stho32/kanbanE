# ADR-0046: Rechte vergeben und entziehen — ein Weg je Berechtigtem (`PUT`/`DELETE …/rechte/{kuerzel}`), nur mit Sitzung, „letzter Administrator“ unter der Boardsperre, Ereignisse `recht.*`, der Strom des Entzogenen endet sofort, eigenes Artboard D0009

**Status**: Akzeptiert **Teilweise überholt durch ADR-0101**: Rechte setzen und entziehen: der Key als eigene Person (ohne Agentenkopf) darf seit ADR-0101 (I0046), ein Agent nie.
**Datum**: 2026-12-02
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #87)
**Kontext-Anforderung**: — (WBS I0087, I0088, I0089, I0090; Auftrag Abschnitt „Rechte“, „Regeln für Agenten“; Vision Zielbild 2, Leitplanken 3, 6, 7, 11, 12; Planlücke der PO-Suche 2026-12-01, Fund 2; Betreiber: „vollständige und nutzbare GUI“)
**Erprobt durch**: — (die Sperrfolge ist die erprobte aus ADR-0013 und ADR-0043; die Wettläufe sind am Bau als Haken-Probe prüfbar, siehe Durchsetzung)
**Ergänzt**: ADR-0007 (Sichtbarkeit beim Senden: hier für `recht.*` eingelöst), ADR-0013 (Punkt 3: „mindestens ein Administrator … Bau mit I0087“), ADR-0014 (neue Arten), ADR-0042 (Liste der Wege, die Keys zulassen), ADR-0043 (Suche, Sperrreihenfolge, Gelöschte)

## Kontext

Belege aus dem Bestand (Stand `main` = Zweig `karte/87`, 2026-12-02):

- `dbo.BoardRecht (BoardId, BenutzerId, Stufe 1–3)`, Schlüssel `(BoardId, BenutzerId)`, Index `(BenutzerId) INCLUDE (BoardId, Stufe)` (`0003_boards.sql`); heute schreibt nur `RechteRepository.GewaehrenAsync` — für den Anleger, mit dem Superadmin als Auslassung (`Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs`). Der Superadmin hat nie Zeilen (ADR-0013, Klarstellung).
- Sichtbarkeit und Stufe werden je Anfrage frisch aus der Datenbank gelesen (`FindeSichtbaresAsync`, `Sichtbarkeitsfilter`); die Sitzung trägt keine Rechte. Ein Entzug wirkt damit auf jede **nächste** Anfrage, ohne dass eine Sitzung enden muss.
- Der Ereignisstrom prüft die Sichtbarkeit beim Verbinden und beim Herzschlag (Standard 20 s), nicht je Ereignis (`EreignisstromEndpunkt.PruefeHerzschlagAsync`, A00081); ein entzogenes Recht beendet ihn heute bis zu 20 s später.
- ADR-0013 Punkt 3 und A00015: „mindestens ein Administrator“ prüft die Rechte-Operation nach `UPDLOCK` auf der Board-Zeile, „Bau mit I0087“. ADR-0043 legt für Gewähren die Reihenfolge Benutzer → Board → BoardRecht fest und weist Gelöschte mit 404 `benutzer.unbekannt` ab; die Suche für das Einladen ist `GET /api/benutzer-suche` (I0186, gebaut).
- ADR-0042: Wege lassen Keys nur mit `.AuchMitKey()` zu; das Pre-Mortem der ADR nennt ausdrücklich „… Passwort oder **Rechte eines Boards ohne Sitzung** änderte“. Auftrag: „Board-Einstellungen ändert ein Agent nie (403), auch nicht mit dem Key eines Administrators“; „Rechte vergeben und entziehen“ steht unter „Nur ein Administrator des Boards darf …“.
- Artboard-Vorlage `Dokumentation/Auftrag/Wireframes/BoardRechte.html` (Liste mit Stufe, „Seit“, „Entziehen“, Zeile „du“, Hinweis „letzter Administrator, kann sich das Recht nicht nehmen“, Feld „Benutzer suchen“ mit „Recht geben“); es gibt kein Artboard D0009 (`Dokumentation/Wireframes/` hat D0002–D0005, D0007, D0010, D0015). Es gibt **keine** Lesestelle für `BoardEreignis` (das kommt mit I0043/I0070).
- `BoardRecht` trägt kein Datum; die Spalte „Seit“ der Vorlage hat keine Quelle.

Qualitätsszenarien, die den Schnitt treiben:

1. **Zugangsentzug** — Nach dem Commit eines Entzugs bekommt der Entzogene auf jedem Weg 404 `board.nicht-gefunden` (nie 403: Existenz bleibt verborgen), das Board fehlt in Umschalter und Suche, und sein offener Ereignisstrom auf dem Board endet in unter 1 s (nicht erst beim Herzschlag), ohne dass ein weiteres Ereignis des Boards ihn noch erreicht.
2. **Integrität unter Wettlauf** — Entziehen sich zwei Administratoren gleichzeitig gegenseitig das Recht, bleibt mindestens eine Administrator-Zeile; Vergeben gegen gleichzeitiges Löschen des Ziels lässt kein Recht für einen Gelöschten zurück; keine Verklemmung (SQL 1205).
3. **Nachvollziehbarkeit** — Jede Vergabe, Änderung und jeder Entzug ist genau ein `BoardEreignis` in derselben Transaktion; eine gescheiterte Aktion hinterlässt keines; eine Aktion ohne Änderung (gleiche Stufe, Entzug ohne Zeile) schreibt keines.
4. **Offenlegung** — Die Rechteliste sieht nur ein Administrator des Boards (und der Superadmin); keine Antwort, kein Ereignis, keine Protokollzeile nennt einen Anmeldenamen; ein nicht sichtbares Board antwortet gleich wie ein nicht vorhandenes.
5. **Nutzbarkeit** — Ein Administrator findet, vergibt, ändert und entzieht Rechte vollständig in der Oberfläche (Suche, Stufe, Liste, letzter Administrator erklärt), auch mit der Tastatur und bei 360 px.

## Entscheidung 1 — Form der API

| | Option | Stärke (warum man sie wählen würde) | Schwäche |
|---|---|---|---|
| **A** | **Eine Ressource je Berechtigtem: `GET /api/boards/{slug}/rechte`, `PUT /api/boards/{slug}/rechte/{kuerzel}` `{"stufe": …}` (vergibt oder ändert), `DELETE …/{kuerzel}`**. Gewählt | je Aktion eine kleine Transaktion mit genau einem Ereignis; idempotent (gleiche Stufe = nichts); zwei Administratoren überschreiben sich nur je Person, nicht die ganze Liste; das Kürzel ist, was die Suche liefert und was Menschen lesen | die Liste kann zwischen Laden und Aktion veralten (zwei Administratoren) — die Antwort nennt den Stand, die Oberfläche lädt nach |
| B | Eine Sammelressource: `PUT /api/boards/{slug}/rechte` mit der ganzen Liste („Speichern“) | die Oberfläche braucht nur einen Knopf; „letzter Administrator“ ist eine Prüfung der Liste | Lost Update (zwei Administratoren, zweiter überschreibt den ersten still); das Ereignis je Änderung muss aus einem Diff gerechnet werden; die Größe des Körpers wächst mit den Berechtigten; ein Fehler an einer Zeile verwirft alles |
| C | Befehlsstil: `POST …/rechte` (anlegen, 409 wenn schon vorhanden), `PATCH …/rechte/{kuerzel}` (ändern), `DELETE` | „schon vorhanden“ ist ausdrücklich sichtbar; klassische Form | drei Wege für eine Tatsache; das Rennen „beide laden, beide `POST`“ erzeugt 409, den kein Mensch versteht; die Oberfläche muss vorher wissen, ob sie `POST` oder `PATCH` ruft |

Bewusst in Kauf genommen (A): kein Schutz vor „zweite Administratorin hat inzwischen etwas anderes gesetzt“ — der letzte Schreiber gilt, beide Schritte stehen im Ereignis. Eine Versionsprüfung wie beim Info-Text (ADR-0030) wäre hier Zeremonie, weil die Aktion je Person gilt und nicht auf einem Text aufbaut.

**Wege** (Form, Fehlercodes, Reihenfolge):

| Weg | Wer | Antwort |
|---|---|---|
| `GET /api/boards/{slug}/rechte` | Administrator des Boards, Superadmin; nur Sitzung | 200 `{board: slug, rechte: [{kuerzel, name, stufe, seit, ich}]}`; Reihenfolge: Administratoren zuerst, dann nach Name, dann Kürzel; `ich` wahr für den Aufrufer; **kein** Anmeldename; der Superadmin steht nie in der Liste (keine Zeile) |
| `PUT /api/boards/{slug}/rechte/{kuerzel}` Körper `{"stufe": "eingeladen"\|"bearbeiten"\|"administrator"}` | wie oben | 200 `{kuerzel, name, stufe, seit, vorher: <stufe>\|null}`; `vorher` null = neu vergeben; gleiche Stufe → 200 ohne Ereignis, `seit` unverändert |
| `DELETE /api/boards/{slug}/rechte/{kuerzel}` | wie oben | 204; war keine Zeile da, ebenfalls 204 ohne Ereignis (idempotent) |

Abweisungen in dieser Reihenfolge (401 vor 403 vor 409, Board vor Ziel): Herkunftsprüfung `herkunft.unzulaessig` (403, bestehend) → 401 `anmeldung.erforderlich` → Key: 403 `anmeldung.sitzung-erforderlich` (Entscheidung 3) → 404 `board.nicht-gefunden` (nicht sichtbar oder unbekannt, gleicher Rumpf; PO-Entscheidung 2026-11-28) → 403 `recht.fehlt` (sichtbar, aber kein Administrator) → `PUT`: 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` → 400 `anfrage.ungueltig` (kein JSON-Objekt, **unbekannte Felder**, fehlendes oder doppeltes Feld) bzw. `stufe.ungueltig` (nicht eine der drei Zeichenketten; kein Zahlwert, kein `null`, keine andere Schreibweise) → 404 `benutzer.unbekannt` (Kürzel unbekannt, ohne Benutzer, **gelöscht** oder von falscher Form `^[a-z0-9]{1,8}$` — ein Rumpf, ADR-0043) → 409 `recht.superadmin` (Ziel ist der Superadmin: er hat auf jedem Board alles, eine Zeile wäre doppelt, ADR-0013) → 409 `recht.letzter-administrator` (Entscheidung 4).

**Body-Grenze** (Lehre der Projektschicht): `PUT` liest den Körper über `Jsonanfrage.LiesBegrenztAsync` mit **1 KiB** (der Körper ist `{"stufe":"administrator"}`, 24 Byte); darüber 413 `anfrage.zu-gross`, **vor** dem Puffern, auch mit `Transfer-Encoding: chunked` ohne `Content-Length`. Grenzprobe fürs Gate: 1024 Byte gültig gepolstert → 200, 1025 → 413, jeweils mit Content-Length und chunked; zusätzlich 415 vor 413 und beides vor 400. `GET` und `DELETE` lesen keinen Körper (ein mitgesendeter wird nicht gelesen).

**Grenze der Arbeit**: die Liste ist nicht seitenweise — die Menge ist durch die Benutzer der Instanz begrenzt (Personen ≤ 1000, Benutzer ≤ Personen, ADR-0041; je Board im Lastprofil ~20, ADR-0013 Punkt 10) und die Abfrage liest genau die Zeilen des Boards (`WHERE BoardId = @id`, Schlüssel `(BoardId, BenutzerId)`), dazu **einen** gebündelten Aufruf für Name und Kürzel der Benutzer dieser Zeilen. Abnahme als Zähler: gelesene Zeilen = Zeilen des Boards + 1 Namensaufruf, bei 1, 20 und 300 Berechtigten.

## Entscheidung 2 — Wer darf, und was gehört in den Schnitt

- **Wer**: Administrator des Boards und Superadmin, **für alle drei Wege** (auch Lesen). Ein Berechtigter mit `eingeladen` oder `bearbeiten` sieht das Board, aber nicht, wer sonst darauf arbeitet (Auftrag: „Eingeladen: sieht das Board und seine Ressourcen“; die Berechtigtenliste ist keine Ressource des Boards). Die eigene Stufe liefert das Board selbst (`recht`, `Boardsichtantwort`).
- **Wer ist Ziel**: jeder aktive Benutzer mit Person außer dem Superadmin; auch der Aufrufer selbst (herabstufen oder sich das Recht nehmen, wenn er nicht der letzte Administrator ist). Der Aufrufer kann sich nicht höher setzen: er ist dafür schon Administrator.
- **Datenhoheit**: `dbo.BoardRecht` bleibt allein im Baustein `Rechte` (`Boards/Rechte`, A00015); neue Spalte **`StufeSeit`** (`DATETIMEOFFSET NOT NULL`, Zeitpunkt der letzten Vergabe oder Stufenänderung, aus dem Zeit-Provider; „Seit“ der Vorlage heißt „seit dieser Stufe“; vorhandene Zeilen bekommen `Board.AngelegtAm`). Namen und Kürzel besitzt `Personen`/`Benutzer`; `Rechte` ruft **deren** Lesefragen (`Benutzer.LiesAnzeige(ids)`, `Benutzer.SperreAktivenNachKuerzel(tx, kuerzel)`), liest nie fremde Tabellen mit eigenem SQL (Richtung Boards → Benutzer, nie umgekehrt; A00015).
- **Bausteine**: drei Integrationen im Unterordner `Boards/Rechte/Verwaltung/` — `RechteLesen`, `RechtSetzen`, `RechtEntziehen` (Interactor je Interaction, Anfrage rein, Ergebnis raus, keine Ausnahme über die Grenze) — und ein dünner Adapter `KanbanE.Web/Boards/Rechteendpunkt` (Modell: A00096). `RechteRepository` bekommt die Schreiboperationen; `GewaehrenAsync` (Anleger) bleibt.

**Schnitt gegen die Nachbarn**:

| Karte | Gehört hierher (I0087) | Bleibt dort |
|---|---|---|
| I0088 Letzter Administrator bleibt | die **Operation** (Zähler und Sperre in der Transaktion von Setzen und Entziehen, 409, Zustand im Artboard und in der Oberfläche) — sie hängt an derselben `UPDLOCK`-Zeile; ohne sie wäre `main` nach #87 ein Stand, in dem ein Board unverwaltbar werden kann | die eigene Abnahme des Kriteriums (Testfälle der Karte, Wettlauf-Probe); der Planer entscheidet, ob #88 dadurch zur reinen Abnahmekarte schrumpft |
| I0089 Eingeladen heißt nur sehen | Vergabe der Stufe; das Board liefert sie schon als `recht` | Durchsetzung an **jedem** Schreibweg (403 `recht.fehlt` ab `bearbeiten`) und die Oberfläche ohne Aktionen; Info und Karte bewegen prüfen bereits `bearbeiten`, alle künftigen Wege prüfen es mit ihrer Karte |
| I0090 Nur Sichtbares, überall | der Entzug wirkt, weil jeder bestehende Weg frisch liest (Szenario 1); Strom endet sofort (Entscheidung 5) | Berichte, Portfolio, Suche über Aufgaben, Verweise — mit ihren Karten; hier kein neuer Sichtbarkeitsfilter |
| I0021 Benutzer löschen | `Gewaehren` sperrt Benutzer vor Board vor BoardRecht und weist Gelöschte ab (ADR-0043) — hier erstmals mit Code | `EntziehenAlle` (Ereignis `recht.entzogen` mit `grund`, Entscheidung 4, Form unten) |
| I0093 Superadmin sieht alle | unverändert (keine Zeilen) | — |

**Nicht hier**: Board-Einstellungen (D0008), eine Lesestelle für `BoardEreignis` (I0043), Gruppen von Berechtigten (ADR-0013 Punkt „keine Gruppen“), Ablaufdatum eines Rechts, Einladungsmail.

## Entscheidung 3 — Keys an den Rechte-Wegen: keine

Alle drei Wege bleiben **nur mit Sitzung** (Vorgabe von ADR-0042, **ohne** `.AuchMitKey()`); ein Key bekommt 403 `anmeldung.sitzung-erforderlich` vor dem Lesen des Körpers. Gründe: (1) ein gestohlener oder missbrauchter Key eines Administrators dürfte sonst einen zweiten Zugang für jemand anderen anlegen, der den Widerruf des Keys überlebt — genau das Pre-Mortem aus ADR-0042; (2) der Auftrag schließt Einstellungen, zu denen die Rechte zählen, für Agenten aus „auch nicht mit dem Key eines Administrators“ — solange der Wer-Kopf (I0032) fehlt, kann man den Agenten am Key nicht von seinem Benutzer trennen, und die einzige sichere Linie ist der Zugang; (3) kein Szenario braucht es (Agenten werden nicht von Agenten eingeladen). Lesen ohne Key folgt derselben Linie, damit die Liste der Key-Wege (ADR-0042, I0031) um diese Wege **nicht** wächst — eine Änderung dort wäre ein sichtbarer Diff mit Abtasttest.

Bewusst in Kauf genommen: eine Automatisierung (Factory) kann Berechtigte nicht per Skript pflegen; sie bittet einen Menschen.

## Entscheidung 4 — Letzter Administrator, Sperrfolge, Ereignisse

**Eine Transaktion je Aktion** (`InTransaktionAsync`), Sperrfolge **Benutzer → Board → BoardRecht** (ADR-0043, ADR-0013; kein Zyklus mit `Benutzer löschen`, das Benutzer zuerst sperrt):

1. Vor der Transaktion (ohne Sperren): Board sichtbar (404), Aufrufer Administrator (403), Körper und Form (415, 413, 400) — wer nur klopft, hält keine Sperre.
2. `PUT`: Ziel mit `UPDLOCK` auf der Benutzerzeile über das Kürzel, `GeloeschtAm IS NULL` (sonst 404 `benutzer.unbekannt`). `DELETE`: Ziel nur lesen (ein Gelöschter hat keine Zeilen; er ist 404).
3. `UPDLOCK` auf der Board-Zeile (`GeloeschtAm IS NULL`, sonst 404).
4. **Der Aufrufer wird unter der Sperre erneut geprüft** (Prüfen-dann-Handeln): wurde er inzwischen herabgestuft oder entfernt, 403 bzw. 404, nichts geschrieben. Ohne das gewänne ein Administrator, dem gerade das Recht genommen wurde, den Wettlauf.
5. Ziel ist der Superadmin → 409 `recht.superadmin`.
6. Zeile des Ziels lesen (`UPDLOCK`). Gleiche Stufe bzw. keine Zeile beim Entziehen → fertig, **kein** Ereignis.
7. Wird eine Administrator-Zeile entfernt oder herabgestuft: Zahl der Administrator-Zeilen des Boards **unter der Sperre** lesen; ist sie 1, dann 409 `recht.letzter-administrator`. Die Regel gilt für **jeden** Aufrufer, auch den Superadmin (er benennt zuerst einen anderen Administrator); sie verlangt keine Zeile auf einem Board ohne Zeilen (ADR-0013, Klarstellung) und gilt **nicht** für das Löschen eines Benutzers (`EntziehenAlle`, I0021 erlaubt verwaiste Boards ausdrücklich).
8. `INSERT`/`UPDATE`/`DELETE` auf `BoardRecht` (`StufeSeit` aus dem Zeit-Provider), Ereignis anhängen (`Ereignisse.Anhaengen`), Commit. **Danach** `IEreignisverteiler.MeldenAsync` (ADR-0007).

**Ereignisse** (Tabelle `BoardEreignis`, Schreiber allein `Ereignisse`; `BenutzerId` = wer handelt, `PersonId` = handelnde Person; das Ziel steht im Wert als **Benutzer-Id**, nie als Kürzel — nachgezogen 2026-12-02 nach der Betreiber-Regel 2026-12-02 (Factory `gemeinsam/gelerntes.md`, Abschnitt Datenmodell): in der Datenbank nie per Kürzel verweisen, das Kürzel ist änderbar; die Anzeige löst Kürzel und Name beim Lesen auf, auch für gelöschte Benutzer über die Zeile in `dbo.Benutzer`):

| Art | AlterWert | NeuerWert |
|---|---|---|
| `recht.gewaehrt` (neue Zeile) | — | `{"benutzerId":7,"stufe":"eingeladen"}` |
| `recht.geaendert` (Stufe wechselt, auch Herabstufung) | `{"benutzerId":9,"stufe":"bearbeiten"}` | `{"benutzerId":9,"stufe":"administrator"}` |
| `recht.entzogen` (Zeile weg) | `{"benutzerId":9,"stufe":"bearbeiten"}` | — (bei `Benutzer löschen`, I0021: `{"grund":"benutzer-geloescht"}`) |

Nie ein Anmeldename, nie ein Titel des Boards. Kein Nachtragen (`Nachgetragen = 0`, Zukunft und Vergangenheit gibt es für Rechte nicht). Das Ereignis erreicht den Strom als Weckruf ohne Inhalt (Entscheidung 5).

## Entscheidung 5 — Wirkung auf offene Sitzungen und Ströme

- **Sitzungen** bleiben bestehen und tragen keine Rechte (Bestand): der Entzogene bleibt angemeldet, sieht das Board aber auf der nächsten Anfrage nicht mehr (404), es fehlt im Umschalter, in der Suche und im „zuletzt benutzt“ (Boardnutzung gibt es für unsichtbare Boards nicht). Kein Zwischenspeicher der Rechte (ADR-0043: kein Zwischenspeicher der Auflösung) — das ist die Voraussetzung dafür; wer einen Rechte-Cache einführt, löst diese ADR ab.
- **Ereignisströme**:

| | Option | Stärke | Schwäche |
|---|---|---|---|
| A | nichts tun, der Herzschlag (≤ 20 s) beendet den Strom (Bestand, A00081) | kein Code | 20 s lang bekommt der Entzogene Weckrufe (Art, Nummer, Zeit) eines Boards, das er nicht mehr sehen darf — Aktivitätsprofil des Boards ohne Inhalt |
| **B** | **Ein Weckruf `recht.*` für das Board löst im Strom jedes Abonnenten die Sichtbarkeitsprüfung des Herzschlags sofort aus; ist das Board nicht mehr sichtbar, schreibt der Strom einen Schlussrahmen `event: zugriff.beendet` und endet (Grund `recht`), ohne den auslösenden Weckruf zu senden**. Gewählt | < 1 s; kein neues Teil am Verteiler (er kennt keine Benutzer); die Prüfung kostet nur bei `recht.*` je Abonnent eine Abfrage (Abonnenten eines Boards ≤ ~20 × seltene Ereignisse) | zwischen Commit und `Melden` liegen Millisekunden, in denen ein früher gemeldetes Ereignis noch durchgehen kann (kein Inhalt) |
| C | Der Verteiler kennt den Benutzer je Abo und schließt dessen Abos gezielt | ein Aufruf „schließe alle Abos von X“ dient auch `Benutzer löschen` (ADR-0043 „Ströme schließen“) | Umbau von Abo, Verteiler und Endpunkt; der Benutzer ist heute im Abo nicht bekannt |

Gewählt B; C bleibt die Rückfallebene, falls I0021 einen sofortigen Schluss aller Ströme eines Benutzers verlangt (dort gilt heute „spätestens der nächste Herzschlag“). `recht.gewaehrt` und `recht.geaendert` erreichen alle Abonnenten des Boards als Weckruf ohne Inhalt (die offene Rechte-Seite eines zweiten Administrators liest nach); der Strom prüft auch dann, schließt aber nur bei verlorener Sichtbarkeit. Der Schlussrahmen verrät nichts Neues (der Betrachter hatte das Board eben noch); die Oberfläche zeigt „Du hast keinen Zugriff mehr auf dieses Board.“ (Zustand im Artboard D0007).

Offene Anfragen **in der Luft** (eine Aktion des Entzogenen, deren Rechteprüfung vor dem Commit des Entzugs lag): läuft zu Ende — die Prüfung (`Darf`) und das Schreiben der Aktion sind getrennte Zugriffe, ein Fenster von Millisekunden. Bewusst in Kauf genommen; der Angreifer gewinnt nichts, was er nicht Sekunden vorher legal durfte, und die Historie nennt ihn als Handelnden.

## Entscheidung 6 — Oberfläche

| | Option | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigenes Artboard D0009 „Rechte eines Boards“, Seite unter `#/board/<slug>/rechte`, Eintrag „Rechte“ in der Kopfzeile der Boardsicht für Administratoren**. Gewählt | der Dialog D0009 ist in der WBS eigener Dialog; freigabefähig und baubar, ohne auf D0008 zu warten; der Zugang ist heute schon sichtbar (die Boardsicht kennt `recht`) | D0008 „Board einrichten“ (Navigation links in der Vorlage) existiert nicht; die Seite zeigt die Navigation als nicht verlinkte Einträge, bis D0008 sie verbindet |
| B | Abschnitt im Artboard D0008 (Board-Einstellungen) | eine Einrichten-Navigation, ein Ort | D0008 hat weder Karte noch Artboard noch Seite; #87 wartet auf Dinge, die niemand gebaut hat |
| C | Dialog über dem Board („Rechte“-Blatt) | schnell erreichbar | Liste mit Suche, Stufenwahl, Fehlern und Tastatur ist kein Dialog; 360 px unbrauchbar |

Gewählt A. Die Oberfläche (A00097) ruft nur die Wege oben und die Suche (`GET /api/benutzer-suche`, jeder Angemeldete, ≤ 20 Treffer, nur Kürzel und Name); Fremdtext (Name, Kürzel) nur als Text (X00013). Bedienung: Suchfeld mit Trefferliste → Stufe wählen (**Vorgabe `eingeladen`**, die kleinste) → „Recht geben“; bereits Berechtigte erscheinen in der Trefferliste mit ihrer Stufe („hat Bearbeiten“) und führen zur Zeile; Stufenwechsel je Zeile sofort wirksam (kein „Speichern“); „Entziehen“ ohne Rückfrage — **außer** bei der eigenen Zeile („Du verlierst den Zugriff auf dieses Board.“ mit Bestätigung); die Zeile des letzten Administrators ist gesperrt und trägt den Hinweis der Vorlage; 403 beim Handeln („Du darfst die Rechte dieses Boards nicht mehr ändern.“, Seite bleibt zum Lesen, falls noch lesbar, sonst 404-Meldung), `recht.letzter-administrator` und `recht.superadmin` mit eigener Meldung, 409/5xx/Netz mit „Erneut versuchen“; die Liste liest bei `recht.*` aus dem Strom nach. Zustände und Wortlaute zeichnet der gestalter; der product-owner gibt frei, bevor gebaut wird (Leitplanke 3).

## Konsequenzen

**Positiv**: ein Ort für Vergabe und Entzug; Entzug wirkt ohne Cache und ohne Sitzungsende; die Regel „letzter Administrator“ hängt an der Sperre statt an Disziplin; die Liste der Key-Wege wächst nicht.

**Negativ / in Kauf zu nehmen**: eine Migration (`StufeSeit`), eine neue Prüfung im Strom, ein neues Artboard; keine Lesestelle für das Ereignis in der Oberfläche (Nachweis im Test über die Testumgebung, bis I0043 liest); ein Entzug ist nicht rückgängig zu machen außer durch erneutes Vergeben (der Eintrag „seit“ beginnt neu).

**Durchsetzung**:
- Abtasttest über die Routentabelle: die drei Wege sind **nicht** in der Liste der Key-Wege; je Methode Key → 403 `anmeldung.sitzung-erforderlich`, auch mit gültigem Administrator-Key, auch mit Cookie daneben.
- Test je Route mit Board-Bezug auf den Sichtbarkeitshelfer (ADR-0007): die neuen Wege sind dabei, 404 für nicht sichtbare Boards mit gleichem Rumpf wie unbekannt.
- Wettlauf mit Haken zwischen Prüfung und Schreiben (kein Thread-Rennen allein): (a) zwei Administratoren entziehen sich gegenseitig, genau einer gelingt, der andere 409, danach ≥ 1 Administrator-Zeile; (b) der Aufrufer wird zwischen Vorprüfung und Sperre herabgestuft → nichts geschrieben; (c) Setzen gegen Löschen des Ziels → 0 Zeilen für den Gelöschten, kein SQL 1205; je mit Positivkontrolle ohne Haken und je 20 Wiederholungen.
- Integrationstest je Weg: genau **ein** Ereignis der erwarteten Art (Zählung je Art), keines bei gleicher Stufe, keines bei zurückgerolltem Haken (Positivkontrolle); aufzeichnender Verteiler sieht die Zeile beim Aufruf schon.
- Strom: Entzug → der Strom des Entzogenen endet in unter 1 s mit `zugriff.beendet`, ein danach gemeldetes Ereignis erreicht ihn nicht; ein Strom eines Berechtigten, der bleibt, endet **nicht**; Herabstufung beendet keinen Strom; Herzschlag-Takt im Test 1 s (damit „sofort“ vom Herzschlag unterscheidbar ist: Takt 30 s im Test, Ende trotzdem < 1 s).
- Grenzproben der Körpergröße (Entscheidung 1) und der Listenarbeit (Zähler bei 1, 20, 300).
- Rücklese-Test des Kürzels durch den lesenden Parser (`^[a-z0-9]{1,8}$`, Zahlpräfixe, Großschreibung, Steuerzeichen, `%2e`, Unicode-Ähnlichkeiten) → 404 mit demselben Rumpf.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| zwei Administratoren sich gegenseitig aussperrten und ein Board ohne Administrator blieb | Zähler der Administrator-Zeilen = 0 in der Konsistenzabfrage | Zähler unter der Board-Sperre, Aufrufer unter der Sperre erneut geprüft, Haken-Probe (a), (b) |
| ein Key eines Administrators Zugang für Fremde anlegte | Zeile in `BoardRecht` ohne Sitzung als Quelle; Eintrag der Wege in der Key-Liste | Vorgabe „nur Sitzung“, Abtasttest, kein `.AuchMitKey()` |
| der Entzogene weiter live mitlas | Weckruf an einen Strom nach `recht.entzogen` in den Probeprotokollen | Prüfung bei `recht.*`, Schlussrahmen, Probe mit Takt 30 s |
| ein gelöschter Benutzer wieder Rechte bekam | Zeile in `BoardRecht` mit `Benutzer.GeloeschtAm` gesetzt | Sperrfolge Benutzer → Board, 404 für Gelöschte, Wettlauf-Probe (c) |
| die Liste einem Fremden offenlegte, wer woran arbeitet | 200 auf `…/rechte` für `bearbeiten` oder `eingeladen` | nur Administrator, 404 vor 403, Matrix je Stufe und je Board |

## Fragen an den PO (mit Empfehlung; sie gelten bis zur Antwort)

1. **Darf der Key eines Administrators Rechte lesen oder ändern?** Empfehlung: nein (Entscheidung 3); wer es braucht, bekommt es mit einer eigenen Karte und dem Wer-Kopf.
2. **Sehen Berechtigte ohne Administratorrecht, wer sonst Zugang hat?** Empfehlung: nein (Szenario 4); die Vorlage zeigt die Liste nur im Einrichten-Bereich.
3. **Meldung im offenen Board des Entzogenen** („Du hast keinen Zugriff mehr auf dieses Board.“ statt stillem Verschwinden)? Empfehlung: ja, als Zustand im Artboard D0007 (Entscheidung 5).

## Quellen / Bezüge

- Vision Zielbild 2, Leitplanken 3, 6, 7, 11, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Rechte, Regeln für Agenten); Vorlage `Dokumentation/Auftrag/Wireframes/BoardRechte.html`; WBS I0087, I0088, I0089, I0090, I0093, I0021, I0043, I0186; Karte #87 samt Planlücke und ADR-0043-Kommentar; PO-Entscheidung 2026-11-28 (404 oder 403).
- Code: `Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs`, `Sichtbarkeitsfilter.cs`; `Source/KanbanE.BL/Ereignisse/EreignisRepository.cs`, `Ereignisverteiler.cs`; `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs`; `Source/KanbanE.Web/Benutzerverwaltung/Benutzerverwaltungsendpunkt.cs` (Suche); `Source/KanbanE.BL/Migrationen/0003_boards.sql`.
- Verwandt: [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), [ADR-0030](0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), [ADR-0042](0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md), [ADR-0043](0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md); Modell [A00015](../Architektur/A00015-rechte.md), [A00026](../Architektur/A00026-ereignisse.md), [A00081](../Architektur/A00081-ereignisstrom-endpunkt.md), [A00092](../Architektur/A00092-benutzerverwaltung.md), [A00096](../Architektur/A00096-rechte-verwalten.md), [A00097](../Architektur/A00097-rechte-seite-der-oberflaeche.md)
