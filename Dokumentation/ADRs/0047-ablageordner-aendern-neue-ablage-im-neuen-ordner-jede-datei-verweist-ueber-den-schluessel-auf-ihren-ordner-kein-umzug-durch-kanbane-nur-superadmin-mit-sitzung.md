# ADR-0047: Ablageordner ändern — neue Ablage im neuen Ordner, jede Datei verweist über den Schlüssel auf ihren Ordner, kein Umzug durch kanbanE, nur Superadmin mit Sitzung

**Status**: Akzeptiert
**Datum**: 2026-12-02
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #197; Fragen an den PO unten mit Empfehlung)
**Kontext-Anforderung**: — (Auftrag des Betreibers 2026-12-02: „nirgends in der UI sehen oder bearbeiten, was der Ablageordner ist“; hebt die PO-Entscheidung 2026-12-01 „in dieser Fassung nicht änderbar“ auf; WBS D0004, neben I0027)
**Erprobt durch**: — (Mechanik am Bau prüfbar; die Wirkung auf Dateien erst mit I0107/I0125, siehe Folgeaufgaben)
**Ergänzt**: ADR-0036 (Datenmodell `dbo.Ablage` und „einmalig“ — das Festlegen im Einrichtungsschritt bleibt einmalig, Ändern ist ein eigener Weg), ADR-0017 (Protokollzeilen)

## Kontext

