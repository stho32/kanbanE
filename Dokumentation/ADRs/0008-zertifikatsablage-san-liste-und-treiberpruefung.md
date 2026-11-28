# ADR-0008: Zertifikatsablage, SAN-Liste und TLS-Prüfung der Treiber (ergänzt ADR-0005)

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanke 15; WBS I0003, I0004, I0005, I0018)
**Erprobt durch**: Probe 2026-11-28, `gemeinsam/scratchpad/arch-3/probe` (Factory-Ablage): CA und Serverzertifikat mit `System.Security.Cryptography.X509Certificates` erzeugt, mit Kestrel `UseHttps` ausgeliefert, mit `HttpClient` und headless Chromium geprüft (Ergebnisse unter „Belege aus der Probe“)

## Kontext

[ADR-0005](0005-https-mit-eigener-ca.md) entscheidet die Richtung: eigene Zertifizierungsstelle mit Hausmitteln, Kestrel nur HTTPS, Stammzertifikat als PEM, kein PFX — und nennt Ablage, Dateirechte, Laufzeiten (CA 10 Jahre, Server 1 Jahr, Erneuerung unter 30 Tagen) und Erneuerung bereits. Diese Entscheidung bleibt unverändert.

Drei Punkte ließ sie offen, und an jedem würden zwei Entwickler verschieden bauen:

1. **Was in die SAN-Liste kommt.** Das Akzeptanzkriterium von I0003 verlangt Vertrauen über den Hostnamen `H` und die beiden Adressen `A1`/`A2`; die Testumgebung ([A00014](../Architektur/A00014-testumgebung.md)) spricht `127.0.0.1` an, und ein Rechner trägt regelmäßig mehr Adressen als sein LAN (Docker-Brücken, wechselnde IPv6-Adressen der Datenschutz-Erweiterung). „alle lokalen IPv4/IPv6“ aus ADR-0005 ist dafür zu grob: Link-Local-Adressen tragen einen Zonen-Index, der in einem SAN nicht ausdrückbar ist, und Adressen wechseln ohne Neustart.
2. **Wie der API-Treiber prüft.** Ein `ServerCertificateCustomValidationCallback` **ersetzt** die Standardprüfung; wer dort nur die Kette gegen die CA baut, verliert den Namensvergleich still. Der Test „TLS-Prüfung besteht“ wäre dann für einen falschen Namen grün — ein lügender Test am Kern des Kriteriums.
3. **Wie Playwright/Chromium headless unter Linux der CA vertraut.** Chromium liest auf Linux keinen frei wählbaren CA-Ordner; Systemvertrauen zu installieren ist ausgeschlossen (Auftrag), `ignoreHTTPSErrors` ist es auch (Auftrag). Ohne Festlegung bleibt nur eines von beidem.

## Optionen

### Frage 1 — SAN-Liste

**Option A: Hostname + Loopback + alle Unicast-Adressen aufwärts gerichteter Schnittstellen, ohne Link-Local; bei jedem Start neu ermittelt und mit der gespeicherten Datei verglichen.**
- Vorteile: Kriterium `H`, `A1`, `A2` und die Testumgebung (Loopback) sind aus demselben Lauf bedient; keine Handpflege.
- Nachteile: SAN-Liste ändert sich mit dem Rechner (Docker-Brücken, IPv6) — braucht den Vergleich beim Start, sonst geht das Zertifikat still kaputt.

**Option B: nur Hostname und die konfigurierte `adresse`.**
- Vorteile: klein und stabil, keine Überraschung beim Vergleich.
- Nachteile: mit der Vorgabe `127.0.0.1` (ADR-0004) fehlt die LAN-Adresse — `https://A1` fällt durch das Kriterium; ein Client, der über eine andere lokale Adresse kommt, scheitert.

**Option C: buchstäblich alle Adressen inklusive Link-Local (`fe80::`).**
- Vorteile: keine Auswahlregel.
- Nachteile: Link-Local trägt einen Zonen-Index, der in ein IP-SAN nicht hineinpasst; die Liste wird bei jedem Neustart unbrauchbar lang und unvergleichbar.

### Frage 2 — TLS-Prüfung des API-Treibers

**Option A: eigener Rückruf, der beides tut — Kette gegen `ca.pem` mit `X509ChainTrustMode.CustomRootTrust` *und* ausdrückliche Ablehnung von `SslPolicyErrors.RemoteCertificateNameMismatch`.**
- Vorteil: prüft, was ein fremder Client auch prüft (Kette und Name); die CA-Datei ist genau das, was der Betreiber weitergeben würde.
- Nachteil: rund 10 Zeilen Prüfcode im Testprojekt, die man falsch schreiben kann — abgesichert durch die Gegenprobe „falscher Name scheitert“.

