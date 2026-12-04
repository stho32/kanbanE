---
id: R00078
status: Neu
datum: 2026-12-03
---

# R00078: Kürzel einer Anwendung ändern

## Beschreibung

Der Superadmin kann das Kürzel einer Anwendung im Register ändern, etwa `kd` in `kx`. Bevor sich etwas ändert, zeigt kanbanE ihm, was ohne Zutun folgt (die Herkunft an Aufgaben) und was ins Leere läuft (Agenten und Skripte, die `kd:…` setzen, Filter `origin:kd:…`, Lesezeichen). Erst nach seiner ausdrücklichen Bestätigung ändert sich das Kürzel. Name, Repository-Text und jede Herkunft bleiben an der Anwendung, die Herkunft `kd:I0007` heißt danach `kx:I0007`, und `kd` wird nie wieder frei.

Auslöser ist die Regel des Betreibers vom 2026-12-02: in der Datenbank wird nie per Kürzel verwiesen, ein Kürzel ist änderbar, die Oberfläche meldet vorher die Folgen, und der Benutzer entscheidet. ADR-0049 macht Anwendungskürzel technisch änderbar (die Herkunft verweist per `AnwendungId`) und empfiehlt „mit derselben Folgenwarnung“. Warnung, Bestätigung und Sperre folgen dem Ablauf für Personen aus R00052; nur das Objekt und seine Folgen sind andere.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 6 (die Arbeit hinter der Karte als Verweis) und Leitplanke 7 (Integrität: jede schreibende Aktion eine Transaktion, die Historie wird nie geändert).

Die Anforderung klammert die Interaction **I0201** „Kürzel einer Anwendung ändern, mit Folgenwarnung“ (D0004 Einstellungen der Instanz).

### Domänenbezug
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) (dort nur das Kürzel einer Person; das Anwendungskürzel ist ein eigener Namensraum, siehe „Missing-Docs“), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)

## User Stories

### US-1
**Kürzel wechseln, die Herkunft folgt**

Als Superadmin, der eine Anwendung im Register umbenennen muss, möchte ich ihr Kürzel ändern, ohne eine Herkunft neu setzen zu müssen, damit jede Aufgabe weiter auf dieselbe Anwendung zeigt.

**Szenario: Anwendung mit Herkunft**
- **Gegeben** die Anwendung `kd` „kanbanD“ mit dem Repository-Text `ssh://host/kanbanD` und die Aufgabe „Login reparieren“ mit der Herkunft `kd:I0007`
- **Wenn** der Superadmin im Abschnitt „Anwendungen“ das Kürzel von „kanbanD“ in `kx` ändert und die Folgen bestätigt
- **Dann** zeigt „Login reparieren“ die Herkunft `kx:I0007`
- **Und** das Register nennt `kx` „kanbanD“ mit `ssh://host/kanbanD` und hat genauso viele Einträge wie vorher
- **Und** die Statuszeile sagt „„kanbanD“ heißt jetzt kx.“

**Szenario: Altes Kürzel läuft ins Leere**
- **Gegeben** derselbe Wechsel ist geschehen
- **Wenn** ein Agent an „Suche verbessern“ die Herkunft `kd:I0008` setzt
- **Dann** wird das mit 400 `herkunft.anwendung-unbekannt` abgewiesen, und mit `kx:I0008` gelingt es

### US-2
**Folgen vorher sehen und bewusst entscheiden**

Als Superadmin möchte ich vor dem Ändern sehen, welche Aufgaben und Texte das Kürzel tragen und welche Agenten danach ins Leere laufen, damit ich entscheide, ob der Wechsel das wert ist.

**Szenario: Warnung mit Zahlen**
- **Gegeben** „Login reparieren“ trägt die Herkunft `kd:I0007` und `kd:I0008`, „Suche verbessern“ die Herkunft `kd:I0009`; der Titel „kd:I0010 Export prüfen“ und die Beschreibung von „Suche verbessern“ („Siehe KD:I0012, danach kd:I0013.“) nennen `kd:`, die Titel „ckd:I0001 prüfen“ und „kd I0007 nachziehen“ nicht; der Info-Bereich von „Entwicklung“ sagt „Release-Notizen: kd:2.1“
- **Wenn** der Superadmin `kx` als neues Kürzel wählt und die Folgen prüft
- **Dann** sagt die Warnung zuerst, dass Agenten und Skripte, die `kd:…` als Herkunft setzen, Adressen und Lesezeichen mit `kd` sowie Schnelleingaben und Filter mit `origin:kd:` nicht umgeschrieben werden und danach abgewiesen werden
- **Und** sie nennt „Herkunft an 2 Aufgaben“ als „Folgt ohne Zutun“ und „„kd:“ in 2 Aufgaben und 1 Info-Bereich“ als „Bleibt als Text stehen“
- **Und** sie sagt, dass `kd` nie wieder frei wird, auch nicht für „kanbanD“

