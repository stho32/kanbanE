---
id: A00016
name: Instanz
code: KanbanE.BL/Instanz
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Instanz/
verwandt: []
domaene: []
---

# Instanz

## Verantwortung

Das Topic Instanz liefert Auskunft über die laufende Instanz: Adresse samt Version, später den Gesundheitszustand aus Datenbank- und Ablageprüfung.

## Schnittstellen

- eingehend: `InstanzInteractor.Auskunft()` aus `GET /api/instanz` ([A00003](A00003-host-und-api.md))
- ausgehend: die Programmversion aus `Programmversion` (Assembly-Metadaten, keine Datei)
- ausgehend: Adresse und Schema aus [A00017 Konfiguration](A00017-konfiguration.md); der Zustand von Datenbank und Ablageordner kommt später über [A00005 Datenzugriff](A00005-datenzugriff.md)

## Abhaengigkeiten

- [A00017 Konfiguration](A00017-konfiguration.md) (geplant)
- Extern: Microsoft SQL Server und der Ablageordner nur, sobald I0009 den Zustand meldet

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](../ADRs/0005-https-mit-eigener-ca.md) — Akzeptiert, 2026-11-28 (die Auskunft nennt `https://`)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Erster Topic der Fachlogik und der einzige ohne Datenbank — damit der Walking Skeleton einen echten Weg durch alle Schichten hat (I0001, B0006). Topic-Root trägt den Einstieg (`InstanzInteractor`, eine Integration); `Instanzauskunft` und `Programmversion` liegen daneben, solange der Ordner klein ist. Unit-Tests in `KanbanE.BL.Tests/Instanz/` (D0001, D0002, D0004: Programmversion, Instanzauskunft, später Einstellungen).
