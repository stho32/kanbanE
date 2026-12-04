---
id: R00085
status: Neu
datum: 2026-12-04
---

# R00085: Kürzelwechsel einer Person nur für die gewarnte Person

## Beschreibung

Der Superadmin bestätigt einen Kürzelwechsel genau für die Person, deren Folgen er gesehen hat. Die Folgenwarnung nennt dazu einen Stand dieser Person. Eine Bestätigung mit einem Stand, der eine andere Person meint, wird abgewiesen, ohne dass sich etwas ändert, und der Dialog sagt das in Worten. Das gilt für die Seite „Personen“ und für die Benutzerverwaltung, denn beide ändern das Kürzel derselben Person.

Auslöser ist Karte #228: Für Anwendungen bindet #212 die Bestätigung an die Anwendung (Stand als `ETag` der Folgen, `If-Match` beim Wechsel, 412 `anwendung.ausgetauscht`). Der Personenweg löst das Ziel beim Wechsel dagegen neu über das Kürzel auf und ignoriert einen `If-Match` still. Ein Angriff ist das heute nicht: ein Kürzel einer Person wird nie wieder frei, auch nicht nach dem Löschen eines Benutzers, und der Wechsel sperrt Anlegen und Ziel vor jeder Prüfung in derselben Transaktion. Diese Anforderung schafft für alle Ziele des geteilten Bausteins „Kürzel ändern“ denselben Vertrag und schützt auch dann, wenn später ein Weg Personen wirklich löscht.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 7 (Integrität: jede schreibende Aktion eine Transaktion) und die Regel des Betreibers vom 2026-12-02 (der Benutzer entscheidet über einen Kürzelwechsel nach gemeldeten Folgen).

Die Anforderung klammert die Interaction **I0227** „Kürzelwechsel einer Person nur für die gewarnte Person“ (D0015 Personen).

### Domänenbezug
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Folgenwarnung](../Dokumentation/Domaenenwissen/D00055-folgenwarnung.md), [abgelöstes Kürzel](../Dokumentation/Domaenenwissen/D00056-abgeloestes-kuerzel.md)

## User Stories

### US-1
**Die Warnung nennt, für wen sie gilt**

Als Superadmin, der ein Kürzel ändern will, möchte ich, dass die Folgenwarnung an genau die Person gebunden ist, für die sie gezählt hat, damit meine Bestätigung nichts anderes trifft.

**Szenario: Stand an den Folgen**
- **Gegeben** der Agent `pk` „Prüfagent“ und der Agent `entw`
- **Wenn** der Superadmin die Folgen für `pk` → `pko` prüft
- **Dann** nennt die Antwort neben den Zahlen einen Stand von „Prüfagent“
- **Und** die Folgen für `entw` → `entw2` nennen einen anderen Stand

### US-2
**Bestätigung mit fremdem Stand ändert nichts**

Als Superadmin möchte ich, dass ein Wechsel mit dem Stand einer anderen Person abgewiesen wird, damit ich nie eine Person umbenenne, deren Folgen ich nicht gesehen habe.

**Szenario: Eigener Stand**
- **Gegeben** die Folgen für `pk` → `pko` mit dem Stand von „Prüfagent“
- **Wenn** der Superadmin den Wechsel mit diesem Stand bestätigt
- **Dann** heißt „Prüfagent“ `pko`

**Szenario: Fremder Stand**
- **Gegeben** die Folgen für `entw` → `entw2` mit dem Stand von `entw`
- **Wenn** der Superadmin den Wechsel `pk` → `pko` mit dem Stand von `entw` bestätigt
- **Dann** kommt 412 `person.ausgetauscht`
- **Und** `pk` heißt weiter `pk`, es entsteht kein abgelöstes Kürzel und kein Verlaufseintrag

**Szenario: Ohne Stand**
- **Gegeben** ein Aufrufer, der keinen Stand mitsendet
- **Wenn** er `pk` → `pko` mit Bestätigung ändert
- **Dann** heißt „Prüfagent“ `pko` wie heute

### US-3
**Der Dialog sagt, was passiert ist**