**Szenario: Keine Herkunft, keine Erwähnung**
- **Gegeben** die Anwendung `gw` „gitreviewA“ ohne Herkunft und ohne Erwähnung
- **Wenn** der Superadmin `gw2` als neues Kürzel wählt und die Folgen prüft
- **Dann** nennt die Warnung „Keine Herkunft an Aufgaben.“ und „Keine Erwähnungen von gw: gefunden.“, die festen Sätze und die Sperre stehen trotzdem da

**Szenario: Abbrechen**
- **Gegeben** die Warnung zu `kd` → `kx`
- **Wenn** der Superadmin abbricht oder nicht bestätigt
- **Dann** heißt die Anwendung weiter `kd`, und nichts wurde gesendet

### US-3
**Ein altes Anwendungskürzel wird nie wieder frei**

Als Superadmin möchte ich, dass ein abgelöstes Anwendungskürzel gesperrt bleibt, damit ein Agent mit `kd:…` nie still eine andere Anwendung trifft.

**Szenario: Neu vergeben scheitert**
- **Gegeben** `kd` wurde in `kx` geändert
- **Wenn** der Superadmin eine Anwendung `kd` anlegt, das Kürzel von `gw` in `kd` oder das von `kx` zurück in `kd` ändern will
- **Dann** wird das mit 409 abgewiesen, und die Meldung steht in Worten am Feld: das Kürzel ist vergeben, auch frühere Kürzel bleiben vergeben

**Szenario: Ungültig oder unverändert**
- **Gegeben** die Anwendung `kx`
- **Wenn** der Superadmin `KX`, `kx ` (mit Leerzeichen), `k-x` oder wieder `kx` als neues Kürzel wählt
- **Dann** wird das mit 400 abgewiesen (Form bzw. „unverändert“), bevor eine Warnung erscheint, und nichts ändert sich

### US-4
**Nur der Superadmin ändert Anwendungskürzel**

Als `mi`, die Aufgaben mit Herkunft anlegt, kann ich kein Anwendungskürzel ändern, damit nur jemand mit dem Überblick über alle Boards diese Entscheidung trifft.

**Szenario: Kein Recht**
- **Gegeben** `mi` (kein Superadmin) und die Anwendung `kd`
- **Wenn** `mi` den Weg zum Ändern oder zum Prüfen der Folgen für `kd` direkt ruft
- **Dann** antworten beide Wege 403 `recht.fehlt` ohne Zahlen, ein Key des Superadmin bekommt 403, und ohne Anmeldung kommt 401

### US-5
**Kürzel dort ändern, wo ich die Anwendung pflege**

Als Superadmin möchte ich das Kürzel im Abschnitt „Anwendungen“ der Einstellungen ändern, mit derselben Warnung wie bei Personen, und keinen Hinweis mehr lesen, das Kürzel bleibe fest.

**Szenario: Zeilenaktion und Hinweis**
- **Gegeben** die Anwendungen `kd` und `gw`
- **Wenn** der Superadmin den Abschnitt „Anwendungen“ öffnet und „Anwendung anlegen“ wählt
- **Dann** bietet jede Zeile „Kürzel ändern“ an
- **Und** der Hinweis am Kürzel sagt nicht mehr, dass das Kürzel fest bleibt, sondern dass es später nur mit Folgen änderbar ist und ein früheres Kürzel nie wieder frei wird

**Szenario: Fenster war vor dem Wechsel offen**
- **Gegeben** das Fenster von „Login reparieren“ mit der Herkunft `kd:I0007` war offen, während der Superadmin `kd` in `kx` geändert hat
- **Wenn** dort jemand die Herkunft `kd:I0007` entfernt
- **Dann** steht eine Meldung in Worten im Abschnitt „Herkunft“, und danach zeigt er `kx:I0007`

