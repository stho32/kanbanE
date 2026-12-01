---
id: R00025
status: Neu
datum: 2026-12-01
---

# R00025: Stammzertifikat per Befehl ausgeben

## Beschreibung

Der Betreiber holt das Stammzertifikat der Instanz auf dem Server mit `kanbanE --stammzertifikat <datei>` als PEM-Datei, ohne privaten Schlüssel, und gibt diese Datei Rechnern und Agenten als CA-Datei; danach erreichen sie die Instanz über HTTPS ohne Zertifikatswarnung. Der Befehl läuft ohne Datenbank und ohne Serverstart, stellt nie selbst ein Zertifikat aus, liest nur `ca.pem` und kann `ca.key` weder ausgeben noch überschreiben. Auf der Konsole nennt er Pfad, SHA-256-Fingerabdruck und Ablauf, damit der Betreiber am Client prüfen kann, dass er dieselbe Datei hat.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 15 („das Stammzertifikat lässt sich herunterladen (Anmeldeseite, CLI-Befehl) … Agenten nennen es als CA-Datei“).

## User Stories

Als Betreiber, der kanbanE im LAN betreibt und Rechnern und Agenten einmal das Stammzertifikat geben will,
möchte ich es auf dem Server mit einem Befehl als Datei holen,
damit jeder Client der Instanz über HTTPS vertraut, ohne dass ich den Zertifikatsordner mit `ca.key` anfasse.

„Zertifikatsordner“ ist der Ordner `zertifikate/` neben der Konfigurationsdatei (ADR-0008). „Ausgestellt am X“ heißt: Zertifizierungsstelle gültig von X bis X + 10 Jahre (R00002).

### US-1

**Stammzertifikat holen und einem Client geben**

- **Gegeben** eine Instanz, die einmal gestartet wurde und deren Zertifizierungsstelle am 2026-12-01 12:00 ausgestellt wurde
- **Wenn** ich auf dem Server `kanbanE --stammzertifikat /home/betrieb/kanbanE-ca.pem` aufrufe
- **Dann** endet der Befehl mit Exit-Code 0, und `/home/betrieb/kanbanE-ca.pem` enthält genau ein Zertifikat als PEM, byte-gleich `zertifikate/ca.pem`, ohne `PRIVATE KEY`
- **Und** auf der Konsole steht eine Zeile mit `/home/betrieb/kanbanE-ca.pem`, dem SHA-256-Fingerabdruck und dem Ablauf 2036-12-01T12:00:00Z
- **Und** ein Client, der nur dieser Datei als CA vertraut, erreicht die laufende Instanz über HTTPS

### US-2

**Vor dem ersten Start gibt es nichts auszugeben**

- **Gegeben** eine Konfigurationsdatei, neben der noch kein Zertifikatsordner liegt (die Instanz wurde nie gestartet)
- **Wenn** ich `kanbanE --stammzertifikat /home/betrieb/kanbanE-ca.pem` aufrufe
- **Dann** endet der Befehl mit Exit-Code 2 und einer Zeile auf stderr, die den Zertifikatsordner nennt und sagt, dass die Instanz zuerst einmal gestartet werden muss
- **Und** es gibt weder `/home/betrieb/kanbanE-ca.pem` noch einen neuen Zertifikatsordner

### US-3

**Ausgegeben wird nur das Zertifikat**

- **Gegeben** ein Zertifikatsordner, in dessen `ca.pem` hinter dem Zertifikat versehentlich ein Block `-----BEGIN PRIVATE KEY-----` steht, und `ca.key` ist für niemanden lesbar (Rechte 000)
- **Wenn** ich den Befehl aufrufe
- **Dann** endet er mit Exit-Code 0, und die Zieldatei enthält nur den Zertifikatsblock, keine Zeile des Schlüsselblocks

### US-4

**Der Zertifikatsordner ist kein Ziel**

- **Gegeben** eine gestartete Instanz
- **Wenn** ich versehentlich `kanbanE --stammzertifikat zertifikate/ca.key` aufrufe
- **Dann** endet der Befehl mit Exit-Code 2 und einer Zeile, dass das Ziel im Zertifikatsordner liegt
- **Und** `ca.key` ist byte-gleich wie vorher

