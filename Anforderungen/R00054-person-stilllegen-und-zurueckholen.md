---
id: R00054
status: Neu
datum: 2026-12-03
---

# R00054: Person stilllegen und zurückholen

## Beschreibung

Wer einen Agenten oder einen abgebildeten Menschen nicht mehr braucht, legt ihn still: Die Person bleibt in der Personenliste und an allen Aufgaben lesbar, wird aber nicht mehr als Zuständige angeboten oder angenommen. Wird sie wieder gebraucht, wird sie zurückgeholt. Einen Agenten darf jeder angemeldete Benutzer stilllegen, einen abgebildeten Menschen nur der Superadmin. Eine Person mit Benutzer wird nur über das Löschen ihres Benutzers stillgelegt (R00037). Die Art einer Person ändert sich dabei nie.

Zahlt ein auf: [Vision](R00000-vision.md) — Ziel 1 „Ein Kanban für Menschen und Agenten“ und Auftrag „Personen werden stillgelegt, nie entfernt“, Ziel 4 „unveränderliche Historie“.

**Stillgelegt ist nicht gelöscht.** „Benutzer gelöscht“ (R00037, I0021) beendet den Zugang eines Menschen mit Anmeldung (Sitzungen, Keys, Rechte) und legt dabei seine Person still. „Person stillgelegt“ (diese Anforderung) nimmt eine Person ohne Anmeldung aus der Auswahl der Zuständigen und berührt keinen Zugang: Die API-Keys, mit denen ein Agent arbeitet, gehören dem Benutzer, nicht der Agenten-Person, und bleiben gültig.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)

## User Stories

### US-1
**Einen Agenten stilllegen, ohne seine Spur zu verlieren**

Als Benutzerin `mi` (kein Superadmin) möchte ich den Agenten `entw` „Entwickler“, den die Factory nicht mehr einsetzt, stilllegen, damit ihn niemand mehr versehentlich als Zuständigen wählt, seine bisherige Arbeit aber lesbar bleibt.

**Szenario: Agent stilllegen**
- **Gegeben** die Agenten-Person `entw` „Entwickler“ ist zuständig an der Aufgabe „Login reparieren“ auf „Entwicklung“
- **Wenn** `mi` auf der Seite „Personen“ bei „Entwickler“ „Stilllegen“ wählt und die Rückfrage bestätigt
- **Dann** steht „Entwickler“ weiter in der Liste, mit dem Chip „stillgelegt“
- **Und** die Karte und das Aufgabenfenster von „Login reparieren“ nennen `entw` weiter als zuständig
- **Und** die Personensuche nach „ent“ findet „Entwickler“ nicht

**Szenario: Abbrechen ändert nichts**
- **Gegeben** dieselbe Lage
- **Wenn** `mi` „Stilllegen“ wählt und die Rückfrage mit „Abbrechen“ oder Esc schließt
- **Dann** wird nichts gesendet, und „Entwickler“ ist nicht stillgelegt

### US-2
**Keine neue Arbeit an Stillgelegte, und zurückholen**

Als Benutzerin `mi` möchte ich, dass eine stillgelegte Person keine neue Zuständigkeit bekommt und ich sie bei Bedarf zurückholen kann, damit die Auswahl der Zuständigen nur Personen nennt, die gerade mitarbeiten.

**Szenario: Neue Zuständigkeit abgewiesen**
- **Gegeben** `entw` ist stillgelegt
- **Wenn** `mi` im Dialog „Neue Aufgabe“ „Testfall schreiben“ mit den Zuständigen `mi, entw` anlegen will
- **Dann** entsteht keine Aufgabe
- **Und** am Feld „Zuständige“ steht die Meldung „entw ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.“; bei mehreren Kürzeln „entw, hk sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.“; Titel und Zuständige bleiben eingetragen

**Szenario: Zurückholen**
- **Gegeben** `entw` ist stillgelegt
- **Wenn** `mi` bei „Entwickler“ „Zurückholen“ wählt
- **Dann** trägt die Zeile keinen Chip „stillgelegt“ mehr, die Personensuche nach „ent“ findet „Entwickler“ wieder
- **Und** dieselbe Aufgabe mit den Zuständigen `mi, entw` lässt sich jetzt anlegen