Der Betreiber sieht in der Oberfläche nicht, welcher Ordner der Ablageordner ist, und kann ihn nicht ändern. ADR-0036 vermerkt ihn einmal in `dbo.Ablage` (eine Zeile, `Id = 1`); I0009 (Zustand, Karte #9) und I0027 (Ablage überblicken) sind noch nicht gebaut.

**Bestand (Code)**: Außer der Schreibprobe schreibt heute nichts in den Ablageordner; `Ablageordner` hat im Code genau zwei Nutzer (`Einrichtungsstand`, `Ablageendpunkt`). Anhänge (I0107) und Transkripte (I0125) sind rot, es gibt keine Tabelle für Dateieinträge. Was Dateien später sind, ist deshalb **noch entscheidbar**: der Schnitt, wie ein Dateieintrag auf seinen Ordner zeigt, kostet jetzt nichts und später einen Umbau.

**Zwei Kräfte**: (1) Ändern darf nie Dateien unauffindbar machen („Dateien erreicht man nur über kanbanE“, Auftrag; Zustand „fehlt“ nur bei echtem Verlust). (2) Betreiber-Regel 2026-12-02: in der Datenbank nie über ein fachliches Merkmal verweisen (Pfad, Kürzel), sondern über den Surrogat-Schlüssel — der Pfad ist ein änderbares Attribut.

## Optionen

### Frage 1 — was geschieht mit vorhandenen Dateien beim Ändern?

**A: kanbanE zieht um** (kopiert oder verschiebt jede Datei in den neuen Ordner, ändert dann den Vermerk).
- Stärke: danach liegt alles an einem Ort; die Sicherung bleibt „ein Ordner“.
- Schwäche: eine Superadmin-Anfrage löst GB-Kopien auf dem Server aus (Anhänge bis 25 MB je Datei, Transkripte, 18.000 Dateien im Wireframe) — Dauer, doppelter Platzbedarf, Fortschritt und Abbruch, ein **Journal zur Wiederaufnahme nach Absturz**, ein Zustand „halb umgezogen“, in dem Lesen und Schreiben beide Orte kennen müssen; neue Zugriffsgrenze (lesen aus dem alten, schreiben in den neuen Ordner im Namen einer Eingabe). Viel Mechanik für einen seltenen Vorgang.

**B: nur Neues kommt in den neuen Ordner; jede Datei verweist über den Schlüssel auf ihren Ordner. Gewählt.** `dbo.Ablage` hält jeden Ordner, den die Instanz je hatte, als eine Zeile mit Surrogat-Schlüssel; genau eine Zeile ist die aktuelle. Jeder Dateieintrag (I0107, I0125) trägt `AblageId`, nie den Pfad. Ändern ist eine Datenbank-Transaktion, kein Dateizugriff außer der Prüfung.
- Stärke: kein Kopieren, kein Zwischenzustand, kein Journal; laufende Schreibvorgänge bleiben richtig (siehe unten); der Pfad ist änderbares Attribut einer Zeile (Betreiber-Regel); ein späteres „Ordner ist umgezogen“ (D) ist nur noch ein `UPDATE` des Pfads einer Zeile.
- Schwäche: die Instanz kennt nach dem Ändern **mehrere** Ordner; die Sicherung („Datenbank und Ablageordner zusammen“) muss alle sichern, die noch Dateien tragen; ein alter Ordner räumt sich nicht auf. Dafür zeigt die Oberfläche frühere Ordner mit Pfad (Betrieb), und ein später gebauter Zähler (I0027) nennt die Belegung je Ordner.

**C: Ändern nur, solange keine Datei im Ordner liegt.**
- Stärke: trivial, kein neues Datenmodell, deckt die Demo heute (Ordner leer).
- Schwäche: sobald eine Datei besteht, ist die Sperre wieder die von heute (Umzug über den Betrieb); der Betreiber stößt in wenigen Wochen erneut an dieselbe Wand. B enthält C als Sonderfall (nichts liegt im alten Ordner, der Wechsel kostet nichts).

**D: „Der Ordner ist umgezogen“** — der Betreiber hat Ordner samt Dateien selbst verschoben und nennt kanbanE den neuen Ort; derselbe Eintrag bekommt einen neuen Pfad, geprüft durch „Dateien fehlen nicht“. Ist **keine Alternative zu B, sondern dessen Ergänzung**; sie braucht Dateieinträge zum Prüfen und wird mit I0027 gebaut (Folgeaufgabe, nicht diese Karte).

Verworfen: **A** (Aufwand und neue Fehlerklassen ohne Anlass; der Betreiber kann Dateien mit Betriebsmitteln umziehen und danach D nutzen), **C allein** (hilft nur heute).

### Frage 2 — was geschieht mit laufenden Schreibvorgängen?

Ein Schreibvorgang (Upload, Transkript) liest die aktuelle Zeile (`AblageId`, Pfad) **einmal zu Beginn**, schreibt dorthin und trägt `AblageId` in seinen Eintrag. Ändert der Superadmin dazwischen, endet der Vorgang im alten Ordner und sein Eintrag zeigt auf den alten — korrekt und auffindbar. Ändern wartet nicht auf laufende Vorgänge und blockiert sie nicht. Kein Eintrag hat je einen Pfad, der erst nach dem Schreiben bestimmt wird.

### Frage 3 — Wiederaufnahme nach Absturz

Ändern ist **eine** Transaktion (`UPDATE` alte Zeile `AbgeloestAm`, `INSERT` neue Zeile bzw. alte Zeile wieder aktivieren). Nach einem Absturz gilt der alte oder der neue Ordner, nie ein halber. Es gibt nichts wiederaufzunehmen. Ein Rest ist höchstens die Probedatei im neuen Ordner (`ablage.probe-rest`, wie ADR-0036).

### Frage 4 — Schnitt zu I0009 (Karte #9)

**A: bündeln** (Anzeige und Zustandsmeldung in einer Karte). Schwäche: zwei **verschiedene Zugriffsgrenzen** — `GET /api/instanz` ist anonym (nur `ok`/`Fehler`, **nie der Pfad**), die neue Anzeige ist Superadmin mit Sitzung (Pfad).
**B: getrennt, mit gemeinsamer Operation. Gewählt.** Die **Operation `Ablagezustand`** (Erreichbarkeit billig bei jedem Aufruf, Schreibbarkeit aus der letzten Schreibprobe, höchstens 60 s alt, sonst frische Probe; Zeitgrenze 10 s) entsteht in dieser Karte (Vorrang) und ist die Zustandsquelle für beide; I0009 verwendet sie ohne Pfad, ergänzt die Datenbank und die Warnzeile beim Start. Reihenfolge: #197 vor #9; #9 bekommt „Braucht: #197 (Operation Ablagezustand)“.

### Entschieden ohne echte Wahl

- **Recht**: Lesen **und** Ändern nur Superadmin mit Cookie-Sitzung (kein Key; der Pfad ist ein Serverdetail, ADR-0042); 401 ohne Sitzung, 403 `recht.fehlt` sonst und bei fremdem `Origin`. `Instanzrecht.DarfAblageFestlegen` gilt auch für Ändern (ein Recht „Ablage verwalten“, kein zweites).
- **Gleiche Prüfungen wie Festlegen**: dieselbe Operation `Ablagepruefung` (Zeichenregeln, Länge, absolut, Normalisierung, geschützte Orte vor und nach dem Auflösen, vorhanden, Ordner, Verweise, Schreibprobe), dieselben Codes `ablage.pfad-ungueltig`, `-nicht-erlaubt`, `-nicht-vorhanden`, `-kein-ordner`, `-nicht-schreibbar`. Kein Anlegen eines fehlenden Ordners (PO-Entscheidung 2026-12-01 gilt unverändert).
- **Zusätzlich beim Ändern**: gleich dem aktuellen Ordner → 409 `ablage.unveraendert`; **ineinander** (neuer Ordner liegt in oder über dem aktuellen oder einem früheren Ordner, Vergleich ganzer Pfadteile wie `GeschuetzteOrte`) → 400 `ablage.ineinander` — sonst räumt jemand „den alten Ordner“ und löscht den neuen; Optimistische Prüfung: die Anfrage trägt die Schlüssel-Nummer der aktuellen Zeile (`bisher`); passt sie nicht mehr → 409 `ablage.inzwischen-geaendert`.
- **Zurückwechseln** auf den Pfad einer früheren Zeile aktiviert diese Zeile wieder (kein Duplikat; `Pfad` ist eindeutig). Höchstens 50 Zeilen; darüber 409 `ablage.zu-viele`.
- **Historie**: die Zeilen von `dbo.Ablage` sind sie (festgelegt am/von, abgelöst am/von); kein Ereignisstrom, keine Historientabelle (wie ADR-0036, Instanzebene, nicht boardbezogen).
- **Datenhoheit**: Topic `Ablage` besitzt `dbo.Ablage`; Dateieinträge (andere Topics) halten nur `AblageId` und fragen den Einstieg des Topics nach dem Pfad — kein Topic speichert einen Ablagepfad.

## Entscheidung

**Gewählt: 1 B (neue Ablage im neuen Ordner, Verweis über Schlüssel; D als Folge), 2 (Vorgang liest die aktuelle Zeile einmal), 3 (eine Transaktion), 4 B (getrennt, gemeinsame Operation `Ablagezustand`), Recht Superadmin mit Sitzung für Lesen und Ändern.**

### Datenmodell

Migration `NNNN_ablage_mehrere.sql` (Nummer: nächste freie auf dem Stand des Baus): Tabelle neu bauen (eine Zeile übernehmen, `Id = 1` bleibt), da `Id` von `TINYINT` mit `CHECK (Id = 1)` auf `INT IDENTITY` wechselt.

```sql
CREATE TABLE dbo.Ablage
(
    Id                       INT IDENTITY(1,1) NOT NULL,
    Pfad                     NVARCHAR(1000) COLLATE Latin1_General_BIN2 NOT NULL,   -- aufgelöster Pfad, Groß-/Kleinschreibung wie im Dateisystem
    FestgelegtAm             DATETIMEOFFSET NOT NULL,
    FestgelegtVonBenutzerId  INT NOT NULL,
    AbgeloestAm              DATETIMEOFFSET NULL,        -- NULL = aktueller Ordner
    AbgeloestVonBenutzerId   INT NULL,
    CONSTRAINT PK_Ablage PRIMARY KEY (Id),
    CONSTRAINT UQ_Ablage_Pfad UNIQUE (Pfad),
    CONSTRAINT FK_Ablage_Benutzer FOREIGN KEY (FestgelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_Ablage_AbgeloestVon FOREIGN KEY (AbgeloestVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_Ablage_Abloesung CHECK ((AbgeloestAm IS NULL) = (AbgeloestVonBenutzerId IS NULL))
);
CREATE UNIQUE INDEX UX_Ablage_Aktuell ON dbo.Ablage (AbgeloestAm) WHERE AbgeloestAm IS NULL;  -- höchstens eine aktuelle Zeile
```

„Höchstens eine aktuelle Zeile“ und „kein Pfad doppelt“ erzwingt die Datenbank (der gefilterte Index kennt nur `NULL`, daher genau eine Zeile mit `AbgeloestAm IS NULL`). Nur ein vorhandener Benutzer kann festlegen; ein gelöschter Benutzer (I0021, stilllegen) lässt die Zeile bestehen.

### Schnittstelle

`GET /api/ablage` — 200:
`{ "id": 3, "pfad": "<aufgelöst>", "erreichbar": true, "schreibbar": true, "geprueftAm": "…", "festgelegtAm": "…", "festgelegtVon": { "id": 1, "kuerzel": "sa" }, "frueher": [ { "id": 1, "pfad": "…", "abgeloestAm": "…" } ] }`;
`erreichbar` = Ort vorhanden und Ordner; `schreibbar` = Schreibprobe gelang (höchstens 60 s alt, Feld `geprueftAm`); beide sind gemerkte Tatsachen der Operation `Ablagezustand`, kein Fehlerstatus (ein fehlender Ordner ist 200 mit `erreichbar: false`). `Cache-Control: no-store`. Früheren Ordnern gibt es keinen Zustand (Sollte, nicht dieser Slice).

`PUT /api/ablage` mit `{ "bisher": 3, "pfad": "<absoluter Pfad>" }`, `Content-Type: application/json`, Körper **höchstens 16 KiB**, geprüft vor dem Puffern (`Content-Length` und chunked) → 413 `anfrage.zu-gross`.

| Antwort | wann |
|---|---|
| 200 | wie GET (der neue Zustand); der Pfad der Antwort ist der aufgelöste |
| 400 `anfrage.ungueltig` | Körper kein Objekt, `pfad` fehlt oder kein Text, `bisher` fehlt oder keine ganze Zahl |
| 400 `ablage.pfad-ungueltig` / `-nicht-vorhanden` / `-kein-ordner` / `-nicht-erlaubt` / `-nicht-schreibbar` | wie ADR-0036 |
| 400 `ablage.ineinander` | neuer Ordner in/über dem aktuellen oder einem früheren |
| 401 / 403 `recht.fehlt` | keine Sitzung / kein Superadmin, Key oder fremder `Origin` |
| 409 `ablage.unveraendert` | gleicher Ordner wie der aktuelle |
| 409 `ablage.inzwischen-geaendert` | `bisher` ist nicht mehr die aktuelle Zeile (auch der unterlegene Wettlauf) |
| 409 `ablage.zu-viele` | 50 Zeilen erreicht |
| 409 `einrichtung.ablage-fehlt` | Schritt `ablage` (Sperre, ADR-0036; dort gilt der Weg der Einrichtung) |
| 413 / 415 | wie bei den anderen Pflegewegen |

Die Antwort nennt **nie** den Ausnahmetext des Betriebssystems und nie, welcher geschützte Ort getroffen wurde. `POST /api/einrichtung/ablage` bleibt unverändert (Schritt `ablage`; danach 409 `ablage.bereits-festgelegt`).

### Ablauf (Interactor `Ablageordner.AendernAsync`)

1. Recht (`DarfAblageFestlegen`) → in der Sperre des Interactors (eine Änderung zugleich im Prozess) → `bisher` gegen die aktuelle Zeile (409) → `Ablagepruefung` wie beim Festlegen (billig vor teuer, Verbote zweimal, Probe) → `ineinander` gegen alle Zeilen → gleicher Pfad (409) bzw. frühere Zeile mit gleichem Pfad (Reaktivieren) → 50er-Grenze.
2. **Eine Transaktion**: `UPDATE` der aktuellen Zeile (`AbgeloestAm`, `AbgeloestVonBenutzerId`), dann `INSERT` der neuen oder `UPDATE` der früheren Zeile (`AbgeloestAm = NULL`, `AbgeloestVonBenutzerId = NULL`, `FestgelegtAm`/`Von` neu); verletzt der gefilterte Index (zweiter Schreiber), antwortet das Ergebnis `inzwischen-geaendert`. Probe **vor** der Transaktion, nie darin.
3. **Zustand**: `Ablagezustand.LiesAsync()` im Topic `Ablage`; eine Zeile `ablage.zustand` wird nicht protokolliert, solange sich nichts ändert; wechselt `erreichbar` von `true` auf `false`, schreibt der Prüfer **einmal** `ablage.nicht-erreichbar ordner={Ordner}` (Warnung) und bei Rückkehr `ablage.wieder-erreichbar`.
4. `Einrichtungsstand` bleibt wie in ADR-0036 (er fragt, ob eine aktuelle Zeile besteht).

### Protokoll (ADR-0017)

- `ablage.geaendert von={Id} nach={Id} ordner={Ordner}` (Information; der aufgelöste Pfad, auf 300 Zeichen gekürzt, nach Normalisierung)
- `ablage.abgewiesen grund={Grund}` (Information; Gründe `pfad-ungueltig`, `nicht-vorhanden`, `kein-ordner`, `nicht-erlaubt`, `nicht-schreibbar`, `ineinander`, `unveraendert`, `inzwischen-geaendert`, `zu-viele`, `kein-json`, `anfrage-ungueltig`, `anfrage-zu-gross`); ab `nicht-vorhanden` zusätzlich `ordner={Ordner}` **normalisiert**; bei `pfad-ungueltig` nie der Pfad
- `ablage.probe-rest` wie ADR-0036; Recht/401 wie die anderen Pflegewege (`recht.abgewiesen`)

### Regel für die Dateizugriffe (bindend für I0107, I0125, I0112, I0027)

- Jeder Dateieintrag trägt `AblageId` (`NOT NULL`, Fremdschlüssel auf `dbo.Ablage.Id`) und einen vom Server vergebenen Dateinamen; **nie** einen Pfad.
- Schreiben: aktuelle Zeile einmal zu Beginn lesen, `CreateNew` dort, Eintrag mit dieser `AblageId`. Lesen/Löschen: Pfad der Zeile des Eintrags; ist **dieser** Ordner nicht erreichbar → 503 `ablage.nicht-erreichbar`, der Eintrag steht mit „fehlt“ statt zu verschwinden.
- Eine Zeile mit abgelöstem Ordner bleibt, solange ein Eintrag auf sie zeigt (kein `DELETE`; der Fremdschlüssel erzwingt es).

## Konsequenzen

**Positiv:**
- Die Oberfläche beantwortet die Frage des Betreibers (Pfad, erreichbar, schreibbar, frühere Ordner), ohne dass ein späterer Umbau des Dateimodells nötig wird.
- Ändern ist eine kleine, atomare Operation; es gibt keinen Zwischenzustand und nichts wiederaufzunehmen.
- Kein Pfad steht an einem Dateieintrag; ein Umziehen (D) ändert genau eine Zelle.

**Negativ / Inkauf zu nehmen:**
- Mehrere Ordner im Betrieb: die Sicherung muss alle Ordner tragen, die Einträge haben; der Betreiber räumt alte Ordner selbst auf (erst nach D oder dem Zähler aus I0027 ist sichtbar, ob einer leer ist).
- Frühere Ordner haben in dieser Fassung keinen Zustand und kein „vergessen“; ein Tippfehler-Ordner bleibt als Zeile (höchstens 50, aufgeführt mit Pfad).
- Die Schreibprobe wird bei jedem Anzeigen höchstens einmal pro Minute wiederholt: ein Neuladen der Seite schreibt nicht jedes Mal auf die Platte.
- Der Wettlauf Prüfung ↔ Nutzung (Verweis später umgebogen) bleibt wie in ADR-0036; ebenso gilt: ein Superadmin kann den Ordner an jeden erlaubten Ort setzen, auch an eine Freigabe, in der andere lesen — die Verbotsliste fängt Versehen, keinen Angriff durch einen Superadmin.

**Durchsetzung (Test zuerst, je einmal rot gewesen):**
- Unit `Ablagepfad`/`GeschuetzteOrte` unverändert (Bestand); neu Unit `Ordnerbezug` (rein): `/srv/a` ↔ `/srv/a/b` ineinander, `/srv/a` ↔ `/srv/ab` nicht (ganzer Pfadteil), gleiche Pfade.
- Integration `Ablageordner` gegen SQL Server: ändern → alte Zeile abgelöst (Zeit, Benutzer), neue aktuell, `LiesAsync` = neuer Pfad; zweimal gleichzeitig → eine Zeile aktuell, die zweite `inzwischen-geaendert`; `THROW` nach dem `UPDATE` → alte Zeile bleibt aktuell; Zurückwechseln → keine neue Zeile; 51. Zeile → `zu-viele`; zweite aktuelle Zeile per `INSERT` → Indexverletzung (Datenbank erzwingt es).
- Integration `Ablagezustand`: Ordner gelöscht → `erreichbar: false` ohne Ausnahme, einmal `ablage.nicht-erreichbar`; Probe nicht öfter als einmal je 60 s (gestellte Uhr); hängendes Dateisystem (gestellt) → nach 10 s `schreibbar: false`.
- Akzeptanztest (API-Treiber, eigene Datenbank): die Kriterienvorschläge; Abtastung der Anmeldepflicht und Rechte beider Wege; Body-Grenze (Content-Length und chunked) → 413 vor dem Puffern; je Abweisung eine Zeile im Protokoll mit Positivkontrolle der Marke.
- Browser-Test (ein Fall): Abschnitt Ablageordner zeigt den Pfad, Ändern auf einen abgewiesenen Pfad zeigt den Grund und lässt die Eingabe, Ändern auf einen guten Ordner zeigt ihn nach Neuladen, ein Nicht-Superadmin sieht den Eintrag nicht.

**Folgeentscheidungen / Aufgaben:**
- [ ] Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I<neu>.md` durch den security-reviewer (Kandidaten im Bericht der Karte #197).
- [ ] I0107, I0125, I0112: Regel „Dateizugriffe“ oben in ihre Kriterien aufnehmen (planer).
- [ ] I0009 (#9): `Ablagezustand` verwenden, anonym nur `ok`/`Fehler`, nie der Pfad; „Braucht: #197“.
- [ ] I0027: Zähler je Ordner (Dateien, fehlen) und Variante D „Ordner ist umgezogen“ als eigene Interaction.
- [ ] Domänenwissen D00012 und LIESMICH (I0011): „Sicherung = Datenbank und **alle Ablageordner mit Einträgen**“; Umzug durch den Betrieb bleibt möglich.
- [ ] Artboard D0004 Abschnitt „Ablageordner“ (gestalter).

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein Dateieintrag doch den Pfad trägt und Ändern ihn verwaist | Spalte `Pfad` an einer Dateitabelle im Review | Regel „Dateizugriffe“ bindend; Fremdschlüssel `AblageId NOT NULL` im Kriterium von I0107 |
| der Betreiber den alten Ordner löscht, weil die Oberfläche „aktuell“ zeigt | Einträge „fehlt“ nach einer Woche | Hinweistext im Dialog, frühere Ordner mit Pfad sichtbar, Zähler mit I0027 |
| ein neuer Ordner in den alten gelegt wird, Aufräumen löscht beide | Wartungsfall | `ablage.ineinander` |
| der Superadmin-Aufruf zum Orakel für Serverpfade wird | viele `ablage.abgewiesen` mit wechselnden Pfaden | jede Abweisung im Protokoll, Codes nennen nie den getroffenen Ort, eine Änderung zugleich, nur Sitzung |
| die Anzeige jedes Mal auf die Platte schreibt | viele `.probe`-Dateien, hängende Anzeige | Schreibstufe gemerkt 60 s, `CreateNew`, Probe räumt auf, Zeitgrenze 10 s |
| Migration der Tabelle scheitert an der Bestandszeile | Start verweigert mit Migrationsfehler | Test mit gefüllter Bestandszeile (`Id = 1`, Pfad mit Schrägstrich), Zeile bleibt `Id = 1` |

## Fragen an den PO (mit Empfehlung)

1. **Soll kanbanE Dateien später selbst umziehen?** Empfehlung: nein; stattdessen D „Ordner ist umgezogen“ (mit I0027), weil Umzug durch kanbanE ein Journal und lange Vorgänge braucht, der Betreiber aber Ordner mit Betriebsmitteln verschieben kann. Ohne Antwort gilt die Empfehlung.
2. **Darf der Superadmin frühere Ordner aus der Liste entfernen?** Empfehlung: erst mit I0027, und nur, wenn kein Eintrag auf sie zeigt; in dieser Karte nein. Ohne Antwort gilt die Empfehlung.

## Quellen / Bezuege

- Auftrag des Betreibers 2026-12-02 (Karte #197); `AI-Team/po-entscheidungen.md` (2026-12-01, „nicht änderbar“, hiermit aufgehoben); `Dokumentation/Auftrag/kanbanE-auftrag.md` (Ablageordner, Transkripte); Betreiber-Regel 2026-12-02 (Factory `gemeinsam/gelerntes.md`)
- WBS `Dokumentation/Planung/kanbane.md` I0009, I0013, I0027, I0107, I0112, I0125; Wireframe `Dokumentation/Auftrag/Wireframes/Instanz.html` (Abschnitt „Ablage und Transkripte“), `Dokumentation/Wireframes/D0004.dc.html` (Navigation „Ablageordner“)
- [ADR-0036](0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), [ADR-0040](0040-register-der-anwendungen-pflegen-eigene-tabelle-kuerzel-fest-repository-text-nie-aufgerufen-lesen-fuer-jeden-pflegen-nur-superadmin-und-entfernen-nur-ohne-gebundene-boards.md) (Muster Pflegeweg), [ADR-0042](0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md) (Instanzwege nur mit Sitzung)
- [A00086 Ablageordner](../Architektur/A00086-ablageordner.md), [A00016 Instanz](../Architektur/A00016-instanz.md)
- Beleg im Code: `Source/KanbanE.BL/Ablage/` (`Ablageordner`, `Ablagepruefung`, `AblageRepository`), `Source/KanbanE.BL/Migrationen/0009_ablage.sql`, `Source/KanbanE.BL/Instanz/Einrichtungsstand.cs`
