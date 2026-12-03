---
id: R00052
status: Neu
datum: 2026-12-03
---

# R00052: Kürzel ändern mit Folgenwarnung

## Beschreibung

Der Superadmin kann das Kürzel einer Person ändern. Das gilt für Menschen mit Benutzer, für abgebildete Menschen und für Agenten. Er tut es auf der Seite „Personen“ oder in der Benutzerverwaltung. Bevor sich etwas ändert, zeigt kanbanE ihm konkret, was folgt und was ins Leere läuft. Erst wenn er das ausdrücklich bestätigt, ändert sich das Kürzel. Das alte Kürzel wird danach nie wieder frei, und der Verlauf eines Benutzers nennt den Wechsel. Außerdem erkennt die Benutzerverwaltung den Superadmin nicht mehr am Kürzel `sa`.

Auslöser ist die Vorgabe des Betreibers vom 2026-12-02: „Die potenziellen Herausforderungen bei der Änderung von Kürzeln sollten bei Personen-/Benutzeranlagen gemeldet werden, aber die finale Entscheidung, ob er das wirklich will, bleibt beim Benutzer. Manchmal ist es halt notwendig.“ Möglich wird das erst durch R00044 (Verweise per Primärschlüssel, ADR-0049): Zuständigkeiten, Rechte, Keys und Verlauf hängen an der Id und folgen ohne Zutun.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 4 (nachvollziehbar, wer handelte; die Historie wird nie umgeschrieben) und Leitplanke 7 (Integrität).

Die Anforderung klammert zwei Interactions der WBS. **I0199** „Kürzel einer Person ändern, mit Folgenwarnung“ (D0015 Personen) umfasst Weg, Warnung, Sperre und Personenseite. **I0200** „Kürzel eines Benutzers in der Benutzerverwaltung ändern“ (D0004) umfasst die Benutzerverwaltung samt Verlauf und Superadmin-Erkennung. Für das Kürzel einer Anwendung gibt es einen eigenen Knoten, **I0201**; er gehört nicht zu dieser Anforderung (siehe „Notizen“).

### Domänenbezug
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)

## User Stories

### US-1
**Kürzel wechseln, Zuständigkeiten folgen**

Als Superadmin, der einen Agenten umbenennen muss, möchte ich sein Kürzel ändern, ohne eine Aufgabe neu zuweisen zu müssen, damit Karten, Rechte und Verlauf weiter zur selben Person gehören.

**Szenario: Agent mit zwei Zuständigkeiten**
- **Gegeben** der Agent `pk` „Prüfagent“, zuständig an „Login reparieren“ und „Suche verbessern“ auf dem Board „Entwicklung“
- **Wenn** der Superadmin auf der Seite „Personen“ das Kürzel von „Prüfagent“ in `pko` ändert und die Folgen bestätigt
- **Dann** zeigen beide Karten `pko`
- **Und** die Liste „Personen“ nennt „Prüfagent“ mit `pko` und hat genauso viele Einträge wie vorher
- **Und** die Statuszeile sagt „„Prüfagent“ heißt jetzt pko.“

**Szenario: Altes Kürzel läuft ins Leere**
- **Gegeben** derselbe Wechsel ist geschehen
- **Wenn** `mi` eine Aufgabe mit dem Zuständigen `pk` anlegt
- **Dann** wird sie mit 400 `zustaendige.unbekannt` abgewiesen, und mit `pko` gelingt sie

### US-2
**Folgen vorher sehen und bewusst entscheiden**

Als Superadmin möchte ich vor dem Ändern sehen, was der Wechsel kaputt macht, damit ich entscheide, ob er das wert ist.

**Szenario: Warnung mit Zahlen**
- **Gegeben** `pk` ist zuständig an 2 Aufgaben; der Titel von „Review @pk“ und die Beschreibung von „Suche verbessern“ („Frage an @PK, danach @pk.“) erwähnen `pk`, der Titel „Rückfrage @pkx“ nicht; der Info-Bereich von „Entwicklung“ sagt „Urlaub: @pk bis Freitag“
- **Wenn** der Superadmin `pko` als neues Kürzel wählt und die Folgen prüft
- **Dann** nennt die Warnung „2 Zuständigkeiten folgen ohne Zutun“ und „Erwähnungen von @pk in 2 Aufgaben und 1 Info-Bereich bleiben als Text stehen“
- **Und** sie sagt, dass Agenten und Skripte mit `X-KanbanE-Wer: pk`, Adressen, Lesezeichen, Schnelleingaben und Filter mit `pk` nicht umgeschrieben werden und danach abgewiesen werden
- **Und** sie sagt, dass `pk` nie wieder frei wird, auch nicht für „Prüfagent“

