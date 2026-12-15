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

- eingehend: `PlatzRepository.LiesAnlageortAsync(tx, board, spalte?)` (liefert den Anlageort samt Kreis und Spaltennamen oder nichts) und `PlatziereObenAsync(tx, ort, aufgabeId)` aus `Aufgaben` (I0094); `Verlegen(tx, board, aufgabe, spalte, index)` mit `Platzvergabe` ([A00056](A00056-platzvergabe.md)) und `Neuordnen(tx, board, spalte)` aus `Boards/Bewegen` ([A00055](A00055-karte-bewegen.md), I0062, ADR-0022); später das Auflegen und Entfernen eines Platzes (I0129; das Auflegen auf eine boardlose Aufgabe ruft danach `Aufgabenanlegeschritt.NummeriereWennNochKeineAsync` als letzten Schreibvorgang, [A00164](A00164-aufgabe-ohne-board-anlegen.md), ADR-0108)
- ausgehend: `dbo.Platz` und `SEQUENCE dbo.PlatzOben` über [A00005 Datenzugriff](A00005-datenzugriff.md)

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00024 Boards](A00024-boards.md) (Topic und Tabelle `Platz`)
- [A00056 Platzvergabe](A00056-platzvergabe.md) (Kind: die reine Entscheidung oben, Mitte, Ende, Neuordnen)

## Entscheidungen

- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28
- [ADR-0108: Aufgabe ohne Board — eigener Weg ohne Nummer, Nummer beim ersten Platz unter der Sperre der Aufgabenzeile, Zählerzeile bleibt, Sichtbarkeit und Maske gehören I0128](../ADRs/0108-aufgabe-ohne-board-eigener-weg-ohne-nummer-nummer-beim-ersten-platz-unter-der-sperre-der-aufgabenzeile-zaehlerzeile-bleibt-sichtbarkeit-und-maske-gehoeren-i0128.md) — Akzeptiert, 2026-12-15 (jeder Weg, der einer bestehenden Aufgabe einen Platz gibt, ruft den Nummernschritt; Abtasttest)

## Offene Fragen

- Keine für I0094. Erledigt mit Karte #184: `READ_COMMITTED_SNAPSHOT` gilt (ADR-0031); die Boardsicht wartet nicht auf offene Einfügungen.

## Notizen / Quellen

**Seit I0062 ([ADR-0022](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md)):** Zug und Neuordnung laufen unter der Sperre der Board-Zeile (`UPDLOCK`), Anlegen nimmt sie nicht, weil es nur Werte ≤ 0 vergibt. Die Invariante gilt erweitert: *der nächste Folgenwert ist kleiner als jede Position*; die Folge wird nie zurückgesetzt. Neuordnung: Rang × 2^20, nur Werte > 0; gemessen 10 000 Karten 320–590 ms.

„Oben“ ist `NEXT VALUE FOR dbo.PlatzOben` (`START 0 INCREMENT BY -1024 CACHE 50`): sperrfrei, nie doppelt, verklemmungsfrei. **Invariante:** Werte der Folge sind ≤ 0 und fallen; jede Neuordnung einer Spalte vergibt nur Werte > 0 aufsteigend; ein Einfügen an Platz n nimmt die Mitte der Nachbarn und ordnet neu, wenn keine Mitte frei ist. Die Reihenfolge der Folge ist die Vergabe-, nicht die Commit-Reihenfolge. `Position` verlässt die Schicht nie ([ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), Punkt 5). Verworfen: `MIN−1024` unter Bereichssperre (Verklemmungen), Zähler je Spalte (heiße Zeile), Textpositionen (widerspricht ADR-0015).

Erster Test (Einheit, Testrepository mit fallender Folge): drei `Platzieren(…, Oben)` in dieselbe Spalte → Reihenfolge der Karten ist umgekehrt zur Vergabe; Integrationstest: 20 parallele Vergaben → 20 verschiedene Positionen, jede später begonnene vor jeder früher abgeschlossenen.

Betrieb: kein Start; Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile.
