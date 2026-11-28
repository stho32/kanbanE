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
- ausgehend: das geladene Serverzertifikat an den Kestrel-Endpunkt in [A00003 Host und API](A00003-host-und-api.md)

## Abhaengigkeiten

- [A00017 Konfiguration](A00017-konfiguration.md) (geplant)
- Extern: Dateisystem (Zertifikatsordner), Netzwerkschnittstellen des Rechners

## Entscheidungen

- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](../ADRs/0005-https-mit-eigener-ca.md) — Akzeptiert, 2026-11-28
- [ADR-0008: Zertifikatsablage, SAN-Liste und TLS-Prüfung der Treiber](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md) — Akzeptiert, 2026-11-28 (ergänzt ADR-0005)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine; R00002 entscheidet den Slice.

## Notizen / Quellen

Geplant mit R00002 (I0003): SAN-Liste, Ausstellbedarf, Ausstellung, Zertifikatsablage und „Zertifikate sicherstellen" liegen in diesem einen Topic-Ordner und **nicht** in Unterordnern nach Operation oder Integration — die IOSP-Rolle steht an der Klasse, nicht am Ordner. Im Host liegt nur die Kestrel-Anbindung mit dem geladenen Serverzertifikat (`KanbanE.Web/Zertifikate/`, host-spezifischer Adapter, C05). Tests: `KanbanE.BL.Tests/Zertifikate/` (SAN-Liste, Ausstellbedarf, Ausstellung mit gestellter Uhr) und `KanbanE.BL.IntegrationTests/Zertifikate/` (Ablage, erster und zweiter Lauf, zusätzliche Adresse). Schlüssel erscheinen nie in Ausgabe, Protokoll oder Antwort.