**Szenario: Keine Erwähnungen**
- **Gegeben** der Agent `entw` ohne Zuständigkeit und ohne Erwähnung
- **Wenn** der Superadmin `entw2` als neues Kürzel wählt und die Folgen prüft
- **Dann** nennt die Warnung „Keine Zuständigkeiten.“ und „Keine Erwähnungen von @entw gefunden.“, die festen Sätze und die Sperre stehen trotzdem da

**Szenario: Abbrechen**
- **Gegeben** die Warnung zu `pk` → `pko`
- **Wenn** der Superadmin abbricht oder nicht bestätigt
- **Dann** heißt die Person weiter `pk`, und nichts wurde gesendet

### US-3
**Ein altes Kürzel wird nie wieder frei**

Als Superadmin möchte ich, dass ein abgelöstes Kürzel gesperrt bleibt, damit ein Agent oder Text mit dem alten Kürzel nie eine andere Person trifft.

**Szenario: Neu vergeben scheitert**
- **Gegeben** `pk` wurde in `pko` geändert
- **Wenn** jemand eine Person `pk` anlegt, der Superadmin einen Benutzer mit Kürzel `pk` anlegt oder das Kürzel von `entw` in `pk` ändern will
- **Dann** wird das mit 409 abgewiesen, und die Meldung steht in Worten am Feld: das Kürzel ist vergeben, auch frühere Kürzel bleiben vergeben

**Szenario: Ungültig oder unverändert**
- **Gegeben** die Person `pko`
- **Wenn** der Superadmin `PKO`, `pko ` (mit Leerzeichen), `p-k` oder wieder `pko` als neues Kürzel wählt
- **Dann** wird das mit 400 abgewiesen (Form bzw. „unverändert“), bevor eine Warnung erscheint, und nichts ändert sich

### US-4
**Nur der Superadmin ändert Kürzel**

Als `mi`, die Agenten anlegt, sehe ich keine Möglichkeit, ein Kürzel zu ändern, damit nur jemand mit dem Überblick über alle Boards diese Entscheidung trifft.

**Szenario: Kein Recht**
- **Gegeben** `mi` (kein Superadmin) und der von ihr angelegte Agent `entw`
- **Wenn** `mi` die Seite „Personen“ öffnet oder den Weg zum Ändern bzw. zum Prüfen der Folgen direkt ruft
- **Dann** bietet ihr keine Zeile „Kürzel ändern“ an, beide Wege antworten 403 `recht.fehlt`, auch für ihr eigenes Kürzel, und ohne Anmeldung kommt 401

### US-5
**Kürzel in der Benutzerverwaltung**

Als Superadmin, der Benutzer verwaltet, möchte ich das Kürzel eines Benutzers dort ändern, wo ich ihn pflege, und den Wechsel in seinem Verlauf sehen. Auch mein eigenes Kürzel will ich ändern können, ohne dass die Verwaltung mich danach für einen gewöhnlichen Benutzer hält.

**Szenario: Superadmin heißt root**
- **Gegeben** der Superadmin hat sein Kürzel `sa` in `root` geändert, `jb` „Jonas Bauer“ in `jbx`, und es gibt `ab`
- **Wenn** er die Liste der Benutzer öffnet
- **Dann** bietet die Zeile `root` weder „Passwort neu setzen“ noch „Löschen“ an, die Zeilen `jbx` und `ab` schon
- **Und** jede aktive Zeile bietet „Kürzel ändern“ mit derselben Folgenwarnung wie die Seite „Personen“

**Szenario: Verlauf und Anmeldung**
- **Gegeben** derselbe Wechsel von `jb` in `jbx`
- **Wenn** der Superadmin den Verlauf von „Jonas Bauer“ öffnet
- **Dann** steht dort „Kürzel geändert: jb → jbx“ mit Zeit und „Durch root“
- **Und** Jonas Bauer meldet sich mit seinem unveränderten Anmeldenamen und Passwort an