## Funktionale Anforderungen
- Nur der Superadmin mit Sitzung ändert ein Anwendungskürzel oder fragt die Folgen ab; ein Key bekommt 403 wie bei den übrigen Wegen der Instanz.
- Der Wechsel geschieht nur mit ausdrücklicher Bestätigung; ein Aufruf ohne Bestätigung wird mit 400 `kuerzel.unbestaetigt` abgewiesen.
- Die Folgenwarnung zählt die Aufgaben mit Herkunft dieser Anwendung (folgen ohne Zutun, je Aufgabe einmal) und die Aufgaben und Info-Bereiche, deren Titel, Beschreibung bzw. Text das Kürzel mit Doppelpunkt nennen (bleiben als Text stehen). Was kanbanE nicht speichert, nennt sie in festen Sätzen: Agenten und Skripte mit `kd:…`, Adressen, Lesezeichen, Schnelleingaben und Filter `origin:kd:`. Titel, Board-Namen oder Texte zeigt sie nicht, nur Zahlen.
- Eine Erwähnung ist das Kürzel gefolgt von `:`, ohne Unterscheidung von Groß- und Kleinschreibung; davor steht der Textanfang oder ein Zeichen außer `a–z` und `0–9`. Eine Aufgabe zählt einmal, auch bei mehreren Treffern in Titel und Beschreibung.
- Das alte Kürzel wird nie wieder vergeben: nicht beim Anlegen einer Anwendung, nicht bei einem weiteren Wechsel, auch nicht an dieselbe Anwendung, und auch nicht, nachdem die Anwendung entfernt wurde. Das aktuelle Kürzel einer entfernten Anwendung wird wie bisher frei.
- Ein abgelöstes Kürzel löst an keinem Eingang eine Anwendung auf (Herkunft setzen und entfernen, Wege `/api/anwendungen/{kuerzel}`); es wird abgewiesen und nie umgeleitet.
- Personenkürzel und Anwendungskürzel bleiben getrennte Namensräume: `kx` darf zugleich Kürzel einer Person sein.
- Die Hinweise „Das Kürzel bleibt fest …“ (Ändern) und „… Das Kürzel bleibt nach dem Anlegen fest.“ (Anlegen) im Abschnitt „Anwendungen“ werden ersetzt; die 409-Meldung beim Anlegen nennt zusätzlich frühere Kürzel.

## Nicht-funktionale Anforderungen
- Sicherheit: Folgen und Wechsel nur für den Superadmin mit Sitzung, sonst wäre die Zählung ein Orakel über Boards, die der Fragende nicht sieht. Anwendungskürzel werden binär und ohne Auffüllen verglichen. Zwei gleichzeitige Vergaben desselben Kürzels (Wechsel gegen Wechsel, Wechsel gegen Anlegen) enden mit genau einem Erfolg. Eine Angriffsmatrix legt der security-reviewer vor dem Bau an.
- Benutzerfreundlichkeit: die Warnung steht vor der Entscheidung, Bestätigen ist ein eigener Schritt, Abbrechen ändert nichts; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Fokus, Senden, Fehlermeldungen, veraltete Antworten).
- Performance: kein eigenes Leistungsziel im Gate; die Zählung über Herkunft, Titel, Beschreibungen und Info-Bereiche wird auf dem Messbestand beobachtet (`zeitkriterien.md`: Ziel in der Messung, nicht im Gate).
- Betrieb: Protokollzeile `anwendung.kuerzel-geaendert anwendungId=… benutzerId=…`; Name, Repository-Text und Texte nie im Protokoll.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser-Tests nur für Browser-Eigenes (Fokus, Esc, Doppelklick, Text statt Markup, Darstellung); kanbanE hat keinen erklärten Hot Path für diesen Ablauf.