### US-3
**Menschen legt nur der Superadmin still**

Als Superadmin möchte ich allein entscheiden, wann ein abgebildeter Mensch aus der Auswahl verschwindet, damit niemand eine Kollegin still aus der Planung nimmt; Menschen mit Anmeldung behandle ich über die Benutzerverwaltung.

**Szenario: `mi` darf keinen Menschen stilllegen**
- **Gegeben** der abgebildete Mensch `hk` „Hanna Kurz“ (ohne Benutzer)
- **Wenn** `mi` die Seite „Personen“ öffnet
- **Dann** trägt die Zeile „Hanna Kurz“ weder „Stilllegen“ noch „Zurückholen“
- **Und** ruft `mi` den Weg direkt, kommt „Recht fehlt“, und `hk` bleibt aktiv

**Szenario: Superadmin legt einen abgebildeten Menschen still**
- **Gegeben** derselbe `hk`
- **Wenn** der Superadmin „Hanna Kurz“ stilllegt
- **Dann** steht „Hanna Kurz“ mit „stillgelegt“ in der Liste und fehlt in der Personensuche

**Szenario: Person mit Benutzer**
- **Gegeben** `jb` „Jonas Bauer“ ist ein aktiver Benutzer, `tk` „Tom Klein“ ein gelöschter
- **Wenn** der Superadmin die Seite „Personen“ öffnet
- **Dann** tragen beide Zeilen keine Zeilenaktion für das Stilllegen; „Tom Klein“ trägt den Chip „stillgelegt“
- **Und** direkt gerufen kommt für `jb` „hat einen Benutzer“ und für das Zurückholen von `tk` „Benutzer gelöscht“, ohne Änderung

## Funktionale Anforderungen

- Eine Person ist `aktiv` oder `stillgelegt`; die Personenliste nennt den Zustand jeder Person, die Personensuche nennt nur aktive.
- Stilllegen und Zurückholen sind ein Weg mit dem Zielzustand; derselbe Zielzustand wie der heutige ändert nichts und antwortet wie ein Erfolg (für Agenten, die wiederholen).
- Recht: Agent ohne Benutzer — jeder angemeldete Benutzer mit Sitzung; abgebildeter Mensch — nur der Superadmin; Person mit aktivem oder gelöschtem Benutzer — niemand auf diesem Weg.
- Jeder Wechsel hinterlässt ein Ereignis mit Person, Art des Wechsels, Zeitpunkt und handelndem Benutzer, per Id; das Ereignis wird nie geändert.
- Bestehende Zuständigkeiten, Ereignisse und die Anzeige von Karten und Aufgaben bleiben unverändert; nur eine neue Zuständigkeit für eine Stillgelegte wird abgewiesen.
- Die Art einer Person ist auf diesem Weg nicht änderbar; ein Feld `art` im Körper wird abgewiesen.
- Kürzel und Name bleiben; das Kürzel einer stillgelegten Person bleibt vergeben.

## Nicht-funktionale Anforderungen

- Sicherheit: nur mit Sitzung und eigener Herkunft (`Origin`), nie mit Key (bis I0031 anders entscheidet); die Rechtefrage hängt an der Art der Person und an „Superadmin“, nie am Kürzel; im Protokoll nur Id und Art, nie der Name.
- Integrität: Prüfung und Wechsel in einer Transaktion unter Zeilensperre; gleichzeitige Aufrufe ergeben genau ein Ereignis, nie einen Fehler 500.
- Darstellung: per Tastatur bedienbar, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, Fehlermeldungen, veraltete Antworten); Wortlaute nach freigegebenem Artboard D0015.

## Akzeptanzkriterien

