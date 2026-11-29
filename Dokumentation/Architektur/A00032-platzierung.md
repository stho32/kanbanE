---
id: A00032
name: Platzierung
code: KanbanE.BL/Boards/Platzierung
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Platzierung/
verwandt:
  - A00024
  - A00028
  - A00031
domaene: []
---

# Platzierung

## Verantwortung

Die Komponente vergibt und schreibt den Platz einer Aufgabe in einer Spalte; die Tabelle `Platz` und die Folge der Positionen schreibt kein anderer Baustein.

## Schnittstellen

- eingehend: `PlatzRepository.LiesAnlageortAsync(tx, board, spalte?)` (liefert den Anlageort samt Kreis und Spaltennamen oder nichts) und `PlatziereObenAsync(tx, ort, aufgabeId)` aus `Aufgaben` (I0094); später `Platzieren(…, An(n))`, `Neuordnen(tx, board, spalte)` und das Entfernen eines Platzes aus den Bewegen-Slices (I0062, I0129)
- ausgehend: `dbo.Platz` und `SEQUENCE dbo.PlatzOben` über [A00005 Datenzugriff](A00005-datenzugriff.md)

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00024 Boards](A00024-boards.md) (Topic und Tabelle `Platz`)

## Entscheidungen

- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0094. Ob die Boardsicht im 20er-Test unter 300 ms bleibt, zeigt der Durchsetzungstest; sonst `READ_COMMITTED_SNAPSHOT` (ADR-0002).

## Notizen / Quellen

„Oben“ ist `NEXT VALUE FOR dbo.PlatzOben` (`START 0 INCREMENT BY -1024 CACHE 50`): sperrfrei, nie doppelt, verklemmungsfrei. **Invariante:** Werte der Folge sind ≤ 0 und fallen; jede Neuordnung einer Spalte vergibt nur Werte > 0 aufsteigend; ein Einfügen an Platz n nimmt die Mitte der Nachbarn und ordnet neu, wenn keine Mitte frei ist. Die Reihenfolge der Folge ist die Vergabe-, nicht die Commit-Reihenfolge. `Position` verlässt die Schicht nie ([ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), Punkt 5). Verworfen: `MIN−1024` unter Bereichssperre (Verklemmungen), Zähler je Spalte (heiße Zeile), Textpositionen (widerspricht ADR-0015).

Erster Test (Einheit, Testrepository mit fallender Folge): drei `Platzieren(…, Oben)` in dieselbe Spalte → Reihenfolge der Karten ist umgekehrt zur Vergabe; Integrationstest: 20 parallele Vergaben → 20 verschiedene Positionen, jede später begonnene vor jeder früher abgeschlossenen.

Betrieb: kein Start; Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile.