Als Superadmin möchte ich nach einer abgewiesenen Bestätigung in Worten lesen, dass unter dem Kürzel jetzt eine andere Person steht, damit ich die Liste neu lade, statt blind erneut zu senden.

**Szenario: Meldung im Dialog**
- **Gegeben** der Dialog „Kürzel ändern“ für `pk` auf der Seite „Personen“, und der Stand der Warnung meint nicht „Prüfagent“
- **Wenn** der Superadmin die Folgen bestätigt und „Kürzel ändern“ wählt
- **Dann** sagt der Dialog „Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst.“ (Wortlaut vorbehaltlich product-owner)
- **Und** er bietet nur „Liste neu laden“, und die Liste zeigt danach `pk`

## Funktionale Anforderungen
- Die Folgen eines Kürzelwechsels einer Person nennen einen Stand, der nur von der Person abhängt, nie von Kürzel oder Name.
- Ein Wechsel mit einem Stand, der nicht genau die Person unter dem Kürzel meint, schreibt nichts und endet mit 412 `person.ausgetauscht`.
- Der Stand wird unter derselben Sperre geprüft, unter der geschrieben wird.
- Ein Wechsel ohne Stand verhält sich wie heute.
- Die Seite „Personen“ und die Benutzerverwaltung zeigen die Abweisung in Worten und bieten nur das Neuladen der Liste.

## Nicht-funktionale Anforderungen
- Sicherheit: Reihenfolge der Prüfungen nach Angriffsmatrix I0199 A5 bleibt; der Stand verrät keinem anderen als dem Superadmin etwas (ohne Recht 403 vor jeder Prüfung des Stands); das Protokoll nennt den Grund `ausgetauscht`, nie Kürzel oder Stand.
- Benutzerfreundlichkeit: die Meldung steht im bestehenden Meldungsbereich des Dialogs, Fokus und Tastaturweg wie bei den übrigen Abweisungen.

## Akzeptanzkriterien

### Bindung an die Person
- [x] **K1** Gegeben der Agent `pk` „Prüfagent“ und der Agent `entw`, wenn der Superadmin die Folgen für `pk` → `pko` und für `entw` → `entw2` prüft, dann nennen beide Antworten einen Stand, die beiden Stände sind verschieden, und eine Abweisung (unbekanntes Kürzel, ungültiges neues Kürzel, ohne Recht) nennt keinen Stand. (US-1; Integration über den Interactor, API für den Kopf)
- [x] **K2** Gegeben die Folgen für `pk` → `pko` mit dem Stand von „Prüfagent“, wenn der Superadmin den Wechsel mit diesem Stand bestätigt, dann heißt „Prüfagent“ `pko`; gezählt: 1 Person geändert, 1 abgelöstes Kürzel neu. Positivkontrolle zu K3. (US-2; Integration und API)
- [x] **K3** Gegeben die Folgen für `pk` → `pko` und für `entw` → `entw2`, wenn der Superadmin `pk` → `pko` mit dem Stand von `entw` bestätigt, dann kommt 412 `person.ausgetauscht`, `pk` heißt weiter `pk`; gezählt: 0 Personen geändert, 0 abgelöste Kürzel neu, 0 Verlaufseinträge. Grenzfälle mit demselben Ergebnis: `*`, die schwache Form des Stands von „Prüfagent“ (`W/…`) und zwei Stände in einer Angabe. Heute rot: der Wechsel gelingt (200), der Stand wird nicht gelesen. (US-2; Integration und API)
- [x] **K4** Gegeben ein Aufrufer ohne Stand, wenn er `pk` → `pko` mit Bestätigung ändert, dann heißt „Prüfagent“ `pko` wie heute; alle bestehenden Proben von R00052 ohne Stand bleiben grün. (US-2; API, Bestand)
- [x] **K5** Gegeben `mi` ohne Superadmin-Recht mit dem Stand von „Prüfagent“, wenn sie den Wechsel sendet, dann kommt 403 `recht.fehlt` wie heute; gegeben der Superadmin mit fremdem Stand und dem unbekannten Kürzel `zz`, dann 404 `person.unbekannt`; gegeben der Superadmin mit fremdem Stand und dem ungültigen neuen Kürzel `PKO`, dann 412 vor 400. Rechnung der Reihenfolge: Recht → Person → Stand → neues Kürzel → Vergabe → Bestätigung. (US-2; Integration)
- [x] **K6** Gegeben der Agent `ax` ohne Zuständigkeit, dessen Folgen der Superadmin geprüft hat, und danach wird `ax` in der Test-Datenbank unter Umgehung der Anwendung entfernt und eine neue Person `ax` angelegt, wenn der Superadmin mit dem Stand der Warnung bestätigt, dann kommt 412 `person.ausgetauscht` und die neue Person heißt weiter `ax`. Begründung: über die Anwendung ist ein Austausch heute nicht herstellbar (Kürzel nie wieder frei); die Probe belegt die Prüfung unter der Sperre. (US-2; Integration)

