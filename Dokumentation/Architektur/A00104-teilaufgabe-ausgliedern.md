---
id: A00104
name: Teilaufgabe ausgliedern
code: KanbanE.BL/Aufgaben/Ausgliedern
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Ausgliedern/
  - Source/KanbanE.Web/Aufgaben/Teilaufgabenausgliederungsendpunkt.cs
  - Source/KanbanE.Web/wwwroot/aufgabe-teilaufgaben.js
verwandt:
  - A00015
  - A00026
  - A00080
  - A00098
  - A00099
  - A00100
domaene: []
---

# Teilaufgabe ausgliedern

## Verantwortung

Der Baustein macht aus einer Teilaufgabe eine neue Aufgabe auf einem Board der Quelle und entfernt die Teilaufgabe, beides in einer Transaktion, und besitzt den Rückverweis der neuen Aufgabe auf ihre Quelle.

## Schnittstellen

- eingehend (Soll): `TeilaufgabeAusgliedern.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Teilaufgabenkennung, Ausgliederungsanfrage{Board, Version, Spalte?}, ct)` → `Ausgegliedert(AngelegteAufgabe) | AufgabeNichtGefunden | BoardNichtGefunden | OhneBearbeitungsrecht | UnzulaessigeSpalte | TeilaufgabeNichtGefunden | Veraltet | TextUngueltig` aus `POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern`; nur mit Sitzung; Körper höchstens 1 KiB
- ausgehend: `Teilaufgabentransaktion`-Prüfstelle (Sperre der Quelle, Sichtbarkeit vor Recht über `Aenderungsentscheidung`, [A00099](A00099-aufgabe-aendern.md)); Recht `bearbeiten` am Zielboard unter den sichtbaren Plätzen der Quelle ([A00015](A00015-rechte.md))
- ausgehend: der Anlegeschritt des Topics (Einfügen, Platz oben, `aufgabe.angelegt`, Zugang, Nummer zuletzt; nimmt eine `SqlTransaktion`) — derselbe, den `AufgabeAnlegen` benutzt ([A00031](A00031-aufgaben.md), [A00032](A00032-platzierung.md), [A00025](A00025-nummernkreise.md))
- ausgehend: der Entfernen-Schritt aus dem Kern von #211 ([A00103](A00103-teilaufgaben-entfernen.md), auf `main`; baut nur das Entfernen mit `SqlTransaktion`, ohne Sperre und Rechteprüfung): löschen, 1…n nummerieren, `teilaufgabe.entfernt` ohne `position` (Stelle über `nach`); `neueAufgabeId` im Wert und die Weigerung `409 teilaufgabe.ausgegliedert` beim Wiederherstellen baut diese Komponente selbst, vor dem Weg (Ergänzung 2026-12-07 zu ADR-0056 Festlegung 11)
- ausgehend: Schreiben von `dbo.AufgabeAusgliederung`; je übernommenes Feld (Klasse, Labels, Beschreibung bei Überlänge) die Zeile des Änderungsweges; `aufgabe.ausgegliedert` auf der neuen Aufgabe ([A00026](A00026-ereignisse.md))
- ausgehend: nach dem Commit eine Meldung `aufgabe.geaendert` je Board der Quelle und eine `aufgabe.angelegt` für das Zielboard ([A00080](A00080-ereignisverteiler.md))
- eingehend: Lesewert `ausgegliedertAus {id, nummer, titel}` in `GET /api/aufgaben/{guid}` ([A00098](A00098-aufgabe-lesen.md)), nur bei sichtbarer Quelle
- Oberfläche ([A00100](A00100-aufgabenfenster-der-oberflaeche.md)): Eintrag „Als Aufgabe ausgliedern“ im Zeilenmenü der Teilaufgabe, ein Hinweis mit Verweis auf die neue Aufgabe, im Kopf der neuen Aufgabe „Ausgegliedert aus #…“

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00099 Aufgabe ändern](A00099-aufgabe-aendern.md)
- Komponenten im Topic `Aufgaben`: `Teilaufgaben`, `Aendern`, `Lesen` — keine hängt von `Ausgliedern` ab (R6, ADR-0054); `Lesen` hat einen eigenen Lesewert für den Rückverweis

## Entscheidungen

- [ADR-0056: Teilaufgabe ausgliedern](../ADRs/0056-teilaufgabe-ausgliedern-ein-weg-an-der-teilaufgabe-anlegen-und-entfernen-in-einer-transaktion-rechte-am-zielboard-verweis-per-primaerschluessel-ohne-rueckgaengig.md) — Vorgeschlagen, 2026-12-05

## Offene Fragen

- PO-Fragen 1–5 der ADR: Titel bei Überlänge, Übernahme (Klasse, Labels, Zuständige), Zielspalte, Rückgängig, Spur an der Quelle. Bis zur Antwort gelten die Empfehlungen.

## Notizen / Quellen

Bestand (am Code gelesen): `Teilaufgabentransaktion` (Sperre, Prüfung, Meldung je Board), `AufgabeAnlegen.SpeichereAsync` (Anlegen in einer Transaktion, Nummer zuletzt), `Aufgabenherkunftspruefung` (Herkunft ist ein Beleg einer anderen Anwendung, nie aufgelöst — deshalb nicht der Rückverweis), `EreignisstromEndpunkt.BildeMeldung`.

Erster Test (Integration gegen SQL Server, Uhr, Kennung und Verteiler ersetzt): `entwicklung#1` mit „A“, „B“, „C“; `mi` gliedert „B“ aus mit der Version von „B“ → „A“, „C“ in Stelle 1, 2; eine neue Aufgabe mit Titel „B“ in der ersten Spalte oben, Klasse und Labels der Quelle, `AufgabeAusgliederung` mit Quelle und Kennung von „B“, `teilaufgabe.entfernt` mit `neueAufgabeId`, genau eine `aufgabe.geaendert` je Board der Quelle und eine `aufgabe.angelegt`; ein Haken, der nach dem Anlegen vor dem Entfernen wirft → Ausgangsstand, kein Ereignis, keine Nummer verbraucht (Positivkontrolle ohne Haken); veraltete Version → 409, nichts geändert; `jb` (eingeladen) → 403; ein Board der Instanz, das nicht zur Quelle gehört → 404 `board.nicht-gefunden`.

Betrieb: keine Konfiguration; Protokoll `teilaufgabe.ausgegliedert aufgabeId teilaufgabeId neueAufgabeId boardId benutzerId` ohne Text; Grenzen (Körper 1 KiB) als benannte Konstante am Endpunkt.
