---
id: R00002
status: Neu
datum: 2026-11-28
---

# R00002: Nur HTTPS mit eigener Zertifizierungsstelle

## Beschreibung

Beim ersten Start erzeugt kanbanE eine eigene Zertifizierungsstelle und daraus ein Serverzertifikat für den Hostnamen und die IP-Adressen des Rechners, legt beide im Zertifikatsordner neben der Konfiguration ab und antwortet ab dann nur noch über HTTPS. Ein Client, der allein dem Stammzertifikat `ca.pem` vertraut, erreicht die Instanz geprüft über Hostname und jede ihrer Adressen; ein Klartext-Aufruf bekommt keine Antwort mit Inhalt. Spätere Starts verwenden die abgelegten Zertifikate wieder und stellen das Serverzertifikat mit derselben Zertifizierungsstelle neu aus, wenn sich die Adressen des Rechners geändert haben.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 15 (nur HTTPS, eigene Zertifizierungsstelle, Serverzertifikat für Hostname und IP-Adressen, keine fremden Zertifikate).

## User Stories

Als Betreiber, der kanbanE auf einem Server im LAN von Hand startet und das Stammzertifikat an Rechner und Agenten weitergibt,
möchte ich, dass kanbanE beim ersten Start seine eigene Zertifizierungsstelle erzeugt und nur über HTTPS antwortet,
damit jeder Client, der diesem einen Stammzertifikat vertraut, die Instanz unter Hostname und jeder ihrer IP-Adressen geprüft erreicht und nichts im Klartext über das Netz geht.

### US-1

**Erster Start, Aufruf über Hostname und beide Adressen**

- **Gegeben** ein Rechner mit Hostname `nuc5`, Loopback `127.0.0.1` und LAN-Adresse `192.168.178.65`, eine Konfiguration mit Adresse `::`, Port 51234 und einem leeren Zertifikatsordner
- **Wenn** ich kanbanE starte und ein Client, der nur der Datei `zertifikate/ca.pem` vertraut, `GET /api/instanz` über `https://nuc5:51234`, `https://127.0.0.1:51234` und `https://192.168.178.65:51234` ruft
- **Dann** besteht die TLS-Prüfung jedes Mal, jede Antwort ist 200, und die genannte Adresse beginnt mit `https://`

### US-2

**Klartext bekommt nichts**

- **Gegeben** kanbanE läuft wie in US-1
- **Wenn** ich `GET http://127.0.0.1:51234/api/instanz` rufe
- **Dann** erhalte ich keine Antwort — keinen Statuscode, keine Umleitung, keinen Inhalt —, und die Verbindung ist geschlossen

### US-3

**Der Schlüssel der Zertifizierungsstelle bleibt auf dem Server**

- **Gegeben** kanbanE ist wie in US-1 gestartet
- **Wenn** ich den Zertifikatsordner, die Konsolenausgabe des Starts und die Antworten der Instanz ansehe
- **Dann** kann nur der Benutzer, unter dem kanbanE läuft, `ca.key` lesen, und weder die Konsole noch eine Antwort der Instanz enthält etwas aus `ca.key`

### US-4

**Zweiter Start verwendet dieselben Zertifikate**

- **Gegeben** der Zertifikatsordner aus US-1, nachdem ich kanbanE beendet habe
- **Wenn** ich kanbanE mit derselben Konfiguration erneut starte
- **Dann** sind die Dateien im Zertifikatsordner unverändert, und derselbe Client mit derselben `ca.pem` besteht die TLS-Prüfung wie in US-1

### US-5

**Zertifikate lassen sich nicht anlegen**

- **Gegeben** ein Zertifikatsordner, in den kanbanE nicht schreiben darf
- **Wenn** ich kanbanE starte
- **Dann** endet es mit Exit-Code 2 und einer Zeile auf stderr, die den Zertifikatsordner und den Grund nennt, und es nimmt auf Port 51234 keine Verbindung an

## Funktionale Anforderungen