### Stilllegen und Zurückholen
- [x] Gegeben der Agent `entw` „Entwickler“, zuständig an „Login reparieren“, wenn `mi` (kein Superadmin) `entw` stilllegt, dann nennen Karte und Aufgabe „Login reparieren“ weiter `entw` als zuständig, die Personenliste führt `entw` mit dem Zustand `stillgelegt` an seinem Platz nach Name, die Personensuche `q=ent` findet `entw` nicht, die Art bleibt `agent`, und genau ein Ereignis „stillgelegt“ nennt `entw` und `mi`; ein zweites Stilllegen antwortet 200 ohne zweites Ereignis. (Interactor, API-Akzeptanz) Beleg: `PersonZustandApiTests` K1_K3_A2_A12 (Antwort, genau zwei Ereignisse mit `mi` und `jb`, zweites Stilllegen 200 ohne Ereignis, Karte), L1_L3_US1_US2 (Liste an seinem Platz, Suche, Board und Karte byte-gleich); `PersonZustandSetzenTests` (Interactor); `PersonenzustandVerzeichnisTests`.
- [x] Gegeben `entw` ist stillgelegt, wenn `mi` `entw` zurückholt, dann führt die Liste `entw` als `aktiv`, die Personensuche `q=ent` findet `entw` wieder, und ein Ereignis „zurückgeholt“ nennt `entw` und `mi`; bei 25 Personen, deren Name „ent“ enthält, davon 5 stillgelegt, nennt die Suche 20 Treffer ohne einen Stillgelegten und „mehr“ ist falsch (25 − 5 = 20). (Integration, API-Akzeptanz) Beleg: `PersonZustandApiTests` L3_US2 (25 passen, 5 stillgelegt → 20, `mehr` falsch, danach wieder gefunden), `PersonenzustandVerzeichnisTests` (Filter vor TOP), `ZustandNurInDerAuswahlSqlTests`.

### Neue Zuständigkeit
- [x] Gegeben `entw` ist stillgelegt, wenn `mi` eine Aufgabe „Testfall schreiben“ mit den Zuständigen `mi` und `entw` anlegt, dann entsteht keine Aufgabe, die Antwort ist 400 `zustaendige.stillgelegt` mit dem Kürzel `entw`, und im Dialog „Neue Aufgabe“ steht am Feld „Zuständige“ die Meldung „entw ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.“ (Kürzel in Festbreite); nach dem Zurückholen gelingt derselbe Aufruf. Gegeben `entw` und `hk` sind stillgelegt, wenn `mi` eine Aufgabe mit den Zuständigen `mi, entw, hk` anlegt, dann nennt die Antwort 400 `zustaendige.stillgelegt` beide Kürzel (`entw`, `hk`, in Eingabereihenfolge), und die Meldung lautet „entw, hk sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.“; Titel und Zuständige bleiben eingetragen. (API-Akzeptanz, Browser für die Meldung) Beleg: `PersonZustandApiTests` K4_L4_L5_L6_L7 (400 mit genau den Kürzeln, keine Aufgabe und keine Nummer, Positivkontrolle nach Zurückholen), `ZustaendigeStillgelegtTests` (Wettlauf unter `HOLDLOCK`), `AufgabeAnlegenImBrowserTests` (Meldung in Einzahl und Mehrzahl, Festbreite, Eingaben bleiben).

### Recht und Grenzen
- [x] Gegeben der abgebildete Mensch `hk`, der aktive Benutzer `jb` und der gelöschte Benutzer `tk`, wenn `mi` `hk` stilllegt, dann 403 `recht.fehlt` ohne Änderung; legt der Superadmin `hk` still, dann ist `hk` stillgelegt; legt der Superadmin `jb` still, dann 409 `person.hat-benutzer`; holt er `tk` zurück, dann 409 `person.benutzer-geloescht`; ein Körper mit `art` ergibt 400 `anfrage.ungueltig`, und die Art keiner Person ändert sich. (Interactor, API-Akzeptanz) Beleg: `PersonZustandApiTests` K2_A1_A3_A10 (403 byte-gleich, 409 `person.hat-benutzer` und `person.benutzer-geloescht` in beiden Richtungen), A9_K5_K6_K7_K8 (`art` und weitere Felder 400), A8_P9; `ZustandsregelTests` (alle 48 Zellen).
- [x] Gegeben der Agent `entw`, wenn der Weg ohne Sitzung, mit einem API-Key (auch dem des Superadmin) oder von fremder Herkunft gerufen wird, dann 401 `anmeldung.erforderlich` bzw. 403 `anmeldung.sitzung-erforderlich` bzw. 403 `herkunft.unzulaessig` ohne Änderung; ein unbekanntes Kürzel ergibt 404 `person.unbekannt`, und `ENTW` trifft `entw` nicht. (API-Akzeptanz) Beleg: `PersonZustandApiTests` A4_A5_A6 (401, 403 `anmeldung.sitzung-erforderlich`, 403 `herkunft.unzulaessig`, Passwortpflicht), P1_P7_A10_A13 (404 byte-gleich, `ENTW` trifft `entw` nie, Methoden).