## Funktionale Anforderungen
- Nur der Superadmin mit Sitzung ändert ein Kürzel oder fragt die Folgen ab, für jede Person; ein Key bekommt 403 wie bei den übrigen Wegen der Instanz.
- Der Wechsel geschieht nur mit ausdrücklicher Bestätigung; ein Aufruf ohne Bestätigung wird mit 400 `kuerzel.unbestaetigt` abgewiesen.
- Die Folgenwarnung zählt, was nicht per Id hängt und in der Datenbank steht: Erwähnungen in Titeln, Beschreibungen und Info-Bereichen. Dazu zählt sie die Zuständigkeiten, die ohne Zutun folgen. Was kanbanE nicht speichert, nennt sie in festen Sätzen: Wer-Kopf von Agenten, Adressen, Lesezeichen, Schnelleingaben, Filter und Wege mit Kürzel. Titel, Board-Namen oder Texte zeigt sie nicht, nur Zahlen. Bei Menschen mit Benutzer nennt sie zusätzlich: Anmeldename und Passwort bleiben unverändert; bei Agenten steht „Läuft ins Leere“ zuerst.
- Eine Erwähnung ist `@` gefolgt vom Kürzel, ohne Unterscheidung von Groß- und Kleinschreibung. Danach folgt kein Kleinbuchstabe und keine Ziffer, oder der Text endet. Eine Aufgabe zählt einmal, auch bei mehreren Treffern in Titel und Beschreibung.
- Das alte Kürzel wird nie wieder vergeben: nicht beim Anlegen einer Person, nicht beim Anlegen eines Benutzers, nicht bei einem weiteren Wechsel, auch nicht an dieselbe Person.
- Ein abgelöstes Kürzel löst an keinem Eingang eine Person auf (Pfade, Zuständige); es wird abgewiesen und nie umgeleitet.
- Für einen Benutzer entsteht ein Ereignis per Id; der Verlauf zeigt es als „Kürzel geändert: alt → neu“. Für jede Person bleiben altes Kürzel, Zeitpunkt und Handelnder in der Tabelle der abgelösten Kürzel.
- Die Benutzerliste nennt je Eintrag, ob er der Superadmin ist; die Oberfläche erkennt den Superadmin daran, nie am Kürzel.
- Die Hinweise „Kürzel nicht änderbar“ in den Dialogen „Person anlegen“ und „Benutzer anlegen“ werden durch „Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.“ ersetzt; die Kollisionsmeldung am Anlegen nennt zusätzlich frühere Kürzel.

## Nicht-funktionale Anforderungen
- Sicherheit: Folgen und Wechsel nur für den Superadmin. Für alle anderen wäre die Zählung ein Orakel über Boards, die sie nicht sehen. Kürzel werden überall binär verglichen, ohne Auffüllen; das betrifft auch die Lesestellen, die der security-reviewer zu #201 benannt hat. Zwei gleichzeitige Vergaben desselben Kürzels enden mit genau einem Erfolg. Eine Angriffsmatrix legt der security-reviewer vor dem Bau an.
- Benutzerfreundlichkeit: Die Warnung steht vor der Entscheidung, nie danach. Bestätigen ist ein eigener Schritt. Abbrechen ändert nichts. Für die Oberfläche gelten die Punkte der Prüfliste Oberfläche aus `AI-Team/entwickler.md`: Fokus, Senden, Fehlermeldungen, veraltete Antworten.
- Performance: kein eigenes Leistungsziel im Gate. Die Zählung über Titel, Beschreibungen und Info-Bereiche wird auf dem Messbestand beobachtet (`zeitkriterien.md`: Ziel in der Messung, nicht im Gate).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser-Tests nur für Browser-Eigenes (Fokus, Esc, Doppelklick, Text statt Markup, Darstellung); kanbanE hat keinen erklärten Hot Path für diesen Ablauf.

