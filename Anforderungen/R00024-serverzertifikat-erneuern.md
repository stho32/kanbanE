---
id: R00024
status: Neu
datum: 2026-12-01
---

# R00024: Serverzertifikat erneuern

## Beschreibung

Läuft das Serverzertifikat in weniger als 30 Tagen ab, ist es abgelaufen oder noch nicht gültig, stellt kanbanE beim Start mit derselben Zertifizierungsstelle ein neues aus; jeder Client, der dem bisherigen Stammzertifikat `ca.pem` vertraut, erreicht die Instanz danach ohne Änderung. Vor dem Unterschreiben prüft kanbanE, dass `ca.pem` und `ca.key` zusammengehören und die Zertifizierungsstelle selbst gültig ist; passt das nicht, verweigert es den Start, statt still eine neue Vertrauensbasis zu schaffen. Ein Serverzertifikat, das nicht zur Zertifizierungsstelle oder nicht zu seinem Schlüssel passt, wird wie ein ablaufendes neu ausgestellt.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 15 („danach ist das Zertifikat gültig, auch nach seiner Erneuerung“).

## User Stories

Als Betreiber, der kanbanE im LAN betreibt und das Stammzertifikat einmal an Rechner und Agenten verteilt hat,
möchte ich, dass kanbanE sein Serverzertifikat beim Start rechtzeitig mit derselben Zertifizierungsstelle erneuert und mir sagt, wann es das getan hat,
damit kein Client nach einem Jahr TLS-Fehler bekommt und ich das Stammzertifikat nie neu verteilen muss.

Alle Zeiten in UTC. „Ausgestellt am X“ heißt: Zertifikat gültig von X bis X + 1 Jahr (Server) bzw. X + 10 Jahre (Zertifizierungsstelle), wie in R00002.

### US-1

**Erneuern in der Frist**

- **Gegeben** ein Zertifikatsordner, dessen Zertifizierungsstelle und Serverzertifikat am 2026-11-28 12:00 ausgestellt wurden (Server gültig bis 2027-11-28 12:00), und ich habe `ca.pem` an einen Client kopiert
- **Wenn** kanbanE am 2027-10-30 12:00 startet (Restlaufzeit 29 Tage, unter 30)
- **Dann** liegt ein neues `server.pem`, gültig bis 2028-10-30 12:00, `ca.pem` und `ca.key` sind byte-gleich
- **Und** der Client mit der kopierten `ca.pem` besteht die TLS-Prüfung über den Hostnamen

### US-2

**Abgelaufen oder noch nicht gültig**

- **Gegeben** derselbe Zertifikatsordner wie in US-1
- **Wenn** kanbanE am 2027-12-05 12:00 startet (Server seit 7 Tagen abgelaufen)
- **Dann** liegt ein neues `server.pem`, gültig bis 2028-12-05 12:00, `ca.*` byte-gleich
- **Und** ein zweiter Start am selben Tag lässt alle vier Dateien byte-gleich

### US-3

**Start verweigert, wenn die Zertifizierungsstelle nicht taugt**

- **Gegeben** ein Zertifikatsordner, in dem `ca.key` zu einer anderen Zertifizierungsstelle gehört als `ca.pem` (Serverzertifikat mit 29 Tagen Rest)
- **Wenn** ich kanbanE starte
- **Dann** endet es mit Exit-Code 2 und einer Zeile auf stderr, die `ca.pem`, `ca.key` und den Grund nennt, öffnet keinen Port, und alle vier Dateien sind byte-gleich

### US-4

**Fremdes oder halbes Server-Paar heilt sich**

- **Gegeben** ein Zertifikatsordner mit gültiger Zertifizierungsstelle, in dem `server.pem` von einer anderen Zertifizierungsstelle gleichen Namens unterschrieben ist (Restlaufzeit 200 Tage)
- **Wenn** kanbanE startet
- **Dann** liegt ein neues `server.pem`, das gegen die vorhandene `ca.pem` prüft, und `ca.*` ist byte-gleich

### US-5

**Das Serverzertifikat überlebt die Zertifizierungsstelle nicht**

