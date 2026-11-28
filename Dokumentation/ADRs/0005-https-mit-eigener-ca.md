# ADR-0005: HTTPS mit eigener Zertifizierungsstelle (Richtung)

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanke 15; WBS I0003, I0004, I0005, I0018)
**Erprobt durch**: — (Bau kommt mit I0003; das Gerüst I0001 darf bis dahin über HTTP laufen, Betreiber 2026-11-28)

## Kontext

kanbanE spricht nur HTTPS und erzeugt beim ersten Start eine eigene Zertifizierungsstelle samt Serverzertifikat für Hostname und IP-Adressen; das Stammzertifikat lässt sich herunterladen bzw. per Befehl ausgeben; ein Rechner vertraut ihm einmal, Agenten nennen es als CA-Datei; fremde Zertifikate (PFX) sind nicht vorgesehen (Leitplanke 15). Das Gerüst läuft zunächst ohne TLS (Betreiber-Entscheidung zu I0001); I0003 schaltet um, danach laufen alle Treiber über HTTPS.

## Optionen

### Option A: Eigene CA mit `System.Security.Cryptography.X509Certificates`, Kestrel `UseHttps`
CA-Schlüssel und -Zertifikat beim ersten Start erzeugen, Serverzertifikat daraus ausstellen, mit `CertificateRequest`/`X509Certificate2.CreateSelfSigned`/`Create`, PEM-Ausgabe der CA, Kestrel bindet nur HTTPS.

- Vorteile: keine Abhängigkeit, die ganze Kette im Programm; Namen und IP-Adressen kommen aus der Laufzeit; Erneuerung ist ein eigener, testbarer Schritt; Zertifikat ist nach Erneuerung mit demselben Stammvertrauen gültig (I0004).
- Nachteile: Kryptografie-Code im Haus (Schlüsselablage, Rechte, Gültigkeit, SAN-Liste); Fehler sind teuer (falsche SANs, abgelaufen).

### Option B: Zertifikat von einer öffentlichen Stelle (Let's Encrypt/ACME)
- Vorteile: allgemein vertraut, keine Verteilung.
- Nachteile: braucht Internet, DNS und einen öffentlichen Namen; kanbanE läuft im LAN auf IP-Adressen — nicht möglich.

### Option C: Fremdes PFX einspielen
- Vorteile: flexibel, Betreiber kann eigenes Zertifikat nutzen.
- Nachteile: von Leitplanke 15 ausdrücklich ausgeschlossen; Verteilung und Erneuerung läge beim Betreiber.

### Option D: Entwicklungszertifikat (`dotnet dev-certs`)
- Vorteile: ein Befehl, in der Entwicklung üblich.
- Nachteile: gilt je Rechner und Benutzer, nicht für andere Rechner und Agenten; nicht herunterladbar; keine SANs für LAN-Adressen.

## Entscheidung

**Gewählt: Option A** als Richtung; der Bau ist I0003, die Erneuerung I0004, die Ausgabe I0005.

Die Leitplanke lässt keine Wahl: nur HTTPS, eigene CA, kein PFX. Die Umsetzung mit Hausmitteln hält Abhängigkeiten und Verteilung klein und erlaubt, Hostname und IP-Adressen beim Start zu lesen statt sie zu erraten.

Bewusst in Kauf genommen: eigener Kryptografie-Code (ein Fehler dort sperrt alle aus); der private CA-Schlüssel liegt auf dem Server und gehört in die Sicherung — er darf nicht verloren gehen, sonst müssen alle Rechner neu vertrauen.

## Konsequenzen

**Positiv:**
- Ein Programm, das ohne Vorbereitung auf einem neuen Rechner startet und seine eigene Vertrauenskette mitbringt.
- Das Stammzertifikat ist eine Datei, die Agenten und Browser als CA hinterlegen können.

**Negativ / Inkauf zu nehmen:**
- Bis I0003 läuft das Gerüst über HTTP; die Akzeptanztreiber bekommen ihre TLS-Prüfung in I0003 (das ist die eine bewusste Lücke, Betreiber 2026-11-28).
- Erneuerung und Ablauf müssen überwacht werden (Logzeile beim Ausstellen, Restlaufzeit).

**Festlegungen, die dazugehören:**
- Ablage: `zertifikate/` unter dem Ordner der Konfigurationsdatei (per Konfiguration verlagerbar): `ca.pem` (öffentlich), `ca.key` (nur Eigentümer lesbar, Dateirechte 600), `server.pfx` bzw. `server.pem`+`server.key`.
- Erzeugung beim ersten Start, wenn für den gewählten Ordner keine CA liegt: RSA 3072, CA 10 Jahre, `BasicConstraints CA=true`, `KeyUsage KeyCertSign|CrlSign`, Serverzertifikat 1 Jahr mit SANs (Hostname, alle lokalen IPv4/IPv6), `ExtendedKeyUsage serverAuth`; Erneuerung beim Start, wenn weniger als 30 Tage bleiben (WBS-Beschluss 2026-11-28).
- Kestrel: nur ein HTTPS-Endpunkt auf `adresse:port`; kein HTTP-Listener (I0003: ein `http://`-Aufruf bekommt keine Antwort mit Inhalt). HSTS ist nicht nötig (LAN), schadet aber nicht.
- Ausgabe: `GET /api/instanz` nennt die Adresse mit `https://`; `GET /api/zertifikat` bzw. `kanbanE --stammzertifikat <datei>` liefert die CA als PEM ohne privaten Schlüssel (I0005, I0018).
- Die Akzeptanztreiber vertrauen der CA: API-Treiber prüft die Kette gegen die PEM-Datei (kein Abschalten der Prüfung), Browser-Treiber vertraut ihr über den Browserstart; der TLS-Fall selbst wird über den API-Treiber abgenommen (I0003).

## Quellen / Bezuege

- Vision Leitplanke 15; WBS `Dokumentation/Planung/kanbane.md`, I0003–I0005, I0018, Offene Fragen „Gerüst vor HTTPS" und „Laufzeit und Erneuerungsfrist" (beide entschieden 2026-11-28)
- Kenntnisstand .NET 10: `System.Security.Cryptography.X509Certificates` (`CertificateRequest`), Kestrel `Listen`/`UseHttps`
- Verwandt: [ADR-0004](0004-konfiguration.md), [ADR-0001](0001-solution-schnitt-und-test-framework.md) (Treiber)
