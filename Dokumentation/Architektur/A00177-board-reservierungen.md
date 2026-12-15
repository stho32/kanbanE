---
id: A00177
name: Reservierungen des Boards
code: KanbanE.BL/Aufgaben/Reservierung/BoardReservierungenLesen
ebene: Komponente
eltern: A00154
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Reservierung/
  - Source/KanbanE.BL/Boards/Ansicht/
  - Source/KanbanE.Web/Boards/
verwandt:
  - A00028
  - A00031
  - A00084
  - A00098
  - A00111
  - A00154
domaene:
  - D00018
---

# Reservierungen des Boards

## Verantwortung

Der Baustein liest, ohne etwas zu schreiben, die lebenden Reservierungen eines Boards als vollständige, nach Beginn geordnete Liste mit Person, Instanz und Beginn und gibt der Karte im Board-Lesen das Schloss (`reservierung`); er rechnet die Frist nie selbst, sondern nur über `Reservierungssicht.Lebend` mit `@Jetzt` aus dem `TimeProvider`.

## Schnittstellen

- Datenhoheit: reiner **Leser** von `dbo.AufgabeReservierung`, `Platz`, `Aufgabe`, `Person`; der einzige Schreiber bleibt [A00154](A00154-aufgabe-reservierung.md) (Architekturtest aus B1484 gilt unverändert)
- eingehend (Interactor): `BoardReservierungenLesen.AusfuehrenAsync(AngemeldeterBenutzer, slug, nach?, limit?, ct)` → `Gefunden(anzahl, zeilen, weiter) | NichtGefunden | FalscheLeseform(limit | cursor)` aus `GET /api/boards/{slug}/reservierungen` (dünner Adapter `Boardreservierungsendpunkt` im Topic `Web/Boards`, `.Wirkung(Wirkungen.BoardLesen).AuchMitKey()`, ohne Körper); Antwort `{anzahl, reservierungen: [{aufgabe, nummer, titel, reservierung: {person: {kuerzel, name}, instanz, beginn, laeuftAb}}], weiter}`; Codes `400 lesen.limit-ungueltig | lesen.cursor-ungueltig`, `404 board.nicht-gefunden` (byte-gleich zu „gibt es nicht“)
- eingehend (Karte): die Teilabfrage der Karten in `BoardleseRepository` bekommt `LEFT JOIN dbo.AufgabeReservierung r WITH (FORCESEEK) … AND {Reservierungssicht.Lebend}` und den Personenjoin; `BoardAnsehen` und `KartenSeiteLesen` bekommen `TimeProvider`; `Karte` trägt `Reservierungsbild?`
- eingehend (Freigeben, Teil von [A00154](A00154-aufgabe-reservierung.md), hier nur genannt): `DELETE …/reservierung?beginn=<gesehener Beginn>` → `409 reservierung.geaendert`, wenn die lebende Zeile einen anderen Beginn hat; `400 beginn.ungueltig`
- Cursor: `(Beginn, AufgabeId)`, Leseform nach ADR-0053/X00015, nie ein freier Wert in SQL
- ausgehend: Lese-Repository über [A00005 Datenzugriff](A00005-datenzugriff.md); Sichtbarkeit des Boards und Rechte über [A00015 Rechte](A00015-rechte.md); Protokoll `reservierungen.gelesen benutzerId boardId zeilen` ([X00001](Aspekte/X00001-logging-und-diagnose.md)); kein Ereignis, keine Historie

## Abhaengigkeiten

- [A00154 Aufgabe Reservierung](A00154-aufgabe-reservierung.md) (Eltern; Frist, Bild, Sichtfragment), [A00028 Board ansehen](A00028-board-ansehen.md) (Karte), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (dieselbe Form), [A00015 Rechte](A00015-rechte.md)
- Nutzer: [A00178](A00178-reservierungen-in-der-oberflaeche.md) (Oberfläche), Agenten über Key (Liste lesen, z. B. nach einem Absturz)

