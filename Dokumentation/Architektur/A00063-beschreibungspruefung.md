---
id: A00063
name: Beschreibungsprüfung
code: KanbanE.AcceptanceTests/Testfaelle/Api
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testfaelle/Api/
  - Source/KanbanE.AcceptanceTests/Testsprache/Api/
verwandt:
  - A00062
  - A00013
domaene: []
blackbox: "Ein Testfall in Fachsprache mit seiner Testsprache; die Treiber und die Testumgebung kommen unverändert aus A00013 und A00014."
---

# Beschreibungsprüfung

## Verantwortung

Die Beschreibungsprüfung beweist mit Akzeptanztests gegen das gestartete Programm, dass jeder registrierte Endpunkt in allen drei Sichten der API-Beschreibung steht.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.AcceptanceTests --filter TestCategory=Akzeptanz`
- ausgehend: `GET /api`, `GET /api/endpunkte`, `GET /api/openapi.json` ohne Cookie, in der Einrichtung „offen“ und danach; die Zeilen `api.endpunkt` und `api.beschreibung-gebaut` aus dem Konsolenprotokoll als Orakel
- ausgehend: `GET /api/endpunkte` (Kurzform), `?format=voll`, `?weg=<Pfad>` je Pfad der Prüfmenge M und die Fehlerfälle der Abfrage; Größen je Form, Feld-Positivliste der Kurzform, Abgleich der Einzelheiten mit dem Dokument (Prüfungen T1 bis T9 der ADR-0090, Mutanten dort)
- ausgehend: Beispielkörper je Weg mit Körper (Tabelle im Test) für die Pflichtfeld-Probe

## Abhaengigkeiten

- [A00062 API-Beschreibung](A00062-api-beschreibung.md)
- [A00010 Akzeptanztests](A00010-akzeptanztests.md)
- [A00013 Treiber](A00013-treiber.md) — Treiber der REST-API; Statuscodes und Adressen stehen nur dort

## Entscheidungen

- [ADR-0090: Endpunkte als Kurzform](../ADRs/0090-endpunkte-als-kurzform-ohne-freitext-einzelheiten-eines-wegs-mit-weg-die-bisherige-liste-mit-format-voll-eigene-grenzen-je-form.md) — Akzeptiert, 2026-12-13 (Wächter T1–T9)
- [ADR-0024: API-Beschreibung lesen](../ADRs/0024-api-beschreibung-lesen-openapi-aus-der-routentabelle-eigenes-metadatum-einmal-gebaut-und-seite-ohne-fremdcode.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine.

## Notizen / Quellen

Prüfmenge M = Zeilen `api.endpunkt` ohne den Fangweg `*`; Vergleich in beide Richtungen mit `endpunkte`, `openapi.json` und der Seite; Pflichtprüfung je Operation (Zusammenfassung, 2xx, 401 bei nicht anonymen Wegen, Körper-Schema und 413 bei Körper); byte-gleiche Antworten bei `Host: evil.example`; genau eine Zeile `api.beschreibung-gebaut` nach 200 Aufrufen; Seite ohne `<script` und ohne Fremdadresse. Mutanten stehen im ADR unter „Konsequenzen“. Wer später einen Weg mit Körper hinzufügt, ergänzt die Beispieltabelle, sonst bricht der Test.
