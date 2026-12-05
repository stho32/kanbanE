---
id: A00103
name: Teilaufgaben entfernen und wiederherstellen
code: KanbanE.BL/Aufgaben/Teilaufgaben
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Teilaufgaben/
  - Source/KanbanE.Web/Aufgaben/Teilaufgabenendpunkt.cs
  - Source/KanbanE.Web/wwwroot/aufgabe-teilaufgaben.js
verwandt:
  - A00015
  - A00026
  - A00080
  - A00099
  - A00100
domaene: []
---

# Teilaufgaben entfernen und wiederherstellen

## Verantwortung

Der Baustein entfernt Teilaufgaben einer Aufgabe als Menge in einer Transaktion und stellt sie aus der Historie unter derselben Kennung wieder her.

## Schnittstellen

- eingehend (Soll): `TeilaufgabenEntfernen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Liste{Teilaufgabenkennung, Version?}, ct)` → `Entfernt(Liste) | Veraltet | TeilaufgabeNichtGefunden | AufgabeNichtGefunden | OhneBearbeitungsrecht | ZuViele` aus `POST /api/aufgaben/{guid}/teilaufgaben/entfernen` und `DELETE …/teilaufgaben/{id}?version=n` (eine Kennung, derselbe Kern)
- eingehend (Soll): `TeilaufgabenWiederherstellen.AusfuehrenAsync(…, Liste{Teilaufgabenkennung}, ct)` → `Wiederhergestellt(Liste) | Unveraendert | KennungVergeben | TeilaufgabeNichtGefunden | …` aus `POST …/teilaufgaben/wiederherstellen`
- ausgehend: `Teilaufgabentransaktion` (Sperre, Sichtbarkeit vor Recht an einer Stelle über `Aenderungsentscheidung`, [A00099](A00099-aufgabe-aendern.md)); Löschen, Einfügen und Nummerieren 1…n über `TeilaufgabenRepository`
- ausgehend: je Teilaufgabe `teilaufgabe.entfernt` (Kennung, Text, Haken, Version, Stelle, Vorgänger) bzw. `teilaufgabe.wiederhergestellt` an [A00026](A00026-ereignisse.md); lesend der jüngste `teilaufgabe.entfernt` je Kennung derselben Aufgabe
- ausgehend: nach dem Commit höchstens eine Meldung `aufgabe.geaendert` je Board an [A00080](A00080-ereignisverteiler.md)
- Oberfläche ([A00100](A00100-aufgabenfenster-der-oberflaeche.md)): Schalter „Erledigte ausblenden“ und Knopf „Erledigte entfernen“ im Abschnitt Teilaufgaben, Hinweis „Rückgängig“; der Ausblendezustand liegt im Browser hinter `Teilaufgabenlage.lade/speichere` (kein Weg, kein Ereignis, I0163 stellt ihn später auf die Datenbank)
- später (#234): der Entfernen-Schritt läuft auch innerhalb einer fremden Transaktion (nimmt die `SqlTransaktion`)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00099 Aufgabe ändern](A00099-aufgabe-aendern.md)

## Entscheidungen

- [ADR-0055: Teilaufgaben entfernen](../ADRs/0055-teilaufgaben-entfernen-als-mengenoperation-in-einer-transaktion-wiederherstellen-aus-der-historie-ausblenden-erledigter-als-betrachterzustand.md) — Vorgeschlagen, 2026-12-05

## Offene Fragen

- Ausblenden im Browser (Empfehlung) oder je Benutzer in der Datenbank? Je Aufgabe oder für alle Aufgaben? Entscheidet der product-owner (ADR-0055, PO-Fragen 1 und 2).

## Notizen / Quellen

Bestand (am Code gelesen): Anlegen und Ändern in `Teilaufgabentransaktion` (eine Transaktion, Sperre der Aufgabe, Meldung je Board nach dem Commit); `DELETE` heute 405. Das Modell kannte die Teilaufgabenwege bisher nicht als Baustein; dieser Baustein beschreibt zunächst nur das Soll des Entfernens, Anlegen/Ändern/Ordnen stehen in R00051 und ADR-0048.

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt): Aufgabe mit „A“, „B“ (erledigt), „C“ (erledigt), „D“; `mi` entfernt „B“ und „C“ mit ihren Versionen → „A“, „D“ in Stelle 1, 2, zwei Zeilen `teilaufgabe.entfernt`, genau eine Meldung je Board; Wiederherstellen von „B“, „C“ → „A“, „B“, „C“, „D“ mit denselben Kennungen, Version je + 1; ein veralteter Stand in der Menge → nichts entfernt, keine Historienzeile; ein Haken, der nach dem Löschen wirft → Ausgangsstand (Positivkontrolle ohne Haken). `jb` (eingeladen): 403, nichts geändert.

Betrieb: keine Konfiguration; Protokoll `teilaufgabe.entfernt aufgabeId anzahl benutzerId` ohne Text (Leitplanke 11); Grenzen 100 je Anfrage und 16 KiB Körper als benannte Konstanten.
