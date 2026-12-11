# ADR-0078: Spalten einrichten — ein Weg je Handlung unter der Sperre der Boardzeile, die Spalte behält ihre Id, Ordnen per Stelle mit dichter Position, Entfernen nur ohne Plätze und weich, Obergrenze 50, Name eindeutig, nur Administrator mit Sitzung

**Status**: Akzeptiert — Fragen 1–5 an den PO unten gelten nach Empfehlung bis zur Antwort
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #75, Lauf 75-architekt-1)
**Kontext-Anforderung**: — (WBS I0075 „Spalten anlegen, umbenennen, ordnen und entfernen“, D0008 Board einrichten; Vision Leitplanken 3, 4, 12; ADR-0066 Entscheidung 3 Regel für Schreiber von Spalten; I0243 Ziele der Menüeinträge)
**Erprobt durch**: nichts gebaut (Auftrag „keine Builds“); Bestand am Quelltext von `karte/75` (= `main` 5d04a24f) gelesen. Zwei Annahmen sind Vermutung und werden am Bau als erste Tests belegt: (a) eine einzige mengenorientierte `UPDATE`-Anweisung auf `Position` verletzt `UX_Spalte_AktivePosition` nicht (Entscheidung 3), (b) die Sperrfolge Board → Spalte → Platz schließt das Zusammentreffen von Entfernen und Karten-Schreiben (Entscheidung 5).
**Ergänzt**: ADR-0013 (`Spalte.Id` ist die Identität, entfernt wird nur markiert), ADR-0022 (Sperre je Board), ADR-0049 (Werte per Id), ADR-0065 (Muster Umbenennen), ADR-0066 (Regel für Schreiber von Spalten; Obergrenze statt Annahme 100), ADR-0073 (Fehlerform), ADR-0075 (Ziele von I0243)

## Kontext

Das Fertig-Kriterium: Gegeben die Spalte „Prüfung“ mit Spaltenwechseln, wenn ein Administrator sie in „Review“ umbenennt, verschiebt und eine leere Spalte entfernt, dann zählen frühere Wechsel nach „Prüfung“ zu „Review“, die Reihenfolge gilt auf dem Board, und eine Spalte mit Karten lässt sich nicht entfernen; ein Benutzer mit Bearbeitungsrecht bekommt 403.

**Bestand (Quelltext `karte/75`, gelesen 2026-12-11)**:

| Frage | Befund |
|---|---|
| Tabelle | `dbo.Spalte (Id IDENTITY, BoardId FK, Name NVARCHAR(200), Position INT CHECK > 0, Angelegt-/Geändert-Audit, EntferntAm NULL)`; `UX_Spalte_AktivePosition` eindeutig auf `(BoardId, Position) WHERE EntferntAm IS NULL` (`0003_boards.sql`). Keine Migration nötig: Name, Position, Audit und die Entfernt-Markierung sind da. |
| Verweise auf die Spalte | `dbo.Platz.SpalteId` (FK); `Spaltenwechsel.VonSpalteId/NachSpalteId` und `BoardEreignis` **ohne** FK (anhängend, `INSTEAD OF`-Trigger). Berichte lesen den Namen also immer über die Id. |
| Wer schreibt | Nur `Boards`: `StandardspaltenEinfuegenAsync` (drei Spalten beim Anlegen), `SpaltenKopierenAsync` (Duplizieren). Kein `UPDATE` und kein Entfernen heute. |
| Wer liest | `BoardleseRepository` (`EntferntAm IS NULL`, `ORDER BY Position`, **Abschluss = höchste aktive Position**, `MAX(Position) OVER ()`), `PlatzRepository` (Zielspalte `EntferntAm IS NULL`), Duplizieren. Lücken in `Position` stören keinen Leser. |
| Sperren | Karte bewegen: Boardzeile `UPDLOCK, ROWLOCK`, dann Zielspalte `HOLDLOCK` (ADR-0022). Aufgabe anlegen: Boardzeile `HOLDLOCK`, Spalte `HOLDLOCK` (`LiesGewaehlteSpalte`). Platz-Lesungen des Bewegens `READCOMMITTEDLOCK` (ADR-0031). Umbenennen, Kreis, Rechte, Archivieren, Duplizieren: Boardzeile `UPDLOCK, ROWLOCK`. |
| Fehlerform | ADR-0073: `{fehler}` mit Code `<thema>.<grund>`; Zusatzfelder nur aus der festen Liste (X00004). Pfadzahlen als Text, 400 `spalte.ungueltig` bei ungültiger Form. |
| Oberfläche | D0008 „Board einrichten“ trägt den Reiter „Spalten“ als deaktivierten Platzhalter (`D0008.dc.html`); das Spaltenmenü (I0058, `A00124`) zeigt „Spalte nach links/rechts“ und „Spalten einrichten“ erst, wenn sie ein Ziel haben (I0243, ADR-0075 Entscheidung 2). |
| Nachbarn mit Spaltenverweisen | I0076 (Einstellungen je Spalte), I0080 („Erledigt heißt“), I0081 (Fever-Zielspalte) kommen nach I0075 und verweisen mit der Spalten-Id; ADR-0066 Entscheidung 4 hält sie über Wächter und Abbildung im Duplizieren. |