### Seite „Personen“
- [x] Gegeben die Agenten `entw` (stillgelegt) und `arch`, der abgebildete Mensch `hk` und der Benutzer `jb`, wenn `mi` die Seite „Personen“ öffnet, dann tragen nur die Zeilen der Agenten eine Zeilenaktion („Zurückholen“ bei `entw`, „Stilllegen“ bei `arch`), beim Superadmin zusätzlich `hk`, bei niemandem `jb`; Stilllegen fragt mit den Folgen nach (Abbrechen und Esc senden nichts), sendet auch bei Doppelklick genau einmal, danach steht eine Statuszeile, die Liste ist neu geladen und der Fokus liegt auf der Zeilenaktion derselben Person; „stillgelegt“ steht als Chip in der Zeile. (Browser) Beleg: `PersonZustandImBrowserTests` O1 (Abtastung beider Seiten), K1_K2_O4 (Rückfrage, Abbrechen, Esc), K1_US2 (Doppelklick einmal, Statuszeile, Fokus), US3, Fehlerwege, O2, Darstellung hell, dunkel, 360 und 320 px.

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Personen/` (Regel, Interactor, Repository-Erweiterung), Lesen in `Source/KanbanE.BL/Personen/Verzeichnis/`, Abweisung neuer Zuständigkeiten in `Source/KanbanE.BL/Aufgaben/`.
- Migration: `Source/KanbanE.BL/Migrationen/NNNN_person_ereignis.sql` (Nummer beim Merge, `main` endet bei 0020; #202 bringt ebenfalls eine).
- Adapter: `Source/KanbanE.Web/Personen/Personenendpunkt.cs`, `Source/KanbanE.Web/Aufgaben/Aufgabenendpunkt.cs` (Fehlercode in der Beschreibung).
- Oberfläche: `Source/KanbanE.Web/wwwroot/personen.js`, `personen.css`, `aufgabe-neu.js`.
- Tests: Unit `KanbanE.BL.Tests/Personen/`, Integration `KanbanE.BL.IntegrationTests/Personen/` (Bestand `PersonStilllegenTests` erweitern), Akzeptanz `KanbanE.AcceptanceTests/Testfaelle/Personen/`.

## Technische Überlegungen

### Ablauf

Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Weg** `PUT /api/personen/{kuerzel}/zustand {"zustand":"stillgelegt"|"aktiv"}`
   - 1.1 Herkunft → Sitzungspflicht (kein Key) → Körper begrenzt lesen (unbekanntes Feld 400)
2. **Interactor** `PersonZustandSetzen` in einer Transaktion
   - 2.1 Zielzustand prüfen (`zustand.ungueltig`)
   - 2.2 Person per Kürzel mit `UPDLOCK` lesen: Id, Art, Benutzer (keiner/aktiv/gelöscht), stillgelegt (404 `person.unbekannt`)
   - 2.3 Regel (B0640): Recht vor Zustand; Mensch ohne Superadmin → `recht.fehlt`; Benutzer aktiv → `person.hat-benutzer`; Benutzer gelöscht → `person.benutzer-geloescht`; gleicher Zustand → unverändert
   - 2.4 `StilllegenAsync` (Bestand) bzw. `ZurueckholenAsync` + Ereignis per Id
   - 2.5 Protokollzeile `person.stillgelegt`/`person.zurueckgeholt personId=… art=…` bzw. `person.zustand-abgewiesen grund=…`
3. **Lesen**: `zustand` je Eintrag in `GET /api/personen`; die Suche filtert bereits (B0411)
4. **Aufgabe anlegen**: `LoeseKuerzelAufAsync` liefert zusätzlich die Stillgelegten; `AufgabeAnlegen` weist mit `zustaendige.stillgelegt` ab (nach `zustaendige.unbekannt`); die 400-Antwort nennt alle abgewiesenen Kürzel als Liste in Eingabereihenfolge, nicht nur das erste
5. **Oberfläche**: Zeilenaktion je Recht (Art, `mitBenutzer`, `zustand`, Superadmin aus `GET /api/wer`), Bestätigung nur beim Stilllegen, Meldung im Dialog „Neue Aufgabe“

Datenfluss der WBS (I0134, Vorplanung):

| Bubble | Eingabe → Ausgabe |
|---|---|
| B0640 Stilllegen und Zurückholen erlauben | Aufrufer + `Personenmerkmale` + Zielzustand → `Zustandsentscheid` |
| B0641 Person unter Sperre lesen, stilllegen, zurückholen und Ereignis anhängen | Kürzel + Transaktion → `Personenmerkmale`; PersonId + Zeit + Benutzer-Id → gewechselt + Ereignis |
| B0642 Zustand einer Person setzen (Interactor) | `AngemeldeterBenutzer` + Kürzel + Zielzustand → `Zustandssetzung` |
| B0643 Endpunkt `PUT /api/personen/{kuerzel}/zustand` | HTTP → B0642 → JSON bzw. `{fehler}` |
| B0644 Liste nennt den Zustand, Suche ohne Stillgelegte | Leseform → `Personenseite` mit `Zustand` |
| B0645 Neue Zuständigkeit für Stillgelegte abweisen | Kürzelliste → `Kuerzelaufloesung` mit Stillgelegten → 400 |
| B0646 Personenseite: Stilllegen und Zurückholen in der Zeile | Liste + Recht → Zeilenaktion → `PUT` → Liste neu |
| B0647 Testsprache, Treiber und Testfälle | Bausteine → Interactor-, API-, Browser-Treiber |

Artboard: `Dokumentation/Wireframes/D0015.dc.html` — der rechte Zeilenbereich ist für I0134 freigehalten; Zeilenaktion, Rückfrage, Chip „stillgelegt“ und Meldungen sind gezeichnet und vom product-owner mit zwei Änderungen freigegeben (2026-12-03, Wortlaut der Meldung am Feld „Zuständige“ und der 409-Hinweis `#stilllegen-409-hat-benutzer`: „Diese Person hat einen Benutzer. Sie wird nur stillgelegt, wenn ihr Benutzer in den Einstellungen der Instanz gelöscht wird.“); die Oberfläche sagt „Löschen“ in den Einstellungen der Instanz (R00037). Für die Meldung im Dialog „Neue Aufgabe“ gilt `Dokumentation/Wireframes/D0010.dc.html` (Fehler am Feld „Zuständige“). Vorlage im Auftrag: `Dokumentation/Auftrag/Wireframes/Personen.html` („Tom Klein tk · stillgelegt“, Token `--kd-still`).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `ApiWege` bindet den neuen Weg im `Personenendpunkt`; `PersonenRepository` (Eigner `dbo.Person`) bekommt Sperr-Lesen, Zurückholen und das Ereignis; `AufgabeAnlegen` nutzt die erweiterte Kürzelauflösung; `personen.js` bekommt die Zeilenaktion.

