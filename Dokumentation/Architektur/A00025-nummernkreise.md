---
id: A00025
name: Nummernkreise
code: KanbanE.BL/Nummernkreise
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Nummernkreise/
verwandt:
  - A00024
  - A00109
domaene: []
---

# Nummernkreise

## Verantwortung

Das Topic Nummernkreise vergibt Nummern atomar aus Zählerzeilen, die es allein besitzt, lückenlos und nie wiederverwendet.

## Schnittstellen

- eingehend: `EigenenAnlegen(tx, slug)` → Kreis-Id (aus `Boards`); `Naechste(tx, kreis, anzahl)` → erste Nummer eines Blocks (aus `Aufgaben`, auch für Sammelanfragen bis 5000); `GlobalenAnlegen(tx, praefix)` und `LiesGlobale` für den Superadmin (I0025, [A00109](A00109-boarduebergreifende-nummernkreise.md)); das Setzen des Kreises am Board gehört `Boards`; `Aufgabenanlegeschritt.NummeriereWennNochKeineAsync` (Topic Aufgaben, [A00164](A00164-aufgabe-ohne-board-anlegen.md)) ruft `Naechste(tx, kreis, 1)` beim ersten Platz einer boardlosen Aufgabe
- Lesen (Soll, ADR-0112): die Nummer einer Aufgabe verlässt die Lesewege nur mit dem Kreis, den der Leser sehen darf — globaler Kreis immer, eigener Kreis nur mit sichtbarem Board gleichen Slugs; sonst fehlt `nummer` (Prädikat `Kreissichtbarkeit` in `Boards/Platzierung`, nicht in diesem Topic: die Sichtbarkeit gehört den Rechten)
- ausgehend: Tabelle `dbo.Nummernkreis` über [A00005 Datenzugriff](A00005-datenzugriff.md)

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)

## Entscheidungen

- [ADR-0112: Kreis eines nicht sichtbaren Boards wird nie genannt](../ADRs/0112-kreis-eines-nicht-sichtbaren-boards-wird-nie-genannt-die-nummer-fehlt-fuer-diesen-leser-der-direktweg-antwortet-404-eine-sichtbarkeitsregel-fuer-den-kreis-in-sql.md) — Akzeptiert, 2026-12-15 (Nummer fehlt für diesen Leser, Direktweg 404, ein Prädikat `Kreissichtbarkeit` in SQL; Soll, nicht gebaut)
- [ADR-0061: Boardübergreifende Nummernkreise](../ADRs/0061-boarduebergreifende-nummernkreise-praefix-fest-und-nie-wieder-frei-board-zeigt-per-id-auf-den-kreis-umstellen-wirkt-nur-auf-neue-aufgaben-eine-zaehlerzeile-je-kreis-anzeige-nach-art-pflegen-nur-superadmin-mit-sitzung.md) — Akzeptiert, 2026-12-08
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0108: Aufgabe ohne Board — eigener Weg ohne Nummer, Nummer beim ersten Platz unter der Sperre der Aufgabenzeile, Zählerzeile bleibt, Sichtbarkeit und Maske gehören I0128](../ADRs/0108-aufgabe-ohne-board-eigener-weg-ohne-nummer-nummer-beim-ersten-platz-unter-der-sperre-der-aufgabenzeile-zaehlerzeile-bleibt-sichtbarkeit-und-maske-gehoeren-i0128.md) — Akzeptiert, 2026-12-15 (Nummer beim ersten Platz, Sperrfolge, Bedeutung von „lückenlos“)

## Offene Fragen

- Keine für I0049 und I0094 ([ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md): `Naechste(tx, kreis, 1)` ist der vorletzte Schritt des Anlegens, danach nur das Eintragen in die eigene Zeile). Wird die Serialisierung je Kreis zum Engpass (Lock-Wartezeit, p95 des Anlegens über 150 ms), ist `SEQUENCE` der Rückweg und kostet die Lückenlosigkeit — Richtungsfrage an den Betreiber.

## Notizen / Quellen

Eine Zeile je Kreis: `Art` (`eigen`|`global`), `Kennung` (Slug bzw. Präfix, `UNIQUE (Art, Kennung)`), `Letzte BIGINT`. Vergabe `UPDATE … SET Letzte = Letzte + @n OUTPUT inserted.Letzte` als **letzte schreibende Anweisung** der Transaktion der Aufgabe; Rollback nimmt die Nummer mit. Die Probe (50 Schreiber, jeder zehnte Versuch zurückgerollt) ergab `1..n` ohne Lücke bei 157 Vergaben/s auf einem Kreis; `SEQUENCE` ließ 213 Lücken. Eindeutig über alle Boards sind Kreis und Nummer zusammen (`Aufgabe UNIQUE (NummernkreisId, Nummer)`). Anzeige: eigener Kreis `entwicklung#12`, globaler `NUM-1234`.

Erster Test: Testrepository mit Zähler 0 → `Naechste(kreis, 1)` → 1, `Naechste(kreis, 3)` → 2 (Block 2–4), nächster Aufruf 5; Integrationstest gegen SQL Server: 50 parallele Vergaben mit jedem zehnten Rollback → `1..n`; Zähler am einzigen Vergabeort: ein UPDATE je Aufgabe, eines je Sammelanfrage.

**Seit ADR-0108 (I0098):** „Lückenlos“ heißt: Rollback hinterlässt keine Lücke; endgültiges Löschen einer Aufgabe (I0112) hinterlässt eine, weil „nie wieder vergeben“ Vorrang hat (der Zähler sinkt nie, kein `MAX+1`). Eine Aufgabe ohne Board hat `Nummer NULL`, bis sie zum ersten Mal einen Platz bekommt (I0129); danach ist die Nummer fix, auch nach „Board löschen“ und „Kreis umstellen“. Die Nummer ist dort wie beim Anlegen der **letzte** Schreibvorgang, unter der Sperre der Aufgabenzeile (Aufgabe → Board (nur Bewegen) → Platz → Zähler). Nachbar I0042 (Nummer ausdrücklich setzen): Zählerhub `Letzte = max(Letzte, gesetzt)` in derselben Transaktion, nur Nummern oberhalb des Zählerstands (sonst 409).