### Kürzel einer Anwendung ändern (I0201)
- [x] **K1** Gegeben die Anwendung `kd` „kanbanD“ mit `ssh://host/kanbanD` und „Login reparieren“ mit der Herkunft `kd:I0007`, wenn der Superadmin `kd` in `kx` ändert und die Folgen bestätigt, dann liest „Login reparieren“ die Herkunft `kx:I0007`, das Register nennt `kx` „kanbanD“ mit `ssh://host/kanbanD` bei unveränderter Anzahl, die Herkunft `kd:I0008` wird mit 400 `herkunft.anwendung-unbekannt` abgewiesen und `kx:I0008` gesetzt, und Name ändern unter `kd` bekommt 404 `anwendung.unbekannt`; gezählt: 1 Anwendung geändert, 1 abgelöstes Kürzel neu, 0 Herkünfte geändert. Heute rot: es gibt keinen Weg zum Wechsel (`Anwendungsendpunkt` kennt nur Liste, Anlegen, Ändern von Name und Text, Entfernen), der Aufruf endet mit 404. (US-1; Integration über den Interactor und API, Browser-Fall in K6)
- [x] **K2** Gegeben die Herkunft `kd:I0007` und `kd:I0008` an „Login reparieren“, `kd:I0009` an „Suche verbessern“, die Titel „kd:I0010 Export prüfen“, „ckd:I0001 prüfen“, „kd I0007 nachziehen“, die Beschreibung „Siehe KD:I0012, danach kd:I0013.“ an „Suche verbessern“ und der Info-Bereich „Release-Notizen: kd:2.1“, wenn der Superadmin die Folgen für `kx` prüft, dann nennt die Warnung zuerst die festen Sätze zu Agenten und Skripten mit `kd:…`, Adressen, Lesezeichen, Schnelleingaben und Filtern `origin:kd:`, danach Herkunft an 2 Aufgaben, Erwähnungen in 2 Aufgaben und 1 Info-Bereich und die Sperre von `kd`. Rechnung: Herkunft an „Login reparieren“ (2 Herkünfte, 1 Aufgabe) und „Suche verbessern“ (1), also 2 Aufgaben; „kd:I0010 Export prüfen“ zählt 1, „Suche verbessern“ zählt 1 (zwei Treffer, eine Aufgabe), „ckd:“ und „kd I0007“ zählen 0, also 2 Aufgaben; ein Info-Bereich mit Treffer, also 1. Leerfall: `gw` ohne alles zeigt 0, 0 und 0 mit denselben festen Sätzen. Heute rot: der Weg der Folgen fehlt (404). (US-2; Integration für die Zählung, Browser für die Darstellung)
- [x] **K3** Gegeben die Warnung zu `kd` → `kx`, wenn der Superadmin abbricht, nicht bestätigt oder den Wechsel ohne Bestätigung direkt sendet, dann heißt die Anwendung weiter `kd`, es entsteht kein abgelöstes Kürzel, und der direkte Aufruf bekommt 400 `kuerzel.unbestaetigt`. Heute rot: der direkte Aufruf bekommt 404 statt 400. (US-2; Integration und API, Browser für Abbrechen und Esc mit Anfragezähler 0)
- [x] **K4** Gegeben `kd` wurde in `kx` geändert, wenn eine Anwendung `kd` angelegt, `gw` in `kd` oder `kx` zurück in `kd` geändert werden soll, dann kommt 409 `anwendung.kuerzel-vergeben` mit der Meldung am Feld, dass auch frühere Kürzel vergeben bleiben; nach dem Entfernen von `kx` (ohne Herkunft) bleibt `kd` vergeben, `kx` wird frei; `KX`, `kx `, `k-x` und 9 Zeichen bekommen 400 `anwendung.kuerzel-ungueltig`, `kx` → `kx` 400 `kuerzel.unveraendert`. Grenze Wettlauf: zwei Wechsel verschiedener Anwendungen auf dasselbe neue Kürzel und ein Wechsel gegen ein gleichzeitiges Anlegen mit demselben Kürzel enden je mit genau einem Erfolg und einer 409, geprüft mit einem Haken zwischen Prüfung und Schreiben (20 Wiederholungen, Positivkontrolle). Heute rot: der Wechsel ist nicht herstellbar; nach Entfernen und Neuanlegen wäre `kd` heute frei. (US-3; Integration gegen eine echte Datenbank, Browser für die Meldung am Feld)
- [x] **K5** Gegeben `mi` ohne Superadmin-Recht und die Anwendung `kd`, wenn sie Folgen oder Wechsel für `kd` direkt ruft, dann antworten beide Wege 403 `recht.fehlt` ohne Zahlen, ein Key des Superadmin bekommt 403 `anmeldung.sitzung-erforderlich`, ohne Anmeldung kommt 401, und ein unbekanntes Kürzel bekommt beim Superadmin 404 `anwendung.unbekannt`. Positivkontrolle: derselbe Aufruf gelingt für den Superadmin mit Sitzung. Heute rot: alle Aufrufe enden mit 404, auch für `mi`. (US-4; API)
- [x] **K6** Gegeben die Anwendungen `kd` und `gw` und ein offenes Fenster von „Login reparieren“ mit `kd:I0007`, wenn der Superadmin im Abschnitt „Anwendungen“ `kd` über „Kürzel ändern“ in `kx` ändert, dann trägt jede Zeile „Kürzel ändern“ (Abtastung aller Zeilen), die Warnung steht vor der Bestätigung, danach sagt die Statuszeile „„kanbanD“ heißt jetzt kx.“ und die Liste zeigt `kx`; die Hinweise am Kürzel in „Anwendung anlegen“ und „Anwendung ändern“ sagen nicht mehr, dass das Kürzel fest bleibt; im offenen Fenster führt das Entfernen von `kd:I0007` zu einer Meldung in Worten und danach zu `kx:I0007`; Kürzel ändern auf den Seiten „Personen“ und „Benutzer“ verhält sich unverändert. Heute rot: die Zeilen bieten nur „Ändern“ und „Entfernen“ (`anwendungen.js:138–146`), die Hinweise sagen „Das Kürzel bleibt fest …“ (`anwendungen.js:174`, `:183`). (US-1, US-2, US-5; Browser)