- **Gegeben** eine Zertifizierungsstelle, gültig bis 2027-03-01 12:00, und ein Serverzertifikat mit 20 Tagen Rest
- **Wenn** kanbanE am 2027-01-15 12:00 startet
- **Dann** ist das neue Serverzertifikat gültig bis 2027-03-01 12:00, nicht bis 2028-01-15 12:00

### US-6

**Das Protokoll sagt, was geschah**

- **Gegeben** der Start aus US-1
- **Wenn** ich das Protokoll des Starts lese
- **Dann** steht dort genau eine Zeile `zertifikate.erneuert` mit Grund (29 Tage), altem Ablauf 2027-11-28T12:00:00Z und neuem Ablauf 2028-10-30T12:00:00Z
- **Und** die Zeile `zertifikate.bereit` nennt Serverablauf, Restlaufzeit 366 Tage (2027-10-30 bis 2028-10-30, 2028 ist ein Schaltjahr) und den Ablauf der Zertifizierungsstelle

## Funktionale Anforderungen

- Beim Start wird das Serverzertifikat neu ausgestellt, wenn `Ablauf − jetzt < 30 Tage` gilt, wenn es abgelaufen ist oder wenn `jetzt` vor seinem Beginn liegt; genau 30 Tage Rest lösen keine Erneuerung aus.
- Neu ausgestellt wird mit `ca.key` und `ca.pem` aus dem Ordner, mit neuem Schlüsselpaar und neuer Seriennummer; `ca.pem` und `ca.key` werden dabei nie geschrieben.
- Der Ablauf des neuen Serverzertifikats ist `min(jetzt + 1 Jahr, Ablauf der Zertifizierungsstelle)`.
- Passen `ca.pem` und `ca.key` nicht zusammen oder ist die Zertifizierungsstelle abgelaufen bzw. noch nicht gültig, endet der Start mit Exit-Code 2 und einer Zeile mit Grund, ohne Port und ohne geschriebene Datei.
- Passt `server.key` nicht zu `server.pem` oder ist `server.pem` nicht von dieser Zertifizierungsstelle unterschrieben, wird das Serverzertifikat neu ausgestellt.
- Jeder Start protokolliert Ablauf und Restlaufzeit des Servers und den Ablauf der Zertifizierungsstelle; eine Erneuerung bekommt eine eigene Zeile, eine Zertifizierungsstelle mit weniger als 90 Tagen Rest eine Warnung.

## Nicht-funktionale Anforderungen

- Sicherheit: keine Protokollzeile, keine Ausgabe und kein Grund enthält PEM, Schlüsselbytes oder einen Fingerabdruck eines privaten Schlüssels — nur Dateinamen, Daten und Tage.
- Betrieb: erkannt wird nur beim Start; ein Prozess, der länger als bis zum Ablauf läuft, wird nicht im Lauf umgestellt (ADR-0032, Konsequenzen).
- Testbarkeit: die Uhr kommt als Parameter in die Logik; das Programm liest keine Uhr aus einer Umgebungsvariablen.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Die Uhr wird in der Logik als Parameter gestellt; im Akzeptanztest wird stattdessen der Zertifikatsordner vor dem Start mit einem Ausstellzeitpunkt in der Vergangenheit erzeugt.

### Erneuern

- [ ] Gegeben Zertifizierungsstelle und Serverzertifikat ausgestellt am 2026-11-28 12:00 (Server bis 2027-11-28 12:00), wenn mit der Uhr 2027-10-30 12:00 gestartet wird (29 Tage Rest), dann ist das neue Serverzertifikat gültig bis 2028-10-30 12:00, `ca.pem` und `ca.key` sind byte-gleich, und ein Client, der nur der vorher kopierten `ca.pem` vertraut, besteht die TLS-Prüfung; mit der Uhr 2027-10-29 12:00 (genau 30 Tage) und 2027-10-28 12:00 (31 Tage) sind alle vier Dateien byte-gleich. (Integrationstest „Zertifikate sicherstellen“ mit gestellter Uhr inkl. Grenzen; ein Akzeptanztest gegen das echte Programm mit Ordner, ausgestellt heute − 340 Tage, und API-Treiber mit alter `ca.pem`)
- [ ] Gegeben dasselbe Serverzertifikat, wenn mit der Uhr 2027-12-05 12:00 (abgelaufen) gestartet wird bzw. ein am 2027-06-01 12:00 ausgestelltes Serverzertifikat mit der Uhr 2027-05-20 12:00 (noch nicht gültig), dann wird es neu ausgestellt (gültig bis 2028-12-05 12:00 bzw. 2028-05-20 12:00), und ein zweiter Start mit derselben Uhr lässt alle vier Dateien byte-gleich. (Integrationstest mit gestellter Uhr)