### US-5

**Auch wenn der Server nicht starten könnte**

- **Gegeben** eine Konfigurationsdatei ohne `datenbank` und `port`, neben der ein Zertifikatsordner einer gestarteten Instanz liegt
- **Wenn** ich `kanbanE --konfiguration <datei> --stammzertifikat /home/betrieb/kanbanE-ca.pem` aufrufe
- **Dann** endet der Befehl mit Exit-Code 0 und schreibt die Datei, ohne eine Datenbank anzusprechen oder einen Port zu öffnen

## Funktionale Anforderungen

- `kanbanE --stammzertifikat <datei>` schreibt das Zertifikat aus `ca.pem` des Zertifikatsordners als PEM nach `<datei>` und beendet sich; ein Serverlauf findet nicht statt.
- Gelesen wird nur `ca.pem`; `ca.key`, `server.key` und `server.pem` werden nicht geöffnet.
- Ausgegeben wird das als Zertifikat gelesene `ca.pem` neu als PEM (ADR-0033 Frage 3); für jede von kanbanE geschriebene `ca.pem` sind die Bytes gleich.
- Fehlt `ca.pem` oder enthält sie kein Zertifikat, endet der Befehl mit Exit-Code 2, ohne etwas auszustellen oder zu schreiben.
- Ein Ziel im Zertifikatsordner (auch relativ oder über einen Verweis), ein Verzeichnis als Ziel und ein fehlender Zielordner ergeben Exit-Code 2; ein vorhandenes Ziel außerhalb wird überschrieben.
- Die Zieldatei entsteht über eine Zwischendatei im Zielordner und Umbenennen, mit Rechten 0644 (unter Linux).
- Nach Erfolg steht auf der Standardausgabe eine Zeile mit vollem Zielpfad, SHA-256-Fingerabdruck und Ablauf; eine abgelaufene Zertifizierungsstelle wird trotzdem ausgegeben.
- Der Befehl liest von der Konfiguration nur den Pfad der Konfigurationsdatei (`--konfiguration` oder neben dem Programm).

## Nicht-funktionale Anforderungen

- Sicherheit: keine Ausgabe, keine Fehlermeldung und keine Protokollzeile des Befehls enthält Schlüssel- oder Zertifikatstext; die Fehlerzeile nennt Ordner und Grund.
- Betrieb: der Befehl ist wiederholbar und braucht weder Datenbank noch freien Port.
- Testbarkeit: der Befehl liest keine Uhr; der Ablauf in der Erfolgszeile stammt aus dem Zertifikat. Tests stellen die Uhr nur beim Erzeugen des Bestands (Aussteller mit `jetzt`).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. „Bestand vom 2026-12-01“ heißt: Zertifikatsordner aus dem Aussteller mit `jetzt` = 2026-12-01 12:00 UTC, Zertifizierungsstelle gültig bis 2036-12-01 12:00 (+ 10 Jahre).

### Ausgeben

- [ ] Gegeben eine einmal gestartete Instanz, wenn `kanbanE --stammzertifikat <tmp>/kanbanE-ca.pem` läuft, dann endet er mit Exit-Code 0, die Datei enthält genau ein PEM-Zertifikat, byte-gleich `zertifikate/ca.pem`, ohne `PRIVATE KEY`, mit Rechten 0644, die Erfolgszeile nennt den vollen Pfad, als Fingerabdruck den SHA-256 der DER-Bytes dieser Datei (64 Hex-Zeichen, Großbuchstaben, durch Doppelpunkte getrennt, wie `openssl x509 -noout -fingerprint -sha256`) und als Ablauf das `NotAfter` der Datei; ein Client, der nur dieser Datei als CA vertraut, erhält von `GET /api/instanz` 200; ein zweiter Aufruf auf dasselbe Ziel gelingt ebenso. (Akzeptanztest gegen das echte Programm mit API-Treiber; Integrationstest am Interactor mit Bestand vom 2026-12-01: Ablauf 2036-12-01T12:00:00Z)
- [ ] Gegeben ein Bestand vom 2026-12-01, dessen `ca.pem` hinter dem Zertifikat einen Block `PRIVATE KEY` trägt, bzw. ein Bestand vom 2016-12-01 (abgelaufen am 2026-12-01 12:00), und `ca.key` mit Rechten 000 (Positivkontrolle: direktes Lesen wirft), wenn der Befehl läuft, dann endet er mit Exit-Code 0, die Datei enthält nur den Zertifikatsblock bzw. das abgelaufene Zertifikat mit Ablauf 2026-12-01T12:00:00Z in der Erfolgszeile; eine `ca.pem` mit dem Text `kein zertifikat` ergibt Exit-Code 2 und keine Zieldatei. (Unit: Stammzertifikat aus PEM-Text; Integrationstest: Ablage liest nur `ca.pem`)