- `Personenzustand` (Enum) — `Aktiv`, `Stillgelegt`; Abbildung `aktiv`/`stillgelegt` an der API.
- `Personenmerkmale` (DTO, immutable) — Id, Art, Benutzerstand (keiner, aktiv, gelöscht), Zustand.
- `Zustandsregel` (Operation, pur) — entscheidet Setzen, Unverändert oder Abweisung.
  - `Zustandsentscheid Entscheide(bool aufruferIstSuperadmin, Personenmerkmale person, Personenzustand ziel)`
- `PersonenRepository` (Ressource, bestehend) — neu `SperreNachKuerzelAsync`, `ZurueckholenAsync`, `HaengeEreignisAnAsync`; `StilllegenAsync` bleibt.
- `PersonZustandSetzen` (Interactor, Integration) — eine Transaktion, kein Wurf über die Grenze.
  - `Task<Zustandssetzung> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string zielzustand, CancellationToken ct)`
- `Zustandssetzung` (Ergebnis-Union) — `Gesetzt`, `Unveraendert`, `KeinRecht`, `HatBenutzer`, `BenutzerGeloescht`, `Unbekannt`, `Ungueltig`.

### Änderungen an bestehenden Klassen

- `Personenzeile`, `PersonenverzeichnisRepository.LiesSeiteAsync`, `Personenlistenantwort.Eintrag`: Feld `zustand`.
- `Kuerzelaufloesung` und `PersonenRepository.LoeseKuerzelAufAsync`: Stillgelegte als eigene Liste (dieselbe eine Abfrage).
- `AufgabeAnlegen`, `Aufgabenanlageergebnis`, `Aufgabenendpunkt`: Ausgang `StillgelegteZustaendige` → 400 `zustaendige.stillgelegt`.
- `aufgabe-neu.js`: Meldung zu `zustaendige.stillgelegt` (Wortlaut Einzahl und Mehrzahl wie in US-2 und im Kriterium „Neue Zuständigkeit“, Kürzel in Festbreite, Reihenfolge der Eingabe, getrennt mit Komma und Leerzeichen).