**Qualitätsziele mit Szenario**

1. **Identität** — Ein Administrator benennt „Prüfung“ in „Review“ um und ordnet die Spalte neu; alle `Spaltenwechsel`, `Platz`-Zeilen und Ereignisse der Spalte gelten unverändert für dieselbe Id. Maß: 0 geänderte Zeilen in `Spaltenwechsel`, `Platz`, `BoardEreignis`; `Spalte.Id` unverändert; ein Bericht über Zeiträume vor dem Umbenennen nennt „Review“.
2. **Keine verwaiste Karte** — Läuft „Spalte entfernen“ gleichzeitig mit „Karte in diese Spalte bewegen“ oder „Karte in diese Spalte anlegen“, endet genau eine der beiden Handlungen mit einer Abweisung; nie zeigt ein `Platz` auf eine entfernte Spalte. Maß: Verschränkungsprobe, 0 Platzzeilen auf `EntferntAm IS NOT NULL` nach jedem Lauf (50 Läufe je Seite).
3. **Gleicher Stand für alle** — Nach einer Änderung der Spalten zeigt jede offene Sicht desselben Boards innerhalb einer Weckrufzeit die neue Reihenfolge und die neuen Namen; ein Eingeladener erfährt nichts außer dem, was er ohnehin sieht. Maß: Weckruf nach dem Commit, Rahmen ohne Name.
4. **Eingegrenzt** — Ein Board hat höchstens 50 aktive Spalten; Ordnen, Anlegen und Entfernen kosten eine feste Zahl Anweisungen unabhängig von der Spaltenzahl. Maß: Anweisungszählung bei 3 und bei 50 Spalten gleich.
5. **Nur wer darf** — Ein Bearbeiter bekommt 403, ein nicht Sichtbarer 404 (byte-gleich zu „unbekannt“), ohne dass eine Zeile geschrieben wird.

## Optionen

### Entscheidung 1 — Wege der Handlungen

| | Variante | Stärke | Benannte Schwäche |
|---|---|---|---|
| A | **Ein Weg je Handlung** (`POST …/spalten`, `PUT …/spalten/{id}/name`, `PUT …/spalten/{id}/stelle`, `DELETE …/spalten/{id}`). Gewählt | ein Recht, eine Regel, ein Ereignis je Weg; Muster `…/titel`, `…/archivierung`; Beschreibung und Fehlercodes je Handlung genau; Agenten-Sperre (I0046) je Weg abtastbar | vier Wege statt einem; kein „alles auf einmal“ |
| B | **Ein Weg `PUT …/spalten`** mit der ganzen Liste (`[{id?, name}]` in Reihenfolge): legt neue an, benennt um, ordnet, entfernt die fehlenden | eine Anfrage richtet ein ganzes Board ein; passt zu einer „Speichern“-Seite | Entfernen ist implizit (eine fehlende Id löscht): ein veralteter Stand der Seite entfernt oder legt an, was jemand anders gerade tat; Rechte- und Leerprüfung je Spalte in einem Weg; Fehlercode je Zeile nötig (kein `feld` erlaubt, ADR-0073); eine Anfrage trägt bis 50 Namen |
| C | **`PATCH …/spalten/{id}`** mit `{name?, position?}` | wenige Wege | zwei Handlungen mit zwei Regeln in einer Anfrage, ein Teilerfolg ist nicht zu vermeiden; das Ereignis müsste beides tragen |
| D | **Form wie Karten** (`POST …/spalten/bewegen` mit `{spalte, index}`) | gleiche Form wie `POST …/bewegen` | `POST` ohne neue Ressource verwischt, welche Handlung läuft; Ordnen ist idempotent-setzend und gehört zu `PUT` |

**Festlegung A.** Alle vier Wege nur für Administrator des Boards und Superadmin, nur Sitzung (Entscheidung 8).

