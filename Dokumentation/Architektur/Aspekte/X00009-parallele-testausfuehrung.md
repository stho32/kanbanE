---
id: X00009
name: Parallele Testausführung
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00007
  - A00009
  - A00010
  - A00014
  - A00070
  - A00071
  - A00073
herkunft: dialog
quellen:
  - Dokumentation/ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md
---

# Parallele Testausführung

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0027](../../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md).

## Systemantwort

- Integrations- und Akzeptanztests laufen klassenweise parallel (`ParallelScope.Fixtures`), die Vorgabe ist 2 Worker, der Aufruf überschreibt sie (Tag 3, Nacht 2); Einheitstests bleiben seriell.
- Jeder Test besitzt seine Betriebsmittel allein: Datenbank, Temp-Ordner mit Konfiguration, Zertifikaten und Log, Programmprozess, Port, Browser. Der Port kommt aus einem Bereich außerhalb der kurzlebigen Ports und ist im Prozess reserviert.
- Tests, die den ganzen Prozess verändern (Umgebungsvariable, `umask`, Konsole, `SelfLog`, Arbeitsordner), tragen `[NonParallelizable]` mit Grund; ihre Summe bleibt unter 5 % der Testzeit.
- Kein Testprojekt hat veränderlichen statischen Zustand.
- Wanduhr, Gleichzeitigkeit und Rechnerlast jedes vollen Laufs werden gemessen; ein Lauf mit Grad > 1, der nie mehr als einen Test gleichzeitig zeigt, ist rot.

## Abweichungen

Keine — geplant. Heute ungeschützt: `ProtokollaufbauTests` (Konsole, `SelfLog`), `Browserpfad` (Umgebungsvariable je Aufruf), `FreierPort` (Portbereich).

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): R7 ([A00071](../A00071-parallelitaetswaechter.md)) im Kern des Gates; `messen.py` ([A00072](../A00072-laufmessung.md)) belegt die Gleichzeitigkeit; Review-Punkt für den code-reviewer: neue Testdateien mit prozessweiten Aufrufen tragen Grund und `[NonParallelizable]`. Mutanten: ADR-0027, „Konsequenzen“.