### Meldung
- [x] **K7** Gegeben der Dialog „Kürzel ändern“ für `pk` auf der Seite „Personen“, dessen Warnung einen Stand von `entw` trägt, wenn der Superadmin die Folgen bestätigt und ändert, dann sagt der Dialog in Worten, dass unter dem Kürzel jetzt eine andere Person steht, bietet nur „Liste neu laden“, sendet genau einen Wechsel, und die Liste zeigt danach `pk`; ohne fremden Stand gelingt derselbe Ablauf (Positivkontrolle). Die Benutzerverwaltung zeigt dieselbe Meldung, weil sie denselben Ablauf öffnet. Heute rot: der Wechsel gelingt. (US-3; Browser, Stand per Route umgeschrieben)

## Betroffene Verzeichnisstruktur
- Logik: `Source/KanbanE.BL/Benutzerverwaltung/Kuerzelwechsel/` (Interactor `KuerzelAendern`, Ausgänge `Kuerzelaenderung`).
- Adapter: `Source/KanbanE.Web/Personen/Kuerzelendpunkt.cs`; Oberfläche `Source/KanbanE.Web/wwwroot/personen.js`, `kuerzel-aendern.js`, `anwendungen.js`.
- Tests spiegeln die Themenordner: `KanbanE.BL.IntegrationTests/Benutzerverwaltung/Kuerzelwechsel/`, `KanbanE.AcceptanceTests/Testfaelle/Personen/`.

## Technische Überlegungen

### Ablauf
1. **Folgen lesen** (`GET /api/personen/{kuerzel}/kuerzel-folgen?neu=…`)
   - 1.1 wie heute zählen; der Ausgang trägt zusätzlich den Stand `"person-<PersonId>"`
   - 1.2 der Adapter setzt den Kopf `ETag` nur bei 200