### Fehlerpfad

- [ ] Gegeben eine Konfigurationsdatei ohne Zertifikatsordner daneben bzw. mit leerem Zertifikatsordner, wenn der Befehl läuft, dann endet er mit Exit-Code 2, die Zeile auf stderr beginnt mit `kanbanE: Start verweigert (2):` und nennt den Zertifikatsordner und „Instanz zuerst einmal starten“, die Zieldatei existiert nicht, und danach liegt kein neuer Ordner und keine neue Datei im Zertifikatsordner. (Integrationstest am Interactor; ein Akzeptanztest gegen das echte Programm für den leeren Ordner)
- [ ] Gegeben eine gestartete Instanz, wenn als Ziel `zertifikate/ca.key`, `zertifikate/neu.pem`, `zertifikate/../zertifikate/ca.key`, ein Verweis außerhalb des Ordners auf `zertifikate/ca.key`, ein vorhandenes Verzeichnis oder eine Datei in einem fehlenden Ordner genannt wird, dann endet der Befehl jeweils mit Exit-Code 2, `ca.key` und `ca.pem` sind byte-gleich, und im Zertifikatsordner und im Zielordner liegt keine neue Datei. (Unit: Ausgabeziel prüfen je Variante; Integrationstest am Interactor für `zertifikate/ca.key` und den Verweis)
- [ ] Gegeben `kanbanE --stammzertifikat` ohne Wert bzw. `--stammzertifikat a.pem --stammzertifikat b.pem`, wenn das Programm läuft, dann endet es mit Exit-Code 2 und einer Zeile auf stderr, es entsteht keine Datei, und es startet kein Server; keine Zeile auf stdout oder stderr enthält `BEGIN` oder eine Zeile aus `ca.key` (Positivkontrolle: die gesuchte Zeile steht in `ca.key`). (Unit: Sonderlauf erkennen; Prüfung der Ausgaben im Akzeptanztest des ersten Kriteriums und des leeren Ordners)

### Ohne Serverlauf

- [ ] Gegeben eine Konfigurationsdatei, die nur `adresse` enthält (ohne `datenbank` und `port`), neben einer Kopie des Zertifikatsordners einer gestarteten Instanz, wenn `kanbanE --konfiguration <datei> --stammzertifikat <tmp>/kanbanE-ca.pem` läuft, dann endet der Befehl mit Exit-Code 0 (heute: Exit-Code 2, weil `datenbank` fehlt), die Datei ist byte-gleich der kopierten `ca.pem`, und es gibt keine Zeile `migration.eingespielt`. (Akzeptanztest gegen das echte Programm — die Verzweigung vor dem Lesen der vollen Konfiguration ist nur am Programm sichtbar)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Zertifikate/` (Topic `Zertifikate`, keine Unterordner) — Stammzertifikat aus PEM-Text, Lesen nur von `ca.pem`, Ausgabeziel, Schreiben der Zieldatei, Interactor.
- Start: `Source/KanbanE.BL/Start/` für das Erkennen des Sonderlaufs (pur), `Source/KanbanE.Web/Program.cs` als dünner Adapter.
- Tests: `Source/KanbanE.BL.Tests/Zertifikate/` und `Source/KanbanE.BL.Tests/Start/` (Unit), `Source/KanbanE.BL.IntegrationTests/Zertifikate/` (Ablage, Schreiben, Interactor), `Source/KanbanE.AcceptanceTests/Testfaelle/Zertifikate/` (echtes Programm).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0322–B0328) und ADR-0033; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Programmstart** (`Program.cs`): vor `Startkonfiguration.Lies(args)` den Sonderlauf erkennen (B0327).
   - 1.1 kein `--stammzertifikat` → Serverlauf wie bisher
   - 1.2 `--stammzertifikat <datei>` → Interactor, Erfolgszeile auf stdout, Exit-Code 0
   - 1.3 Schalter ohne Wert oder doppelt → `StartVerweigertException` (Code 2)
2. **Stammzertifikat ausgeben** (Interactor, B0326)
   - 2.1 `Konfigurationsdatei.Ermittle(args)` → `Zertifikatsablage.NebenDerKonfiguration(pfad)`
   - 2.2 `LiesStammzertifikat()` liest nur `ca.pem` (B0323); fehlt sie → Code 2 mit Ordner und Handgriff
   - 2.3 Stammzertifikat bilden: parsen, `ExportCertificatePem()`, Fingerabdruck, Ablauf (B0322)
   - 2.4 Ausgabeziel prüfen (B0324): voller Pfad, vorhandenen Verweis auflösen, nicht im Zertifikatsordner, kein Verzeichnis, Zielordner vorhanden
   - 2.5 schreiben über Zwischendatei und Umbenennen, 0644 (B0325)
3. **Fehler** laufen über das bestehende `catch` und `Startausgang` (Exit 2 bzw. 1, ADR-0011).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` (Verzweigung vor dem Serverlauf), `IZertifikatsablage` (neue Lesemethode).