## Entscheidungen

- [ADR-0119: Reservierungen sehen und freigeben](../ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md) — Akzeptiert, 2026-12-15 (Fragen an den PO mit Empfehlung)
- [ADR-0099: Reservieren und freigeben](../ADRs/0099-reservieren-und-freigeben-eigene-tabelle-je-aufgabe-besitzer-ist-benutzer-und-instanz-ein-bedingtes-update-mit-insert-entscheidet-den-wettlauf-frist-24-stunden-kooperatives-schloss-ohne-versionssprung.md) — Akzeptiert, 2026-12-14

## Offene Fragen

- Index `IX_AufgabeReservierung_Beginn`: nur nach der Messung der Abnahme (ADR-0119 Festlegung 8); sonst keine Migration.

## Notizen / Quellen

**Ist** (main a4308541): die Karte kennt kein Schloss (`Karte.cs`), es gibt keine Liste je Board, `BoardAnsehen`/`KartenSeiteLesen` haben keine Uhr; `GET /api/aufgaben` kennt `reserviert` nicht (F0114 offen). **Soll**: ein Leser, ein Weg, zwei Joins im Karten-Lesen, ein Feld an Karte, Boardsicht- und Kartenseitenantwort.

**Invarianten**: (1) Karte, Liste und Aufgaben-Lesen zeigen dieselbe Reservierung zum selben `@Jetzt` (ein Fragment, Grenztest bei 24 h je Pfad); (2) die Liste nennt alle lebenden Reservierungen der Aufgaben mit Platz auf dem Board, unabhängig vom Paging der Spalten; (3) kein Lesen nimmt eine Sperre (ADR-0031) oder schreibt; (4) `@Jetzt` nur aus dem `TimeProvider`; (5) Eingeladene sehen das Schloss; wer das Board nicht sieht, bekommt 404 wie für ein unbekanntes.

**Erster Test** (Integration gegen SQL Server, `GestellteUhr`, Benutzer `st` mit Key und Wer `entw`, `mi` (Mensch, `bearbeiten`), `jb` (eingeladen), Board „Entwicklung“ mit 120 Karten in „Bereit“, davon 3 reserviert, eine mit `Beginn` = Uhr − 24 h): (1) Liste → `anzahl` 2, zwei Zeilen nach Beginn aufsteigend, je Person (heutiges Kürzel und Name), Instanz, Beginn, `laeuftAb` = Beginn + 24 h; die abgelaufene fehlt; (2) die erste Spalten-Seite (50 Karten) trägt `reservierung` an den reservierten Karten, `null` sonst, die zweite Seite ebenso; die Antwort einer nie reservierten Karte ist byte-gleich zu der mit abgelaufener Zeile; (3) `jb` sieht dasselbe; wer das Board nicht sieht → 404 byte-gleich; (4) Zähler der Datenbankaufrufe der Spalte mit 0 und mit 3 Reservierungen gleich; Zähler der gelesenen Zeilen der Liste bei 1, 10, 30 Reservierungen auf 10 000 Plätzen ≤ `limit + 1`; (5) Grenze 24 h − 1 Tick/24 h über Liste, Spalte und Aufgaben-Lesen (Kontrollpaar). Ersetzte Provider: Uhr. Ebene: Integration gegen den Interactor, ein Akzeptanztest über das echte Programm für Pfad, Codes, Cursor und Sicht; kein Browser (die Anzeige ist A00178).

Betrieb: kein Start, keine Konfiguration; nur bei durchgefallener Messung eine idempotente Migration. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); nie die Kennung im Wortlaut im Protokoll. Body-Grenze: GET ohne Körper, keine neue; `limit` höchstens 100, Cursor höchstens die Länge seiner Form (Tür). Beschreibung: Zuwachs eine Kurzform-Zeile, Probe vor/nachher gegen 22 118 B / 44 237 B (nie anheben).

Angriffsmatrix: nötig (Label `sicherheit`), siehe A00178 und ADR-0119.
