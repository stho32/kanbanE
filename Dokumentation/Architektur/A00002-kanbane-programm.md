---
id: A00002
name: kanbanE-Programm
code: KanbanE.Host
ebene: Container
eltern: A00001
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Host/
verwandt: []
domaene: []
---

# kanbanE-Programm

## Verantwortung

Ein .NET-10-Prozess liefert Oberfläche, REST-API, Ereignisstrom aus eingebetteten Dateien, während sein Bestand in einer SQL-Server-Datenbank liegt.

## Schnittstellen

- eingehend: HTTP(S) auf `adresse:port` aus der Konfiguration; `GET /` liefert `index.html`, `GET /api/…` die API, `GET /api/ereignisse` den Ereignisstrom
- eingehend: Kommandozeile (`--konfiguration`, `--port`, …) und Umgebungsvariablen `KANBANE_*`
- ausgehend: SQL Server über `Microsoft.Data.SqlClient`; Ablageordner und Log-Ordner im Dateisystem
- ausgehend: Konsole (Protokollzeilen, Adresse und Port beim Start)

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md) (geplant)
- [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md) (geplant)
- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md) (geplant)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — Akzeptiert, 2026-11-28
- [ADR-0004: Konfiguration aus Datei, Umgebungsvariablen und Argumenten](../ADRs/0004-konfiguration.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001; die Startreihenfolge ist entschieden (Konfiguration prüfen → Zertifikate sicherstellen → Migrationen → Port öffnen, [ADR-0008](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md)).

## Notizen / Quellen

Kein Dienst, kein Browser-Öffnen (Leitplanke 1/13). Ein zweiter Prozess auf derselben Datenbank ist nicht vorgesehen (Leitplanke 2); der Verteiler der Live-Ereignisse lebt deshalb im selben Prozess ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md)).