### Entscheidung 2 — Identität, Name, Eindeutigkeit, Obergrenze

- **Identität**: `Spalte.Id` ist die Identität; Umbenennen schreibt nur `Name` (plus `GeaendertAm`, `GeaendertVonBenutzerId`), Ordnen nur `Position`, Entfernen nur `EntferntAm`. Nichts wird kopiert, umgehängt oder neu angelegt. Es gibt **keinen** Weg „Spalte in eine andere umwandeln“; „Prüfung → Review“ ist eine Umbenennung.
- **Namensregel**: Einzeiler nach `Fremdtext.Einzeiler` (NFC, getrimmt, keine Steuerzeichen, ADR-0052), 1–100 Codepunkte (`NVARCHAR(200)` fasst 100 Codepunkte immer). `spalte.name-leer`, `spalte.name-zu-lang`, `spalte.name-ungueltig` (400). Ein Name ohne Buchstaben oder Ziffern ist erlaubt (anders als der Boardtitel braucht der Name keine Adresse).
- **Eindeutigkeit**: Unter den **aktiven** Spalten eines Boards ist ein Name eindeutig, verglichen nach NFC, getrimmt, ohne Beachtung der Groß-/Kleinschreibung (`OrdinalIgnoreCase`). Verstoß 409 `spalte.name-vergeben`. Geprüft **in der Sperre** der Boardzeile (alle Schreiber der Spalten sperren sie, Entscheidung 4): kein Wettlauf, kein Index nötig. Ein entfernter Name wird frei. Grund: Namen sind für Menschen und Agenten der Anker in Meldungen, Auswahlfeldern und Berichten („nach Review“); zwei gleiche Namen auf einem Board sind für sie nicht unterscheidbar. Das Umbenennen auf den **eigenen** Namen in anderer Schreibweise („review“ → „Review“) ist erlaubt und ändert den Namen. Gegenstück: Boardtitel dürfen gleich sein, weil der Slug ihre Identität für Menschen ist (ADR-0065) — eine Spalte hat keinen.
- **Obergrenze**: höchstens **50 aktive Spalten** je Board; Verstoß beim Anlegen 409 `spalte.zu-viele`. Entfernte zählen nicht. Grund: der Lesepfad liefert je Spalte eine erste Kartenseite (`OUTER APPLY`), die Zeilenzahl der Antwort wächst mit `Spalten × Seitengröße`; 50 Spalten sind nicht mehr bedienbar (Handy: eine Spalte je Bildschirm, ADR-0077); die Obergrenze schützt Lesen, Kopieren (`Boardteile`, eine Anweisung je Teil) und die Last der Weckrufe. **Ersetzt die Annahme 100** in B1036 (ADR-0066); die Messung dort läuft mit 50, ergänzt um „Boardlesen bei 50 Spalten“. Für entfernte Zeilen gibt es keine Grenze (Härtung in den Konsequenzen).
- **Mindestzahl**: mindestens **eine** aktive Spalte; die letzte ist nicht entfernbar (409 `spalte.letzte`). Grund: ohne Spalte hat „Karte anlegen“ keinen Ort (`LiesErsteSpalte`), `Abschlussspalte` (`Boardantwort`) hätte keinen Wert.

### Entscheidung 3 — Reihenfolge: Darstellung und Weg

| | Variante | Stärke | Benannte Schwäche |
|---|---|---|---|
| A | **Dichte Position 1…n, Ordnen per `{index}` an einer Spalte, ein mengenorientiertes `UPDATE`** (`ROW_NUMBER()` über die neue Folge). Gewählt | jede Position ist ihr Rang; Duplizieren und Lesen unverändert; eine Anweisung; der Index `UX_Spalte_AktivePosition` bleibt Netz | alle n Zeilen werden geschrieben (n ≤ 50); die Teilindex-Prüfung innerhalb einer Anweisung ist Vermutung (a) — Ersatz unten |
| B | Raster mit Lücken wie bei `Platz` (`Position = Rang × 1024`) | meist nur eine Zeile | Neuordnung bei erschöpftem Abstand; Lücken tragen keine Bedeutung; für ≤ 50 Zeilen kein Gewinn |
| C | Verkettete Liste (`VorgaengerId`) | nur zwei Zeilen je Zug | jede Lesung rollt die Kette ab; kein `ORDER BY`; Duplizieren und Lesen umzubauen |
| D | Ganze Reihenfolge senden (`PUT …/spalten/reihenfolge {ids}`) | eine Anfrage, klares Ergebnis | verlangt den vollständigen Stand; eine zwischenzeitlich angelegte oder entfernte Spalte macht die Liste unpassend (`409 spalte.veraltet`); „nach links“ im Menü müsste die ganze Liste bauen |