### Fehlerpfad

- [ ] Gegeben ein Zertifikatsordner, in dem `ca.key` zu einer anderen Zertifizierungsstelle gehört als `ca.pem`, bzw. eine Zertifizierungsstelle gültig bis 2036-11-28 12:00 und die Uhr 2036-12-01 12:00, wenn kanbanE startet, dann endet es mit Exit-Code 2, die Zeile auf stderr nennt `ca.pem`/`ca.key` bzw. das Ablaufdatum 2036-11-28, kein Port nimmt Verbindungen an, und alle vier Dateien sind byte-gleich. (Unit: Ausstellbedarf je Variante; Akzeptanztest gegen das echte Programm für den vertauschten `ca.key`)
- [ ] Gegeben eine gültige Zertifizierungsstelle und ein `server.pem` mit 200 Tagen Rest, das von einer anderen Zertifizierungsstelle gleichen Namens unterschrieben ist, bzw. ein `server.key` aus einem anderen Paar, wenn kanbanE startet, dann wird das Serverzertifikat neu ausgestellt, seine Kette gegen die vorhandene `ca.pem` besteht, und `ca.*` ist byte-gleich. (Unit: Ausstellbedarf mit Gegenprobe „fremde CA gleichen Namens“; Integrationstest für den Abbruch zwischen dem Austausch von `server.key` und `server.pem`)

### Laufzeit

- [ ] Gegeben eine Zertifizierungsstelle, gültig bis 2027-03-01 12:00, und ein Serverzertifikat mit 20 Tagen Rest, wenn mit der Uhr 2027-01-15 12:00 gestartet wird, dann ist das neue Serverzertifikat gültig bis 2027-03-01 12:00 (min(2028-01-15, 2027-03-01)), und seine Kette gegen `ca.pem` besteht. (Unit: Ausstellung mit gestellter Uhr)

### Protokoll

- [ ] Gegeben der Start aus dem ersten Kriterium, wenn das Protokoll gelesen wird, dann steht dort genau eine Zeile `zertifikate.erneuert` mit Grund (29 Tage), `alter_ablauf` 2027-11-28T12:00:00Z und `neuer_ablauf` 2028-10-30T12:00:00Z, und `zertifikate.bereit` nennt `restlaufzeit_tage` 366; eine Zertifizierungsstelle mit 89 Tagen Rest (Uhr 2026-10-30 12:00, Ablauf 2027-01-27 12:00) ergibt eine Warnung `zertifikate.ca-laeuft-ab`, mit 90 Tagen (Uhr 2026-10-29 12:00) keine; keine Zeile enthält `PRIVATE KEY` oder eine Zeile aus `ca.key`/`server.key` (Positivkontrolle: die gesuchte Zeile steht in der Datei). (Unit: Felder der Zeilen; Akzeptanztest: `zertifikate.erneuert` im Lauf des ersten Kriteriums über den Protokollleser)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Zertifikate/` (Topic `Zertifikate`, keine Unterordner) — Ausstellbedarf, Prüfung der Zusammengehörigkeit, Aussteller, Ablage, Sicherstellen, Felder der Protokollzeilen.
- Start: `Source/KanbanE.Web/Program.cs` (dünner Adapter: Uhr lesen, Zeilen schreiben).
- Tests: `Source/KanbanE.BL.Tests/Zertifikate/` (Unit), `Source/KanbanE.BL.IntegrationTests/Zertifikate/` (Ablage, Sicherstellen), `Source/KanbanE.AcceptanceTests/Testfaelle/Zertifikate/` (echtes Programm).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0315–B0321) und ADR-0032; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Programmstart** (`Program.cs`): `DateTimeOffset.UtcNow` einmal lesen und als `jetzt` an Sicherstellen und Protokoll geben (keine weitere Uhr im Produktivcode).
2. **Zertifikate sicherstellen** (B0319, erweitert B0022)
   - 2.1 Bestand lesen (Bestand)
   - 2.2 Ausstellbedarf bestimmen mit `jetzt` (B0315, B0316), Regelreihenfolge nach ADR-0032, erste zutreffende gewinnt:
     - 2.2.1 keine CA → CA und Server neu; CA-Teil fehlt → unmöglich (Bestand)
     - 2.2.2 `ca.pem`↔`ca.key` verschieden (SPKI-Vergleich) → unmöglich
     - 2.2.3 CA abgelaufen oder noch nicht gültig → unmöglich
     - 2.2.4 Server-Teil fehlt oder Paar passt nicht → nur Server
     - 2.2.5 `server.pem` nicht von dieser CA (Kette mit `CustomRootTrust`, ohne Zeitprüfung) → nur Server
     - 2.2.6 SAN weicht ab (Bestand) → nur Server
     - 2.2.7 `jetzt` vor Beginn, `Ablauf − jetzt < 30 Tage` oder abgelaufen → nur Server
     - 2.2.8 sonst keine
   - 2.3 bei „nur Server“: ausstellen mit Deckelung durch die CA (B0317), austauschen erst `server.key`, dann `server.pem` (B0318)
   - 2.4 bei „unmöglich“: `ZertifikateNichtVerfuegbarException` → Exit-Code 2 (ADR-0011)
3. **Protokoll** (B0320): `zertifikate.bereit` mit neuen Feldern, `zertifikate.erneuert`, `zertifikate.ca-laeuft-ab`.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` (Uhr und Zeilen), `ZertifikateSicherstellen.Sicherstellen` (nimmt `jetzt` schon heute).