### Kürzel einer Person ändern (I0199)
- [x] **K1** Gegeben der Agent `pk` „Prüfagent“, zuständig an „Login reparieren“ und „Suche verbessern“, wenn der Superadmin sein Kürzel in `pko` ändert und die Folgen bestätigt, dann zeigen beide Karten `pko`, die Personenliste nennt „Prüfagent“ mit `pko` bei unveränderter Anzahl, eine neue Aufgabe mit dem Zuständigen `pk` wird mit 400 `zustaendige.unbekannt` abgewiesen und mit `pko` angelegt; außerhalb der Person und der abgelösten Kürzel ändert sich keine Zeile (gezählt: 1 Person geändert, 1 abgelöstes Kürzel neu, 0 Zuständigkeiten geändert). Heute rot: der Wechsel scheitert an `person.kuerzel-fest`. (US-1; Integration über den Interactor, ein Browser-Fall über die Seite „Personen“) — Beleg: KuerzelAendernApiTests.K1, KuerzelAendernTests.K1 (Interactor), KuerzelWechselnTests (1 Person, 1 Registerzeile, 0 Zuständigkeiten geändert), KuerzelAendernImBrowserTests.K1_K2
- [x] **K2** Gegeben `pk` mit 2 Zuständigkeiten, Titel „Review @pk“, Beschreibung „Frage an @PK, danach @pk.“, Titel „Rückfrage @pkx“ und Info-Bereich „Urlaub: @pk bis Freitag“, wenn der Superadmin die Folgen für `pko` prüft, dann nennt die Warnung 2 Zuständigkeiten, Erwähnungen in 2 Aufgaben und 1 Info-Bereich, die festen Sätze zu `X-KanbanE-Wer: pk`, Adressen, Lesezeichen, Schnelleingaben und Filtern und die Sperre von `pk`. Rechnung: „Review @pk“ zählt 1, „Suche verbessern“ zählt 1 (zwei Treffer, eine Aufgabe), „@pkx“ zählt 0, also 2 Aufgaben; ein Info-Bereich mit Treffer, also 1. Leerfall: `entw` ohne alles zeigt 0 und 0 mit denselben festen Sätzen. (US-2; Integration für die Zählung, Browser für die Darstellung) — Beleg: KuerzelfolgenZaehlenTests (Rechenbeispiel 2/2/1, Regeltabelle, Leerfall), KuerzelAendernApiTests.K2, KuerzelAendernImBrowserTests.K1_K2 und K2 (Mensch mit Benutzer)
- [x] **K3** Gegeben die Warnung zu `pk` → `pko`, wenn der Superadmin abbricht, nicht bestätigt oder den Wechsel ohne Bestätigung direkt sendet, dann heißt die Person weiter `pk`, es entsteht kein Ereignis und kein abgelöstes Kürzel, und der direkte Aufruf bekommt 400 `kuerzel.unbestaetigt`. (US-2; Integration und API, Browser für Abbrechen und Esc mit Anfragezähler 0) — Beleg: KuerzelAendernApiTests.K3 (8 Körper), KuerzelAendernTests.K3, KuerzelAendernImBrowserTests.K3 (Esc, Abbrechen, Anfragezähler 0)
- [x] **K4** Gegeben `pk` wurde in `pko` geändert, wenn eine Person `pk`, ein Benutzer mit Kürzel `pk` angelegt oder `entw` in `pk` geändert werden soll, dann kommt 409 mit der Meldung am Feld, dass auch frühere Kürzel vergeben bleiben; `PKO`, `pko ` und `p-k` als neues Kürzel bekommen 400, `pko` → `pko` 400 „unverändert“. Grenze Wettlauf: zwei Wechsel verschiedener Personen auf dasselbe neue Kürzel und ein Wechsel gegen ein gleichzeitiges Anlegen mit demselben Kürzel enden je mit genau einem Erfolg und einer 409, geprüft mit einem Haken zwischen Prüfung und Schreiben (20 Wiederholungen, Positivkontrolle). (US-3; Integration gegen eine echte Datenbank, Browser für die Meldung am Feld) — Beleg: KuerzelAendernApiTests.K4, KuerzelAendernTests.K4, F4, F5, F6 (je 20 Runden mit Haken), KuerzelregisterMigrationTests, KuerzelAendernImBrowserTests.K4
- [x] **K5** Gegeben `mi` ohne Superadmin-Recht und ihr Agent `entw`, wenn sie die Seite „Personen“ öffnet oder Folgen bzw. Wechsel für `entw` oder für sich selbst direkt ruft, dann bietet keine Zeile „Kürzel ändern“ an (Abtastung aller Zeilen), beide Wege antworten 403 `recht.fehlt` ohne Zahlen, ein Key des Superadmin bekommt 403, ohne Anmeldung kommt 401, und ein unbekanntes Kürzel bekommt beim Superadmin 404. Positivkontrolle: derselbe Aufruf gelingt für den Superadmin mit Sitzung. (US-4; API, Browser-Spiegelfall `mi`) — Beleg: KuerzelAendernApiTests.K5, KuerzelAendernTests.K5 (gegen unerreichbare Datenbank), KuerzelAendernImBrowserTests.K5; Keys bekommen 403 anmeldung.sitzung-erforderlich (Angriffsmatrix E1)

