---
id: A00037
name: Abweisungsprotokoll
code: KanbanE.Web/Protokoll
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Protokoll/Anfragekontext.cs
  - Source/KanbanE.Web/Protokoll/Abweisung.cs
verwandt:
  - A00022
  - A00036
domaene: []
---

# Abweisungsprotokoll

## Verantwortung

Die Middleware ganz außen setzt je Anfrage die Kennung `anfrage` in den Protokollkontext und schreibt nach der Antwort bei Status ≥ 400 mit gemerktem Grund genau eine Zeile `anfrage.abgewiesen` (`status`, `grund`, `methode`, `pfad`).

## Schnittstellen

- eingehend: jede HTTP-Anfrage, vor `Fehlerprotokoll`
- eingehend: `Abweisung.Merke(kontext, grund)` von allen abweisenden Stellen (Anmeldepflicht, Herkunftsprüfung, Einrichtungssperre, später Flut I0008)
- ausgehend: Zeile über [A00036](A00036-protokollzeile.md)

## Abhaengigkeiten

- [A00036 Protokollzeile](A00036-protokollzeile.md)
- [A00022 Einrichtungssperre und Sitzung im Host](A00022-einrichtungssperre-und-sitzung-im-host.md) — die Abweiser

## Entscheidungen

- [ADR-0017: Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Soll `anfrage` auch in der Antwort (Kopf `X-Anfrage`) stehen, damit ein Mensch eine Fehlermeldung einer Zeile zuordnen kann? Empfehlung: ja, aber nicht in I0006 (eigene Anforderung, kein Muss).

## Notizen / Quellen

Pfad und Methode sind Teil der Zeile, die Abfragezeichenkette nicht (kann Marken tragen). Der Rumpf wird von dieser Middleware nie angefasst. Durchsetzung: Abtasttest über alle Abweiser mit Positivkontrolle; Test „401 mit Rumpf Marke-XY und Kopf Key → Konsole und Datei ohne beides, Zeile da“; Mutant: eine Zeile, die den Kopf protokolliert, macht ihn rot.
