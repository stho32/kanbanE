---
id: A00061
name: Auslieferungsprüfung
code: KanbanE.AcceptanceTests/Testfaelle/Auslieferung
ebene: Komponente
eltern: A00058
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testfaelle/Auslieferung/
  - Source/KanbanE.AcceptanceTests/Testumgebung/Programmpfad.cs
  - Source/KanbanE.AcceptanceTests/Testumgebung/Programmprozess.cs
verwandt:
  - A00010
  - A00014
domaene: []
blackbox: "Ein Testfall in Fachsprache und eine Auswahl bestehender Testfälle, die über KANBANE_PROGRAMM das veröffentlichte Programm statt der Bau-DLL starten."
---

# Auslieferungsprüfung

## Verantwortung

Die Auslieferungsprüfung beweist mit den Akzeptanztests, dass das veröffentlichte Programm ohne .NET startet und die Version seines Tags nennt.

## Schnittstellen

- eingehend: `KANBANE_PROGRAMM=<Pfad>` und `KANBANE_ERWARTETE_VERSION=<x.y.z>`; Kategorie `Auslieferung` (mit SQL Server, Linux-Job und lokal) und `AuslieferungStart` (ohne SQL Server, beide Jobs)
- ausgehend: das Programm als Kindprozess mit bereinigter Umgebung (kein `DOTNET_ROOT`, `PATH` ohne `dotnet`); `GET /api/instanz`, `GET /` und die Dateien aus `wwwroot/`; bei der Probe ohne Datenbank der Exit-Code 5
- ausgehend: der Aufruf von `veroeffentlichen.sh` (A00060), auch mit ungültigen Tags, die kein Paket erzeugen dürfen

## Abhaengigkeiten

- [A00010 Akzeptanztests](A00010-akzeptanztests.md) — Testsprache, Treiber, Testumgebung (A00014) werden wiederverwendet
- [A00060 Veröffentlichungsskript](A00060-veroeffentlichungsskript.md)
- Extern: SQL Server (Dienst-Container im Linux-Job, lokal `mssql-lokal`), Docker für den Start im Abbild `runtime-deps`

## Entscheidungen

- [ADR-0023: Release ausliefern](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md) — Akzeptiert, 2026-11-30 (Entscheidung 4)

## Offene Fragen

- Läuft unter Windows auch die volle Kategorie `Auslieferung`? Hängt an einer startbaren SQL-Instanz des Runners (ADR-0023, offene Frage 3).

## Notizen / Quellen

Lokal ohne GitHub fahrbar unter Linux: `Auslieferung/veroeffentlichen.sh linux-x64 v1.2.3 <ziel>`, dann `KANBANE_PROGRAMM=<ziel>/…/kanbanE KANBANE_ERWARTETE_VERSION=1.2.3 dotnet test Source/KanbanE.AcceptanceTests --filter "TestCategory=Auslieferung"`. Nur auf dem Runner prüfbar: Windows-Programm, Veröffentlichung, Berechtigungen. Unter Windows wird nie bis `/api/instanz` gestartet, solange der Runner keine SQL-Instanz hat — dort belegt der Exit-Code 5, dass Programm, Zertifikat und die native SqlClient-Bibliothek ohne .NET laden.
