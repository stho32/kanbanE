---
id: R00097
status: Neu
datum: 2026-12-08
---

# R00097: Zustand von Datenbank und Ablageordner melden

## Beschreibung

Wer die Instanz betreibt oder überwacht, liest am anonymen Weg `GET /api/instanz` neben Adresse, Version und Einrichtung, ob kanbanE die Datenbank und den Ablageordner gerade benutzen kann. Die Antwort nennt je Teil nur einen kleinen, stabilen Wert (`ok`, `fehler`, vor dem Abschluss der Einrichtung für den Ablageordner `offen`), nie einen Pfad, Servernamen oder Ausnahmetext, und ist immer 200. Eine Dauerabfrage belastet Datenbank und Dateisystem nicht mehr als eine Prüfung je 2 s.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 11 „Gesundheit: `GET /api/instanz` meldet zusätzlich den Zustand von Datenbank und Ablageordner“ und Leitplanke 12 (Spitze rund 50 Anfragen je Sekunde).

### Domänenbezug
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Ereignisname (Protokoll)](../Dokumentation/Domaenenwissen/D00026-ereignisname-protokoll.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin und Ablageordner `<w>/a` festgelegt (zentrale Hilfe der Testsprache, wie in R00041); `<w>` ist ein Wegwerf-Ordner des Tests; „eigene Test-Datenbank“ ist die Datenbank nur dieser Testinstanz auf dem gemeinsamen SQL Server. Der Zustand wird höchstens 2 s gemerkt; „danach“ heißt in den Szenarien: nach dem Ablauf des Gedächtnisses (Testsprache wartet auf den Zustand, keine feste Pause).

### US-1

**Alles in Ordnung erkennen**

Als Überwachungsdienst des Superadmins möchte ich am anonymen Weg lesen, dass Datenbank und Ablageordner benutzbar sind, damit ich ohne Anmeldung und ohne Serverzugang „gesund“ melden kann.

**Szenario: Beide Teile benutzbar**
- **Gegeben** eine eingerichtete Instanz mit erreichbarem, beschreibbarem Ablageordner `<w>/a`
- **Wenn** `GET /api/instanz` ohne Sitzung gerufen wird
- **Dann** antwortet kanbanE 200 mit `adresse`, `version`, `einrichtung` `abgeschlossen`, `datenbank` `ok` und `ablage` `ok`
- **Und** die Antwort trägt `Cache-Control: no-store`

### US-2

**Ausfall des Ablageordners erkennen, ohne den Pfad zu verraten**

Als Superadmin möchte ich sehen, dass der Ablageordner nicht benutzbar ist, ohne dass ein anonymer Aufrufer seinen Pfad erfährt, damit ich den Ausfall bemerke und die Instanz kein Serverdetail preisgibt.

**Szenario: Ordner entfernt**
- **Gegeben** eine eingerichtete Instanz, deren Ordner `<w>/a` danach entfernt wird
- **Wenn** `GET /api/instanz` ohne Sitzung gerufen wird
- **Dann** antwortet kanbanE 200 mit `datenbank` `ok` und `ablage` `fehler`
- **Und** der Antwortkörper enthält `<w>/a` nicht, während `GET /api/ablage` mit der Sitzung des Superadmins denselben Pfad nennt

**Szenario: Ordner schreibgeschützt**
- **Gegeben** eine eingerichtete Instanz, deren Ordner `<w>/a` erreichbar, aber schreibgeschützt ist (Modus 0500)
- **Wenn** `GET /api/instanz` gerufen wird
- **Dann** nennt die Antwort `ablage` `fehler` (den Unterschied „nicht erreichbar“ / „nicht beschreibbar“ sieht nur der Superadmin in `GET /api/ablage`)

### US-3

**Ausfall der Datenbank erkennen**

Als Überwachungsdienst des Superadmins möchte ich lesen, dass die Datenbank nicht erreichbar ist, auch nachdem die Einrichtung längst abgeschlossen ist, damit „ok“ nie ohne Prüfung gemeldet wird.

**Szenario: Datenbank ausgeschaltet**
- **Gegeben** eine eingerichtete Instanz, deren eigene Test-Datenbank danach ausgeschaltet wird
- **Wenn** `GET /api/instanz` gerufen wird
- **Dann** antwortet kanbanE 200 mit `datenbank` `fehler`, `ablage` `fehler` und `einrichtung` `abgeschlossen`
- **Und** der Körper enthält weder den Servernamen der Verbindungszeichenfolge noch einen Ausnahmetext; wird die Datenbank wieder eingeschaltet, nennt die Antwort danach beide `ok`

**Szenario: Datenbank fällt während der Einrichtung aus**
- **Gegeben** eine Instanz mit offener Einrichtung (`einrichtung` `offen`, noch kein Superadmin), deren eigene Test-Datenbank danach ausgeschaltet wird
- **Wenn** `GET /api/instanz` gerufen wird
- **Dann** nennt die Antwort `einrichtung` `unbekannt`, `datenbank` `fehler` und `ablage` `fehler`
- **Und** Anmeldeseite und Seitenkopf der Oberfläche bleiben benutzbar wie bei `ablage` `fehler`

### US-4

**Neuaufbau ist kein Ausfall**

Als Superadmin, der eine Instanz gerade einrichtet, möchte ich für den noch nicht festgelegten Ablageordner `offen` statt `fehler` lesen, damit eine Überwachung keinen Alarm für einen gesunden Neuaufbau meldet.

**Szenario: Ablageordner noch nicht festgelegt**
- **Gegeben** eine Instanz im Einrichtungsschritt `ablage` (Superadmin festgelegt, Ablageordner noch nicht)
- **Wenn** `GET /api/instanz` gerufen wird
- **Dann** nennt die Antwort `einrichtung` `ablage`, `datenbank` `ok` und `ablage` `offen`
- **Und** nach dem Festlegen von `<w>/a` nennt sie `ablage` `ok`, nie wieder `offen`

### US-5

**Wechsel im Protokoll nachlesen**

Als Superadmin möchte ich im Protokoll genau einmal lesen, wann die Datenbank weg war und wann sie wiederkam, damit ich den Ausfall zeitlich einordnen kann, ohne dass eine Dauerabfrage das Protokoll flutet.

**Szenario: Ausfall und Rückkehr**
- **Gegeben** eine eingerichtete Instanz, deren Datenbankprüfung nacheinander `ok`, `fehler`, `fehler`, `ok` ergibt
- **Wenn** der Zustand viermal geprüft wird
- **Dann** stehen im Protokoll genau zwei Zeilen: `datenbank.nicht-erreichbar` (Warning) mit dem Typ der Ausnahme als Ursache und `datenbank.wieder-erreichbar` (Information)
- **Und** keine Zeile enthält den Ausnahmetext

### US-6

**Dauerabfrage belastet die Instanz nicht**

Als Superadmin möchte ich, dass beliebig viele anonyme Aufrufe höchstens eine Prüfung je 2 s auslösen und nie länger als 3 s auf einen hängenden Teil warten, damit ein Dauerabfrager weder Datenbankverbindungen noch Arbeitsfäden aufbraucht.

**Szenario: Viele Aufrufe zugleich**
- **Gegeben** eine eingerichtete Instanz und eine gestellte Uhr
- **Wenn** 100 Aufrufe gleichzeitig eintreffen
- **Dann** wird Datenbank und Ablageordner je genau einmal geprüft

**Szenario: Hängender Ablageordner**
- **Gegeben** ein Ablageordner, dessen Erreichbarkeitsprüfung hängt
- **Wenn** über 3 s der gestellten Uhr wiederholt gerufen wird
- **Dann** nennt jede Antwort spätestens nach 3 s `ablage` `fehler`, und es läuft je Ablageordner genau eine Untersuchung

## Funktionale Anforderungen
- `GET /api/instanz` nennt additiv `datenbank` (`ok` | `fehler`) und `ablage` (`ok` | `fehler` | `offen`); alle bestehenden Felder bleiben.
- `ablage` ist `ok` nur, wenn der aktuelle Ablageordner erreichbar und beschreibbar ist; `offen` nur, solange noch kein Ordner festgelegt ist.
- Ist die Datenbank `fehler`, ist `ablage` `fehler`, und `einrichtung` ist der gemerkte Abschluss oder `unbekannt`.
- Die Antwort ist immer 200, anonym, in jedem Einrichtungsschritt erreichbar und trägt `Cache-Control: no-store`.
- Die Antwort nennt nie Pfad, Servername, Ausnahmetext, Zeitpunkt oder Dauer.
- Der Zustand stammt für die Ablage aus derselben Prüfung wie `GET /api/ablage` (`Ablagezustand`, I0194); es gibt keine zweite Ablageprüfung.
- Wechsel des Datenbankzustands schreiben je Richtung eine Protokollzeile; gleichbleibender Zustand schreibt nichts.

## Nicht-funktionale Anforderungen
- Last: höchstens eine Prüfung von Datenbank und Ablageordner je 2 s, unabhängig von der Zahl der Anfrager (Leitplanke 12: Spitze rund 50 Anfragen/s); höchstens eine laufende Erreichbarkeitsuntersuchung je Ablageordner.
- Antwortzeit: ein Aufruf wartet höchstens 3 s auf die gemeinsame Prüfung. Das Gate prüft das mit gestellter Uhr (Mechanismus und Endzustand); die Wanduhr ist nur grobe Schranke (Testsprache wartet bis höchstens 10 s), kein fester Assert (`zeitkriterien.md`).
- Sicherheit: anonymer Weg; nur Zustandswörter, kein Serverdetail; keine Begrenzung je Anfrager nötig, weil die Last der Prüfung nicht von der Rate abhängt (ADR-0058).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Akzeptanzkriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für Browser-Eigenes (die Oberfläche bricht nicht an den neuen Werten). Der Weg ist kein Hot Path der Oberfläche.

### Zustand melden (I0009)

- [ ] Gegeben eine eingerichtete Instanz mit erreichbarem, beschreibbarem `<w>/a`, wenn `GET /api/instanz` ohne Sitzung und mit der Sitzung des Superadmins gerufen wird, dann antwortet kanbanE beide Male 200 mit genau den Feldern `adresse`, `version`, `einrichtung` (`abgeschlossen`), `datenbank` (`ok`) und `ablage` (`ok`) und `Cache-Control: no-store`. (Akzeptanztest über den API-Treiber; Namen der Werte zusätzlich Unit am `InstanzInteractor`)
- [ ] Gegeben eine eingerichtete Instanz, deren Ordner `<w>/a` entfernt bzw. schreibgeschützt (0500) wird, wenn `GET /api/instanz` danach gerufen wird, dann nennt die Antwort 200, `datenbank` `ok`, `ablage` `fehler`, und der Körper enthält `<w>/a` nicht — Positivkontrolle: `GET /api/ablage` des Superadmins nennt `<w>/a`. (Akzeptanztest für „entfernt“; „schreibgeschützt“ als Integrationstest mit Wegwerf-Ordner, übersprungen mit Wurzelrechten, Positivkontrolle im Nachbarordner)
- [ ] Gegeben eine eingerichtete Instanz bzw. eine Instanz mit offener Einrichtung (`einrichtung` `offen`), wenn ihre eigene Test-Datenbank ausgeschaltet und danach `GET /api/instanz` gerufen wird, dann nennt die Antwort 200, `datenbank` `fehler`, `ablage` `fehler` und `einrichtung` `abgeschlossen` bzw. `unbekannt`, ohne Servername und Ausnahmetext; nach dem Wiedereinschalten nennt sie beide `ok`; bei `einrichtung` `unbekannt` und bei `ablage` `fehler` sind Anmeldeseite und Seitenkopf benutzbar. (Akzeptanztest über den API-Treiber; Oberfläche als ein Browser-Test)
- [ ] Gegeben eine Instanz im Einrichtungsschritt `ablage`, wenn `GET /api/instanz` gerufen wird, dann nennt die Antwort `ablage` `offen` und `datenbank` `ok`; nachdem `<w>/a` festgelegt ist, nennt sie `ablage` `ok`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine gestellte Uhr und eine Prüfung, die sofort antwortet, wenn 100 Aufrufe gleichzeitig eintreffen und danach Aufrufe bei 1,9 s und 2,1 s folgen, dann prüft kanbanE Datenbank und Ablageordner je zweimal (einmal für die 100 gleichzeitigen samt dem Aufruf bei 1,9 s, einmal bei 2,1 s); ist die Datenbank `fehler`, wird der Ablageordner in diesem Lauf nicht geprüft (Zähler 0). (Unit an `Instanzgesundheit` mit Fakes und Zählern)
- [ ] Gegeben eine gestellte Uhr und eine Datenbank- bzw. Ablageprüfung, die hängt, wenn wiederholt gerufen wird, dann antwortet jeder Aufruf nach 3 s der gestellten Uhr mit dem hängenden Teil `fehler`, solange die Prüfung hängt, startet keine zweite, und für denselben Ablageordner läuft auch über `GET /api/ablage` höchstens eine Erreichbarkeitsuntersuchung zugleich (zwei und zehn Aufrufe → Zähler 1); die echte Datenbankprüfung setzt Verbindungs- und Befehlszeit auf 3 s, auch wenn die Verbindungszeichenfolge 15 s oder 1 s nennt. (Unit an `Instanzgesundheit`; Integration an `Ablagezustand` mit hängendem gestelltem Dateisystem; Integration gegen SQL Server mit freiem Port für die Datenbankprüfung)
- [ ] Gegeben eine Datenbankprüfung, die nacheinander `ok`, `fehler` (Ausnahme mit einer Marke im Text), `fehler`, `ok` ergibt, wenn viermal geprüft wird, dann stehen im Protokoll genau zwei Zeilen — `datenbank.nicht-erreichbar` (Warning, Ursache = Typname der Ausnahme) und `datenbank.wieder-erreichbar` (Information) —, die Marke steht nirgends in der Protokolldatei, der Typname schon. (Integrationstest mit Protokolldatei)

Rechenbeispiel Gedächtnis: Prüfung bei 0 s gilt bis 2 s; Aufrufe bei 0 s (100 zugleich) und 1,9 s lesen sie (eine Prüfung), der Aufruf bei 2,1 s löst die zweite aus — zusammen 2 Prüfungen. Rechenbeispiel Protokoll: `ok → fehler → fehler → ok` hat zwei Wechsel, also zwei Zeilen; der Anfangszustand gilt als `ok` (der Start verweigert bei toter Datenbank), die erste Prüfung mit `ok` schreibt nichts.

## Betroffene Verzeichnisstruktur

Logik im Topic `Source/KanbanE.BL/Instanz/` (`Instanzgesundheit`, `IDatenbankpruefung`, Erweiterung `InstanzInteractor`, `Instanzauskunft`) und `Source/KanbanE.BL/Ablage/` (`Ablageordner.GesundheitAsync`, Auflage in `Ablagezustand`); der Endpunkt bleibt dünner Adapter in `Source/KanbanE.Web/Start/Webanwendung.cs`. Tests spiegeln die Themenordner: `KanbanE.BL.Tests/Instanz`, `KanbanE.BL.IntegrationTests/Instanz` und `…/Ablage`, `KanbanE.AcceptanceTests/Testfaelle/Instanz` mit Treiber unter `Treiber/`.

## Technische Überlegungen

Entschieden in [ADR-0058](../Dokumentation/ADRs/0058-zustand-in-get-api-instanz-datenbank-mit-select-1-und-3-s-ablage-ueber-ablagezustand-ein-gemeinsames-gedaechtnis-von-2-s-mit-einer-pruefung-zugleich-immer-200-nur-ok-oder-fehler.md); Modell [A00016 Instanz](../Dokumentation/Architektur/A00016-instanz.md), [A00086 Ablageordner](../Dokumentation/Architektur/A00086-ablageordner.md). Keine Oberfläche neu; Artboard entfällt.

### Ablauf
1. **Aufruf `GET /api/instanz`** (anonym, jeder Einrichtungsschritt)
   - `Instanzgesundheit.LiesAsync(ct)`: gemerktes Ergebnis jünger als 2 s → zurück; sonst an die laufende Prüfung hängen oder eine starten; höchstens 3 s warten
2. **Gemeinsame Prüfung**
   - 2.1 `IDatenbankpruefung.PruefeAsync` (`SELECT 1`, 3 s)
   - 2.2 Wenn `fehler`: Ablage `fehler`, Einrichtungsstand nicht lesen, Wechsel protokollieren
   - 2.3 Sonst `Ablageordner.GesundheitAsync` → `Offen | Ok | Fehler`
3. **Antwort**: `InstanzInteractor.Auskunft(einrichtung, gesundheit)` → 200, `no-store`

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Vorplanung** aus der WBS (Bubbles B0949–B0955); welche Bubbles es am Ende werden, entscheidet der entwickler.

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0949 Instanzgesundheit mit gemeinsamem Gedächtnis | Uhr + `IDatenbankpruefung` + Ablagegesundheit → `Gesundheit(Datenbank, Ablage)` | 2-4 |
| B0950 Eine Untersuchung je Ablage zugleich | `AblageId` + Pfad → `Ablagezustand` mit höchstens einer laufenden Untersuchung | 2-4 |
| B0951 Datenbank prüfen | Verbindungszeichenfolge → wahr/falsch (+ Typ) | 2 |
| B0952 Ablagegesundheit ohne Pfad | aktuelle Ablagezeile → `Offen` \| `Ok` \| `Fehler` | 2 |
| B0953 Wechsel des Datenbankzustands protokollieren | Ergebnis + letzter Zustand → höchstens eine Zeile | 2 |
| B0954 Auskunft und Endpunkt erweitern | `Gesundheit` + `Einrichtungsstand` → `Instanzauskunft` → 200 | 2 |
| B0955 Treiber, Testfälle und Wächter „Zustand melden“ | Testsprache + API-/Browser-Treiber → Testfälle | 2-4 |

- `Instanzgesundheit` (Operation mit Gedächtnis, Topic Instanz) — merkt das Ergebnis 2 s, eine Prüfung zugleich, Gesamtfrist 3 s, Datenbank zuerst.
  - `Task<Gesundheit> LiesAsync(CancellationToken ct)`
- `Gesundheit` (DTO, immutable) — Datenbank- und Ablagewort.
- `IDatenbankpruefung` (Ressource, API-Klasse, Fake im Test) — `SELECT 1` mit Verbindungs- und Befehlszeit 3 s.
  - `Task<bool> PruefeAsync(CancellationToken ct)` (Typ der Ausnahme für das Protokoll nach Wahl des entwicklers)
- `Ablageordner.GesundheitAsync(CancellationToken ct)` → `Ablagegesundheit` (`Offen` | `Ok` | `Fehler`), ohne Pfad.

### Änderungen an bestehenden Klassen
- `Instanzauskunft`: um `Datenbank` und `Ablage` erweitert.
- `InstanzInteractor.Auskunft(einrichtung, gesundheit)`: Werte klein, `einrichtung` `unbekannt` bei toter Datenbank ohne gemerkten Abschluss.
- `Ablagezustand`: Auflage — je `AblageId` höchstens eine Erreichbarkeitsuntersuchung zugleich (heute je Aufruf ein neuer `Task.Run`).
- `Webanwendung` (Endpunkt `/api/instanz`): `Cache-Control: no-store`, Beschreibung der neuen Felder.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests:** `Instanzgesundheit` (Gedächtnis, Gleichzeitigkeit, Frist, Reihenfolge — mit Fakes und gestellter Uhr; erster Test „beide ok“), `InstanzInteractor` (Namen der Werte).
**Integration:** Datenbankprüfung gegen SQL Server (echt, freier Port, eigene Test-Datenbank offline), `Ablageordner.GesundheitAsync` mit Wegwerf-Ordnern, Auflage an `Ablagezustand` (hängendes gestelltes Dateisystem, Zähler), Protokollzeilen.
**E2E:** API-Akzeptanz für Kriterien 1–4; ein Browser-Test für die benutzbare Oberfläche bei `unbekannt` und `fehler`.

## Abhängigkeiten
- Abhängig von: I0013 Ablageordner festlegen (gruen), I0194 Ablageordner sehen — R00041, liefert `Ablagezustand` (gruen)
- Blockiert: keine bekannte Interaction; I0027 nutzt später dieselbe Ablageprüfung

## Offene Fragen
- keine; die Fragen aus ADR-0058 hat der PO am 2026-12-08 entschieden (`AI-Team/po-entscheidungen.md`, #9 Fragen 1–5).

## Manuelle Vorbereitungstätigkeiten
- keine (keine neue Konfiguration; 2 s und 3 s sind Konstanten).

## Manuelle Nachbereitungstätigkeiten
- keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute liest `GET /api/instanz` die Datenbank nur, bis die Einrichtung abgeschlossen ist; danach könnte er „gesund“ nicht ehrlich sagen, und vom Ablageordner weiß der anonyme Weg gar nichts — ein Ausfall fällt erst auf, wenn ein Anhang scheitert. Wenn der Weg Datenbank und Ablageordner wirklich prüft und das Ergebnis als `ok`/`fehler` nennt, kann jede Überwachung ohne Anmeldung den Ausfall sehen, und der Superadmin erfährt ihn, bevor Benutzer ihn melden. Weil der Wert aus derselben Prüfung stammt wie die Ansicht des Superadmins, widersprechen sich beide nie; weil nur Zustandswörter herausgehen, verrät der anonyme Weg nichts über den Server. Das Gedächtnis von 2 s mit einer Prüfung zugleich ist der Hebel, der eine anonyme Gesundheitsprüfung überhaupt erst tragbar macht: ohne ihn würde genau dieser Weg zum Lasthebel gegen Datenbank und Dateisystem.

## Missing-Docs
- Verhalten von `SqlConnection.OpenAsync` gegen eine `OFFLINE` geschaltete Datenbank (Fehlerart, Dauer bis zur Ausnahme) — am Bau belegen.

## Notizen

**Verworfene Alternativen** (ADR-0058): Prüfung bei jedem Aufruf (Last in Höhe der Anfragerate, hängende Fäden); Hintergrundprüfer (neuer Dauerläufer, ADR-0047 verwarf ihn); 503 bei Fehler (bricht Anmeldung und Seitenkopf bei einem reinen Ablageausfall); Lesen einer Tabelle statt `SELECT 1` (Last, Kopplung an Migration).

**Außerhalb dieser Anforderung:** ein Betriebsschalter `GET /api/instanz?streng=1` mit 503 kommt erst als eigene Anforderung, wenn ein Betrieb ihn nennt (PO 2026-12-08).