- `Ausstellbedarf` (DTO, immutable, mit purer Fabrik) — Art und Grund.
  - `static Ausstellbedarf Bestimme(Zertifikatsbestand bestand, SanListe aktuell, DateTimeOffset jetzt)`
- `SichergestellteZertifikate` (DTO, immutable) — um Grund, alten Ablauf (falls lesbar), neuen bzw. aktuellen Serverablauf und CA-Ablauf erweitert.
- `Zertifikatsaussteller.StelleServerzertifikatAus(...)` — Ablauf gedeckelt durch die CA.
- `Zertifikatsablage.ErsetzeServer(Serverzertifikat)` — Reihenfolge `server.key` vor `server.pem`.
- Felder der Startzeilen als pure Funktion im Topic `Zertifikate` (Name nach Wahl des entwicklers), damit Restlaufzeit und Warnschwelle ohne Programmstart testbar sind.

### Änderungen an bestehenden Klassen

- `Ausstellbedarf.Bestimme`: Parameter `jetzt`, Regeln 3–8 aus ADR-0032.
- `ZertifikateSicherstellen`: `jetzt` an `Bestimme` durchreichen, erweitertes Ergebnis.
- `Zertifikatsaussteller`: Deckelung.
- `Zertifikatsablage.ErsetzeServer`: Reihenfolge der Umbenennung.
- `Program.cs`: Zeilen nach ADR-0032, Abschnitt Protokoll.

### Bauhinweise für den entwickler

- **Test zuerst** je Regel von `Bestimme` (Unit, Grenzen 29/30/31 Tage, Uhr vor Beginn, CA abgelaufen/noch nicht gültig, vertauschter `ca.key`, fremde CA gleichen Namens, unpassender `server.key`), dann Integration „Sicherstellen“ mit Bestand aus dem Aussteller mit `jetzt` in der Vergangenheit und Bytes von `ca.*` vorher/nachher.
- **Uhr über den Parameter** `jetzt` (Logik) bzw. über einen vorab mit vergangener Uhr erzeugten Zertifikatsordner (Akzeptanztest) — keine Uhr-Umgebungsvariable, kein Schalter im Programm.
- Zeitangaben im Akzeptanztest relativ zu heute (−340 Tage ergibt 25 oder 26 Tage Rest, auch über ein Schaltjahr unter 30); die festen Daten der Kriterien gelten für Unit- und Integrationstests.
- Mutanten, die rot werden müssen: Frist ignoriert, Frist `<=` statt `<`, Signaturprüfung entfernt, SPKI-Vergleich entfernt, Deckelung entfernt, Reihenfolge `pem` vor `key`.
- Den Ausnahmetyp von `CreateFromPem` bei unpassendem Schlüssel legt ein Test fest; die Regel selbst stützt sich nicht darauf.
- Abbruch zwischen den beiden Umbenennungen deterministisch über einen Haken prüfen, nicht über Zeitglück.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: die Regeln sind pure Logik mit gestellter Uhr (Unit), Ablage und Sicherstellen laufen gegen einen echten temporären Ordner (Integration); gegen das echte Programm laufen nur ein Erneuerungsfall (Vertrauen mit alter `ca.pem`, Zeile im Protokoll) und ein Fehlerpfad (Exit-Code 2). Kein Browser-E2E — keine Oberfläche.