**Festlegung A.** Weg: `PUT /api/boards/{slug}/spalten/{id}/stelle` mit `{"index": n}`; `index` ist 0-basiert und zählt die aktiven Spalten **ohne die bewegte** (Regel der Karten, PO #62 (b)); fehlend, negativ oder keine ganze Zahl: 400 `spalte.index-ungueltig`; größer als die Zahl gilt als „ans Ende“. Dieselbe Stelle noch einmal → 200 ohne Schreiben, ohne Ereignis, ohne Weckruf. „Spalte nach links/rechts“ (I0243) und die Griffe der Seite rechnen den Zielindex aus dem frischen Stand der Sicht und senden ihn; ein veralteter Stand ergibt eine Stelle, die der Weckruf sofort sichtbar macht. **Nach jedem Schreiben ist `Position` dicht 1…n** (auch nach Anlegen mit `index` und nach Entfernen).

**Probe (a), erster Test des Ordnens**: Spalten 1…4, die vierte an Stelle 0 und die erste ans Ende, je in einer Anweisung `UPDATE … SET Position = neu` über `ROW_NUMBER()`; dann Zufallsfolgen bei 50 Spalten. Scheitert sie an `UX_Spalte_AktivePosition` (2601), gilt der Ersatz ohne neue Entscheidung: **zwei Schritte in derselben Transaktion** (zuerst `Position = Position + 1000`, dann die dichten Werte; 1000 liegt über der Obergrenze). Weg und Vertrag ändern sich nicht.

### Entscheidung 4 — Sperre und Wettläufe der Schreiber der Spalten

**Eine Regel** (ADR-0066 Entscheidung 3, hier verbindlich): Anlegen, Umbenennen, Ordnen und Entfernen nehmen als Erstes `UPDLOCK, ROWLOCK` auf der **Boardzeile** (`Boardzustand.Aktiv`, sonst 404), prüfen danach Recht, Eindeutigkeit, Obergrenze und Leere **in** der Sperre. Folgen: gleichzeitiges Anlegen/Ordnen/Umbenennen laufen nacheinander (letzter Schreiber gewinnt wie in ADR-0065, jedes Ereignis bleibt in der Kette); Duplizieren liest die Spalten gleich alt; zwei gleichzeitige Anlegen mit gleichem Namen: eines 201, eines 409 `spalte.name-vergeben`.

### Entscheidung 5 — Entfernen: nur ohne Plätze, weich, Wettlauf mit Karten

- **„Eine Spalte mit Karten“** heißt: es gibt mindestens eine Zeile `dbo.Platz` mit dieser `SpalteId` — **auch** wenn die Aufgabe archiviert ist (I0111 lässt den Platz erhalten, damit „Zurückholen“ ein Ziel hat; Frage 3). Entfernen einer solchen Spalte: 409 `spalte.nicht-leer` mit Zusatzfeld `karten` (Zahl der Plätze; Aufnahme in die Liste der Zusatzfelder, X00004). Die Oberfläche nennt die Zahl; die Karten verschiebt der Administrator vorher selbst (oder archiviert sie mit I0242).
- **Weich**: `EntferntAm`, `GeaendertAm`, `GeaendertVonBenutzerId` setzen; die Zeile bleibt (Historie, Berichte, Ereignisse behalten ihren Anker). Die übrigen rücken dicht nach. Eine zweite Entfernung ist 404 `spalte.nicht-gefunden`, nicht 204 (entfernte Spalten sind unbekannt, wie gelöschte Boards).
- **Künftige Spaltenverweise** (I0076/I0080/I0081): Entfernen prüft jeden über ein Register `Spaltenverweise` im Topic `Boards` (Eintrag je Tabelle mit Spalte `…SpalteId`: Tabelle, Zählanweisung). Heute steht nur `dbo.Platz` darin. Verwendet eine Einstellung die Spalte („Erledigt heißt“, Fever-Zielspalte), ist die Antwort 409 `spalte.in-verwendung` (ohne Zusatzfeld). Ein Schemawächter (Muster `BoardteileTests`, ADR-0066/0071) findet jede Tabelle mit Fremdschlüssel auf `dbo.Spalte` oder Spalte `…SpalteId` und verlangt einen Eintrag im Register oder eine Zeile „anhängend, ohne Wirkung beim Entfernen“ mit Grund (`Spaltenwechsel`). Wer I0076/I0080/I0081 baut, trägt seinen Verweis ein — Teil seiner Definition of Done, neben dem Kopierschritt von ADR-0066.
- **Wettlauf (Annahme b, am Bau zu belegen)**: Alle Schreiber von Karten (Bewegen, Anlegen, Ausgliedern, „als neue Aufgabe“) lesen die Zielspalte mit `HOLDLOCK` (Bestand). Entfernen geht in der Folge **Boardzeile `UPDLOCK` → Spaltenzeile `UPDLOCK, HOLDLOCK` → Zählung der Plätze mit `READCOMMITTEDLOCK` → `UPDATE EntferntAm`** (Board vor Spalte vor Platz, X00007). Fall 1: Die Karte hat die Spalte gelesen und den Platz geschrieben, ist aber nicht committet — ihr `HOLDLOCK` auf der Spalte hält das `UPDLOCK` des Entfernens zurück; nach ihrem Commit zählt `READCOMMITTEDLOCK` den Platz → 409. Fall 2: Das Entfernen ist zuerst — die Karte liest die Spalte nach dem Commit mit `EntferntAm IS NOT NULL` → 400 `spalte.ungueltig` (Bestand), kein Platz. **Wichtig**: `HOLDLOCK` auf der Boardzeile (Anlegen) verträgt sich mit `UPDLOCK` (S mit U), die Boardzeile schützt hier also **nicht**; Schutz sind die Sperre der Spaltenzeile und die Zählung unter `READCOMMITTEDLOCK`. Wer später einen Weg baut, der `Platz` schreibt, **muss** die Zielspalte mit `HOLDLOCK` lesen (Architekturtest: jede Anweisung, die in `dbo.Platz` einfügt oder `SpalteId` ändert, steht in einer Transaktion, die vorher `dbo.Spalte` mit `HOLDLOCK` liest; Prüfpunkt im Review).

### Entscheidung 6 — Ereignisse und Meldungen an offene Sichten

- Vier Arten in `BoardEreignis`, Werte als JSON **mit Ids** (ADR-0049), Namen nur als Wert: `spalte.angelegt` (`{spalteId, name, stelle}`), `spalte.umbenannt` (`{spalteId, name}` alt und neu), `spalte.geordnet` (`{spalteIds:[…]}` alt und neu — die **volle Folge**, damit „welche Spalte war damals Abschluss“ aus der Historie rekonstruierbar bleibt), `spalte.entfernt` (`{spalteId, name}`). Je Handlung genau eine Zeile in derselben Transaktion; eine unveränderte Handlung (gleicher Name, gleiche Stelle) schreibt nichts.
- **Weckruf nach dem Commit** je Art; Rahmen mit den Grundfeldern und dem Feld `spalte` (Id, nie Name; `Strommeldung.ZusatzfelderJeArt`). Die offene Sicht lädt bei diesen vier Arten die Spaltenstruktur des Boards neu (Muster `board.platz-entfernt`): Reihenfolge, Namen, Zahl; das Zugriffsrecht prüft der Strom wie bisher. Kein anderer Weckruf (`spalte.archiviert` aus ADR-0075 ist ein anderer Vorgang) löst dieses Nachladen aus.
- **Betrachterzustand** je Spalten-Id (zugeklappt, Lage im Browser, `karte/60`) bleibt wirksam; Einträge entfernter Spalten sind harmlos und fallen beim nächsten Schreiben der Lage weg.

### Entscheidung 7 — Wirkung auf Berichte und den Abschluss

- Berichte lesen **Namen über die Id beim Lesen**, nie aus einer Kopie. Damit gilt „frühere Wechsel nach ‚Prüfung‘ zählen zu ‚Review‘“ ohne Umschreiben von `Spaltenwechsel`. Regel für Leser: kein Bericht, Cache oder Export speichert einen Spaltennamen als Schlüssel (Prüfpunkt im Review).
- **Abschlussspalte ist abgeleitet** (aktive Spalte mit höchster Position, ADR-0013). Anlegen am Ende, Ordnen an oder von der letzten Stelle und Entfernen der letzten Spalte **ändern sie** — für alle Leser, die ihr folgen, auch rückwirkend. Das ist bewusst: bis I0080 („Erledigt heißt“ nennt die Spalte per Id) gibt es keinen anderen Anker. Schutz: (a) Anlegen nimmt einen optionalen `index` (`{name, index?}`, fehlt er, ans Ende), damit eine neue Spalte **vor** „Erledigt“ stehen kann; (b) die Seite nennt den Abschluss und weist darauf hin, wenn er wechselt (Hinweis, keine Sperre; Frage 4); (c) I0080 löst die Kopplung (Verweis per Id, Standard bleibt die letzte Spalte).

### Entscheidung 8 — Recht, Zugang, Reihenfolge der Abweisung

- **Wer**: Administrator des Boards oder Superadmin, **nur mit Sitzung** (kein `.AuchMitKey()`; Einordnung nach der Regel von ADR-0064: Pflege des Boards durch Menschen, ein Agent braucht den Weg nicht, ein gestohlener Key könnte sonst die Struktur eines Boards zerlegen). Mit Key: 403 `anmeldung.sitzung-erforderlich`. **I0046** („Board-Einstellungen für Agenten gesperrt“) entscheidet später, ob ein Key als sein Benutzer handeln darf; eine Änderung der Einordnung zeigt die Abtastung der Zugangsgrenze (A00063) und braucht eine eigene ADR.
- **Reihenfolge** (Recht vor Körper, Muster ADR-0065): 401 → Pfad (`slug`; `id` als Text, 400 `spalte.ungueltig` bei ungültiger Form, vor jeder Abfrage) → Board nicht sichtbar, gelöscht oder archiviert 404 `board.nicht-gefunden` → sichtbar, aber nicht Administrator 403 `recht.fehlt` (keine Zeile geschrieben) → 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` → 400 (Form, Name, Index) → Spalte nicht auf **diesem** Board oder entfernt 404 `spalte.nicht-gefunden` (byte-gleich für „gibt es nicht“, „gehört zu einem anderen Board“, „entfernt“) → 409 (`spalte.name-vergeben`, `spalte.zu-viele`, `spalte.nicht-leer`, `spalte.letzte`, `spalte.in-verwendung`) → Erfolg. Ein Bearbeiter erfährt über 403 nichts über die Spalte; die Id einer Spalte eines anderen Boards ist 404, nie 403.
- **Körper-Grenze** (Projektregel „Body-Grenze vor dem Bau“): 2048 Byte für `POST …/spalten`, `PUT …/name`, `PUT …/stelle` (100 Codepunkte als `\uXXXX`-Paare ≈ 1,2 KiB), geprüft vor dem Puffern; `DELETE` liest keinen Körper. Grenzprobe fürs Gate: Content-Length und chunked über der Grenze → 413 `anfrage.zu-gross`, nichts geschrieben.

### Entscheidung 9 — Oberfläche und Verhältnis zum Spaltenmenü

- **Eine Wahrheit für die Handlungen**: die Seite „Einrichten · Spalten“ (D0008): Liste der Spalten in Reihenfolge mit Name, Zahl der Karten, Griffen „nach oben/unten“ (Tastatur Alt+↑/↓ wie bei Teilaufgaben, PO #104), „Umbenennen“, „Entfernen“ (Bestätigung), „Spalte hinzufügen“ (Name, Stelle). Kein Ziehen von Spalten (ADR-0075 Frage 6).
- **Das Spaltenmenü** (I0243) bleibt Abkürzung: „Spalte nach links/rechts“ sendet `PUT …/stelle` mit dem Zielindex, „Spalten einrichten“ öffnet die Seite; beide nur für Administrator und Superadmin; deaktiviert in der ersten/letzten Spalte (ADR-0075 Entscheidung 2). Das Menü ist Komfort, nie Schutz.
- Zahl der Karten und der Spalten kennt die Seite aus dem Boardlesen (`anzahl` je Spalte); die Obergrenze steht **nicht** doppelt im Client: die Seite zeigt die Abweisung 409 `spalte.zu-viele`, keine Vorab-Sperre mit eigener Konstante.
- Artboard „Einrichten · Spalten“ (D0008) mit Zuständen vor dem Bau (Bedarf im Bericht).

## Entscheidung

1. Vier Wege, je Handlung einer: `POST /api/boards/{slug}/spalten` (`{name, index?}` → 201 `{id, name, index}`), `PUT …/spalten/{id}/name` (`{name}` → 200 `{id, name}`, gleicher Name 200 ohne Schreiben), `PUT …/spalten/{id}/stelle` (`{index}` → 200 `{id, index}`), `DELETE …/spalten/{id}` (→ 204).
2. Die Spalte behält ihre `Id`; Umbenennen, Ordnen und Entfernen ändern nur Name, Position und `EntferntAm` samt Audit; keine Migration.
3. Name: Einzeiler 1–100 Codepunkte, unter den aktiven Spalten eines Boards eindeutig (ohne Beachtung der Groß-/Kleinschreibung); höchstens 50 aktive Spalten; mindestens eine.
4. Reihenfolge: dichte Position 1…n; Ordnen per Zielindex in einer mengenorientierten Anweisung (Probe a; Ersatz in zwei Schritten ohne neue Entscheidung).
5. Alle Schreiber der Spalten nehmen zuerst `UPDLOCK, ROWLOCK` auf der Boardzeile (Regel aus ADR-0066 verbindlich); Eindeutigkeit, Obergrenze und Leere werden in der Sperre geprüft.
6. Entfernen: nur ohne Zeile in `dbo.Platz` (archivierte Karten zählen), weich über `EntferntAm`; Sperrfolge Board → Spalte (`HOLDLOCK`) → Zählung `READCOMMITTEDLOCK` → Markierung; Register `Spaltenverweise` mit Schemawächter; 409 `spalte.nicht-leer` (Zusatzfeld `karten`), `spalte.letzte`, `spalte.in-verwendung`.
7. Ereignisse `spalte.angelegt|umbenannt|geordnet|entfernt` mit Ids (beim Ordnen die volle Folge); Weckruf je Art mit Feld `spalte`; die offene Sicht lädt die Spaltenstruktur nach.
8. Berichte lesen Namen über die Id; die Abschlussspalte bleibt abgeleitet, ihr Wechsel wird in der Oberfläche genannt (I0080 löst die Kopplung).
9. Nur Administrator oder Superadmin mit Sitzung; Reihenfolge 404 → 403 → Körper → 404 der Spalte → 409; Spalte eines anderen Boards und unbekannte Spalte byte-gleich 404; Körper höchstens 2 KiB.
10. Schnitt: Unterordner `Boards/Spalten/` (A00127) mit je einer Integration je Handlung (`SpalteAnlegen`, `SpalteUmbenennen`, `SpalteOrdnen`, `SpalteEntfernen`) über einem gemeinsamen Zugang (`Spaltenzugang`: Sperre, Recht, Zustand) und einem `SpaltenRepository` (einzige Stelle, die `dbo.Spalte` nach dem Anlegen eines Boards ändert, R4); Web-Endpunkt `Boards/Spaltenendpunkt.cs`; Oberfläche A00128.

## Konsequenzen

- **Keine Migration.** `dbo.Spalte` bleibt; kein neuer Index. `Boardteile` (ADR-0066) ändert sich nicht (keine neue Spalte zu kopieren); I0076 ergänzt es für seine Spalten selbst.
- **Durchsetzung** (Makro): (a) Integrationstest „Prüfung → Review“: Spaltenwechsel, Plätze und frühere Ereignisse vor und nach Umbenennen und Ordnen zeilengleich, ein Lesen über die Id nennt „Review“ (Kriterium); (b) Wettlaufprobe mit Haken nach der Zählung (Muster `Bewegungsschritte`): Entfernen gegen Bewegen und gegen Anlegen, beide Reihenfolgen, 50 Läufe, Endzustand „0 Plätze auf entfernten Spalten“ und genau eine Abweisung; (c) Anweisungszählung bei 3 und bei 50 Spalten gleich (Mechanismus, im Gate); (d) Architekturtest zur `HOLDLOCK`-Lesung der Spalte vor jedem Platz-Schreiben; (e) Schemawächter `Spaltenverweise`; (f) Abtastung der Zugangsgrenze (`api.endpunkt … zugangsgrenze=sitzung`, A00063) über die vier Wege; (g) R4: `dbo.Spalte` und `spalte.*`-Ereigniswerte werden nur an den bekannten Schreibstellen geschrieben (Liste um `Boards/Spalten/` ergänzt); (h) Strom: kein Name im Rahmen (Test auf die Felderliste).
- **Zeilenzählung** über alle Tabellen vor und nach jeder Abweisung 403/404/409 gleich.
- **B1036** (Messung „100 Spalten“) und die Abnahme-Probe in ADR-0066 ändern ihre Größe auf 50 (Vorschlag an den planer).
- **Schwächen, bewusst in Kauf genommen**: (1) stilles Überschreiben bei gleichzeitigem Umbenennen und Ordnen (letzter gewinnt, die Historie zeigt beide); (2) eine veraltete Sicht kann ein „nach links“ auf eine Stelle senden, die nicht mehr die gemeinte ist — der Weckruf korrigiert beide Sichten, kein Datenverlust; (3) der Abschluss kann sich rückwirkend für Berichte ändern, solange I0080 fehlt; (4) entfernte Zeilen wachsen unbegrenzt (Anlegen und Entfernen in Schleife durch einen Administrator; Index und Lesepfad filtern `EntferntAm`) — Härtung wäre ein Zähler je Board, kein Muss.
- Folgearbeit: Wächter `Spaltenverweise` und Definition of Done für I0076/I0080/I0081; Menüeinträge I0243; Agentenregeln I0046.

## Pre-Mortem

1. „Die Spalte ist weg, aber die Karte hing noch an ihr“ — ein neuer Weg schreibt `Platz`, ohne die Spalte mit `HOLDLOCK` zu lesen. Früh-Indikator: Architekturtest (d) rot; Wettlaufprobe schlägt in 1 von 50 Läufen an.
2. „Das Ordnen scheitert mit 2601 im Betrieb, nicht im Test“ — die Teilindex-Prüfung hängt vom Plan ab. Früh-Indikator: Probe (a) mit 50 Spalten und 100 Zufallsfolgen; der zweistufige Ersatz ist vorbereitet.
3. „‚Erledigt‘ steht plötzlich nicht mehr hinten, die Auswertung zählt anders“ — Ordnen oder Anlegen veränderte den Abschluss. Früh-Indikator: Hinweis der Seite beim Wechsel; Beschwerde im Betrieb; Gegenmittel I0080.
4. „Zwei Administratoren überschreiben sich“ — letzter gewinnt (Entscheidung 4), der Weckruf zeigt es in beiden Sichten, die Historie belegt beides.
5. „Eine fremde Spalten-Id gibt einen Unterschied preis“ — 403 statt 404 bei Spalten fremder Boards. Früh-Indikator: Test „Spalte von Board B über Board A“ byte-gleich zu „unbekannte Id“.
6. „Die Obergrenze wird beim Duplizieren umgangen“ — Duplizieren kopiert nur aktive Spalten, eine Vorlage hat höchstens 50. Probe: Kopie einer Vorlage mit 50 Spalten gelingt, das Anlegen der 51. in der Kopie ist 409.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Obergrenze **50 aktive Spalten** je Board? Empfehlung ja (Lesen, Bedienen auf dem Handy); die WBS ersetzt die Annahme 100.
2. Namen unter den aktiven Spalten eines Boards **eindeutig** (ohne Beachtung der Groß-/Kleinschreibung)? Empfehlung ja; Gegenvorschlag: erlaubt wie beim Boardtitel (Meldungen und Berichte nennen dann zwei gleiche Namen).
3. Zählen **archivierte Karten** für „Spalte hat Karten“ (sie behalten ihren Platz, I0111)? Empfehlung ja: Meldung „n Karten (auch archivierte)“, sonst hätte „Zurückholen“ kein Ziel.
4. Wechselt durch Ordnen oder Anlegen die **Abschlussspalte**, soll die Seite nur **hinweisen** (Empfehlung) oder das Verschieben der letzten Spalte sperren, bis I0080 „Erledigt heißt“ setzt?
5. Name **1–100 Zeichen** (Empfehlung; breite Namen kürzt die Anzeige) oder kürzer, z. B. 1–40?

## Quellen / Bezuege

- `Source/KanbanE.BL/Migrationen/0003_boards.sql`, `0006_aufgabe.sql`, `0005_board_ansehen.sql`
- `Source/KanbanE.BL/Boards/BoardRepository.cs`, `Boardspalten.cs`, `Spaltenabbildung.cs`, `Ansicht/BoardleseRepository.cs`, `Platzierung/PlatzRepository.cs`, `Bewegen/KarteBewegen.cs`
- `Source/KanbanE.BL/Boardkopie/Boardteile.cs`, `Source/KanbanE.BL/Ereignisse/Strommeldung.cs`, `Source/KanbanE.Web/Boards/Boardtitelendpunkt.cs`, `Source/KanbanE.Web/wwwroot/strom.js`
- `Dokumentation/Wireframes/D0008.dc.html` (Reiter „Spalten“ deaktiviert)
- [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0022](0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), [ADR-0065](0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md), [ADR-0066](0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md), [ADR-0073](0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md), [ADR-0075](0075-kontextmenue-des-spaltenkopfs-ein-menue-baustein-fuer-alle-menues-ausgeblendet-nach-recht-deaktiviert-nach-zustand-spalte-archivieren-als-ein-weg-mit-erwartungszahl-rueckgaengig-per-lauf-kennung.md)