2. **Wechseln** (`PUT /api/personen/{kuerzel}/kuerzel` mit `If-Match`)
   - 2.1 Adapter: Recht, Inhaltstyp, Größe, Körper wie heute; `If-Match` als erwarteter Stand an den Interactor (fehlt der Kopf: `null`)
   - 2.2 Interactor in einer Transaktion: Anlegen sperren → Ziel sperren → unbekannt? 404 → erwarteter Stand gesetzt und ungleich `"person-<Id>"`? `Ausgetauscht` (412) → neues Kürzel → Vergabe → Bestätigung → schreiben
   - 2.3 Vergleich als exakte Zeichenkette: `*`, `W/…` und Listen sind ungleich

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Kuerzelendpunkt.WechsleAsync` und `LiesFolgenAsync`; `KuerzelAendern.PruefeAsync` nach `SperreZielAsync`; `personen.js` `oeffnePersonenkuerzel`.

- `KuerzelAendern` (Interactor, Integration)
  - `Task<Kuerzelaenderung> AendereAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string neu, bool bestaetigt, string? erwarteterStand, CancellationToken ct)`
  - `static string StandVon(int personId)` — Stand nur aus der Id
- `Kuerzelaenderung.Ausgetauscht` (neuer Ausgang, DTO) — die Person unter dem Kürzel ist nicht die gewarnte
- `Kuerzelaenderung.FolgenGezaehlt` (erweitert) — trägt den Stand

### Änderungen an bestehenden Klassen
- `Kuerzelendpunkt`: `If-Match` lesen, `ETag` setzen, 412 abbilden, Beschreibung um 412 und den Kopf ergänzen.
- `kuerzel-aendern.js`: der Satz zu `anwendung.ausgetauscht` zieht in den Auftrag (`anwendungen.js`); der Baustein nennt kein Ziel mehr.
- `personen.js`: Auftrag um Code und Text für `person.ausgetauscht` und `neuLadenBei` ergänzen.

### Vorplanung der Bubbles (WBS, Entscheidung des entwickler)
- B0824 Stand der Person an den Folgen: PersonId → Stand → Kopf `ETag`
- B0825 Wechsel nur mit dem Stand der gesperrten Person: erwarteter Stand + gesperrtes Ziel → `Ausgetauscht` oder weiter
- B0826 Weg `PUT …/kuerzel` mit `If-Match`: Anfrage → Interactor → 412 bzw. 200
- B0827 Meldung bei Austausch: Fehlercode → Dialogmeldung aus dem Auftrag, nur „Liste neu laden“

Artboard: `Dokumentation/Wireframes/` D0015 (Dialog „Kürzel ändern“, Meldungsbereich) — kein neuer Zustand nötig, die Meldung nutzt den Bereich der übrigen Dialogmeldungen.

## Tests
- Beleg für K1–K3 und K5: `KuerzelAendernApiTests` (Methoden `R00085_…`) und `KuerzelAendernTests.R00085_Wenn_Folgen_zu_einer_anderen_Person_gehoeren_dann_schreibt_nur_der_eigene_Stand`.
- Beleg für K1–K3 und K5 in der Tiefe der Angriffsmatrix I0199 G: `KuerzelAendernStandApiTests` (G1_G3, G4, G5, G11, G12_G16, G13, G15, G17, G19, G20, G21, G24, G35, G40) und `KuerzelAendernStandTests` (G11, G20, G23).
- Beleg K4 (ohne Stand wie heute): `KuerzelAendernStandApiTests.G19_Wenn_derselbe_Wechsel_mit_und_ohne_richtigen_Stand_gesendet_wird_dann_sind_Antwort_und_Zustand_gleich`, dazu die unveränderten R00052-Proben (`KuerzelAendernApiTests`, `KuerzelAendernGrenzenApiTests`); Mutant „Stand pflichtig“ rot.
- Beleg K6 (Austausch unter der Sperre): `KuerzelAendernStandTests.G30_…` (Austausch per Test-SQL, 412; Kontrolle mit dem Stand der neuen Person 200), `G31_…` (Austausch im Fenster vor der Sperre über den Haken `VorDerSperre`: 412 / nur entfernt 404 / sonst 200), `G32_…` (Zeilensperre hält bis zum Schreiben, 1222 aus zweiter Verbindung), `G33_…`; Mutanten „Vergleich entfernt“, „Stand nach dem neuen Kürzel“, „beide Sperren weg“ rot.
- Beleg K7 (Meldung): `KuerzelBindungImBrowserTests.G50_…` (Seite „Personen“, Stand per Route umgeschrieben, echte 412), `G51_…` (Benutzerverwaltung), `G52_…` (Code des anderen Namensraums: allgemeine Abweisung), `G53_…` (Stand je Dialog); Mutanten „Satz fehlt im Auftrag“, „Stand nicht mitgesendet“, „fester Satz im Baustein“ rot.
- Mitnahme B0828 (R00078 CR-M1): `AnwendungskuerzelStandImFensterTests` (G20–G29 über den Haken `vorDerRegistersperre`) und `AnwendungskuerzelStandVertragApiTests` (Vertrag des Stands für Anwendungen, dieselben Angaben aus `Standvertrag`); Mutanten „Stand nicht unter die Sperre“, „null auch als ausgetauscht“, „zielBestehtNoch entfernt“ rot.
- **Unit:** keine neue pure Logik (der Vergleich ist eine Zeile im Interactor).
- **Integration:** K1–K3, K5, K6 über den Interactor gegen SQL Server (Treiber in-process); Zähler je Tabelle für „nichts geschrieben“; Mutant „Vergleich entfernt“ → rot.
- **API:** K1 (Kopf), K2–K4 über den API-Treiber mit roher Verbindung; Beschreibungsprüfung nennt 412.
- **E2E (Browser-Eigenes):** K7 auf der Seite „Personen“, Stand per Route umgeschrieben, Anfragezähler für den Wechsel; die Browser-Tests von I0199, I0200 und I0201 laufen unverändert.

## Abhängigkeiten
- Abhängig von: R00052 Kürzel ändern mit Folgenwarnung (I0199, I0200, grün); Baustein mit `If-Match` aus R00078 / #212 (auf `main`).
- Mitnahme auf derselben Karte #228, Anforderung bleibt R00078: **B0828** (I0201) „Austausch zwischen Vorprüfung und Registersperre als Austausch melden“, Abnahme-Probe aus 212-code-reviewer-2 wörtlich: „Gegeben `kd`/„kanbanD“ und der ETag seiner Warnung, `PUT kd → kx` mit gültigem `If-Match`. Den PUT nach der Vorprüfung, unmittelbar vor der Registersperre anhalten; `kd` regulär entfernen und als „Andere Anwendung“ neu anlegen; PUT freigeben. Erwartet: 412 `anwendung.ausgetauscht`, Ersatzanwendung bleibt `kd`, kein Registereintrag abgelöst. Nur entfernen → 404; nichts austauschen → 200.“ Heute rot: 404 `anwendung.unbekannt`.
- Blockiert: —

## Offene Fragen
- Bauen oder verwerfen: über die Anwendung entsteht unter einem Personenkürzel nie eine andere Person. Empfehlung: bauen (gleicher Vertrag, kein still ignorierter `If-Match`, Schutz für künftige Löschwege). Frage an den product-owner; bis zur Antwort gilt die Empfehlung.
- Wortlaut der Meldung (K7): Vorschlag „Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst.“ — für die Seite „Personen“ und die Benutzerverwaltung gleich. Frage an den product-owner.

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix I0199 um die Zeilen zum Stand ergänzen (security-reviewer, vor dem Bau).

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die offene Stelle aus #212: der Baustein „Kürzel ändern“ bindet die Bestätigung bei Anwendungen an die Anwendung, bei Personen aber nur an das Kürzel, und ein mitgesendeter `If-Match` verpufft dort still. Wenn die Folgen einer Person einen Stand aus ihrer Id nennen und der Wechsel diesen Stand unter derselben Sperre prüft, unter der er schreibt, dann kann eine Bestätigung nur die Person treffen, deren Folgen der Superadmin gesehen hat. Das führt zu einem Vertrag für alle Ziele des Bausteins: wer den Stand mitsendet, bekommt bei Personen und Anwendungen dieselbe Zusage, und die Oberfläche zeigt in beiden Fällen dieselbe Art Meldung. Der Hebel sitzt an der Prüfung unter der Sperre und nicht an der Oberfläche, weil nur dort der Zustand gilt, der geschrieben wird; heute schützt das Kürzelregister davor, später nicht mehr, sobald ein Weg Personen wirklich löscht.

## Missing-Docs
- Glossar „Folgenwarnung“ (D00055) nennt den Stand der Warnung nicht; Ergänzung durch den fachspezialist, wenn gebaut.

## Notizen
- **Prämisse der Karte geprüft (228-planer-1):** ein Austausch der Person zwischen Warnung und Bestätigung ist über die Anwendung nicht herstellbar — `UQ_Kuerzelregister_Kuerzel` (Migration 0023) hält jedes je vergebene Kürzel, Personen werden nur stillgelegt, `BenutzerLoeschenApiTests` belegt „Kürzel bleibt vergeben“; der Wechsel sperrt Anlegen und Ziel vor jeder Prüfung.
- **Verworfene Alternativen:**
  - Nichts bauen, nur die Prämisse festhalten: spart 4 Bubbles, lässt aber einen still ignorierten `If-Match` und zwei Verträge im selben Baustein stehen (bleibt Option des product-owner).
  - Stand aus Kürzel und Zeitpunkt der letzten Änderung: bindet zusätzlich an „Folgen unverändert“, macht aber jede neue Zuständigkeit zwischen Warnung und Bestätigung zu einer 412 — mehr als die Karte verlangt.
  - Stand als Feld im Körper statt `If-Match`: wäre ein zweiter Vertrag neben dem der Anwendungen.