### Bauhinweise für den entwickler

- **Bestand wiederverwenden**, nicht doppelt bauen: `Person.StillgelegtAm` (Migration 0016), `PersonenRepository.StilllegenAsync`, der Filter der Personensuche und `PersonStilllegenTests` stammen aus #21 (I0021, B0411). Der Löschweg `BenutzerLoeschen` ruft `StilllegenAsync` weiter; er schreibt kein Personenereignis, sein `benutzer.geloescht` ist die Spur.
- **Reihenfolge**: nach #202 (I0199 Kürzel ändern, `karte/202`) bauen — beide ändern `personen.js` (Zeilenaktionen rechts), `Personenendpunkt`, `PersonenRepository` und D0015 und bringen eine Migration. Vor B0646 auf `main` rebasen; der Dialog-Baustein und die Superadmin-Erkennung aus `GET /api/wer` kommen von dort.
- **Recht nie am Kürzel**: der Superadmin wird über `Instanzrecht` erkannt, nie über `sa` (#202, ADR-0049).
- **Zeitkritisches**: keines; Wettlauf über Haken zwischen Prüfung und Schreiben, nicht über Threads allein (Gelerntes „Prüfen-dann-Handeln“).
- **Lesewege nie filtern**: Board, Aufgabe, Aufgabenfenster und Ereignisse zeigen Stillgelegte unverändert; ein Test mit Positivkontrolle sichert das ab (Karte zeigt `entw` nach dem Stilllegen).

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`; Akzeptanzkriterien als Integrationstests gegen den Interactor bzw. als API-Akzeptanz, Browser nur für die Seite und die Meldung.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Zustandsregel` — vollständiges Kreuzprodukt der Merkmale (Aufrufer × Art × Benutzerstand × Zustand × Ziel), ohne Datenbank.

**Integration:** `PersonenRepository` (Sperre, Zurückholen, Ereignis, Rollback), `PersonZustandSetzen` (alle Ausgänge, Wettlauf 20 × gleichzeitig), `PersonenverzeichnisRepository` (Zustand in der Liste, Abtastung der Suche), `AufgabeAnlegen` (Abweisung).
**E2E:** US-1 und US-3 je Szenario auf der Seite „Personen“; US-2 „Neue Zuständigkeit abgewiesen“ für die Meldung im Dialog.

## Abhängigkeiten

- Abhängig von: R00033 Person anlegen (I0133, gruen), R00038 Personen im Browser (I0190, gruen), R00037 Löschen eines Benutzers als Stilllegen (I0021, gruen); Reihenfolge nach R00052 Kürzel ändern (I0199, `karte/202`).
- Blockiert: keine Interaction in `Braucht`; I0106 und I0193 sehen Stillgelegte über die Personensuche bereits nicht.

## Offene Fragen

Frage 3 gilt mit Empfehlung, bis der architekt widerspricht; Fragen 1 und 2 sind beantwortet.

1. ~~Person mit aktivem Benutzer stilllegen~~ — beantwortet (product-owner, 2026-12-03): 409 `person.hat-benutzer` ohne Änderung; ein Mensch mit Anmeldung wird nur über das Löschen seines Benutzers (R00037) stillgelegt.
2. ~~Zurückholen der Person eines gelöschten Benutzers~~ — beantwortet (product-owner, 2026-12-03): 409 `person.benutzer-geloescht` ohne Änderung; ein Wiederherstellen des Benutzers wird nicht gebaut und nicht ohne Auftrag geplant (wäre eine eigene Interaction in D0004 und ginge an den Auftraggeber).
3. **Spur als eigene Ereignistabelle** (architekt, nur falls er widerspricht): Empfehlung anhängende Ereignisse per Id (Option A unten), weil die Vision jede Aktion in der Historie verlangt und ein Zurückholen eine Spalte „stillgelegt von“ überschriebe.

## Manuelle Vorbereitungstätigkeiten

- Artboard D0015 (Zeilenaktion, Rückfrage, Chip, Meldungen) und der Wortlaut der Meldung in D0010 durch den gestalter, Freigabe durch den product-owner.
- Angriffsmatrix des security-reviewer vor dem Bau (neuer Schreibweg mit Rechtefrage).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist, dass eine Factory ihre Agenten-Personen über die API anlegt und Rollen wieder aufgibt: Heute bleibt jeder einmal angelegte Agent für immer in der Auswahl der Zuständigen, und ein getipptes Kürzel nimmt ihn als neue Zuständige an. Wenn eine Person stillgelegt werden kann, dann fehlt sie in der Personensuche und wird beim Anlegen einer Aufgabe abgewiesen, was dazu führt, dass neue Arbeit nur noch an Personen geht, die tatsächlich mitarbeiten. Weil Stilllegen nur einen Zustand setzt und nichts entfernt, bleiben Zuständigkeiten und Ereignisse lesbar (Vision Ziel 4), und das Zurückholen macht einen Irrtum ohne Datenverlust rückgängig. Der Hebel liegt bei der Person und nicht in jeder Auswahl einzeln: Suche und Anlegen lesen denselben Zustand, so sehen künftige Auswahlen (I0106, I0193) Stillgelegte automatisch nicht.

## Missing-Docs

- Keine.

## Notizen

### Optionen

| | Weg | Spur | Bewertung |
|---|---|---|---|
| **A (gewählt)** | ein Weg `PUT …/zustand` mit Zielzustand, gleicher Zustand → 200 | anhängendes Ereignis per Id | idempotent für Agenten, ein Adapter, Historie vollständig; eine Tabelle mehr |
| B | zwei Wege `POST …/stilllegen` und `…/zurueckholen`, gleicher Zustand → 409 | nur Protokollzeile | ohne Migration; wer stilllegte, steht nicht in der Datenbank, Wiederholungen eines Agenten werden Fehler |
| C | `DELETE /api/personen/{kuerzel}` wie beim Benutzer, Zurückholen als eigener Weg | Spalte „stillgelegt von“ | vertrautes Muster; `DELETE` verspricht Entfernen, die Spalte wird beim Zurückholen überschrieben (Historie geändert) |

### Verworfene Alternativen und Abgrenzung (mit Zielknoten)

- Filter `zustand` in der Personenliste: verworfen für diese Anforderung — Chip und Suchtext reichen bei höchstens 1000 Personen; wird er gebraucht, ist er eine Ausbaustufe von I0190.
- Zeiten einer stillgelegten Person bleiben lesbar und laufende Timer beim Stilllegen: Zeiterfassung ist nicht gebaut → I0114 (Notiz dort).
- `X-KanbanE-Wer` mit einem stillgelegten Agenten → 403 `wer.stillgelegt`: → I0032 (Wer-Kopf, nicht gebaut; Vermerk an I0134, weil die Zeile von I0032 auf `karte/202` geändert wird).
- Stilllegen und Anlegen von Agenten mit API-Key: → I0031 (Notiz dort).
- Stillgelegte in der Personenübersicht: → I0135.
- Kürzel einer stillgelegten Person ändern: gilt wie für jede Person nach R00052, hier nicht geregelt.