- `Stammzertifikat` (DTO, immutable, mit purer Fabrik) — PEM nur des Zertifikats, Fingerabdruck, Ablauf; die eine Operation, die I0018 wiederverwendet.
  - `static Stammzertifikat Bilde(string pemText)`
- `IZertifikatsablage.LiesStammzertifikat()` (Ressource) — Text von `ca.pem`, sonst `ZertifikateNichtVerfuegbarException`.
- `Ausgabeziel` (DTO mit Prüfung) — voller Zielpfad, abgelehnt mit Grund (Code 2).
- Schreiben der Zieldatei (Ressource, Name nach Wahl des entwicklers).
- Interactor „Stammzertifikat ausgeben“ (Integration) — Argumente rein, ausgegebenes Stammzertifikat (Pfad, Fingerabdruck, Ablauf) raus.
- Sonderlauf (pure Operation in `Start`) — Argumente → Serverlauf, Stammzertifikat mit Ziel oder Fehler; I0010 ergänzt `--superadmin-passwort`.

### Änderungen an bestehenden Klassen

- `IZertifikatsablage`, `Zertifikatsablage` und ihre Testdoppel: `LiesStammzertifikat()`.
- `Program.cs`: Verzweigung vor `Startkonfiguration.Lies`, Erfolgszeile.

### Bauhinweise für den entwickler

- **Test zuerst** je Bubble: Stammzertifikat aus PEM-Text (Unit: PEM aus dem Aussteller, PEM mit angehängtem Schlüssel, Text ohne Zertifikat, abgelaufene CA), Ausgabeziel je Variante des vierten Kriteriums, dann Integration (Ablage mit `ca.key` 000, Schreiben, Interactor) und zuletzt der Akzeptanztest.
- **Uhr über den Parameter**: der Befehl braucht keine Uhr. Den Bestand in Unit- und Integrationstests mit dem Aussteller und `jetzt` = 2026-12-01 12:00 (bzw. 2016-12-01 12:00 für die abgelaufene CA) erzeugen, damit der Ablauf der Erfolgszeile fest ist; im Akzeptanztest den Ablauf gegen das `NotAfter` der gelesenen `ca.pem` prüfen, nie gegen die Wanduhr.
- Rechte 000 auf `ca.key` schützen nicht, wenn der Test als root läuft — Positivkontrolle im Test (direktes Lesen wirft), sonst ist die Probe wertlos.
- Mutanten, die rot werden müssen: `ca.pem` byteweise kopieren statt parsen (Schlüsselblock geht mit), Zielprüfung entfernt, Verweis nicht aufgelöst, Sonderlauf nach `Startkonfiguration.Lies` statt davor, Zwischendatei nicht entfernt.
- Prüfpunkt für den code-reviewer (ADR-0033): im Pfad des Befehls wird nur `ca.pem` geöffnet.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: Bilden des Stammzertifikats, Zielprüfung und Erkennen des Sonderlaufs sind pure Logik (Unit); Ablage, Schreiben und Interactor laufen gegen einen echten temporären Ordner (Integration, Treiber in-process); gegen das echte Programm laufen nur der Erfolgsfall mit HTTPS-Client, der leere Ordner (Exit 2) und die Minimal-Konfiguration. Kein Browser-E2E — keine Oberfläche.