### Kürzel in der Benutzerverwaltung (I0200)
- [x] **K6** Gegeben der Superadmin hat sein Kürzel `sa` in `root` und das von `jb` in `jbx` geändert, und es gibt `ab`, wenn er die Liste der Benutzer öffnet, dann bietet `root` weder „Passwort neu setzen“ noch „Löschen“, `jbx` und `ab` schon, jede aktive Zeile bietet „Kürzel ändern“, der Verlauf von „Jonas Bauer“ nennt „Kürzel geändert: jb → jbx“ durch `root`, und Jonas Bauer meldet sich mit seinem Anmeldenamen an. Heute rot: die Liste erkennt den Superadmin am Kürzel `sa` (`benutzer.js`), nach dem Wechsel hätte `root` „Löschen“. (US-5; Integration für Liste und Verlauf, Browser für die Zeilenaktionen) — Beleg: KuerzelInDerBenutzerverwaltungApiTests.K6, KuerzelwechselImVerlaufTests, KuerzelInDerBenutzerverwaltungImBrowserTests.K6 (hell 1120, dunkel 360)

## Betroffene Verzeichnisstruktur
- Migration: `Source/KanbanE.BL/Migrationen/00xx_kuerzel_aenderbar.sql`. Die Nummer wird beim Merge vergeben; heute ist `0021` auf `karte/108` die höchste.
- Logik im Themenordner `Source/KanbanE.BL/Personen/` (Wechsel, Folgen, abgelöste Kürzel), Anpassungen in `Benutzer/` (Anlegen, Anzeige, Stilllegung: binärer Vergleich), `Benutzerverwaltung/` (Liste mit `istSuperadmin`, Verlauf).
- Wege in `Source/KanbanE.Web/Personen/`; Oberfläche `wwwroot/personen.js`, `benutzer.js`, `benutzer-verlauf.js`, neuer Baustein `wwwroot/kuerzel-aendern.js`, Hinweise in `index.html`.
- Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests` und `KanbanE.AcceptanceTests`.

## Technische Überlegungen

### Ablauf
1. **Folgen prüfen** — `GET /api/personen/{kuerzel}/kuerzel-folgen?neu=pko`
   - 1.1 Sitzung, Herkunft, Superadmin; sonst 401/403
   - 1.2 altes Kürzel binär auflösen, sonst 404 `person.unbekannt`
   - 1.3 neues Kürzel prüfen: Form (400), unverändert (400), vergeben als aktuelles oder abgelöstes (409)
   - 1.4 zählen: Zuständigkeiten, Aufgaben mit Erwähnung, Info-Bereiche mit Erwähnung; dazu Art und „mit Benutzer“
2. **Wechseln** — `PUT /api/personen/{kuerzel}/kuerzel {neu, bestaetigt}`
   - 2.1 wie 1.1–1.3; ohne `bestaetigt: true` → 400 `kuerzel.unbestaetigt`
   - 2.2 in einer Transaktion: Person sperren → neues Kürzel unter Sperre frei? → `Person.Kuerzel` setzen → altes Kürzel als abgelöst eintragen → bei einem Benutzer `benutzer.kuerzel-geaendert` per Id
   - 2.3 Protokoll `person.kuerzel-geaendert personId=… benutzerId=…`, Antwort `{kuerzel, name}`
3. **Oberfläche** — Zeilenaktion → Dialog: neues Kürzel → Folgen laden → Warnung → Bestätigung ankreuzen → „Kürzel ändern“ → Liste neu laden, Statuszeile; ein geändertes Kürzel nach der Warnung verwirft die Bestätigung

### Grobentwurf (Vorplanung)

Die Bubbles der WBS als Datenfluss. Es ist Vorplanung; welche es am Ende werden, entscheidet der entwickler beim Bauen.

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0614 Migration: Kürzel änderbar, abgelöste Kürzel gesperrt | Schema mit Trigger → ohne Trigger + Tabelle abgelöster Kürzel | 2 |
| B0615 Kürzelwechsel prüfen | altes + neues Kürzel → gültig oder Fehlercode | 2 |
| B0616 Folgen eines Kürzelwechsels zählen | PersonId + altes Kürzel → `Kuerzelfolgen` | 2-4 |
| B0617 Kürzel unter Sperre wechseln | PersonId + neues Kürzel + Handelnder + Zeit → `Kuerzelwechselausgang` | 2-4 |
| B0618 Kürzel ändern (Interactor) und Folgen lesen | Superadmin + Kürzel (+ Bestätigung) → Folgen bzw. Ergebnis | 2 |
| B0619 Wege `kuerzel-folgen` und `kuerzel` | HTTP → B0618 → JSON | 2 |
| B0620 Kürzelvergleiche binär an allen Lesestellen | SQL-Konstanten → binärer Vergleich | 2 |
| B0621 Personenseite: Kürzel ändern mit Folgenwarnung | Zeilenaktion → Folgen → Bestätigung → `PUT` | 2-4 |
| B0622 Testsprache, Treiber und Testfälle „Kürzel ändern“ | Bausteine → Treiber | 2-4 |
| B0623 Benutzerliste nennt den Superadmin | Benutzerseite → Einträge mit `istSuperadmin` | 2 |
| B0624 Verlauf zeigt den Kürzelwechsel | Ereignis + abgelöste Kürzel → „alt → neu“ | 2 |
| B0625 Benutzerverwaltung: Kürzel ändern, Superadmin aus der Liste | Liste → Zeilenaktionen → Dialog aus B0621 | 2-4 |
| B0626 Testfälle „Kürzel in der Benutzerverwaltung“ | Bausteine → Treiber | 2 |

**Wichtige Einstiegsstellen:**
- Die Migration entfernt `TR_Person_KuerzelFest` und legt die Tabelle der abgelösten Kürzel an. Vorschlag nach ADR-0049: `Id` PK, `PersonId` FK, `Kuerzel` UNIQUE BIN2, `AbgeloestAm`, `AbgeloestVonBenutzerId`. Als Variante bietet sich ein Register aller je vergebenen Kürzel mit einer UNIQUE-Bedingung an. Dann erzwingt die Datenbank „nie wieder frei“ selbst, ohne Prüfen-dann-Handeln. Die Wahl trifft der entwickler; bei Zweifel entscheidet der architekt.
- Die Anlegewege von Person (I0133) und Benutzer (I0019) prüfen zusätzlich gegen die abgelösten Kürzel.
- Personen-Endpunkt: zwei neue Unterwege unter `/api/personen/{kuerzel}`, nur mit Sitzung.

**Klassen-Entwurf** (Vorschlag):
- `Kuerzelwechsel` (Kalkulator, pure) — prüft altes und neues Kürzel mit der vorhandenen `Kuerzelregel`.
  - `Kuerzelwechselpruefung Pruefe(string altesKuerzel, string neuesKuerzel)`
- `Kuerzelfolgen` (DTO, immutable) — Zuständigkeiten, Aufgaben mit Erwähnung, Info-Bereiche mit Erwähnung, Art, mit Benutzer.
- `KuerzelwechselRepository` (Operation, Ressource) — Folgen zählen, Wechsel unter Sperre schreiben, abgelöste Kürzel lesen.
  - `Task<Kuerzelfolgen> ZaehleFolgenAsync(SqlTransaktion tx, int personId, string altesKuerzel, CancellationToken ct)`
  - `Task<Kuerzelwechselausgang> WechsleAsync(SqlTransaktion tx, int personId, string neuesKuerzel, int benutzerId, DateTimeOffset zeit, CancellationToken ct)`
- `KuerzelAendern` (Interactor, Integration) — Recht, Bestätigung, Transaktion, Protokoll.
  - `Task<KuerzelfolgenErgebnis> LiesFolgenAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu, CancellationToken ct)`
  - `Task<KuerzelwechselErgebnis> AendereAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu, bool bestaetigt, CancellationToken ct)`

### Änderungen an bestehenden Klassen
- `PersonenRepository`, `BenutzerRepository` (Anlegen): neues Kürzel auch gegen die abgelösten prüfen; 409 wie bisher.
- `BenutzerRepository.Stilllegung` (`SperreZielNachKuerzel`), `BenutzeranzeigeRepository` (`SperreNachKuerzel`, `LiesNachKuerzel`) und jede weitere Kürzel-Lesestelle: Vergleich `COLLATE Latin1_General_100_BIN2`.
- `Benutzerliste`/Listeneintrag: Feld `istSuperadmin`.
- `Verlaufszusatz`/`Verlaufseintraege`, `benutzer-verlauf.js`: Art `benutzer.kuerzel-geaendert` → „Kürzel geändert: alt → neu“.
- `benutzer.js`: `superadminKuerzel` entfällt; `personen.js`: Zeilenaktion für den Superadmin.
- `PersonMigrationTests`: Bestand nach allen Migrationen ohne `TR_Person_KuerzelFest`.

### Hinweise für den gestalter (Artboards D0015 und D0004)
- **D0015 Personen**: Zeilenaktion „Kürzel ändern“ nur in der Ansicht des Superadmin. Für `mi` bleibt die Zeile wie heute; das Bild zeigt beide.
- **Dialog** in zwei Schritten. Zustände:
  - Eingabe
  - prüft (Folgen laden)
  - Warnung mit Zahlen
  - Warnung im Leerfall
  - Agent und Mensch mit Benutzer (der Satz zum Wer-Kopf steht beim Agenten zuerst)
  - bestätigt (Ankreuzfeld, „Kürzel ändern“ erst danach aktiv)
  - sendet
  - 400 Form
  - 400 unverändert
  - 409 vergeben
  - fehlgeschlagen
  - erledigt (Statuszeile)
  - Fremdtext im Namen
- Jeder Zustand hell, dunkel und 360 px.
- Wortlaut der Warnung (bindend, Zeichen genau; bei Agenten steht „Läuft ins Leere“ zuerst, bei Menschen mit Benutzer „Folgt ohne Zutun“ zuerst), Überschrift „Folgen der Änderung“:
  - „Folgt ohne Zutun: 2 Zuständigkeiten, Rechte, API-Keys und Verlauf.“
  - „Bleibt als Text stehen: Erwähnungen von @pk in 2 Aufgaben und 1 Info-Bereich.“
  - „Läuft ins Leere: Agenten und Skripte mit „X-KanbanE-Wer: pk“, Adressen und Lesezeichen mit „pk“, Schnelleingaben und Filter mit „@pk“.“
  - „„pk“ wird nie wieder frei, auch nicht für „Prüfagent“.“
  - Leerfall: „Keine Zuständigkeiten.“ und „Keine Erwähnungen von @entw gefunden.“
  - nur bei Menschen mit Benutzer: „Anmeldename und Passwort bleiben unverändert.“
  - Ankreuzfeld: „Ich habe die Folgen gelesen und will das Kürzel ändern.“
  - Freigegeben (PO #202, Zeile 146).
- Hinweis im Dialog „Person anlegen“ neu (`#personen-bereit` und folgende).
- **D0004 Benutzer**: Zeilenaktion „Kürzel ändern“ neben „Passwort neu setzen“, „Verlauf“ und „Löschen“, auch in der Zeile des Superadmin. Dazu derselbe Dialog wie in D0015, ohne eigene Gestaltung. Der Verlauf bekommt die Zeile „Kürzel geändert: jb → jbx“ (`#benutzer-verlauf`). Die Zeile des Superadmin zeigt das Beispiel `root`. Der Hinweis „Kürzel nicht änderbar.“ in allen Anlegen-Zuständen wird ersetzt.