**Kandidaten für Unit Tests:** `Ausstellbedarf.Bestimme` (alle Regeln und Grenzen), Deckelung im Aussteller, Felder der Startzeilen.
**Integration:** `ZertifikateSicherstellen` mit gestellter Uhr, `Zertifikatsablage.ErsetzeServer` inkl. Abbruch.
**Akzeptanz:** Testfälle in `Testfaelle/Zertifikate` mit präpariertem Ordner.

## Abhängigkeiten

- Abhängig von: R00002 Nur HTTPS mit eigener Zertifizierungsstelle (I0003 — Code auf `main`); ADR-0005, ADR-0008, ADR-0011, ADR-0017, ADR-0032; Architektur A00019.
- Blockiert: keine Interaction hat `Braucht` I0004.

## Offene Fragen

- Keine. Frist und Laufzeiten entschied der Betreiber am 2026-11-28 (WBS, Offene Fragen); Haltung bei abgelaufener CA und Austauschreihenfolge entschied ADR-0032.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: das Serverzertifikat aus R00002 gilt ein Jahr, und heute erkennt kanbanE seinen Ablauf nicht — nach einem Jahr scheitert jeder Client an der TLS-Prüfung, obwohl er dem Stammzertifikat vertraut. Wenn kanbanE beim Start die Restlaufzeit prüft und unter 30 Tagen mit derselben Zertifizierungsstelle neu ausstellt, dann bleibt die Kette jedes Clients gültig, und das einmal verteilte Stammzertifikat muss nie erneut verteilt werden — das ist das Versprechen der Leitplanke 15. Weil vor dem Unterschreiben Paar und Signatur geprüft werden, kann ein vertauschter oder fremder Schlüssel kein Zertifikat ausstellen, dem niemand vertraut, ohne dass der Start es meldet; eine abgelaufene Zertifizierungsstelle hält den Start an, statt allen Clients still das Vertrauen zu entziehen. Der Hebel liegt im Start, weil das Programm dort ohnehin Zertifikate sicherstellt und Release-Aktualisierungen ohnehin neu starten; ein Wechsel im laufenden Prozess wäre aufwendiger, ohne dass der Betrieb ihn heute verlangt.

## Missing-Docs

- `X509Chain` mit `CustomRootTrust` und `IgnoreNotTimeValid`: ob der Kettenbau ohne Zeitprüfung unter Linux und Windows gleich urteilt — im Projekt noch nicht erprobt.

## Notizen

**Verworfene Alternativen** (aus ADR-0032, dort mit Begründung):
- Abgelaufene CA: still eine neue CA erzeugen — entzöge jedem Client das Vertrauen ohne Hinweis; mit abgelaufener CA weiter unterschreiben — Instanz erreichbar, aber unbrauchbar.
- Austausch über Ordnerwechsel oder eine einzige Datei — ändert die Ablage aus ADR-0008; die gewählte Reihenfolge heilt einen Abbruch beim nächsten Start.

**Außerhalb dieses Slices:** Erneuern im laufenden Prozess ohne Neustart (Empfehlung des architekt: erst einplanen, wenn Betrieb über ein Jahr ohne Neustart gefordert wird); Erneuerung der Zertifizierungsstelle selbst (Handarbeit des Betreibers, angekündigt durch die Warnung 90 Tage vorher); Ausgabe des Stammzertifikats (I0005).

**Umfang:** I0004: 7 Bubbles — 5 Standardmuster (2h), 2 unklar (2–4h): 14–18h, ungemessen (0 von 7 Werten belegt, Richtwerte).
