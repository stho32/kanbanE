---
id: A00013
name: Treiber
code: KanbanE.AcceptanceTests/Treiber
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Treiber/
verwandt: []
domaene: []
---

# Treiber

## Verantwortung

Die Treiber setzen je Testfall genau einen Weg um — REST-Aufrufe über HTTP oder Bedienschritte im Browser.

## Schnittstellen

- eingehend: Aufträge der Testsprache über die Schnittstelle `ITreiber`
- ausgehend: `ApiTreiber` — `HttpClient` gegen `adresse:port`, JSON-Formen, Statuscodes
- ausgehend: `BrowserTreiber` — `Microsoft.Playwright` (Chromium, headless), Selektoren, Klicks, Tastatur
- ausgehend: Adresse und Port von der [Testumgebung](A00014-testumgebung.md)

## Abhaengigkeiten

- [A00014 Testumgebung](A00014-testumgebung.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](../ADRs/0005-https-mit-eigener-ca.md) — Akzeptiert, 2026-11-28 (CA-Vertrauen der Treiber ab I0003)
- [ADR-0008: Zertifikatsablage, SAN-Liste und TLS-Prüfung der Treiber](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md) — Akzeptiert, 2026-11-28 (ergänzt ADR-0005)

## Offene Fragen

- Keine.

## Notizen / Quellen

Der einzige Ort im Projekt, der URLs, Selektoren und Statuscodes kennt (Leitplanke 10). `ITreiber` bleibt fachlich: `Starte`, `RufeInstanz`, `OeffneBoard`. Ab I0003 prüft der API-Treiber die TLS-Kette gegen die ausgegebene CA-Datei **und** den Namen (kein Abschalten der Prüfung, [ADR-0008](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md)); der Browser-Treiber startet Chromium mit dem festgelegten Blatt-Schlüssel (`--ignore-certificate-errors-spki-list`), nie mit `ignoreHTTPSErrors`. Playwright-Browser liegen außerhalb des Repositories (`PLAYWRIGHT_BROWSERS_PATH`).