## Tests
Nach der Test-Pyramide; jedes Szenario wird mindestens ein Test, jeder Test war einmal rot.

**Unit:**
- `Kuerzelwechsel` (Form, unverändert, Groß-/Kleinschreibung, Leerzeichen).
- Regel der Erwähnung, falls sie als pure Funktion entsteht (Wortgrenze, `@PK`, `@pkx`, Textende).

**Integration (echte Datenbank):**
- Migration, Zählung (Rechenbeispiel K2), Wechsel mit Sperre und Wettlauf-Haken (K4).
- Abtasttest der binären Kürzelvergleiche über alle SQL-Konstanten.
- Interactor mit allen Fehlercodes (K1, K3, K5).
- Benutzerliste und Verlauf (K6).
- Abtasttest der Ereigniswerte aus I0196 bleibt grün.

**E2E (Browser):**
- Dialog auf der Seite „Personen“: Fokus, Esc, Doppelklick mit verzögertem Server, Bestätigung, Meldung am Feld, Fremdtext.
- Zeilenaktionen der Benutzerverwaltung mit `root`.
- Spiegelfall `mi`.
- Die Fälle für Schließwege und Fehlausgänge werden aus der Aufzählung erzeugt, wie in der Projektschicht des entwicklers beschrieben.

## Abhängigkeiten
- Abhängig von:
  - R00044 Verweise per Primärschlüssel (I0196, Code auf `main`)
  - R00038 Personen im Browser (I0190, I0192)
  - R00035 Benutzerverwaltung (I0185)
  - R00036 Passwort neu setzen samt Verlauf (I0020)
  - R00037 Benutzer löschen (I0021)
