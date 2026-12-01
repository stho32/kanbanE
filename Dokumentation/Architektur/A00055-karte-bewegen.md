---
id: A00055
name: Karte bewegen
code: KanbanE.BL/Boards/Bewegen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Bewegen/
verwandt:
  - A00024
  - A00032
  - A00056
  - A00026
  - A00015
domaene: []
---

# Karte bewegen

## Verantwortung

Die Integration bewegt eine Karte eines Boards in einer Transaktion an eine Stelle einer Spalte desselben Boards, mit genau einem Historieneintrag je Spaltenwechsel.

## Schnittstellen

- eingehend: `KarteBewegen.AusfuehrenAsync(AngemeldeterBenutzer, Bewegungsanfrage{Board, Aufgabe, Spalte, Index?}, ct)` → `Bewegt(von, nach, bewegt) | OhneSichtbaresBoard | OhneBearbeitungsrecht | UngueltigerIndex | UnzulaessigeSpalte | AufgabeNichtGefunden` aus `POST /api/boards/{slug}/bewegen` ([A00003](A00003-host-und-api.md)); später Sammelbewegung (I0064, `ziele` in derselben Transaktion), Tastatur (I0063), Rückgängig (I0065) — alle rufen denselben Schreibweg
- ausgehend: `PlatzRepository` und `Platzvergabe` ([A00032](A00032-platzierung.md), [A00056](A00056-platzvergabe.md)): Board-Zeile `UPDLOCK`, Zielspalte `HOLDLOCK`, Platz lesen, Position bestimmen, `UPDATE dbo.Platz`
- ausgehend: `Ereignisse`: ein `Spaltenwechsel` bei `VonSpalteId ≠ NachSpalteId`, sonst nichts; nach dem Commit `IEreignisverteiler.MeldenAsync` (`aufgabe.bewegt` mit der `Nr` der Wechselzeile, `aufgabe.umgeordnet` mit einer `Nr` aus `EreignisNr`) ([A00026](A00026-ereignisse.md))
- ausgehend: `Rechte.Darf(benutzer, board, bearbeiten)` ([A00015](A00015-rechte.md)); später `Zusatzregeln(agent)` an derselben Stelle (I0044, I0045)
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00032 Platzierung](A00032-platzierung.md), [A00056 Platzvergabe](A00056-platzvergabe.md)
- [A00026 Ereignisse](A00026-ereignisse.md), [A00015 Rechte](A00015-rechte.md), [A00024 Boards](A00024-boards.md)

## Entscheidungen

- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29

## Offene Fragen

- Soll der Verlauf auch ein Umsortieren in derselben Spalte zeigen? Empfehlung nein; Frage an den product-owner (ADR-0022, Offene Fragen).
- Heißt „Platz 2“ in der API Index 1? Ja (0-basiert wie in kanbanD); der Treiber der Testsprache rechnet um.

## Notizen / Quellen

Eine Transaktion, Reihenfolge: Board-Zeile `UPDLOCK, ROWLOCK` → Zielspalte `HOLDLOCK` → Platz der Karte lesen → Position → `UPDATE` → Wechsel anhängen; Board vor Spalte vor Platz (X00007). Platz-Lesungen des Bewegens (bisheriger Platz, Nachbarn, höchste Position) lesen `WITH (READCOMMITTEDLOCK)`: unter `READ_COMMITTED_SNAPSHOT` (ADR-0031) sähen sie sonst offene Einfügungen des Anlegens nicht und könnten einen Folgenwert treffen (`PK_Platz`). Anlegen nimmt die Board-Zeile nicht (es vergibt nur Werte ≤ 0, Probe ohne Verklemmung). Mehrere Boards in einer Transaktion: Board-Zeilen aufsteigend nach Id. Ein Zug an die Stelle, an der die Karte steht, und jedes Umsortieren schreiben **keine** Historie; `Aufgabe.GeaendertAm` bleibt unberührt. `PersonId` aus `AngemeldeterBenutzer.PersonId` (neu, ADR-0022 Punkt 6). Antwort 200 `{bewegt, aufgabe, von, nach}` ohne Position; 400 `aufgabe.ungueltig | spalte.ungueltig | index.ungueltig`, 401, 403 `recht.fehlt`, 404 `board.nicht-gefunden | aufgabe.nicht-gefunden`, 413 `anfrage.zu-gross` (Körper höchstens 16 KiB, `Jsonanfrage`); kein 409 bis I0044.

Erster Test (Einheit, Testrepository mit Platzvergabe, Uhr und Verteiler ersetzt): „In Arbeit“ mit A, B, C und `mi` mit Recht „bearbeiten“; Karte X aus „Zu erledigen“ mit `index 1` → Reihenfolge A, X, B, C, ein Wechsel mit `mi` und gestellter Uhr, eine Meldung `aufgabe.bewegt`; ohne Index → X, A, B, C; derselbe Zug erneut → `bewegt: false`, kein zweiter Wechsel, keine Meldung; ein Umsortieren in „In Arbeit“ → kein Wechsel, Meldung `aufgabe.umgeordnet`. Integrationstest gegen SQL Server: Orakel mit 3000 Zügen, 20 gleichzeitige Beweger neben 4 Anlegern ohne Verklemmung, Rollback-Haken je zehnten Zug.

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); die Zeile nennt Board, Aufgabe, Von, Nach und Ergebnis, nie den Titel; eine Neuordnung erscheint als Zähler und, über der Schwelle der langen Transaktion, mit Dauer ([X00001](Aspekte/X00001-logging-und-diagnose.md)).
