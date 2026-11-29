---
id: A00056
name: Platzvergabe
code: KanbanE.BL/Boards/Platzierung/Platzvergabe
ebene: Komponente
eltern: A00032
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Platzierung/
verwandt:
  - A00055
  - A00032
domaene: []
---

# Platzvergabe

## Verantwortung

Die reine Funktion bestimmt aus Index, den zwei Nachbarpositionen und der höchsten Position der Zielspalte, ob die Karte oben, in der Mitte, am Ende steht oder die Spalte neu geordnet werden muss.

## Schnittstellen

- eingehend: `Platzvergabe.Bestimme(index, links?, rechts?, hoechste?)` → `Oben | Mitte(position) | Ende(position) | Neuordnen` aus `Boards/Bewegen` ([A00055](A00055-karte-bewegen.md)); `Raster` = 2^20 für Ende und Neuordnung
- ausgehend: nichts (rein, ohne Datenbank, Uhr und Zufall); die Datenbank-Seite (Nachbarn per `OFFSET`, Neuordnung per `ROW_NUMBER()`, `NEXT VALUE FOR dbo.PlatzOben`) liegt in `PlatzRepository` ([A00032](A00032-platzierung.md))

## Abhaengigkeiten

- keine

## Entscheidungen

- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29 (Entscheidung 1)
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28 (Folge ≤ 0, Neuordnung > 0)

## Offene Fragen

- Keine.

## Notizen / Quellen

Regeln: Index ≤ 0 oder leere Spalte → Oben (Folgenwert, ≤ 0); Index ≥ Zahl der anderen Karten → Ende (`hoechste + Raster`); sonst Mitte `links + (rechts − links) / 2`, wenn `rechts − links ≥ 2`, sonst Neuordnen (Rang × Raster, nur Werte > 0) und danach neu bestimmen. **Invariante:** der nächste Wert von `PlatzOben` ist kleiner als jede Position; sie hält, weil jede Position aus der Folge stammt, positiv ist oder über einer bestehenden liegt, und bricht, wenn jemand die Folge zurücksetzt (Migrationen enthalten nie `ALTER SEQUENCE … RESTART`). Gerechnet: Raster 2^20 → 20 Halbierungen je Lücke (Folgenabstand 1024: 10); „immer Platz 2“ → 49 Neuordnungen in 1000 Zügen. Gemessen: Neuordnung 10 000 Karten 320–590 ms.

Erster Test (Einheit, ohne Datenbank): `Bestimme(1, 100, 200, 500)` → Mitte 150; `Bestimme(1, 100, 101, 500)` → Neuordnen; `Bestimme(5, 100, null, 100)` → Ende `100 + 2^20`; `Bestimme(0, …)` → Oben; negative Nachbarn `(−2048, −1024)` → Mitte −1536. Zähler am einzigen Ort: 100 Züge „immer Platz 2“ ≤ 6 Neuordnungen; Mutant „Raster 1024“ rot.

Betrieb: keine Konfiguration, kein Fehlerpfad (rein).