- Fehlt im Zertifikatsordner die Zertifizierungsstelle, erzeugt kanbanE beim Start eine neue samt Serverzertifikat, bevor es den Port öffnet.
- Das Serverzertifikat nennt den Hostnamen, `127.0.0.1`, `::1`, die konfigurierte Adresse (falls sie eine bestimmte IP ist) und jede Unicast-Adresse aufwärts gerichteter Schnittstellen; Link-Local- und Multicast-Adressen nicht.
- Bei jedem Start vergleicht kanbanE diese Liste mit dem abgelegten Serverzertifikat und stellt bei Abweichung mit derselben Zertifizierungsstelle ein neues aus; sonst bleibt alles unverändert.
- kanbanE öffnet genau einen Port und spricht dort nur TLS; es gibt keinen Klartext-Endpunkt und keine Umleitung.
- `GET /api/instanz` nennt die Adresse mit `https://`.
- Können die Zertifikate nicht angelegt oder geladen werden, endet der Start ohne geöffneten Port mit Exit-Code 2 und einer Zeile mit Grund (ADR-0004, ADR-0008).

## Nicht-funktionale Anforderungen

- Sicherheit: der private Schlüssel der Zertifizierungsstelle (`ca.key`) ist nur für den Benutzer lesbar, unter dem kanbanE läuft, erscheint nie in Konsole, Protokoll oder einer Antwort und verlässt den Server nie über die API.
- Sicherheit: kein Testtreiber schaltet die Zertifikatsprüfung ab (`ignoreHTTPSErrors`, `DangerousAcceptAnyServerCertificateValidator`, `IgnoreCertificateErrors` kommen im Repository nicht vor).
- Betrieb: kein Eingriff in den Vertrauensspeicher des Rechners, keine zusätzliche Abhängigkeit (Hausmittel von .NET, ADR-0005).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. H ist der Hostname des Testrechners, A1 = `127.0.0.1`, A2 seine erste aufwärts gerichtete LAN-Adresse, P ein freier Port; die Beispielwerte stammen vom Rechner der Probe aus ADR-0008.

### Vertrauen

- [ ] Gegeben der erste Start mit leerem Zertifikatsordner auf einem Rechner mit Hostname H (`nuc5`) und den Adressen A1 und A2 (`192.168.178.65`), Adresse `::` und Port P, wenn ein Client, der nur `ca.pem` aus diesem Ordner vertraut, `GET /api/instanz` über `https://H:P`, `https://A1:P` und `https://A2:P` ruft, dann besteht die TLS-Prüfung — Kette und Name — jedes Mal, und die Antwort ist 200 mit einer Adresse, die mit `https://` beginnt. (Akzeptanztest über den API-Treiber, echtes Programm)
- [ ] Gegeben dieselbe Instanz, wenn derselbe Client ohne `ca.pem` ruft oder mit `ca.pem` über einen Namen, der nicht im Zertifikat steht (`https://localhost:P`, löst auf A1 auf), dann scheitert die TLS-Prüfung beide Male, und der Client erhält keine Antwort. (Akzeptanztest über den API-Treiber — Gegenprobe, ohne sie ist das erste Kriterium nicht belegt)
- [ ] Gegeben dieselbe Instanz, wenn ein Browser die Startseite über `https://H:P/` öffnet, dann erscheint sie wie in R00001, und der Browser meldet keinen Zertifikatsfehler. (Browser-E2E: der Treiber vertraut über den Schlüssel-Pin nach ADR-0008, nie über abgeschaltete Prüfung)

### Kein Klartext

- [ ] Gegeben die Instanz läuft auf Port P, wenn ein Client `GET http://A1:P/api/instanz` im Klartext sendet, dann empfängt er 0 Bytes und die Verbindung wird geschlossen — kein Statuscode, keine Umleitung; und unter den lauschenden Ports des kanbanE-Prozesses steht genau einer, P. (Akzeptanztest: rohe TCP-Verbindung im API-Treiber, Ports über `ss -ltnp` bzw. `/proc/<pid>/net`; Positivkontrolle: P wird gefunden)

### Zertifikate