**Option B: nur Kette gegen die CA prüfen (Namensvergleich weggelassen).**
- Vorteil: kürzer.
- Nachteil: Kriterium wird hohl — ein Zertifikat für einen anderen Namen bestünde den Test.

**Option C: `ignoreHTTPSErrors` / Prüfung abschalten.**
- Vorteil: nichts zu schreiben.
- Nachteil: vom Auftrag ausgeschlossen; prüft nichts.

### Frage 3 — Vertrauen des Browser-Treibers

**Option A: Chromium mit `--ignore-certificate-errors-spki-list=<base64(sha256(SPKI des Serverzertifikats))>` starten; den Wert holt die Testumgebung aus dem ersten TLS-Handschlag, mit dem sie ohnehin auf Startbereitschaft wartet.**
- Vorteile: funktioniert headless ohne Systemeingriff, ohne zusätzliche Werkzeuge; die Prüfung bleibt an, es wird auf genau diesen öffentlichen Schlüssel festgelegt (probiert, siehe Belege).
- Nachteile: gepinnt ist der Blatt-Schlüssel, nicht die CA — dasselbe Schlüsselmaterial in einem anderen Zertifikat würde ebenfalls angenommen; nach einer Erneuerung muss der Pin je Lauf neu gelesen werden (die Testumgebung tut das ohnehin je Lauf).

**Option B: je Lauf eine eigene NSS-Datenbank (`~/.pki/nssdb` unter eigenem `HOME`) mit `certutil` füllen.**
- Vorteile: echtes CA-Vertrauen, kein Pin auf den Blatt-Schlüssel.
- Nachteile: braucht `libnss3-tools` (auf diesem Rechner nicht vorhanden, `which certutil` leer) und ein künstliches `HOME` je Browserstart; mehr bewegliche Teile ohne Gewinn für den Testzweck.

**Option C: CA in den System-Vertrauensspeicher legen.**
- Vorteil: alles funktioniert ohne Zutun.
- Nachteil: vom Auftrag ausgeschlossen, verändert den Rechner des Betreibers.

## Entscheidung

ADR-0005 gilt unverändert; diese ADR ergänzt sie um vier Festlegungen.

**Frage 1 → Option A.** SAN-Liste beim Ausstellen: DNS `Environment.MachineName` (und die konfigurierte `adresse`, falls sie ein Name ist), IP `127.0.0.1`, `::1`, die konfigurierte `adresse`, falls sie eine IP ist, und alle Unicast-Adressen aufwärts gerichteter Schnittstellen. Ausgeschlossen: Link-Local (`fe80::/10`, `169.254.0.0/16`), Multicast, alles ohne gültige Adresse. Bei jedem Start wird die Liste neu ermittelt; weicht sie von der im gespeicherten Serverzertifikat ab, wird mit **derselben** CA neu ausgestellt — sonst bricht TLS nach einem Netzwechsel, ohne dass jemand etwas geändert hätte. Die Ablaufprüfung (Restlaufzeit unter 30 Tagen) baut I0004, der Adressvergleich gehört schon zu I0003 (er ist derselbe Ausstellvorgang und drei Zeilen).

**Frage 2 → Option A.** Der API-Treiber prüft beides und macht beides sichtbar: Kette gegen die PEM-Datei der CA, Namensvergleich nicht abgeschaltet. Der Test wird so gebaut, dass die Gegenprobe „Zertifikat für einen anderen Namen scheitert“ mitläuft — sonst ist der Namensvergleich nicht belegt.

**Frage 3 → Option A**, mit der Schwäche ausdrücklich in Kauf genommen (Blatt-Pin statt CA-Vertrauen). Die Abnahme von I0003 läuft über den API-Treiber (ADR-0005); der Browser-Treiber braucht die Festlegung nur, damit niemand `ignoreHTTPSErrors` einschaltet.

**Ablage (Präzisierung zu ADR-0005).** Ordner `zertifikate/` neben der Konfigurationsdatei, verlagerbar; Rechte `0700`. Vier Dateien, alle PEM, kein PFX (die Alternative „`server.pfx` bzw. `server.pem`+`server.key`“ aus ADR-0005 wird damit entschieden): `ca.pem` (0644), `ca.key` (0600), `server.pem` (0644), `server.key` (0600). Geladen wird mit `X509Certificate2.CreateFromPem(certText, keyText)`. Geschrieben wird in eine Zwischendatei und umbenannt, damit ein Abbruch keine halbe CA hinterlässt — eine CA ohne Schlüssel wäre für alle Clients eine Sackgasse. Fehlt der Ordner, ist er nicht beschreibbar oder schlägt das Ausstellen fehl, endet der Start wie bei einer ungültigen Konfiguration: eine Zeile mit dem Schlüssel und dem Grund auf stderr, Exit-Code 2, kein Port geöffnet ([ADR-0004](0004-konfiguration.md)). Der Start ordnet sich damit als Konfiguration prüfen → Zertifikate sicherstellen → Migrationen → Port öffnen.

