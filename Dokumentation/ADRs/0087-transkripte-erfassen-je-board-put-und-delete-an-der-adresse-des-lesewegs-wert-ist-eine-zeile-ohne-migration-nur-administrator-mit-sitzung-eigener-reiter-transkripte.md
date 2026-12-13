# ADR-0087: „Transkripte erfassen“ je Board — `PUT` und `DELETE` an der Adresse des Lesewegs, der Wert bleibt eine Zeile ohne Migration, nur Administrator mit Sitzung, eigener Reiter „Transkripte“

**Status**: Akzeptiert — Fragen 1 und 2 unten vom PO beantwortet (PO #82 (1), (2), gleich der Empfehlung)
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #82 I0082, Lauf 82-architekt-1)
**Nachtrag 2026-12-13** (Lauf 82-architekt-2, Karte #82): E7 ohne „zuletzt gesetzt von … am …“ (PO #82 (a)); Reiter „nach ‚Berichte‘, vor ‚Rechte‘“ statt „vor dem Abschnitt ‚Board‘“; Zugangsbaustein, Reiterleiste und Artboard sind auf `main`; keine Migration weiter richtig (`0030`); Grenzen der API-Beschreibung nach ADR-0090 ergänzt; Fragen 1 und 2 beantwortet.
**Kontext-Anforderung**: — (WBS I0082 „‚Transkripte erfassen‘ je Board“, D0008; PO #80 (5): „Transkripte erfassen“ gehört nicht in den Reiter „Berichte“; DoD aus ADR-0066 Entscheidung 4)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build); Bestand am Quelltext von `main` (09e050d1) und an den Architekturständen von `karte/77` (ADR-0082) und `karte/81` (ADR-0086) gelesen
**Ergänzt**: ADR-0059 (Tabellen, Auflösung, Leseweg; kündigt `PUT`/`DELETE` an derselben Adresse und ein Board-Ereignis an), ADR-0064 (nur Sitzung), ADR-0066 (Kopierschritt besteht), ADR-0073 (Fehlerform), ADR-0078 und ADR-0082 (Zugangsbaustein, Sperrfolge, Weckruf-Regel), ADR-0085/0086 (Reiter unter „Einrichten“)

## Kontext

Kriterium (WBS I0082): Gegeben die Vorgabe der Instanz „an“, wenn ein Administrator „Entwicklung“ auf „aus“ stellt, dann wird ein Transkript an einer Karte dieses Boards abgewiesen, und „zurück auf Vorgabe“ lässt wieder die Vorgabe gelten. Auftrag: „Nur ein Administrator des Boards darf … ‚Transkripte erfassen‘ setzen“; abgelegt wird nur, wenn der Wert für alle Boards der Karte an ist.

**Bestand (Code, `main`)**:

| Frage | Befund | Fundstelle |
|---|---|---|
| Wert je Board | Tabelle `dbo.BoardTranskriptwert` (`BoardId` PK, `Erfassen`, `GesetztAm` und `GesetztVonBenutzerId` NOT NULL); Zeile fehlt = ungesetzt; **kein Schreibweg** | `Migrationen/0030_transkripterfassung.sql` |
| Auflösung und Lesen | `Transkriptregel.Wirksam`, `TranskriptAuskunft.WirksamFuerBoardsAsync`, `BoardTranskriptLesen`; `GET /api/boards/{slug}/transkripte` → `{erfassen, quelle}`, auch mit Key, Unsichtbares = 404 | `Transkripterfassung/`, `Boardtranskriptendpunkt.cs` |
| Kopie (I0084, gebaut) | `Boardteile` führt `dbo.BoardTranskriptwert` als `KopierterBoardteil` (`WertKopierenAsync`); I0084 trägt die Zeile „Kopie trägt den Transkriptwert“ | `Boardkopie/Boardteile.cs` |
| Hilfe der Testumgebung | `Transkriptbestand.SetzeBoardwertAsync` schreibt die Zeile direkt „bis I0082“ | `AcceptanceTests/Testumgebung/Transkriptbestand.cs` |
| Wirkung „abweisen“ | gibt es nicht: `ErfasstFuerAlleAsync` und das Ablegen sind **I0125** (rot, Braucht I0082) | WBS I0125, ADR-0059 Frage 3 |
| Zugangsbaustein | `Boardeinstellungszugang` (Sitzung, Sichtbarkeit, Stufe, Sperre der Boardzeile) steht in ADR-0082 und **ist seit I0077 auf `main`** (zur Zeit der Entscheidung nur auf `karte/77`; Nachtrag 2026-12-13) | ADR-0082 Entscheidung „Zugangsbaustein“, `Boards/Einstellungen/Boardeinstellungszugang.cs` |
| Reiter unter „Einrichten“ | `main` (Nachtrag 2026-12-13, Reiterleiste `board-einrichten-navigation` in `index.html`): „Allgemein“, „Spalten“, „Klassen“, „Anwendungen“ (grau), „Termine“, „Berichte“, „Fever“ (grau), „Transkripte“ (grau), „Rechte“ — einen Reiter „Board“ gibt es nicht; zur Zeit der Entscheidung `main`: „Allgemein“, „Spalten“; Wireframe `BoardEinrichten.html` führt zusätzlich „Fever“, **„Transkripte“**, „Rechte“, „Board“ (Abschnitt „Berichte und Transkripte“ mit Segment „an · aus · Vorgabe“); PO #80 (5) hält „Transkripte erfassen“ aus „Berichte“ heraus | `BoardEinrichten.html`, `AI-Team/po-entscheidungen.md` (Zeile #80 (5)) |

**Kräfte / Szenarien (mit Maß)**:
1. **Eine Wahrheit, eine Lesestelle** — der geltende Wert wird nur über `Transkriptregel.Wirksam` bestimmt; der neue Weg ändert nur, was gespeichert ist (Probe: nach jedem Setzen und Zurücksetzen liefert `GET` dasselbe wie die Antwort des Schreibwegs; Architekturtest „nur das Topic `Transkripterfassung` greift auf die Tabelle zu“).
2. **Zurück heißt zurück** — „zurück auf Vorgabe“ ist nicht „auf den heutigen Wert der Vorgabe stellen“: ändert der Superadmin die Vorgabe danach, folgt das Board (Probe: Board zurücksetzen, Vorgabe auf aus → Board aus/vorgabe, ohne weiteren Schreibvorgang am Board).
3. **Kein Orakel, keine Fremdeinrichtung** — wer das Board nicht sieht, erfährt nichts (404); wer es nur sieht, ändert nichts; ein Key schreibt nie (Probe: schlanke Angriffsmatrix).
4. **Zwei Setzer, ein Endstand ohne Zwischenzustand** — letzter bestätigter Schreiber gewinnt; Ereignis zeigt je Handlung Alt und Neu **dieser** Handlung (Probe: zwei gleichzeitige Handlungen in beiden Reihenfolgen mit Haken, 0 Verklemmungen, 0 Doppelzeilen).
5. **Kopie bleibt wahr** — der Kopierschritt aus I0084 bleibt unverändert; ein neuer Wert hier ändert ihn nicht.

## Optionen

### Entscheidung 1 — Wege

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`PUT /api/boards/{slug}/transkripte` mit `{"erfassen": true|false}` setzt einen eigenen Wert (absolut, kein Umschalten); `DELETE` an derselben Adresse nimmt den eigenen Wert weg („zurück auf Vorgabe“); beide antworten 200 mit dem ganzen Zustand wie `GET`.** Gewählt | die Adresse ist die des Lesewegs (ADR-0059 hat sie so angekündigt); drei Zustände = zwei Handlungen, jede wörtlich ein HTTP-Verb mit eindeutiger Bedeutung; `DELETE` hat keinen Körper, damit keine Körpergrenze und keine Auslegung von „null“; beide idempotent | zwei Verben an einer Adresse, die Beschreibung muss beide nennen |
| B | `PATCH` mit Teilkörper `{"erfassen": true|false|null}` (Muster ADR-0086) | ein Weg für alle drei Zustände | Teilsemantik ohne Gewinn: es gibt **ein** Feld, nichts kann verloren gehen; `null` als „zurück“ ist die zweideutigste Form von „ungesetzt“ (ADR-0059 Variante C); strenger Leser für `fehlt` gegen `null` ohne Zweck |
| C | `PUT` mit Dreiwert-Körper `{"erfassen": true|false|"vorgabe"}` | ein Verb | gemischter JSON-Typ (Boolean und Text) an einem Feld; jede Clientbibliothek muss ihn eigens behandeln; „vorgabe“ ist ein Wert, der nichts speichert |
| D | drei Wege (`…/an`, `…/aus`, `…/vorgabe`) | je Weg ein Wort | drei Beschreibungen, drei Ereignisarten für ein Segment; Verben ohne Körper verstecken den Zustand in der Adresse |

**Gewählt A.** Körper `PUT` (1 KiB, ein JSON-Objekt mit genau dem Feld `erfassen` als JSON-Boolean; `"true"`, `1`, `null`, fehlendes Feld, zweites Feld, Array → `400 anfrage.ungueltig`; strenger Leser wie `PUT /api/transkripte/vorgabe`). Gleicher Wert wie gespeichert, `DELETE` ohne eigenen Wert: 200 ohne Schreiben, ohne Ereignis, ohne Weckruf, `GesetztAm` bleibt.

**Antwort** (für `GET`, `PUT`, `DELETE` dieselbe): `{"erfassen": bool, "quelle": "board"|"vorgabe", "vorgabe": bool}` — **neu additiv `vorgabe`** (die Vorgabe der Instanz), damit das Segment „Vorgabe (derzeit an)“ ohne zweiten Aufruf zeigen kann, was „zurück“ ergäbe; ein Leser, der das Feld nicht kennt, bleibt unberührt. `Cache-Control: no-store`.

### Entscheidung 2 — Speicher

**Keine Migration.** `dbo.BoardTranskriptwert` ist bereits so geschnitten, wie der Schreibweg es braucht (ADR-0059 Frage 1 A): `PUT` = `UPDATE`, bei 0 Zeilen `INSERT` (ein Schreiber unter der Boardsperre, daher kein Doppeleintrag); `DELETE` = `DELETE`; Setzer und Zeitpunkt stehen in der Zeile, die **letzte** Wahl des Administrators (Historie über das Board-Ereignis). Besitzer bleibt das Topic `KanbanE.BL/Transkripterfassung` (A00106): derselbe Besitzer schreibt beide Tabellen und besitzt die Regel (Datenhoheit); das Topic `Boards` bekommt keine Spalte.

Schlüssel auf `BoardId` (Surrogat, Betreiber-Regel 2026-12-02); kein Eintrag im Register `Spaltenverweise` (kein Spaltenbezug).

### Entscheidung 3 — Recht, Zugang, Abweisungsfolge, Nebenläufigkeit

Nur **Sitzung**, nur **Administrator des Boards oder Superadmin**; **kein** `.AuchMitKey()` an `PUT` und `DELETE` (ADR-0064, Auftrag „Agent nie“); `GET` mit Key bleibt. Der Weg läuft über den `Boardeinstellungszugang` (ADR-0082); keine eigene Sperre auf `dbo.Board` und kein eigener Zugang.

Folge der Abweisung: `401` ohne Sitzung → Key `403 anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board, auch für unbekannte Slugs) → Pfad (`slug`, Punktsegmente A00129/A00130) → Board nicht sichtbar, gelöscht, archiviert `404 board.nicht-gefunden` (derselbe Körper für Unsichtbares und Unbekanntes) → sichtbar ohne Administrator `403 recht.fehlt` → `PUT`: `415 anfrage.kein-json` → `413 anfrage.zu-gross` → `400 anfrage.ungueltig` → Erfolg. Kein Verweis auf eine fremde Id, daher kein `404 spalte…`, kein `409`.

**Körper-Grenze** (Projektregel „Body-Grenze vor dem Bau“): `PUT` **1024 Byte**, geprüft vor dem Puffern, Antwort `413 anfrage.zu-gross`; Grenzprobe fürs Gate: Content-Length 1025 und chunked über der Grenze → 413 und nichts geschrieben, 1024 wird gelesen. `DELETE` liest keinen Körper und puffert nichts; eine Grenze entfällt, ein mitgesendeter Körper wird nicht gelesen.

**Sperrfolge**: Boardzeile (`UPDLOCK, ROWLOCK`, im Zugang) → Zeile `BoardTranskriptwert` lesen (`UPDLOCK`, bisheriger Wert für das Ereignis) → `UPDATE`/`INSERT`/`DELETE`; die Boardzeile wird nie geschrieben, keine Sperre eines anderen Besitzers (Muster `atomar-pruefen-und-schreiben`). **Mutanten, die rot werden müssen**: Lesen des bisherigen Wertes ohne die Boardsperre (Alt-Wert des Ereignisses falsch, zwei `INSERT` → 2627 → 500); `PUT` mit `.AuchMitKey()`; `DELETE` stellt die Zeile auf den heutigen Vorgabewert, statt sie zu löschen. **Deterministische Probe mit Haken** zwischen Lesen und Schreiben, beide Reihenfolgen (`gemeinsam/gelerntes.md`, Prüfen-dann-Handeln).

### Entscheidung 4 — Wirkung und Kriterium (Teilung)

Dieser Schnitt liefert **Wert setzen und zurücksetzen und die Auflösung am Lese-Weg**; das **Abweisen** („wird ein Transkript abgewiesen“) ist die Wirkung beim Ablegen und gehört I0125, das den Weg zum Ablegen und `ErfasstFuerAlleAsync` erst baut (ADR-0059; I0125 hat „ist eines der Boards aus, kommt 409“ schon als eigenes Kriterium und Braucht I0082). Wie bei I0079 bis I0081 wird das Kriterium **geteilt, nicht zurückgegeben**: I0082 gilt am Lese-Weg (siehe „Betroffen für den planer“); die Wirkung bleibt in I0125, und der Auftrag bleibt über sie erfüllt. Die Wirkung ist **nicht rückwirkend**: bereits abgelegte Transkripte bleiben (ADR-0059).

### Entscheidung 5 — Duplizieren (DoD aus ADR-0066)

**Keine Änderung am Kopierschritt.** `Boardteile` führt `dbo.BoardTranskriptwert` bereits (I0084, gebaut), `WertKopierenAsync` kopiert den Wert und setzt Setzer und Zeit auf den Kopierer; ein Board ohne Zeile ergibt eine Kopie ohne Zeile (folgt weiter der Vorgabe). Für I0082 bleibt: die Hilfe `Transkriptbestand.SetzeBoardwertAsync` der Testumgebung wird durch den neuen Weg ersetzt (Notiz in B0964), und die Zeile „Kopie trägt den Transkriptwert“ aus I0084 läuft mit einem **über den Weg gesetzten**, von der Vorgabe abweichenden Wert (damit „kopiert“ von „folgt der Vorgabe“ unterscheidbar ist).

### Entscheidung 6 — Ereignis und Live

`BoardEreignis` bekommt **eine** Art `board.transkripte-gesetzt` mit `{alt, neu}`, Werte `an | aus | vorgabe` (Wörter, keine Namen, keine Ids); je wirksamer Handlung genau eine Zeile in derselben Transaktion (ADR-0059: „I0082 schreibt sein Board-Ereignis beim Ändern des Board-Werts“); eine unveränderte Handlung schreibt nichts. Nach dem Commit meldet der Verteiler `board.transkripte-geaendert`, Rahmen **ohne** Inhalt; der offene Reiter lädt den Lese-Weg neu. Eine Änderung der **Vorgabe** der Instanz meldet nichts (ADR-0059: zu viele Boards) — der Reiter zeigt „Vorgabe (derzeit …)“ aus dem letzten Lesen und lädt beim Öffnen, bei Fokus und bei jedem Weckruf neu. Protokoll: `board.transkripte gesetzt boardId=… von=aus nach=vorgabe` (nie Texte aus der Anfrage; X00001).

### Entscheidung 7 — Oberfläche

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigener Reiter „Transkripte“ unter „Einrichten“** (nach „Berichte“, vor „Rechte“; der graue Platzhalter „Transkripte“ der Leiste wird zum Reiter; Nachtrag 2026-12-13, vorher „vor dem Abschnitt ‚Board‘“) | das Wireframe führt den Eintrag; PO #80 (5) hält ihn aus „Berichte“ heraus; der Reiter ist ohne Bezug zu I0080/I0081 baubar; Platz für später („n Boards ohne eigenen Wert“ gehört der Vorgabe-Seite, nicht hier) | ein Reiter für ein Segment ist dünn |
| B | Abschnitt im Reiter „Allgemein“ | kein neuer Reiter | „Allgemein“ trägt Titel und Adresse (I0083); mischt Namen mit einer Wirkungseinstellung; Allgemein ist der Einstieg für Umbenennen/Duplizieren, nicht für Agentenverhalten |
| C | Abschnitt im Reiter „Berichte“ (Wireframe-Abschnitt „Berichte und Transkripte“) | wie gezeichnet | **verworfen durch PO #80 (5)** (eigene Interaction, nicht Teil der Berichte); I0080/I0081 hängen am selben Reiter, ein Blocker mehr |

**Gewählt A (Frage 1 an den PO).** Inhalt: erklärender Satz (gilt nur für **dieses** Board; abgelegt wird nur, wenn der Wert für **alle** Boards der Karte an ist; abgelegte Transkripte bleiben), Segment **„an · aus · Vorgabe (derzeit an|aus)“** nach `BoardEinrichten.html` mit dem geltenden Wert und seiner Quelle; **kein** „zuletzt gesetzt von … am …“ — die Antwort `{erfassen, quelle, vorgabe}` trägt weder Setzer noch Zeit (PO #82 (a), Artboard D0008 ohne diese Zeile; Nachtrag 2026-12-13); Wahl „an“/„aus“ → ein `PUT`, „Vorgabe“ → ein `DELETE` (Sendesperre nach A00105, Segment gesperrt während des Sendens), Zustand nach jedem Senden aus der Antwort (nicht optimistisch); Fehler 400/403/404 in Worten; Pfeiltasten im Segment; erreichbar für Administrator und Superadmin, Bearbeiter und Eingeladene sehen den Reiter nicht. Kein Fremdtext (X00013: keine Besonderheit). **Regel in zwei Sprachen**: die Worte `an | aus | vorgabe` und die Antwortform stehen je Seite einmal.

**Artboard** (liegt vor und ist freigegeben, PO #82 (5), Nachtrag 2026-12-13; ursprünglich: nötig, gestalter vor dem Bau der Oberfläche): D0008 „Einrichten · Transkripte“ (Vorgabe an, Vorgabe aus, eigener Wert an/aus, sendet, unbestätigt, 400/403/404, Laden, Ladefehler, live nachgeladen; 320 und 1280 px, hell und dunkel). Zur Zeit der Entscheidung enthielt D0008 keinen Abschnitt „Transkripte“.

## Entscheidung (Zusammenfassung)

1. **`PUT /api/boards/{slug}/transkripte` `{erfassen}` und `DELETE` an der Adresse des Lesewegs**, absolut, idempotent, 200 mit dem ganzen Zustand `{erfassen, quelle, vorgabe}` (neu additiv `vorgabe`).
2. **Keine Migration**; `BoardTranskriptwert` wird `UPDATE`/`INSERT`/`DELETE`; Besitzer `Transkripterfassung`; Setzer und Zeit in der Zeile.
3. **Nur Administrator oder Superadmin mit Sitzung**, kein Key; Folge 401 → 403 Key → 404 → 403 → 415 → 413 (1 KiB `PUT`) → 400; Sperrfolge Boardzeile → Wertzeile.
4. **Kriterium teilen**: I0082 am Lese-Weg, Abweisen in I0125.
5. **Kopierschritt unverändert**; Testhilfe wird ersetzt.
6. **Ereignis** `board.transkripte-gesetzt` `{alt, neu}`, Weckruf `board.transkripte-geaendert`.
7. **Eigener Reiter „Transkripte“** unter „Einrichten“ (nach „Berichte“, vor „Rechte“), Artboard zuerst (liegt vor).

## Konsequenzen

- Positiv: kleiner Schnitt ohne Migration; jede Eigenschaft hat einen Besitzer; I0125 findet Wert, Auflösung und Weg fertig vor; „zurück auf Vorgabe“ löscht, folgt also künftigen Vorgabewechseln.
- Kosten: zwei Verben an einer Adresse, ein Ereignis, ein Weckruf, ein Reiter.
- Nicht gelöst: der Reiter erfährt eine Änderung der Vorgabe erst beim nächsten Lesen (Fokus, Öffnen); die **Wirkung** ist bis I0125 nicht abnehmbar.
- Abhängigkeit im Bau: der `Boardeinstellungszugang` (ADR-0082, I0077) ist auf `main` (Nachtrag 2026-12-13); I0082 nutzt ihn, kein zweiter Zugang. Ring-Vorsicht (ADR-0054): `Transkripterfassung` ← `Boardkopie` (ruft `WertKopierenAsync`) und `Transkripterfassung` → Zugang; zeigt der Ring-Test R6 einen Ring, wird der Zugang am Host eingespeist (wie ADR-0082).
- Größe der API-Beschreibung (Nachtrag 2026-12-13): `PUT` und `DELETE` sind zwei neue Wege in `GET /api/endpunkte`; es gelten die Grenzen aus ADR-0090 (Karte #287, noch nicht auf `main`): Kurzform 24 576 Byte (Schwelle 22 118), Vollform 49 152 Byte; bis dahin 40 960 Byte (Schwelle 36 864) nach PO #80. Der Bericht des entwicklers nennt beide Formen vorher → nachher; keine Grenze wird still angehoben.
- Schreibweg mit Zugriffsgrenze ⇒ **schlanke Angriffsmatrix nötig** (Label `sicherheit`); sichtbare Änderung ⇒ Label `oberflaeche`.
- **Durchsetzung**: Beschreibungsprobe der Zugangsgrenze (A00063: `PUT`/`DELETE` ohne `.AuchMitKey()`, `GET` mit), Architekturtest „nur `Transkripterfassung` greift auf `dbo.BoardTranskriptwert` zu“, `Boardteile`-Wächter (Zeile besteht), Mutanten aus Entscheidung 3.

## Pre-Mortem

*Es ist drei Monate später und „Transkripte erfassen“ je Board hat Ärger gemacht, weil …*
- … ein Agent die Einstellung selbst umstellte (`.AuchMitKey()` am Schreibweg). Gegenmittel: Beschreibungsprobe, Angriffsmatrix; Früh-Indikator: Probe „Key schreibt → 403“ rot.
- … „zurück auf Vorgabe“ den Vorgabewert **kopierte**, und das Board nach dem Wechsel der Vorgabe still auf dem alten Wert blieb. Gegenmittel: `DELETE` löscht die Zeile (Mutant), Probe Vorgabe nach dem Zurücksetzen wechseln.
- … zwei Administratoren gleichzeitig setzten und eine Zeile doppelt entstand (500). Gegenmittel: Boardsperre vor dem Lesen, Haken-Probe in beiden Reihenfolgen.
- … der Reiter „Vorgabe (derzeit an)“ zeigte, obwohl der Superadmin sie schon umgestellt hatte, und ein Administrator auf „Vorgabe“ stellte und sich wunderte. Gegenmittel: Neuladen bei Öffnen, Fokus und Weckruf; die Antwort des Schreibwegs trägt die Vorgabe; Rest bleibt Inkauf (Konsequenzen).
- … niemand merkte, dass „aus“ nur das Ablegen abweist, aber der Wert schon gilt, weil I0125 noch fehlt. Gegenmittel: Kriterium geteilt, I0125 trägt die Wirkung; der erklärende Satz im Reiter nennt sie.
- … das Wort „aus“ eines Boards still in einer Kopie fehlte. Gegenmittel: Kopierschritt besteht, Akzeptanzzeile mit abweichendem Wert über den echten Weg.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Eigener Reiter „Transkripte“ unter „Einrichten“ (nach „Berichte“) oder Abschnitt in „Allgemein“?** Empfehlung: **eigener Reiter** (Wireframe führt ihn, „Berichte“ ist durch #80 (5) ausgeschlossen, „Allgemein“ trägt Titel und Adresse). Anordnung, nicht richtungsweisend.
2. **Soll die Antwort die Vorgabe der Instanz mitnennen (`vorgabe`), damit das Segment „Vorgabe (derzeit an)“ zeigen kann?** Empfehlung: ja (additives Feld, kein zweiter Aufruf, kein auseinanderlaufendes Bild).

(Kein weiterer Punkt ist offen: Rechte, Grenzen und Kopie folgen den Regeln des Hauses.)

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- **Kriterium von I0082 teilen** (Muster I0079–I0081): I0082 nimmt Setzen, Zurücksetzen und Auflösung am Lese-Weg ab: „Gegeben die Vorgabe der Instanz ‚an‘, wenn ein Administrator ‚Entwicklung‘ auf ‚aus‘ stellt, dann liefert `GET /api/boards/{slug}/transkripte` `erfassen: false, quelle: board`; ‚zurück auf Vorgabe‘ entfernt den eigenen Wert (`quelle: vorgabe`), und ändert der Superadmin danach die Vorgabe, folgt das Board; eine Kopie des Boards (I0084) trägt den eigenen Wert.“ Die Hälfte „wird ein Transkript … abgewiesen“ gehört **I0125** (dort als „ist eines der Boards aus, kommt 409“ schon geführt; I0125 Braucht I0082). Ohne Teilung bliebe I0082 bis I0125 nicht abnehmbar (Alternative: Rückweg `kriterium_fehlt`; Empfehlung: teilen).
- **`Braucht` ergänzen**: I0077 (Zugangsbaustein `Boardeinstellungszugang`); seit 2026-12-13 auf `main`, die Abhängigkeit ist erfüllt.
- **Zwei Features** nach „Schnittstellen“ (erst der Weg, dann die Seite): F-a Wert je Board über die API samt Ereignis, Weckruf, Kopie-Zeile (erfüllt das Kriterium allein), F-b Reiter „Transkripte“ (Artboard nötig; Label `oberflaeche`).
- **Bubbles** (Skizze): Wertregel `Transkriptwahl` (rein: Vorgabewort `an|aus|vorgabe`, strenger Boolean); Repository (`LiesBoardwertUnterSperre`, `SetzeBoardwert`, `LoescheBoardwert`); Interactors `BoardTranskriptSetzen` und `BoardTranskriptZuruecksetzen` über dem `Boardeinstellungszugang`; Endpunkte `PUT`/`DELETE` samt Beschreibung (`.Beschreibe`, `.Fehler`, A00121; 1 KiB) und `vorgabe` im Lese-Weg; Ereignisart und Weckruf; Treiber und Testfälle (`Transkriptbestand` ersetzen, B0964-Notiz); Wächter und Haken-Probe; Reiter. **Kein** Register-Eintrag, **keine** Migration, **kein** neuer Kopierschritt.
- Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0082.md` durch den security-reviewer vor dem Bau.

## Quellen / Bezüge

ADR-0047, ADR-0049, ADR-0054, ADR-0059, ADR-0064, ADR-0066, ADR-0073, ADR-0078, ADR-0082 (Karte #77), ADR-0084 (Karte #79), ADR-0085 (Karte #80), ADR-0086 (Karte #81); A00005, A00026, A00080, A00105, A00106, A00113, A00121, A00127, A00129, A00130; X00001, X00007, X00013; `Dokumentation/Auftrag/kanbanE-auftrag.md` (Abschnitte „Transkripte“, Rechte der Administratoren), `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html`; PO-Zeile #80 (5) in `AI-Team/po-entscheidungen.md`.