## Betroffene Verzeichnisstruktur
- Migration: `Source/KanbanE.BL/Migrationen/00xx_anwendungskuerzel_aenderbar.sql`. Die Nummer wird beim Merge vergeben; heute ist `0024` auf einem Kartenzweig die höchste.
- Logik im Themenordner `Source/KanbanE.BL/Anwendungsregister/` (neuer Unterordner `Kuerzelwechsel/`: Folgen zählen, Wechsel unter Sperre, Interactor), Anpassung in `AnwendungRepository` (Anlegen gegen abgelöste Kürzel, Entfernen lässt abgelöste stehen).
- Wege in `Source/KanbanE.Web/Anwendungsregister/`; Oberfläche `wwwroot/anwendungen.js`, `wwwroot/kuerzel-aendern.js` (parametrisiert), `wwwroot/index.html` (Kopf des Dialogs neutral benannt).
- Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests` und `KanbanE.AcceptanceTests`.

## Technische Überlegungen

### Ablauf
1. **Folgen prüfen** — `GET /api/anwendungen/{kuerzel}/kuerzel-folgen?neu=kx`
   - 1.1 Sitzung, Herkunft der Anfrage, Superadmin; sonst 401/403
   - 1.2 altes Kürzel binär auflösen, sonst 404 `anwendung.unbekannt`
   - 1.3 neues Kürzel prüfen: Form (400 `anwendung.kuerzel-ungueltig`), unverändert (400 `kuerzel.unveraendert`), vergeben als aktuelles oder abgelöstes (409 `anwendung.kuerzel-vergeben`)
   - 1.4 zählen: Aufgaben mit Herkunft, Aufgaben mit Erwähnung, Info-Bereiche mit Erwähnung
2. **Wechseln** — `PUT /api/anwendungen/{kuerzel}/kuerzel {neu, bestaetigt}`
   - 2.1 wie 1.1–1.3; ohne `bestaetigt: true` → 400 `kuerzel.unbestaetigt`
   - 2.2 in einer Transaktion: Zeile der Anwendung sperren → neues Kürzel unter Sperre frei? → `Anwendung.Kuerzel` setzen → altes Kürzel als abgelöst eintragen
   - 2.3 Protokoll `anwendung.kuerzel-geaendert anwendungId=… benutzerId=…`, Antwort `{kuerzel, name, repository}`
3. **Oberfläche** — Zeilenaktion „Kürzel ändern“ → Baustein `kuerzel-aendern.js` mit Wegen, Sätzen und Fehlercodes der Anwendung → Liste neu laden, Statuszeile

### Grobentwurf (Vorplanung)

Die Bubbles der WBS als Datenfluss. Es ist Vorplanung; welche es am Ende werden, entscheidet der entwickler beim Bauen.

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0773 Migration: Anwendungskürzel änderbar, abgelöste gesperrt | Schema `dbo.Anwendung` → Schema + Register der Anwendungskürzel | 2-4 |
| B0774 Folgen eines Anwendungskürzelwechsels zählen | AnwendungId + altes Kürzel → `Anwendungskuerzelfolgen` | 2-4 |
| B0775 Anwendungskürzel unter Sperre wechseln | AnwendungId + neues Kürzel + Handelnder + Zeit → `Anwendungskuerzelwechselausgang` | 2-4 |
| B0776 Anwendungskürzel ändern (Interactor) und Folgen lesen | Superadmin + Kürzel (+ Bestätigung) → Folgen bzw. Ergebnis | 2 |
| B0777 Wege `kuerzel-folgen` und `kuerzel` unter `/api/anwendungen/{kuerzel}` | HTTP → B0776 → JSON | 2 |
| B0778 Baustein „Kürzel ändern“ für mehrere Ziele | Auftrag (Wege, Sätze, Codes, Ziel) → Dialog | 2 |
| B0779 Abschnitt Anwendungen: Kürzel ändern mit Folgenwarnung | Zeilenaktion → B0778 → Liste neu lesen | 2-4 |
| B0780 Testsprache, Treiber und Testfälle „Kürzel einer Anwendung ändern“ | Bausteine → Treiber | 2-4 |

**Wichtige Einstiegsstellen:**
- Die Migration legt ein Register der Anwendungskürzel an, Vorbild `0023_kuerzel_aenderbar.sql` (`dbo.Kuerzelregister` mit UNIQUE in `Latin1_General_100_BIN2`, gespeist von einem Auslöser): die Datenbank selbst weist ein früheres Kürzel ab, ohne Prüfen-dann-Handeln. Es ist ein eigenes Register, nicht `dbo.Kuerzelregister`, weil Personen- und Anwendungskürzel getrennte Namensräume sind (ADR-0040). Das Entfernen einer Anwendung (I0024) darf nicht am Register scheitern und lässt die abgelösten Kürzel stehen; wie (Zeilen des aktuellen Kürzels mitlöschen, abgelöste ohne Fremdschlüssel), wählt der entwickler, bei Zweifel der architekt.
- `AnwendungRepository.AnlegenAsync` sperrt heute die ganze Tabelle (`ZaehleAnwendungenFuerAnlage`); der Wechsel sperrt die Zeile wie Entfernen und Herkunft setzen (Angriffsmatrix I0108 E6). Beide Reihenfolgen gehören in den Haken-Test.
- Anwendungs-Endpunkt: zwei neue Unterwege unter `/api/anwendungen/{kuerzel}`, nur mit Sitzung, Vorbild `Kuerzelendpunkt` (Personen).
- Baustein `kuerzel-aendern.js`: nach dem Hinweis aus dem Code-Review #202 zuerst parametrisieren (`auftrag.pfad`, `auftrag.saetze`), die Zustandslogik bleibt.

**Klassen-Entwurf** (Vorschlag):
- `Anwendungskuerzelfolgen` (DTO, immutable) — Aufgaben mit Herkunft, Aufgaben mit Erwähnung, Info-Bereiche mit Erwähnung; nur Zahlen.
- `AnwendungskuerzelwechselRepository` (Operation, Ressource) — Folgen zählen, Wechsel unter Sperre schreiben.
  - `Task<Anwendungskuerzelfolgen> ZaehleFolgenAsync(SqlTransaktion tx, int anwendungId, string altesKuerzel, CancellationToken ct)`
  - `Task<Anwendungskuerzelwechselausgang> WechsleAsync(SqlTransaktion tx, int anwendungId, string neuesKuerzel, int benutzerId, DateTimeOffset zeit, CancellationToken ct)`
- `AnwendungskuerzelAendern` (Interactor, Integration) — Recht, Wechselregel, Bestätigung, Transaktion, Protokoll.
  - `Task<AnwendungskuerzelfolgenErgebnis> LiesFolgenAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu, CancellationToken ct)`
  - `Task<AnwendungskuerzelwechselErgebnis> AendereAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu, bool bestaetigt, CancellationToken ct)`
- Wechselregel: `Kuerzelwechselregel` (Personen) prüft mit `Kuerzelregel`; `Anwendungskuerzel` hat dieselbe Form (`\A[a-z0-9]{1,8}\z`). Eine Regel mit der Formprüfung als Eingabe statt einer Kopie.

### Änderungen an bestehenden Klassen
- `AnwendungRepository`: Anlegen auch gegen abgelöste Kürzel (409 wie bisher), Entfernen lässt abgelöste Kürzel stehen.
- `kuerzel-aendern.js`: Wege, Sätze der Warnung, Fehlercodes und Bezeichnung des Ziels aus dem Auftrag; `personen.js` und `benutzer.js` übergeben ihre heutigen Werte.
- `anwendungen.js`: Zeilenaktion „Kürzel ändern“, Hinweise am Kürzel, 409-Meldung beim Anlegen.
- `index.html`: Kopf des Dialogs `kuerzel-person-name` neutral benennen.

### Hinweise für den gestalter (Artboard D0004, Abschnitt Anwendungen)
- Zeilenaktion „Kürzel ändern“ neben „Ändern“ und „Entfernen“; derselbe Dialog wie in D0015, ohne eigene Gestaltung, mit Kopf „kanbanD · Bisheriges Kürzel: kd“.
- Zustände der Warnung für eine Anwendung: mit Zahlen, Leerfall, 409 vergeben (auch früheres Kürzel), erledigt (Statuszeile), Fremdtext im Namen; hell, dunkel, 360 px.
- Hinweise in allen Zuständen „Anwendung anlegen“ und „Anwendung ändern“ ersetzen (heute „Das Kürzel bleibt fest …“).
- Wortlaut-Vorschlag (Freigabe durch den product-owner), Überschrift „Folgen der Änderung“, „Läuft ins Leere“ zuerst:
  - „Läuft ins Leere: Agenten und Skripte, die „kd:…“ als Herkunft setzen, Adressen und Lesezeichen mit „kd“, Schnelleingaben und Filter mit „origin:kd:“.“
  - „Folgt ohne Zutun: Herkunft an 2 Aufgaben, Name und Repository-Text.“ — Leerfall „Keine Herkunft an Aufgaben.“
  - „Bleibt als Text stehen: „kd:“ in 2 Aufgaben und 1 Info-Bereich.“ — Leerfall „Keine Erwähnungen von kd: gefunden.“
  - „„kd“ wird nie wieder frei, auch nicht für „kanbanD“.“
  - Ankreuzfeld wie bei Personen: „Ich habe die Folgen gelesen und will das Kürzel ändern.“
  - Erfolg „„kanbanD“ heißt jetzt kx.“; 404 „Diese Anwendung ist unter dem bisherigen Kürzel nicht mehr verfügbar.“; 409 „Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.“
  - Hinweis „Anwendung anlegen“: „1 bis 8 Zeichen: Kleinbuchstaben a–z und Ziffern 0–9. Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.“; Hinweis „Anwendung ändern“: „Das Kürzel änderst du mit „Kürzel ändern“ in der Liste.“

## Tests
Nach der Test-Pyramide; jedes Szenario wird mindestens ein Test, jeder Test war einmal rot.

**Unit:**
- Wechselregel mit der Form der Anwendung (Form, unverändert, Groß-/Kleinschreibung, Leerzeichen).
- Regel der Erwähnung `kd:`, falls sie als pure Funktion entsteht (Wortgrenze davor, `KD:`, `ckd:`, `kd ` ohne Doppelpunkt).

**Integration (echte Datenbank):**
- Migration (Rückfüllung, Auslöser, Entfernen), Zählung (Rechenbeispiel K2), Wechsel mit Sperre und Wettlauf-Haken in beiden Reihenfolgen (K4).
- Interactor mit allen Fehlercodes (K1, K3, K5).
- Schemaregel aus I0196 bleibt grün (Kürzel nie Fremd- oder Primärschlüssel).

**E2E (Browser):**
- Zeilenaktion und Dialog im Abschnitt „Anwendungen“: Fokus, Esc, Doppelklick mit verzögertem Server, Bestätigung, Meldung am Feld, Fremdtext.
- Offenes Fenster mit Herkunft `kd:I0007` nach dem Wechsel (K6).
- Bestehende Browser-Tests von I0199 und I0200 laufen unverändert grün (Parametrisierung des Bausteins).

## Abhängigkeiten
- Abhängig von:
  - R00032 Register der Anwendungen pflegen (I0024, grün)
  - R00047 Herkunft setzen und entfernen (I0108, Code auf `main`)
  - R00052 Kürzel ändern mit Folgenwarnung (I0199, Code auf `main`: Baustein, Muster der Sperre)
  - R00044 Verweise per Primärschlüssel (I0196, Code auf `main`: `Anwendung.Id`, Herkunft per `AnwendungId`)
- Blockiert: nichts.
- Berührt (Bauhinweise):
  - **#203 Git-Remotes (I0202–I0205, R00056–R00058, Zweig `karte/203`, nicht auf `main`)**: Zuordnungen hängen an der Anwendungs-Id und folgen ohne Zutun (R00057, Notiz „#212“). Wer später auf `main` kommt, nimmt den anderen mit: neue Wege unter `/api/anwendungen/{kuerzel}` (z. B. Lesen einer Anwendung mit Klon-Adresse) lösen das abgelöste Kürzel nicht auf, und `anwendungen.js` bekommt Zeilenaktionen von beiden Karten (Konflikt erwartet). Kommt #203 zuerst, nennt der feste Satz „Folgt ohne Zutun“ zusätzlich „Git-Remote-Zuordnungen“.
  - **I0078 Anwendungen binden (nicht auf `main`)**: bindet ein Board per Id, gehört „gebundene Boards“ in „Folgt ohne Zutun“, wenn I0078 vorher kommt.
  - **I0066 Filter `origin:`** und **I0095 Schnelleingabe** (nicht auf `main`): bis dahin nur fester Satz; ein gespeicherter Filter mit Kürzel wäre ein Verweis per Kürzel (Factory-Regel „Datenmodell“) und muss dort per Id gespeichert werden.

## Offene Fragen
Alle Fragen sind nach Empfehlung entschieden und gelten bis zur Antwort des product-owner (WBS „Offene Fragen“).
- **Abgelöstes Anwendungskürzel nie wieder frei, auch nach dem Entfernen der Anwendung?** Empfehlung: ja, gleiche Regel wie bei Personen (PO #202, Zeile 145); das aktuelle Kürzel einer entfernten Anwendung wird wie bisher frei.
- **Wortlaute** der Warnung, der Hinweise und der Meldungen für Anwendungen: Vorschlag unter „Hinweise für den gestalter“; Freigabe mit dem Artboard-Nachtrag D0004.
- **Was die Warnung zählt**: dieselben Quellen wie bei Personen (Titel, Beschreibung, Info-Bereich), Kommentare nicht. Empfehlung: ja; sollen Kommentare zählen, dann für Personen und Anwendungen zugleich in einer eigenen Karte.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0004, Abschnitt Anwendungen, ergänzen (gestalter), Freigabe durch den product-owner vor B0779.
- Angriffsmatrix durch den security-reviewer vor dem Bau. Kandidaten: Zählung als Orakel, Recht je Weg (Key, `mi`), Wettlauf Wechsel gegen Anlegen und gegen Entfernen, Auflösung abgelöster, groß geschriebener und aufgefüllter Kürzel an Herkunft- und Registerwegen, LIKE-Muster der Erwähnung.

## Manuelle Nachbereitungstätigkeiten
- Glossar: Eintrag „Anwendung“ mit Anwendungskürzel (änderbar mit Folgenwarnung, nie wieder frei) und Abgrenzung zu D00041 (fachspezialist; offene Frage der WBS seit I0024).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Regel des Betreibers: Kürzel sind änderbar, der Benutzer entscheidet nach einer Folgenwarnung. Für Anwendungen verbietet heute die Oberfläche den Wechsel („Das Kürzel bleibt fest“), obwohl die Datenbank seit R00044 und R00047 nur noch per Id verweist. Wenn der Superadmin das Kürzel ändert, ändert sich deshalb genau eine Zeile; jede Herkunft folgt ohne Zutun und liest sich danach als `kx:I0007`. Was danach bricht, liegt außerhalb der Ids: Agenten und Skripte, die `kd:…` schreiben, Texte mit `kd:`, Lesezeichen. Genau das zählt und nennt die Warnung vor der Bestätigung, so dass der Superadmin entscheidet. Die Sperre des alten Kürzels verhindert den gefährlichsten Folgefehler: ein Agent mit `kd:…` träfe sonst still eine später angelegte Anwendung `kd`.

## Missing-Docs
- Das Glossar kennt „Anwendung“ und „Herkunft (einer Aufgabe)“ nicht (offene Fragen der WBS zu I0024 und I0108); D00041 beschreibt nur das Kürzel einer Person.
- Die Regel der Erwähnung `kd:` stammt aus dieser Anforderung, nicht aus dem Auftrag; die Schnelleingabe (I0095) und der Filter `origin:` (I0066) sollten dieselbe Regel nutzen.

## Notizen
- **Teilbelege #212:** K3 — `AnwendungskuerzelApiTests.N5_*`, `AnwendungskuerzelBrowserTests` (Esc, danach unverändertes Register, positiver Wechsel). K5 — `AnwendungskuerzelApiTests.A1_*`, `A2_A3_*` und `Wenn_der_Superadmin_bestaetigt_*`. Die Muss-Matrix ist noch nicht vollständig belegt. Nacharbeit Lauf 5: K3 auch bei ausgetauschter Anwendung — `AnwendungskuerzelStandApiTests` (412 `anwendung.ausgetauscht`, Stand als ETag/`If-Match`), `AnwendungskuerzelBrowserTests.CR_M1_*`.
- **Umfang**: I0201 Kürzel einer Anwendung ändern: 8 Bubbles · 3 klar (Aufwand 2, Richtwert ungemessen) · 5 unklar (Bandbreite 2–4 h je Bubble) — gezählt in der WBS.
- **Verworfene Alternativen**:
  - *Alte Herkunftstexte umleiten (`kd:` → `kx:`)*: ein still weiterlaufender Agent unter neuem Kürzel fällt weniger auf als ein Fehler; gleiche Entscheidung wie bei Personen (ADR-0049).
  - *Texte mit `kd:` umschreiben*: ändert Inhalte anderer ohne deren Zutun und widerspricht der unveränderlichen Historie; die Warnung zählt nur.
  - *Ein gemeinsames Register für Personen- und Anwendungskürzel*: verbindet zwei Namensräume, die heute gleich lauten dürfen (ADR-0040), und würde bestehende Kürzel kollidieren lassen.
  - *Kürzel im Dialog „Anwendung ändern“ freigeben*: der Wechsel bräuchte dann Warnung und Bestätigung mitten im Speichern von Name und Text; ein eigener Weg mit dem bestehenden Baustein trennt die Entscheidung sauber.