**`http://`.** Kein HTTP-Endpunkt, kein Umleiten, keine Antwort mit Inhalt. Kestrel hat genau einen Endpunkt mit `https`. Ein Klartext-Aufruf auf diesen Port erhält null Bytes und eine geschlossene Verbindung; ein Aufruf auf einen Port ohne Listener eine abgelehnte Verbindung. Beides erfüllt das Kriterium wörtlich; die Karte prüft es wörtlich, nicht die Bauart.

## Konsequenzen

**Positiv:**
- I0003, I0004 und I0005 bauen auf denselben Dateien und derselben Ausstellfunktion auf; es gibt genau einen Ort, an dem Zertifikate entstehen.
- Ein Netz- oder Adresswechsel kann TLS nicht mehr still brechen.
- Die Treiberprüfung ist beweisbar streng: ohne die CA-Datei scheitert der Aufruf, mit falschem Namen ebenfalls.

**Negativ / Inkauf zu nehmen:**
- Der Browser-Treiber vertraut einem Schlüssel, nicht der CA (Blatt-Pin); für einen Testtreiber genügt das, aber es ist kein Beweis für CA-Vertrauen im Browser — dieser Beweis bleibt dem Betreiber (einmalig, von Hand, Anleitung in I0005/I0018).
- Link-Local-Adressen sind nicht abgedeckt: ein Client, der die Instanz über eine `fe80::`-Adresse anspricht, scheitert an der Namensprüfung. Bewusst, weil ein SAN sie nicht ausdrücken kann.
- Die SAN-Liste wächst mit den Schnittstellen des Rechners (Docker-Brücken erscheinen mit); sie ist damit nicht minimal.

**Folgeentscheidungen / Aufgaben:**
- [ ] I0004: Ablaufprüfung (Restlaufzeit unter 30 Tagen) und Adresswechsel im selben Ausstellvorgang; Logzeile mit Restlaufzeit und SAN-Anzahl.
- [ ] I0005/I0018: `GET /api/zertifikat` liefert die Bytes von `ca.pem` unverändert (`application/x-pem-file`, `attachment; filename="kanbanE-ca.pem"`), `--stammzertifikat <datei>` schreibt dieselben Bytes.
- [ ] Prüfpunkt für den code-reviewer: kein `IgnoreCertificateErrors`, kein `DangerousAcceptAnyServerCertificateValidator`, kein `ignoreHTTPSErrors` im Testprojekt.

## Quellen / Bezuege

- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](0005-https-mit-eigener-ca.md) (Richtung), [ADR-0004: Konfiguration](0004-konfiguration.md) (Ablageort, Exit-Code 2)
- Vision Leitplanke 15; WBS `Dokumentation/Planung/kanbane.md` I0003, I0004, I0005, I0018
- [A00003 Host und API](../Architektur/A00003-host-und-api.md), [A00013 Treiber](../Architektur/A00013-treiber.md), [A00014 Testumgebung](../Architektur/A00014-testumgebung.md)
- **Belege aus der Probe** (2026-11-28, Linux, .NET 10.0.100, `arch-3/probe`):

  | Prüfung | Ergebnis |
  |---|---|
  | CA (RSA 3072, `BasicConstraints CA=true`, `KeyCertSign`/`CrlSign`) + Blatt (RSA 2048, SAN `nuc5` + IP-Adressen inkl. `127.0.0.1`, `::1` und LAN-IP; EKU `serverAuth`), PEM-Dateien mit `0600` für Schlüssel | erzeugt, geladen, Kestrel `UseHttps` bedient |
  | `HttpClient` mit `CustomRootTrust` gegen `https://nuc5`, `https://127.0.0.1`, `https://192.168.178.65`, `https://[::1]` | 4× HTTP 200 |
  | derselbe Client **ohne** CA-Datei | `HttpRequestException` (SSL-Verbindung scheitert) |
  | derselbe Client **mit** CA-Datei gegen `https://localhost` (Name nicht im SAN, zeigt auf `127.0.0.1`) | scheitert — Namensvergleich greift |
  | Klartext-HTTP auf den HTTPS-Port | 0 Bytes, Verbindung geschlossen |
  | Klartext-HTTP auf einen Port ohne Listener | Verbindung abgelehnt |
  | Chromium headless ohne Zusatz | `ERR_CERT_AUTHORITY_INVALID` |
  | Chromium headless mit `--ignore-certificate-errors-spki-list=<SPKI der CA>` | scheitert weiter (der Schalter gilt dem Blatt) |
  | Chromium headless mit `--ignore-certificate-errors-spki-list=<SPKI des Blattes>` | `PROBE-OK` über Hostname **und** über LAN-IP |