**Kandidaten für Unit Tests:** `Stammzertifikat.Bilde`, Ausgabeziel (Pfadvergleich), Sonderlauf erkennen.
**Integration:** `Zertifikatsablage.LiesStammzertifikat`, Schreiben der Zieldatei, Interactor.
**Akzeptanz:** Testfälle in `Testfaelle/Zertifikate` neben `NurHttpsTests`.

## Abhängigkeiten

- Abhängig von: R00002 Nur HTTPS mit eigener Zertifizierungsstelle (I0003 — Code auf `main`); ADR-0004, ADR-0005, ADR-0008, ADR-0011, ADR-0033; Architektur A00019.
- Blockiert: I0018 Stammzertifikat von der Anmeldeseite laden (`Braucht` I0005, I0014) — nutzt dieselbe Operation.

## Offene Fragen

- Keine. Konfigurationsumfang, Verhalten ohne CA, Herkunft der Bytes, Ziel und Exit-Codes entschied ADR-0033; die Schreibweise des Fingerabdrucks (wie `openssl`) ist hier festgelegt.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Seit R00002 spricht kanbanE nur HTTPS mit eigener Zertifizierungsstelle, aber der Betreiber kommt an das Stammzertifikat nur, indem er im Zertifikatsordner neben `ca.key` eine Datei kopiert — ein Griff daneben gibt den Schlüssel weiter, und ohne Stammzertifikat scheitert jeder Agent an der TLS-Prüfung. Wenn ein Befehl nur `ca.pem` liest, als Zertifikat neu ausgibt und nie in den Zertifikatsordner schreibt, dann bekommt der Betreiber eine Datei, die nachweislich nur das Zertifikat enthält, und kann sie ohne Risiko verteilen. Mit dieser Datei als CA vertraut jeder Client der Instanz — auch nach der Erneuerung des Serverzertifikats (R00024), weil die Zertifizierungsstelle gleich bleibt. Der Hebel liegt in einem Sonderlauf vor dem Serverlauf, weil der Betreiber das Zertifikat auch dann braucht, wenn Datenbank oder Port noch nicht stimmen, und weil die Anmeldeseite (I0018) dieselbe Operation nur noch anbinden muss.

## Missing-Docs

- `X509Certificate2.CreateFromPem` bei einer PEM-Datei mit Zertifikats- und Schlüsselblock: welchen Block .NET 10 für das Zertifikat nimmt, wenn mehrere Zertifikatsblöcke vorkommen — im Projekt noch nicht erprobt; der Test mit angehängtem Schlüssel legt das Verhalten fest.

## Notizen

**Verworfene Alternativen** (aus ADR-0033, dort mit Begründung):
- Volle Konfiguration prüfen — der Befehl scheiterte an Datenbank oder Port, obwohl er nur eine öffentliche Datei ausgibt.
- Ohne CA ausstellen und ausgeben — zweiter Ausstellpfad neben dem Start, zwei Prozesse könnten einander die CA überschreiben.
- `ca.pem` byteweise kopieren — ein versehentlich angehängter Schlüssel ginge unbemerkt hinaus.

**Außerhalb dieses Slices:** Ausgabe auf die Standardausgabe (`-`) und DER-Format (ADR-0033: erst, wenn ein Client PEM nicht liest); Download über die Anmeldeseite (I0018); Kombination mit `--superadmin-passwort` (I0010 ergänzt den Fehler „zwei Sonderläufe“).

**Umfang:** I0005: 7 Bubbles — 5 Standardmuster (2h), 2 unklar (2–4h): 14–18h, ungemessen (0 von 7 Werten belegt, Richtwerte).