- [ ] Gegeben Hostname `nuc5`, Adresse `::` und die Schnittstellen lo (`127.0.0.1`, `::1`), eth0 (`192.168.178.65`, `fe80::1`), docker0 (`172.17.0.1`, aufwärts) und wlan0 (`10.0.0.5`, abwärts), wenn das Serverzertifikat ausgestellt wird, dann nennt es genau DNS `nuc5` und die IP-Adressen `127.0.0.1`, `::1`, `192.168.178.65`, `172.17.0.1` — nicht `fe80::1`, nicht `10.0.0.5`, nicht `::`. (Unit: SAN-Liste aus gestellten Adressen)
- [ ] Gegeben die Uhr steht auf 2026-11-28, wenn die Zertifikate erzeugt werden, dann ist das Stammzertifikat eine Zertifizierungsstelle (`CA=true`, Zertifikate und Sperrlisten signieren) mit RSA 3072, gültig bis 2036-11-28, und das Serverzertifikat ist von ihr ausgestellt, für Server-Authentifizierung, gültig bis 2027-11-28 (2026 + 10 = 2036, 2026 + 1 = 2027). (Unit: Ausstellung mit gestellter Uhr)
- [ ] Gegeben der erste Start ist erfolgt, wenn der Zertifikatsordner, die Konsolen- und Protokollausgabe des Starts und die Antworten auf `GET /api/instanz`, `GET /`, `GET /api/gibt-es-nicht` und `GET /zertifikate/ca.key` angesehen werden, dann trägt der Ordner die Rechte `0700`, `ca.key` und `server.key` `0600`, `ca.pem` und `server.pem` `0644`; keine Ausgabe und keine Antwort enthält `PRIVATE KEY` oder eine Zeile aus `ca.key`, und `GET /zertifikate/ca.key` ist 404. (Rechte: Integrationstest der Ablage; Ausgabe und Antworten: Akzeptanztest, echtes Programm, mit Positivkontrolle, dass die gesuchte Zeile in `ca.key` steht)
- [ ] Gegeben der Zertifikatsordner aus dem ersten Start, wenn kanbanE mit derselben Konfiguration und unveränderten Adressen erneut startet, dann sind alle vier Dateien byte-gleich, und der Client mit derselben `ca.pem` besteht die TLS-Prüfung wie im ersten Kriterium. (Integrationstest „Zertifikate sicherstellen“; ein Akzeptanzlauf mit zwei Starts)
- [ ] Gegeben ein Serverzertifikat für A1 und A2, wenn kanbanE startet und der Rechner zusätzlich die Adresse A3 (`192.168.178.70`) trägt, dann sind `ca.pem` und `ca.key` byte-gleich, `server.pem` nennt A3, und ein Client mit der bisherigen `ca.pem` besteht die TLS-Prüfung über `https://A3:P`. (Integrationstest mit gestellten Schnittstellenadressen)

### Fehlerfall

- [ ] Gegeben ein leerer Zertifikatsordner mit Rechten `0500` (nicht beschreibbar) bzw. ein Ordner mit `ca.pem`, aber ohne `ca.key`, wenn kanbanE startet, dann endet es mit Exit-Code 2, auf stderr steht eine Zeile mit dem Zertifikatsordner und dem Grund, Port P nimmt keine Verbindung an, und im Ordner liegt danach keine neue Datei. (Akzeptanztest, echtes Programm; beide Varianten)

## Betroffene Verzeichnisstruktur

Solution-Schnitt nach der Hausvorlage (Betreiber 2026-11-28; ADR-0001 nennt noch die alten Projektnamen). Innerhalb von `KanbanE.BL` wird nach fachlichen Topics geordnet, nicht nach technischer Schicht; HTTPS gehört zum Topic `Zertifikate`, die Adresse der Instanz zum Topic `Instanz`. Feinheiten der Ordnung legt die Umbaukarte fest, die vor dieser Karte gebaut wird:

- Start und Endpunkt: `Source/KanbanE.Web/` (`Program.cs`, Themenordner `Zertifikate/` nur für die Kestrel-Anbindung mit HTTPS).
- Topic `Zertifikate`: `Source/KanbanE.BL/Zertifikate/` — SAN-Liste, Ausstellbedarf, Ausstellung, Schnittstellenadressen, Zertifikatsablage und „Zertifikate sicherstellen“ liegen alle in diesem einen Topic-Ordner, keine Unterordner nach Operation oder Integration (die IOSP-Rolle steht an der Klasse, nicht am Ordner).
- Topic `Instanz`: `Source/KanbanE.BL/Instanz/` — die Instanzauskunft nennt `https://`.
- Tests: `Source/KanbanE.BL.Tests/Zertifikate/` (Unit), `Source/KanbanE.BL.IntegrationTests/Zertifikate/` (Ablage, Sicherstellen), `Source/KanbanE.AcceptanceTests/` (Testfälle „Nur HTTPS“, Testsprache, API- und Browser-Treiber, Testumgebung).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0016–B0026); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Programmstart** (`Program.cs`, Integration, B0023)
   - 1.1 Konfiguration lesen und prüfen (I0001, ADR-0004)
   - 1.2 Zertifikate sicherstellen (B0022)
     - 1.2.1 Schnittstellenadressen lesen (B0016) → SAN-Liste bilden (B0017)
     - 1.2.2 Zertifikatsbestand lesen (B0021) → Ausstellbedarf bestimmen (B0020)
     - 1.2.3 je Bedarf: Zertifizierungsstelle ausstellen (B0018), Serverzertifikat ausstellen (B0019), schreiben über Zwischendatei und Umbenennen (B0021)
     - 1.2.4 Fehler → eine Zeile auf stderr, Exit-Code 2, kein Port
   - 1.3 Migrationen einspielen (I0001)
   - 1.4 genau ein Endpunkt `https` auf `adresse:port` mit dem geladenen Serverzertifikat; Startzeile mit `https://`-Adresse