- Blockiert:
  - I0201 Kürzel einer Anwendung ändern (nutzt Warnung und Dialog-Baustein)
  - I0032 Als Agent handeln (Kriterium „abgelöstes Kürzel im Wer-Kopf wird abgewiesen“, Notiz dort)

## Offene Fragen
Alle bisherigen Fragen sind entschieden (WBS „Offene Fragen“).
- **Recht**: entschieden (PO #202, `AI-Team/po-entscheidungen.md`, Zeile 144): ja, nur der Superadmin, auch für Agenten und abgebildete Menschen.
- **Eigenes früheres Kürzel zurück**: entschieden (PO #202, Zeile 145): nein, „nie wieder frei“ ohne Ausnahme.
- **Wortlaute** der Warnung, der Meldungen und des neuen Hinweises: entschieden (PO #202, Zeile 146).

## Manuelle Vorbereitungstätigkeiten
- Artboards D0015 und D0004 ergänzen (gestalter), Freigabe durch den product-owner vor B0621 und B0625.
- Angriffsmatrix durch den security-reviewer vor dem Bau. Kandidaten: Zählung als Orakel, Recht je Weg, Wettlauf, Auflösung abgelöster und formfalscher Kürzel, Ereigniswert ohne Kürzel.

## Manuelle Nachbereitungstätigkeiten
- Glossar D00041 „Kürzel“ fortschreiben: änderbar mit Folgenwarnung, nie wieder frei. Dazu die Begriffe „Folgenwarnung“, „abgelöstes Kürzel“ und „Erwähnung“ (fachspezialist).
- ~~PO-Entscheidung #94 „Kürzel unveränderlich“ als überholt markieren~~ (erledigt: Zeile 42 Status `überholt`, Zeile 143).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist ein Fall aus dem Betrieb: ein Kürzel muss manchmal geändert werden, etwa nach einem Tippfehler, einer Namensänderung oder der Umbenennung eines Agenten. Bisher verbietet ein Datenbank-Auslöser jeden Wechsel. Seit R00044 hängen Zuständigkeiten, Rechte und Verlauf an der Id. Das Entfernen des Auslösers ändert deshalb nur noch eine Zeile, und alles Gespeicherte folgt ohne Zutun. Was danach noch bricht, liegt außerhalb dieser Ids: Agenten mit dem alten Wer-Kopf, Texte mit `@alt`, Lesezeichen. Genau das zählt und nennt die Warnung vor der Bestätigung, so dass der Superadmin selbst entscheidet, wie es der Betreiber verlangt. Die Sperre des alten Kürzels verhindert den gefährlichsten Folgefehler: ein alter Agent oder Text träfe sonst still eine neue Person. Die Erkennung des Superadmin über `istSuperadmin` schließt die Lücke, die der Wechsel des eigenen Kürzels sonst in der Benutzerverwaltung öffnete.

## Missing-Docs
- Es gibt kein Glossar für „Erwähnung“ (`@kürzel`). Die Regel der Wortgrenze stammt aus dieser Anforderung, nicht aus dem Auftrag. Die Schnelleingabe (I0095) und der Filter `@mi` (I0066) sollten dieselbe Regel nutzen.

## Notizen
- **Umfang**: 13 Bubbles (I0199: 9, I0200: 4), gezählt in der WBS, Aufwand je Bubble 2 oder 2-4. I0201 ist nur bis Interaction geplant und hier nicht enthalten.
- **Abnahme-Probe der Karte angepasst**:
  - „Ein Aufruf mit `X-KanbanE-Wer: pk` wird abgewiesen“ ist heute nicht herstellbar, weil es den Wer-Kopf erst mit I0032 gibt. Stellvertretend prüft K1 die Zuständigen `pk` → 400; das Kriterium zum Wer-Kopf steht als Notiz an I0032.
  - Aus der Probe zu #20 ist „Benutzer `ab` heißt `sa`“ mit „nie wieder frei“ nicht mehr herstellbar. K6 nimmt `root`, `jbx` und `ab`; der Mutant „Erkennung am Kürzel `sa`“ wird damit trotzdem rot.
- **Verworfene Alternativen**:
  - *Umleitung des alten Kürzels auf das neue*: ein still weiterlaufender Agent unter neuem Namen fällt weniger auf als ein Fehler (ADR-0049, Empfehlung an #202).
  - *Texte mit `@alt` umschreiben*: ändert Inhalte anderer ohne deren Zutun und widerspricht der unveränderlichen Historie. Die Warnung zählt nur.
  - *Recht für den Anleger eines Agenten*: die Zählung über alle Boards wäre für ihn ein Orakel; mit Sichtfilter wiederum wäre die Warnung unvollständig.
  - *Kürzel der Anwendung im selben Slice*: anderes Objekt, andere Folgen (Herkunft `kd:I0007`, Filter `origin:`), und die Herkunft (I0108) liegt noch nicht auf `main`. Deshalb eigener Knoten I0201.
