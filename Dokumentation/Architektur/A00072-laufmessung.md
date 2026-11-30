---
id: A00072
name: Laufmessung
code: Werkzeuge/Testlauf/messen.py
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Werkzeuge/Testlauf/
verwandt:
  - A00067
  - A00069
domaene: []
blackbox: "Ein Python-Werkzeug und ein Begleitskript, die aus TRX und Lastdatei Wanduhr, Gleichzeitigkeit und Rechnerlast eines Testlaufs auswerten."
---

# Laufmessung

## Verantwortung

Die Laufmessung belegt je Testlauf Wanduhr, Summe der Testdauern, größte Gleichzeitigkeit und Rechnerlast.

## Schnittstellen

- eingehend: `python3 Werkzeuge/Testlauf/messen.py --trx <ordner> [--last <datei>] [--vorher <ordner>] [--grad <n>]`; Begleitskript `lastprobe.sh <datei>` schreibt alle 5 s `loadavg` und die CPU-Auslastung (`/proc/stat`) und endet mit dem Lauf
- ausgehend: je Testprojekt Wanduhr, Σ, größte Gleichzeitigkeit (Überlappung der Testzeiten), Ergebnisse, nicht bestandene Tests, Reihenfolge der Klassen; Last: Maximum, 95. Perzentil, Stationärwert, CPU-Mittel; Vergleich mit dem Ausgangswert; bei Grad > 1 gibt es Ausgang 1 nur bei Gleichzeitigkeit 1 in einem parallelen Projekt mit mindestens zwei gelaufenen Klassen, sonst ist eine Unterschreitung des Grads ein Hinweis

## Abhaengigkeiten

- Extern: Python 3 (nur Standardbibliothek), TRX von `dotnet test --logger trx`

## Entscheidungen

- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidungen 6 und 7)

## Offene Fragen

- Keine; die Funktionen wandern später in `abgleichen` und `lernen` des Auswahlwerkzeugs ([A00067](A00067-testauswahl.md)).

## Notizen / Quellen

Eigenes Verzeichnis, damit #170 und #173 keine Datei gemeinsam anlegen. Positivkontrolle für die Selbsttests: die TRX der Proben von ADR-0027 (Gleichzeitigkeit 3, Wanduhr 162 s bzw. 273 s). Der Makespan der Klassen nach LPT wird mit derselben Funktion berechnet wie im Auswahlwerkzeug.
