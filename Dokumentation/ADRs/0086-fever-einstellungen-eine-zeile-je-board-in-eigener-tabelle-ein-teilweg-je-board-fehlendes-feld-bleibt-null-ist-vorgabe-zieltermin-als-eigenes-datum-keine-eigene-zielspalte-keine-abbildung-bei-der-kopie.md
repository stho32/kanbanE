# ADR-0086: Fever-Einstellungen — eine Zeile je Board in eigener Tabelle, ein Teilweg je Board (fehlendes Feld bleibt, `null` ist Vorgabe), Zieltermin als eigenes Datum, keine eigene Zielspalte, keine Abbildung bei der Kopie

**Status**: Akzeptiert — Frage 1 unten gilt nach Empfehlung bis zur Antwort des PO
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #81 I0081, Lauf 81-architekt-1)
**Kontext-Anforderung**: — (WBS I0081 „Fever-Einstellungen setzen“, D0008; PO #80 (2): keine eigene Zielspalte; DoD aus ADR-0066 Entscheidung 4; Vision/Auftrag, Abschnitt „Berichte → Projekt-Fever-Chart“)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build); Bestand am Quelltext von `main` und an den Architekturständen von `karte/79` (ADR-0084) und `karte/80` (ADR-0085) gelesen, Vorgänger kanbanD `R00078`, `R00080`, `R00166`, `R00170` und `src/modell/board.rs` gelesen. Vermutung, die der erste Bau-Test belegt: zwei gleichzeitige Teilsetzungen **verschiedener** Felder verlieren keines (Entscheidung 3, Mutant „Mischen ohne Boardsperre“).
**Ergänzt**: ADR-0049 (Verweise per Id; hier gibt es keinen), ADR-0064 (nur Sitzung), ADR-0066 (Kopierschritt, Wächter), ADR-0073 (Fehlerform), ADR-0078 (Zugang, Sperrfolge), ADR-0082/0083/0084 (gleicher Zugangsbaustein `Boardeinstellungszugang`, gleiche Weckruf-Regel, Bereich „Einrichten“), ADR-0085 (Lesestelle `Boardberichtsbasis`, „Erledigt heißt“ ist die Fever-Zielspalte; Reiter „Berichte“).

## Kontext

Kriterium (WBS I0081, Fassung nach PO #80 (2)): Gegeben ein Administrator, wenn er Puffer, Perzentil, Woche, Zonen, Auflösung und Zieltermin setzt und rasch zweimal hintereinander ändert, dann gilt der zuletzt gesetzte Stand, und das Projekt-Fever-Chart rechnet damit. Eine Kopie des Boards (I0084) trägt dieselben Fever-Einstellungen; Fever-Punkte je Tag werden nicht kopiert. Auftrag: das Chart zeigt je Tag Fortschritt gegen Pufferverbrauch bis zum Zieltermin vor den Zonen grün, gelb, rot; einstellbar sind Puffer, Perzentil, Woche, Zonen, Auflösung Tag/Woche/Monat; nur ein Administrator setzt sie, ein Agent nie (I0046).

**Bestand**:

| Frage | Befund | Fundstelle |
|---|---|---|
| Fever in kanbanE | gibt es nicht: keine Tabelle, kein Weg, kein Chart; I0146 (Chart, braucht I0081) ist `rot` | `Source/`, WBS |
| Zielspalte | **entfällt**: „Erledigt heißt“ aus I0080 ist die Fever-Zielspalte (PO #80 (2)); der Verweis samt Register-Eintrag und Kopie über die Abbildung steht in ADR-0085 | ADR-0085 Entscheidung 3, 6 |
| Projektstart | kanbanD hat eine eigene Einstellung „Projektstart“; kanbanE hat **„Rechnen ab“** (ADR-0085): das Chart beginnt dort (WBS I0146), ohne Wahl am ersten Tag mit einer Karte | WBS I0146, kanbanD R00078 |
| Zieltermin | kanbanD: einer der Termine (`target: true`, höchstens einer); kanbanE: Termine (ADR-0084, Karte #79) sind eine Tabelle mit Id, **nicht gebaut**; I0081 braucht in der WBS nur I0050, nicht I0079 | kanbanD R00078; ADR-0084 |
| Werte und Regeln | kanbanD (`Fieber::pruefen`): Puffer ≥ 1 Tag (leer = keiner), Perzentil 50/70/85/95 (Vorgabe 95), Woche 5 (Arbeitstage, Vorgabe) oder 7 (Kalendertage), Zonen Gelb (Vorgabe 10→70) und Rot (30→100) mit Grenzen 0–1000 und Gelb nicht über Rot, Auflösung 1/7/30 Tage (Vorgabe 1) | kanbanD `src/modell/board.rs` |
| Verlorene Änderung | kanbanD R00170: eine Einstellung ersetzt das **ganze** Objekt; drei schnelle Änderungen aus einem alten Stand ließen zwei Felder still verloren gehen — Abhilfe nur im Browser | kanbanD R00170 |
| Rechnen | die Einstellungen ändern in kanbanD **nur die Darstellung** (Puffer, Zieltermin, Perzentil, Woche, Zonen, Auflösung rechnen den Cache nicht neu; der Cache hält das Ende je Perzentil und Woche) | kanbanD R00078, R00080 |
| Zugang, Sperre, Kopie | `Boardeinstellungszugang`; Boardzeile nie geschrieben; `Boardteile` Wächter; `Spaltenabbildung` nur für Spaltenverweise | ADR-0078/0082/0085 |

**Kräfte / Szenarien (mit Maß)**:
1. **Nichts geht verloren** — zwei Änderungen kurz hintereinander (auch aus zwei Sitzungen) an **verschiedenen** Feldern bleiben beide; an **demselben** Feld gilt die später bestätigte (Probe: beide Reihenfolgen mit Haken, 0 verlorene Felder, 0 Verklemmungen, 50 Läufe).
2. **Eine Wahrheit, ein Lesen** — das Chart (I0146), das Portfolio (I0155 ff.) und die Einrichtungsseite lesen dieselbe Stelle; ein Board ohne Einstellung liefert die Vorgaben ohne Zeile (Probe: Lesestelle für neues Board, Bestandsboard, Kopie).
3. **Kein Orakel, keine Fremdeinrichtung** — wer das Board nicht sieht, erfährt nichts; wer es nur sieht, ändert nichts; ein Key liest und schreibt nie (Probe: Angriffsmatrix).
4. **Kopie trägt die Einstellung** — alle sieben Werte, Änderung an der Kopie lässt die Vorlage unverändert, keine Fever-Punkte (Probe: Akzeptanzzeile, Wächter).
5. **Nicht zu den Berichtsgrundlagen verklumpen** — Fever-Einstellungen ändern nur Darstellung und Schwellen, „Rechnen ab“ und „Erledigt heißt“ ändern, **was gezählt wird**; getrennte Besitzer, getrennte Weckrufe (Probe: Architekturtest „nur das Topic greift auf die eigene Tabelle zu“).

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Tabelle `dbo.BoardFever (BoardId PK/FK, Puffer INT NULL, Perzentil TINYINT NULL, Wochentage TINYINT NULL, GelbVon/GelbBis SMALLINT NULL, RotVon/RotBis SMALLINT NULL, Aufloesung TINYINT NULL, Zieltermin DATE NULL, Audit-Spalten)`, eine Zeile je Board, die Zeile entsteht beim ersten Setzen; `NULL` bei Perzentil, Wochentage, Zonen, Auflösung = Vorgabe, `NULL` bei Puffer und Zieltermin = nicht gesetzt.** Gewählt | Boardzeile bleibt ungeschrieben (ADR-0078); Wertregeln als `CHECK` (Perzentil in 50/70/85/95, Wochentage in 5/7, Auflösung in 1/7/30, Zonengrenzen 0–1000, je Zone beide Grenzen oder keine); eine Zeile = eine Lesung; ein Boardteil, ein Kopierschritt ohne Abbildung (kein Wert verweist auf eine Id); ändert sich eine Vorgabe, folgen alle Boards ohne eigenen Wert | eine Migration; die Zeile fehlt bei Boards ohne Wahl (Lesen mit `LEFT JOIN`) |
| B | Spalten in `dbo.BoardBerichtsbasis` (ADR-0085, `karte/80`) | eine Zeile für alle Berichtsgrundlagen, eine Lesung | koppelt die Migration dieser Karte an eine **ungebaute** Tabelle (`ALTER` auf einen Stand, den es noch nicht gibt, Reihenfolge-Zwang I0080 vor I0081); mischt Einstellungen, die ändern, **was** gezählt wird, mit solchen, die nur die Darstellung ändern (Szenario 5); der Architekturtest „nur das Topic `Berichtsbasis` greift zu“ und die Ereignisart wären nicht mehr eindeutig; I0081 braucht in der WBS nur I0050 |
| C | Zeile je Einstellung (`Schluessel`, `Wert`) | beliebig erweiterbar | Wertregeln nur im Code, Werte als Text, der Wächter sieht nichts (ADR-0085 Variante D) |
| D | Ein JSON-Text am Board oder in einer Zeile | ein Lesen | Wertregeln nur im Code; zwei Administratoren überschreiben einander den ganzen Text (Szenario 1 unlösbar); Kopie wäre Textkopieren |
| E | Zwei Tabellen (Werte und Zonen) | je Teil ein Besitzer | ein Zweck, immer zusammen gelesen; zwei Kopierschritte; kein Gewinn |

**Festlegungen zu A**: Besitzer ist das Board-Topic **`KanbanE.BL/Boards/Fever`** (neben `Berichtsbasis`, `Termine`, `Info`); Schreiber der Tabelle ist nur dieses Topic. **Werte**: `Puffer` ganze Zahl 1…3650, in **Tagen der gewählten Woche** (5 = Arbeitstage, 7 = Kalendertage); `Perzentil` 50, 70, 85, 95 (Vorgabe 95); `Wochentage` 5 oder 7 (Vorgabe 5, wie kanbanD; der Name des Feldes ist `wochentage`, damit „Woche“ als Auflösung nicht gemeint wird); Zonen als je zwei ganze Zahlen **0…1000** in Prozent, Vorgabe Gelb 10→70, Rot 30→100, **Gelb nicht über Rot** an beiden Enden (`GelbVon ≤ RotVon`, `GelbBis ≤ RotBis`); `Aufloesung` 1, 7, 30 Tage (API-Wörter `tag`, `woche`, `monat`; Vorgabe `tag`); `Zieltermin` ein Kalendertag (`DATE`, 2000-01-01 bis 2100-12-31, derselbe **eine** strenge Datumsparser des Hauses wie `Berichtsbasisdatum`, kein weiterer Nachbau). Die Vorgaben stehen an **einer** Stelle in BL (`Feverstandard`), nicht im Schema. Die Zeile bleibt stehen, wenn alle Werte zurückgesetzt sind (kein Löschen: „Zeile fehlt“ und „Zeile leer“ lesen sich gleich). Migration: nächste freie Nummer zum Bauzeitpunkt **über alle Zweige** (`karte/77` hat `0039`, `karte/79` und `karte/80` bringen je eine), nur `CREATE TABLE`, **kein Rückfüllen**.

### Entscheidung 2 — Zieltermin

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigenes Datum `Zieltermin` in `BoardFever`.** Gewählt (nach Empfehlung, Frage 1) | I0081 hängt nur an I0050 und baut sofort; kein Verweis, also keine Löschregel, keine Abbildung, kein Wettlauf mit dem Entfernen eines Termins; Kriterium „Zieltermin setzen“ ist für sich prüfbar; Kopie ohne Sonderfall | das Datum kann von einem Termin „Release“ aus „Wie lange noch“ abweichen (zwei Stellen für dasselbe Wort); die Seite schwächt das ab (Sollte: „aus Termin wählen“ **kopiert** das Datum, speichert keinen Verweis, sobald I0079 gebaut ist) |
| B | Verweis `ZielterminId` auf `dbo.BoardTermin` (ADR-0084), wie kanbanD („einer der Termine“) | eine Wahrheit: der Termin „Release“ ist Linie und Ziel; Datum ändern wirkt im Chart | I0081 braucht I0079 (in der WBS nicht so); `Boardteile` von ADR-0084 sagt „keine Abbildung nötig“ — wird falsch, I0079 müsste eine Terminabbildung liefern (Änderung am Stand von `karte/79`); Löschen eines Ziel-Termins braucht eine Regel (409 oder still zurücksetzen) und eine Wettlaufprobe; zwei ungebaute Besitzer koppeln |
| C | Kennzeichen „ist Ziel“ am Termin (`target`, höchstens einer, kanbanD-Weg) | eine Wahrheit, kein Verweis | schreibt die Tabelle des Besitzers I0079 aus I0081; „höchstens einer“ ist eine zweite Regel an dessen Sperrfolge; Kopie in zwei Schritten |

**Gewählt A**; B ist die Alternative, falls der PO „der Zieltermin ist immer ein Termin“ will — Folge dann: I0081 braucht I0079, ADR-0084 E6 bekommt die Terminabbildung, `ZielterminId` wird `Einstellung` im Register (Zählung für „Termin entfernen“ → `409 termin.in-verwendung`), und diese Entscheidung ändert sich (Fremdschlüssel statt Datum). Der Gesamtstand bleibt über die Lesestelle gleich (`zieltermin` als Datum), der Weg `PATCH` nähme `zielterminId`.

### Entscheidung 3 — Wege

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Ein `PUT …/fever` mit allen Feldern ersetzt den Stand (kanbanD) | ein Aufruf, einfach | **genau der Fehler aus kanbanD R00170**: wer aus einem alten Stand das ganze Objekt sendet, überschreibt fremde und eigene frühere Änderungen; die Abhilfe liegt dort im Browser, der Agent an der API ist ungeschützt; mit `version` würde jede zweite schnelle Änderung abgewiesen (das Kriterium verlangt „der zuletzt gesetzte Stand gilt“) |
| B | Ein `PUT` je Einstellung (sechs Wege: Puffer, Perzentil, Wochentage, Zonen, Auflösung, Zieltermin) | Muster ADR-0085, absolute Werte | sechs Wege, sechs Beschreibungen, sechs Ereignisarten für **ein** Formular; Zonenregel „Gelb nicht über Rot“ liegt zwischen zwei Wegen, der Zustand dazwischen ist ungültig |
| **C** | **Ein `PATCH /api/boards/{slug}/fever` mit Teilkörper: nur die genannten Felder werden gesetzt, ein fehlendes Feld bleibt, `null` setzt auf die Vorgabe (Puffer und Zieltermin: nicht gesetzt) zurück; Antwort 200 mit dem ganzen Zustand.** Gewählt | je Handlung ein Weg (eine „Fever-Einstellung ändern“); zwei Änderungen **verschiedener** Felder verlieren einander nie, auch ohne Sorgfalt des Aufrufers (Szenario 1 ist eine Eigenschaft des Servers, nicht des Browsers); die Zonenregel prüft den **zusammengeführten** Stand in einer Transaktion; ein Ereignis je Handlung; der Weg `PATCH` mit Teilkörper hat im Haus Vorbild (`Aufgabenaenderungsendpunkt`) | der Server muss „fehlt“ von `null` unterscheiden (`JsonElement.TryGetProperty`, strenger Leser); die Beschreibung des Weges nennt Teilsemantik |

**Gewählt C.** Körper (1024 Byte, ein JSON-Objekt, mindestens ein Feld, unbekannte oder doppelte Felder → `400 anfrage.ungueltig`): `puffer` (ganze JSON-Zahl 1…3650 oder `null`), `perzentil` (50, 70, 85, 95 oder `null`), `wochentage` (5, 7 oder `null`), `gelb` und `rot` (je `{"von": n, "bis": n}` mit ganzen Zahlen 0…1000, beide Felder Pflicht, oder `null`), `aufloesung` (`"tag" | "woche" | "monat"` oder `null`), `zieltermin` (`"yyyy-MM-dd"` streng oder `null`). `1.0`, Text, `true` statt Zahl → 400. Unter der Boardsperre wird gelesen, gemischt, geprüft (Gelb ≤ Rot **am zusammengeführten Stand**: `400 fever.zonen-ungueltig`) und geschrieben; eine Handlung, die den Stand nicht ändert, schreibt nichts, meldet nichts und antwortet 200. **Wer „rasch zweimal hintereinander ändert“**: beide Handlungen laufen nacheinander unter derselben Boardsperre; der Endstand ist der der später bestätigten Handlung **je Feld**, jede Antwort trägt den Stand nach ihrer Handlung. Der Browser braucht keine Schreibreihe mit Stand aus der letzten Antwort, um nichts zu verlieren (die Klasse R00170 entfällt); er zeigt weiter den Zustand der Antwort, nicht den eigenen Wunsch.

### Entscheidung 4 — Lesen

**Eigener Weg `GET /api/boards/{slug}/fever` für jeden, der das Board sieht (auch Eingeladene und Keys) und eine Lesestelle `Boardfever.LiesAsync(boardId)`** in BL (eine Anweisung, `LEFT JOIN`, Vorgaben aufgelöst; nicht im Boardlesen, der heiße Pfad bleibt schlank; ein Agent liest die Einstellungen für eigene Auswertungen). Antwort: `{puffer, perzentil, wochentage, gelb: {von, bis}, rot: {von, bis}, aufloesung, zieltermin, vorgabe: ["perzentil", …]}`; `vorgabe` nennt die Felder, die der Vorgabe folgen (die Seite zeigt „Vorgabe“ statt eines scheinbar gesetzten Wertes). Nicht sichtbar, gelöscht, archiviert: `404 board.nicht-gefunden`.

**Regel für alle Leser**: I0146 (Chart), die Portfolio-Interactions und die Seite lesen **nur** über `Boardfever.LiesAsync` und `Boardberichtsbasis.LiesAsync` (ADR-0085; dort „Rechnen ab“ als Beginn und „Erledigt heißt“ als Zielspalte — **diese Entscheidung speichert beides nicht**); kein Bericht speichert die Werte als Schlüssel oder Kopie; Architekturtest: nur das Topic `Fever` greift auf `dbo.BoardFever` zu.

**Rechenvertrag für I0146** (gerechnet wird dort, nicht hier): (a) Beginn des Charts ist „Rechnen ab“, ohne Wahl der erste Tag mit einer Karte; Fortschritt zählt die Ankunft in „Erledigt heißt“ (ADR-0085); (b) Gesamtdauer D = Dauer von Beginn bis `zieltermin` in der Einheit `wochentage`, Arbeitsbereich W = D − Puffer; ein Board ohne `zieltermin` oder ohne `puffer` hat **keinen Punkt** („ohne Fever-Einstellung“, Auftrag Portfolio); Puffer ≥ D ist ein Zustand, den das Chart benennt, keiner, den dieser Weg abweist (D hängt von „Rechnen ab“ und vom Verlauf ab, nicht vom Körper); (c) **Empfehlung für den Prüfpunkt von ADR-0085 E7**: die gespeicherten Punkte je Tag halten das prognostizierte Ende **je Perzentil und Woche** (wie kanbanD); Puffer, Zieltermin, Zonen und Auflösung entstehen erst beim Lesen — dann macht **keine** Änderung aus dieser Entscheidung gespeicherte Punkte ungültig, nur die Berichtsbasis tut es; „Puffer vorschlagen“ (1/3 der Gesamtdauer) braucht den Beginn und gehört I0146.

### Entscheidung 5 — Recht, Zugang, Abweisungsfolge, Nebenläufigkeit

Nur Sitzung, nur Administrator des Boards oder Superadmin; **kein** `.AuchMitKey()` am `PATCH` (ADR-0064; I0046); `GET` mit Key erlaubt. Zugang: `Boardeinstellungszugang`; keine eigene Sperre auf `dbo.Board`.

Folge: 401 → Key `403 anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board, auch für unbekannte Slugs) → Pfad (`slug`, Punktsegmente A00129/A00130) → Board nicht sichtbar, gelöscht, archiviert `404 board.nicht-gefunden` → sichtbar ohne Administrator `403 recht.fehlt` → `415 anfrage.kein-json` → `413 anfrage.zu-gross` → Körper `400 anfrage.ungueltig` → Werte in fester Reihenfolge Puffer, Perzentil, Wochentage, Zonen (Form und Bereich), Auflösung, Zieltermin: `400 fever.puffer-ungueltig`, `fever.perzentil-ungueltig`, `fever.wochentage-ungueltig`, `fever.zonen-ungueltig`, `fever.aufloesung-ungueltig`, `fever.zieltermin-ungueltig` → unter der Sperre Gelb ≤ Rot am zusammengeführten Stand (`400 fever.zonen-ungueltig`, dieselbe Meldung) → Erfolg. Kein Verweis auf eine fremde Id, daher **kein** `404 spalte.nicht-gefunden`, kein Eintrag im Register `Spaltenverweise`, kein `409`. **Körper-Grenze** (Projektregel „Body-Grenze vor dem Bau“): **1024 Byte**, geprüft vor dem Puffern; Grenzprobe fürs Gate: Content-Length und chunked über der Grenze → `413`, nichts geschrieben.

**Sperrfolge**: Boardzeile (`UPDLOCK, ROWLOCK`, im Zugang) → Zeile `BoardFever` lesen (mit `UPDLOCK`) → `INSERT` oder `UPDATE`; die Boardzeile wird nie geschrieben, keine weitere Sperre eines anderen Besitzers (Muster `atomar-pruefen-und-schreiben`: die Voraussetzung — der gelesene Stand — steckt in der Sperre vor der Lesung). **Mutant, der rot werden muss**: Lesen und Mischen **ohne** Boardsperre → zwei gleichzeitige Setzungen verschiedener Felder verlieren eine (Haken im Setzen zwischen Lesen und Schreiben, beide Reihenfolgen, 50 Läufe); zweiter Mutant: ein fehlendes Feld wird wie `null` behandelt (setzt zurück). **Deterministische Probe mit Haken**, nicht nur Threads (`gemeinsam/gelerntes.md`, Prüfen-dann-Handeln).

### Entscheidung 6 — Duplizieren (DoD aus ADR-0066)

`Boardteile` bekommt `dbo.BoardFever` → `KopierterBoardteil` (Schritt `FeverKopierenAsync`, Besitzer `Boards/Fever`; kopiert alle sieben Werte unverändert, ersetzt `BoardId`, Audit durch den Kopierer; **eine `INSERT … SELECT`-Anweisung, keine Abbildung nötig**, weil nichts auf eine Id im Board verweist — die Zielspalte trägt „Erledigt heißt“ (ADR-0085) und kommt über die Abbildung dort; nur wenn die Vorlage eine Zeile hat). Zeile im Wächter-Fixture mit **allen sieben Werten gesetzt und abweichend von der Vorgabe** (damit „kopiert“ von „Vorgabe“ unterscheidbar ist); Akzeptanzzeile „Kopie trägt die Einstellung“ (gleiche Werte, Änderung an der Kopie lässt die Vorlage unverändert, Vorlage ohne Einstellung → Kopie ohne). `BleibtBeimLoeschenWeil`: „Die Einstellung bleibt gespeichert und ist unwirksam; sie hält nichts fest.“ **Fever-Punkte je Tag** (Tabelle von I0146) tragen `NichtKopiert` mit Grund „sind Messungen dieses Boards, die Kopie beginnt ohne Verlauf“ — der Eintrag gehört I0146 und macht den Wächter beim Bau rot, solange er fehlt.

### Entscheidung 7 — Ereignisse und Live

`BoardEreignis` bekommt **eine** Art `board.fever-gesetzt` mit `{alt, neu}` nur für die **geänderten** Felder (Werte als Zahlen, Wörter, Datum oder leer; keine Namen, keine Ids); je Handlung genau eine Zeile in derselben Transaktion; eine unveränderte Handlung schreibt nichts. Nach dem Commit meldet der Verteiler `board.fever-geaendert`, Rahmen **ohne** Inhalt; offene Sichten (Einrichten · Berichte, später das Chart) laden den Lese-Weg neu. Protokoll: `board.fever gesetzt boardId=… felder=puffer,zieltermin` (Feldnamen, nie Werte; X00001).

### Entscheidung 8 — Oberfläche

- **Abschnitt „Fever-Chart“ im Reiter „Berichte“ unter „Einrichten“** (D0008; [A00140](A00140-berichte-reiter-der-oberflaeche.md) lässt den Platz, der Rahmen PO #80 (5) zeichnet ihn nicht): unter „Rechnen ab“ und „Erledigt heißt“ ein Abschnitt mit **Puffer** (Zahl in Tagen, leer = kein Puffer; die Einheit nennt die Woche daneben), **Perzentil** (Auswahl 50/70/85/95), **Woche** (5 Arbeitstage / 7 Kalendertage), **Zonen** (Gelb von/bis, Rot von/bis, Vorgabe sichtbar), **Auflösung** („Tag“, „Woche (alle 7 T)“, „Monat (30 T)“) und **Zieltermin** (Datumsfeld `TT.MM.JJJJ`, Tastaturweg, leer = keiner); ein „Speichern“ für den Abschnitt (sendet **nur die geänderten** Felder als ein `PATCH`), „Zurücksetzen“ je Feld (`null`); Zustand nach jedem Senden aus der Antwort (nicht optimistisch); Hinweis, wenn der Zieltermin vor „Rechnen ab“ liegt (reine Anzeige, kein Fehler); Fehler 400/403 in Worten (`fever.zonen-ungueltig` am Zonenfeld). Kein Fremdtext, daher keine Besonderheit nach X00013. Erreichbar für Administrator und Superadmin.
- **Regel in zwei Sprachen**: Wertebereiche (Puffer, Zonen, Perzentil-Liste, Datumsbereich) und das strenge Datumsformat gelten im Browser und auf dem Server; die Abnahme proben mit dem größten und kleinsten zulässigen Wert **beider** Seiten (`gemeinsam/gelerntes.md`); die Listen (Perzentile, Wochentage, Auflösungen) stehen je Seite **einmal** (Muster `eine-regel-zwei-laufzeiten`).
- **Artboard nötig (gestalter, vor dem Bau der Oberfläche; Freigabe product-owner)**: D0008 „Einrichten · Berichte“ um den Abschnitt „Fever-Chart“ erweitern (Vorgabe, gesetzt, Zonen ungültig, Zieltermin vor Beginn, sendet, 400-/403-Fälle, Ladefehler, live nachgeladen; 320 und 1280 px, hell und dunkel). Das freigegebene Artboard der Seite „Berichte“ ändert sich nicht.

## Entscheidung (Zusammenfassung)

1. **Tabelle `dbo.BoardFever`**, eine Zeile je Board (entsteht beim ersten Setzen), sieben Werte, `NULL` = Vorgabe (Puffer und Zieltermin: nicht gesetzt); Besitzer das Topic `Boards/Fever`; Boardzeile bleibt ungeschrieben; **keine Zielspalte** (PO #80 (2)), **kein Projektstart** („Rechnen ab“ ist er).
2. **Zieltermin ist ein eigenes Datum**; Verweis auf einen Termin ist die Alternative (Frage 1).
3. **Ein Teilweg `PATCH /api/boards/{slug}/fever`**: genannte Felder gesetzt, fehlende bleiben, `null` setzt zurück; Mischen und Prüfen unter der Boardsperre; unveränderte Handlung schreibt nichts; 200 mit dem ganzen Zustand.
4. **Lesen** über `GET /api/boards/{slug}/fever` für jeden, der das Board sieht, und die eine Lesestelle `Boardfever.LiesAsync`; Rechenvertrag für I0146.
5. **Nur Administrator oder Superadmin mit Sitzung**, kein Key; Folge 401 → 403 Key → 404 Board → 403 Recht → 415 → 413 (1 KiB) → 400 → 400 Zonen am gemischten Stand; Sperrfolge Boardzeile → Zeile `BoardFever`.
6. **Duplizieren** kopiert die Zeile in einer Anweisung ohne Abbildung; Fever-Punkte nicht.
7. **Ereignis** `board.fever-gesetzt` (nur geänderte Felder, Alt und Neu), Weckruf `board.fever-geaendert` ohne Inhalt.
8. **Oberfläche**: Abschnitt „Fever-Chart“ im Reiter „Berichte“, Artboard zuerst.

## Konsequenzen

- Positiv: die verlorene Änderung (kanbanD R00170) ist am Server ausgeschlossen, nicht erst im Browser; I0081 baut ohne I0079 und ohne I0080 (der Reiter „Berichte“ ist die gemeinsame Heimat, aber die API steht für sich: Feature „über die API“ erfüllt das Kriterium allein, die Seite folgt); die Kopie braucht keine Abbildung; I0146 findet Lesestelle, Vorgaben und Rechenvertrag fertig vor.
- Kosten: eine Migration, eine Tabelle, ein Boardteil, ein Schreibweg mit Teilsemantik, ein Lese-Weg, ein Abschnitt der Seite.
- Nicht gelöst: Zieltermin und Termin „Release“ können auseinanderlaufen (Frage 1); Puffer ≥ Gesamtdauer ist Sache des Charts (I0146); das Neurechnen gespeicherter Punkte bleibt Prüfpunkt von ADR-0085 (hier empfohlen: gar nicht nötig, Entscheidung 4 (c)).
- Schreibweg mit Zugriffsgrenze ⇒ **schlanke Angriffsmatrix nötig** (Label `sicherheit`; kein Verweis auf eine fremde Id, daher kleiner als bei I0080); sichtbare Änderung ⇒ Label `oberflaeche` (Abschnitt im Reiter „Berichte“).
- **Durchsetzung**: Schemawächter (`Boardteile` kennt die Tabelle), Architekturtest „nur das Topic `Fever` greift auf `dbo.BoardFever` zu“, Beschreibungsprobe der Zugangsgrenze (A00063: `PATCH` ohne `.AuchMitKey()`, `GET` mit), Wertetabelle der Vorgaben an einer Stelle.

## Pre-Mortem

*Es ist drei Monate später und die Fever-Einstellungen haben Ärger gemacht, weil …*
- … zwei Administratoren oder ein Agent und die Seite Felder überschrieben, ohne es zu merken. Gegenmittel: Teilkörper, Mischen unter der Boardsperre, Ereignis mit Alt und Neu je geändertem Feld (Früh-Indikator: Probe „zwei Felder gleichzeitig“ rot).
- … ein fehlendes Feld als „zurücksetzen“ gelesen wurde und Puffer still verschwand. Gegenmittel: strenger Leser (fehlt ≠ `null`), Mutant, Testfall „nur Perzentil senden lässt Puffer stehen“.
- … Zieltermin und Termin „Release“ verschieden waren und niemand wusste, welcher gilt. Gegenmittel: das Chart nennt in der Kopfleiste den Zieltermin mit Datum (I0153); Sollte: „aus Termin wählen“ kopiert; PO-Frage 1.
- … Gelb über Rot gesetzt wurde, weil zwei Wege je eine Zone prüften. Gegenmittel: Prüfung am gemischten Stand unter der Sperre, ein Weg.
- … die Kopie Fever-Punkte der Vorlage trug oder die Einstellung nicht. Gegenmittel: `Boardteile`-Eintrag, Wächter, Fixture mit abweichenden Werten, I0146 trägt `NichtKopiert` für seine Tabelle.
- … ein Agent die Einstellung änderte (`.AuchMitKey()` am `PATCH`). Gegenmittel: Beschreibungsprobe A00063, Angriffsmatrix.
- … Browser und Server verschiedene Grenzen kannten (Puffer 3650, Zonen 1000, Datum 2100). Gegenmittel: Grenzprobe beider Seiten, Listen je Seite einmal.
- … eine spätere Fassung doch eine Spalte speicherte (eigene Zielspalte). Gegenmittel: PO #80 (2) und diese Entscheidung; käme sie doch, gelten Register-Eintrag und Akzeptanzzeile 409 aus ADR-0078 wieder.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Ist der Zieltermin des Fever-Charts ein eigenes Datum der Einstellung oder einer der Termine des Boards?** Empfehlung: **eigenes Datum** — I0081 hängt dann nur am Board (nicht an I0079), und „Zieltermin“ lässt sich ohne Termine setzen und prüfen; die Seite bietet später „aus Termin wählen“ als Kopie an (Sollte). Alternative: Verweis auf einen Termin (wie kanbanD): eine Wahrheit mit der Linie in „Wie lange noch“, aber I0081 braucht I0079, und ein Termin lässt sich dann nicht mehr entfernen, solange er Ziel ist. Richtungsfrage (berührt das Zusammenspiel von Termin und Fever), daher an den PO.

(Kein weiterer Punkt ist offen: Wertebereiche und Vorgaben übernehmen kanbanD; „Rechnen ab“ ersetzt den Projektstart nach der WBS-Fassung von I0146.)

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- **Kriterium von I0081**: die Fassung aus PO #80 (2) bleibt; an der Schnittstelle „Fever-Einstellungen setzen“ ist sie nach dem Muster I0079/I0080 am **Lese-Weg** abnehmbar: „… dann liest `GET /api/boards/{slug}/fever` den zuletzt gesetzten Stand mit allen sechs Werten zurück; zwei Setzungen verschiedener Felder kurz hintereinander bleiben beide; die Kopie des Boards trägt dieselben Werte; **das Chart rechnet damit**“ — der letzte Halbsatz („rechnet damit“) ist ohne I0146 (rot) nicht prüfbar und gehört I0146 (Braucht I0081 schon). Empfehlung: aufteilen wie bei I0079/I0080, nicht zurück.
- **Zwei Features nach „Schnittstellen“** (erst der Weg, dann der Dialog): F-a Kern über die API samt Lesestelle, Kopie und Weckruf — erfüllt das Fertig-Kriterium allein —, F-b Abschnitt „Fever-Chart“ im Reiter „Berichte“ (Artboard-Erweiterung nötig; Braucht F0096 aus I0080, sonst Reiter „Berichte“ eigenständig anlegen). I0081 braucht **nicht** I0080 oder I0079 für F-a.
- **Bubbles** (Skizze): Migration; Wertregeln (`Feverpuffer`, `Feverperzentil`, `Feverwochentage`, `Feverzone`, `Feveraufloesung`, `Fevertermin` über den einen Datumsparser); Repository `Boards/Fever` (Lesen, Teilsetzen unter Sperre, Kopieren); Interactor über `Boardeinstellungszugang`; Endpunkte samt Beschreibung (`.Beschreibe`, `.Fehler`, A00121; 1 KiB; `PATCH` ohne Key, `GET` mit); Eintrag `Boardteile`; Ereignisart und Weckruf; Vorgabentabelle `Feverstandard`; Treiber, Testfälle, Wächter; Akzeptanzzeile „Kopie trägt die Einstellung“; Wettlaufprobe mit Haken. **Kein** Register-Eintrag, **keine** Zeile „409 `spalte.in-verwendung`“.
- I0146: Prüfpunkte Entscheidung 4 (Rechenvertrag, Punkte je Perzentil und Woche, `NichtKopiert`-Eintrag der Punkte-Tabelle).

## Quellen / Bezüge

ADR-0049, ADR-0064, ADR-0066, ADR-0073, ADR-0078, ADR-0082 (Karte #77), ADR-0083 (Karte #78), ADR-0084 (Karte #79), ADR-0085 (Karte #80); A00113, A00127, A00129, A00130, A00137 (Karte #79), A00139 und A00140 (Karte #80); X00001, X00007; `Dokumentation/Auftrag/kanbanE-auftrag.md` (Berichte → Projekt-Fever-Chart, Portfolio-Fever-Chart); kanbanD `Anforderungen/R00078`, `R00079`, `R00080`, `R00166`, `R00170`, `src/modell/board.rs` (`Fieber::pruefen`).
