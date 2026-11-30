---
id: A00073
name: Portvergabe
code: FreierPort
ebene: Komponente
eltern: A00014
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testumgebung/FreierPort.cs
verwandt:
  - A00070
domaene: []
---

# Portvergabe

## Verantwortung

Die Portvergabe gibt jedem Akzeptanztest einen Port, den kein anderer Test und keine ausgehende Verbindung im selben Moment braucht.

## Schnittstellen

- eingehend: `FreierPort.Ermittle()` aus `Geruest` und `NurHttps`; Freigabe, wenn die Testinstanz endet
- ausgehend: ein Port aus 20000–29999 (nie im Bereich der kurzlebigen Ports nach `/proc/sys/net/ipv4/ip_local_port_range`, nie 46767 oder 46780), zufällig gewählt, per bind geprüft, in einer prozessweiten Reservierung gehalten

## Abhaengigkeiten

- [A00014 Testumgebung](A00014-testumgebung.md) (geplant)
- [A00070 Testparallelität](A00070-testparallelitaet.md) (geplant)

## Entscheidungen

- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidung 4)

## Offene Fragen

- Keine; Exit-Code 4 aus der Testumgebung im vollen parallelen Lauf löst die Nachbesserung aus (Neustart mit neuem Port, höchstens drei).

## Notizen / Quellen

Heute: bind(0), freigeben, das Programm bindet Sekunden später — im Bereich der ausgehenden Quellports. `Testport` (hält den Port, für Tests mit belegtem Port) bleibt. Deterministische Probe: viele Vergaben aus mehreren Threads ohne Doppelte, alle außerhalb des kurzlebigen Bereichs; die Zwischenstufe (Vergabe ohne Freigabe) wird direkt aufgerufen.
