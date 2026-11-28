---
id: A00011
name: Testfälle in Fachsprache
code: KanbanE.AcceptanceTests/Testfaelle
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testfaelle/
verwandt: []
domaene: []
---

# Testfälle in Fachsprache

## Verantwortung

Die Testfälle beschreiben je Kriterium einer Interaction den Ablauf in der Fachsprache des Projekts.

## Schnittstellen

- eingehend: ein Kriterium der WBS (Gegeben/Wenn/Dann) als Testfall
- ausgehend: Aufrufe der Testsprache [A00012](A00012-testsprache.md); der Testfall nennt keinen Treiber und keine Technik

## Abhaengigkeiten

- [A00012 Testsprache](A00012-testsprache.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Ein Testfall je Kriterium, nicht je Weg: derselbe Testfall läuft gegen beide Treiber, wo Oberfläche und API denselben Ablauf bieten (Leitplanke 10). Namen in der Sprache des Auftrags („Gerüst: Programm starten"), nicht in der Sprache des Codes.