2. **`GET /api/instanz`**: unverändert dünner Adapter; die Instanzauskunft nennt das Schema `https`.
3. **Akzeptanztest** (B0024–B0026)
   - 3.1 Testumgebung: Konfiguration mit Adresse `::` und frischem Zertifikatsordner im temporären Ordner, H/A1/A2 vom Testrechner
   - 3.2 Warten auf Startbereitschaft über HTTPS; im ersten Handschlag den SPKI-Fingerabdruck des Serverzertifikats lesen
   - 3.3 API-Treiber mit Kettenprüfung gegen `ca.pem` und Namensvergleich; Klartext-Probe als rohe TCP-Verbindung
   - 3.4 Browser-Treiber: Chromium mit `--ignore-certificate-errors-spki-list=<Fingerabdruck>`

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` in `KanbanE.Web` (Startreihenfolge Konfiguration → Zertifikate → Migrationen → Port, A00003); Kestrel-Endpunkt; Testumgebung und Treiber des Akzeptanztest-Projekts (A00013, A00014).

- `Schnittstellenadressen` (benannte Collection) — Adressen des Rechners mit Angabe, ob ihre Schnittstelle aufwärts gerichtet ist.
- `SanListe` (DTO, immutable) — DNS-Namen und IP-Adressen des Serverzertifikats, vergleichbar unabhängig von der Reihenfolge.
  - `static SanListe Bilde(string hostname, string adresse, Schnittstellenadressen adressen)`
- `Zertifikatsbestand` (DTO, immutable) — was im Ordner liegt: CA-Zertifikat, CA-Schlüssel, Serverzertifikat, Serverschlüssel als PEM, je fehlend möglich.
- `Ausstellbedarf` (DTO, immutable) — keiner, nur Server, CA und Server oder Fehler mit Grund.
  - `static Ausstellbedarf Bestimme(Zertifikatsbestand bestand, SanListe aktuell)`
- `Zertifikatsaussteller` (Operation) — stellt Zertifizierungsstelle und Serverzertifikat mit Hausmitteln aus.
  - `Zertifizierungsstelle StelleZertifizierungsstelleAus(DateTimeOffset jetzt)`, `Serverzertifikat StelleServerzertifikatAus(Zertifizierungsstelle ca, SanListe san, DateTimeOffset jetzt)`
- `Zertifikatsablage` (Operation, Ressourcenzugriff, wirft) — liest und schreibt die vier PEM-Dateien mit Rechten, atomar.
  - `Zertifikatsbestand Lies()`, `void Schreibe(Zertifikatsbestand bestand)`
- `ZertifikateSicherstellen` (Integration) — orchestriert Lesen, Bedarf, Ausstellen, Schreiben; liefert das Serverzertifikat für Kestrel oder einen Startfehler.

### Änderungen an bestehenden Klassen

- `Program.cs` in `KanbanE.Web` (I0001): Zertifikate vor den Migrationen sicherstellen; Endpunkt nur mit HTTPS.
- Instanzauskunft (I0001, B0006): Schema `https`.
- Testumgebung, API-Treiber, Browser-Treiber (I0001): alle Aufrufe über HTTPS; die Testfälle aus R00001 laufen unverändert in der Testsprache weiter.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: SAN-Liste, Ausstellbedarf und Ausstellung sind pure Logik; der TLS-Handschlag selbst ist nur am echten Programm beobachtbar, deshalb laufen Vertrauen, Klartext und Fehlerfall gegen den gestarteten Prozess.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- SAN-Liste aus gestellten Schnittstellenadressen (Auswahlregel).
- Ausstellbedarf aus Bestand und aktueller SAN-Liste.
- Ausstellung mit gestellter Uhr: Erweiterungen, Laufzeiten, Kette gegen die CA.

**Integration:** Zertifikatsablage gegen einen echten temporären Ordner (Rechte, Rücklesen, Abbruch mitten im Schreiben); „Zertifikate sicherstellen“ mit erstem, zweitem Lauf und zusätzlicher Adresse.
**E2E:** Testfälle „Nur HTTPS“ über den API-Treiber (Vertrauen über H/A1/A2, Gegenprobe, Klartext, `ca.key` nicht in Ausgabe und Antworten, zweiter Start, Fehlerfall); die Startseite über den Browser-Treiber.

## Abhängigkeiten

- Abhängig von: R00001 Gerüst: Programm starten (I0001, rot — Code wird parallel gebaut, liegt noch nicht auf `main`); die Vorrang-Karte zum Umbau der Solution nach der Hausvorlage (Projekte und Topics in `KanbanE.BL`, direkt nach #1); ADR-0004, ADR-0005, ADR-0008; Architektur A00003, A00013, A00014.
- Blockiert: I0004 Serverzertifikat erneuern, I0005 Stammzertifikat per Befehl ausgeben (beide `Braucht` I0003).

## Offene Fragen

- Keine offenen. Entschieden mit Empfehlung (planer, Karte #3, WBS „Stammzertifikat ohne Schlüssel“): liegt `ca.pem` ohne `ca.key`, verweigert kanbanE den Start, statt still eine neue Zertifizierungsstelle zu erzeugen.

## Manuelle Vorbereitungstätigkeiten

- Keine. Der Testrechner braucht eine aufwärts gerichtete LAN-Adresse für A2; fehlt sie, nennt der Akzeptanztest das, statt grün zu werden.

## Manuelle Nachbereitungstätigkeiten

- Keine. Das Vertrauen eines echten Browsers in die Zertifizierungsstelle prüft der Betreiber einmalig von Hand, sobald das Stammzertifikat ausgegeben werden kann (I0005, I0018).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die bewusste Lücke aus I0001: das Gerüst antwortet im Klartext, und jede weitere Karte würde Keys und Passwörter über HTTP schicken und ihre Treiber darauf bauen. Wenn kanbanE beim ersten Start selbst eine Zertifizierungsstelle erzeugt und nur noch TLS spricht, dann braucht der Betreiber genau eine Datei, um jedem Rechner und Agenten Vertrauen zu geben, und kein Aufruf kann versehentlich unverschlüsselt bleiben, weil es den Klartext-Endpunkt nicht gibt. Weil das Serverzertifikat Hostname und alle Unicast-Adressen trägt und bei Adresswechsel mit derselben Zertifizierungsstelle neu ausgestellt wird, bricht TLS nicht still nach einem Netzwechsel, und das einmal verteilte Vertrauen bleibt gültig (Grundlage für I0004). Der Hebel liegt hier und nicht später, weil die Treiber des Akzeptanztest-Projekts jetzt erst den einen Testfall „Gerüst: Programm starten“ tragen; jeder weitere Slice über HTTP vergrößert den Umbau.

## Missing-Docs

- Kestrel unter .NET 10 ohne Vorgabe-Endpunkt: welche Quellen (`ASPNETCORE_URLS`, `urls` in `appsettings`) trotz `Listen` einen Klartext-Endpunkt öffnen können — im Projekt noch nicht erprobt.
- `File.SetUnixFileMode` bzw. `UnixCreateMode` beim Anlegen: ob die Rechte vor dem ersten geschriebenen Byte gelten.

## Notizen

**Verworfene Alternativen** (Optionen aus ADR-0005 und ADR-0008, dort mit Achsen bewertet):
- SAN-Liste nur aus Hostname und konfigurierter Adresse: verworfen, weil mit Adresse `127.0.0.1` die LAN-Adresse fehlte und `https://A2` durch das Kriterium fiele.
- Adressvergleich beim Start erst mit I0004: verworfen, weil er derselbe Ausstellvorgang ist und ohne ihn TLS nach einem Netzwechsel still bricht.
- Browser-Vertrauen über eine eigene NSS-Datenbank: verworfen, weil `certutil` fehlt und der Pin den Testzweck ohne Systemeingriff erfüllt.

**Außerhalb dieses Slices:** Erneuerung bei Restlaufzeit unter 30 Tagen (I0004), Ausgabe des Stammzertifikats per Befehl (I0005), Download auf der Anmeldeseite (I0018), Protokollzeile mit Restlaufzeit (I0004/I0006).

**Umfang:** I0003: 11 Bubbles — 7 Standardmuster (2h), 4 unklar (2–4h): 22–30h, ungemessen (0 von 11 Werten belegt, Richtwerte).
