---
id: A00019
name: Zertifikate
code: KanbanE.BL/Zertifikate
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Zertifikate/
verwandt: []
domaene: []
---

# Zertifikate

## Verantwortung

Das Topic Zertifikate stellt beim Start die eigene Zertifizierungsstelle samt Serverzertifikat für den Hostnamen sowie die Adressen des Rechners sicher.

## Schnittstellen

- eingehend: `ZertifikateSicherstellen.SicherstellenAsync(konfiguration)` aus `Program.cs`, nach der Konfiguration und vor den Migrationen
- eingehend: die konfigurierte Adresse aus [A00017 Konfiguration](A00017-konfiguration.md) und die Unicast-Adressen der aufwärts gerichteten Schnittstellen
- ausgehend: Zertifikatsordner `zertifikate/` über eine API-Klasse — `ca.pem` und `server.pem` `0644`, `ca.key` und `server.key` `0600`, Ordner `0700`, Schreiben über Zwischendatei und Umbenennen
- ausgehend (I0004): Protokollzeilen `zertifikate.bereit` (mit `server_ablauf`, `restlaufzeit_tage`, `ca_ablauf`), `zertifikate.erneuert` (mit `grund`) und `zertifikate.ca-laeuft-ab` (Warnung unter 90 Tagen)
- eingehend (I0005, ADR-0033): `Stammzertifikat.Lies(ablage)` — liest nur `ca.pem` über `IZertifikatsablage.LiesStammzertifikat()`, parst es und liefert PEM, SHA-256-Fingerabdruck und Ablauf; Aufrufer: der Sonderlauf `--stammzertifikat <datei>` in `Program.cs`, `GET /api/zertifikat` (I0018, ADR-0037)
- eingehend (I0018, ADR-0037): `GET /api/zertifikat` — anonym, in jedem Einrichtungsschritt frei, 200 mit dem PEM aus `Stammzertifikat.Lies` (`application/x-pem-file`, `attachment; filename="kanbanE-ca.pem"`, `no-store`), 404 `zertifikat.nicht-verfuegbar` ohne Pfad; Protokoll `zertifikat.heruntergeladen` (Debug, mit Fingerabdruck) und `zertifikat.nicht-verfuegbar` (Warnung); Adapter `KanbanE.Web/Zertifikate/Stammzertifikatendpunkt.cs`
- ausgehend (I0005): die Zieldatei des Befehls (Zwischendatei, Umbenennen, `0644`), nie im Zertifikatsordner
- ausgehend: das geladene Serverzertifikat an den Kestrel-Endpunkt in [A00003 Host und API](A00003-host-und-api.md)

## Abhaengigkeiten

- [A00017 Konfiguration](A00017-konfiguration.md) (geplant)
- [A00023 Start](A00023-start.md) (geplant) — Exit-Code 2 bei Zertifikatsfehlern
- Extern: Dateisystem (Zertifikatsordner), Netzwerkschnittstellen des Rechners

## Entscheidungen

- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](../ADRs/0005-https-mit-eigener-ca.md) — Akzeptiert, 2026-11-28
- [ADR-0008: Zertifikatsablage, SAN-Liste und TLS-Prüfung der Treiber](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md) — Akzeptiert, 2026-11-28 (ergänzt ADR-0005)
- [ADR-0032: Serverzertifikat erneuern — Frist unter 30 Tagen, Paar- und Signaturprüfung, abgelaufene CA verweigert den Start, Schlüssel vor Zertifikat](../ADRs/0032-serverzertifikat-erneuern-frist-30-tage-paar-und-signaturpruefung-abgelaufene-ca-verweigert-den-start-schluessel-vor-zertifikat.md) — Akzeptiert, 2026-12-01 (ergänzt ADR-0005, ADR-0008)
- [ADR-0033: Stammzertifikat per Befehl ausgeben — nur `ca.pem` gelesen, keine Konfigurationsprüfung, keine Ausstellung, Ziel außerhalb des Zertifikatsordners](../ADRs/0033-stammzertifikat-per-befehl-ausgeben-nur-ca-pem-ohne-konfigurationspruefung-keine-ausstellung-ziel-ausserhalb-des-zertifikatsordners.md) — Akzeptiert, 2026-12-01 (ergänzt ADR-0005, ADR-0008)
- [ADR-0037: Stammzertifikat herunterladen — anonymer `GET /api/zertifikat`, in jedem Einrichtungsschritt frei, `no-store`, Link auf der Anmeldeseite](../ADRs/0037-stammzertifikat-herunterladen-anonymer-get-api-zertifikat-ueber-dieselbe-operation-in-jedem-einrichtungsschritt-frei-no-store-und-link-auf-der-anmeldeseite.md) — Akzeptiert, 2026-12-01 (ergänzt ADR-0033)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md) — Akzeptiert, 2026-11-28

## Erneuerung (I0004, ADR-0032)

`Ausstellbedarf.Bestimme(bestand, aktuell, jetzt)` ist die eine Regel (pur): CA-Paar `ca.pem`↔`ca.key` und CA-Gültigkeit vor allem anderen (Verstoß: `Unmoeglich`, Exit 2, nie eine stille neue CA); danach Server-Paar, Signatur durch die CA, SAN, Gültigkeit und Restlaufzeit unter 30 Tagen (Verstoß: `NurServer`, gleiche CA, neues Schlüsselpaar, `NotAfter` höchstens das der CA). `ErsetzeServer` benennt `server.key` vor `server.pem` um; ein Abbruch dazwischen heilt der nächste Start. Erkannt wird nur beim Start.

## Stammzertifikat ausgeben (I0005, ADR-0033)

`kanbanE --stammzertifikat <datei>` ist ein Sonderlauf ohne Datenbank, Port und Serverstart: er liest nur den Pfad der Konfigurationsdatei, dann `zertifikate/ca.pem` (nie `ca.key`), parst es, schreibt das PEM über eine Zwischendatei nach `<datei>` (`0644`, überschreibt, nie in den Zertifikatsordner) und meldet Pfad, Fingerabdruck und Ablauf. Ohne `ca.pem`, bei Nicht-Zertifikat oder unbeschreibbarem Ziel: Exit 2, nichts wird ausgestellt. I0018 nutzt dieselbe Operation: `GET /api/zertifikat` liefert dieselben Bytes über HTTPS (ADR-0037); der Adapter liegt im Host, die Operation im Topic.

## Offene Fragen

- Keine; R00002 entscheidet den Slice. Erneuern im laufenden Prozess ohne Neustart ist bewusst nicht Teil von I0004 (ADR-0032, Konsequenzen).

## Notizen / Quellen

Geplant mit R00002 (I0003): SAN-Liste, Ausstellbedarf, Ausstellung, Zertifikatsablage und „Zertifikate sicherstellen" liegen in diesem einen Topic-Ordner und **nicht** in Unterordnern nach Operation oder Integration — die IOSP-Rolle steht an der Klasse, nicht am Ordner. Im Host liegt nur die Kestrel-Anbindung mit dem geladenen Serverzertifikat (`KanbanE.Web/Zertifikate/`, host-spezifischer Adapter, C05). Tests: `KanbanE.BL.Tests/Zertifikate/` (SAN-Liste, Ausstellbedarf, Ausstellung mit gestellter Uhr) und `KanbanE.BL.IntegrationTests/Zertifikate/` (Ablage, erster und zweiter Lauf, zusätzliche Adresse). Schlüssel erscheinen nie in Ausgabe, Protokoll oder Antwort.
