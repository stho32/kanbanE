---
id: D00058
name: entfernt (Spalte)
status: Aktiv
sprache: de
verwandt: [D00001, D00003, D00004, D00006, D00007, D00045]
gebiet: Board
code: [Spalte.EntferntAm, SpalteEntfernen, spalte.entfernt, spalte.nicht-leer, spalte.letzte, spalte.in-verwendung]
---

# entfernt (Spalte)

## Definition

Eine Spalte ist entfernt, wenn ein Administrator des Boards (oder der Superadmin) sie bei leerer Spalte aus dem Board genommen hat: Die Zeile bleibt erhalten und trägt den Zeitpunkt `EntferntAm`, die Spalte gehört nicht mehr zu den aktiven Spalten des Boards. Ihre Identität bleibt, damit frühere [Spaltenwechsel](D00045-spaltenwechsel.md), Ereignisse und Berichte weiter ihren Namen nennen.

## ELI14

Eine entfernte Spalte ist ein Fach, das vom Board abgeschraubt wurde, dessen Namensschild aber im Archiv der Berichte weiter lesbar bleibt.

## Bestandteile

- `Spalte.EntferntAm` (leer = aktiv, gesetzt = entfernt); `Id`, `Name` und `Position` bleiben stehen
- die übrigen aktiven Spalten rücken dicht nach (Position 1…n)
- ein Ereignis `spalte.entfernt` und ein Weckruf an die offenen Sichten des Boards

## Beziehungen

- ist ein Zustand einer [Spalte](D00003-spalte.md) eines [Boards](D00001-board.md); es gibt keine zweite Art Spalte
- Voraussetzung ist die Leere: keine Zeile in `dbo.Platz` auf der Spalte; die [Karten](D00007-karte.md) **auch archivierter** [Aufgaben](D00006-aufgabe.md) zählen mit
- frühere [Spaltenwechsel](D00045-spaltenwechsel.md) von oder nach der Spalte zeigen weiter auf ihre Id und lesen ihren Namen
- die [Abschlussspalte](D00004-abschlussspalte.md) ist die aktive Spalte mit der höchsten Position; eine entfernte zählt nie dazu
- nicht dasselbe wie „gelöscht (Board)“ (Karte #86; Eintrag folgt dort) und nicht dasselbe wie „archiviert“ ([Aufgabe](D00006-aufgabe.md))

## Wechselwirkungen

- Entfernen einer nicht leeren Spalte wird abgewiesen (409 `spalte.nicht-leer` mit der Zahl der Karten); nichts ändert sich
- die letzte aktive Spalte ist nicht entfernbar (409 `spalte.letzte`); eine Spalte, auf die eine Einstellung verweist, auch nicht (409 `spalte.in-verwendung`)
- eine zweite Entfernung derselben Spalte antwortet 404 `spalte.nicht-gefunden`
- läuft Entfernen gleichzeitig mit „Karte in die Spalte bewegen“ oder „Aufgabe in der Spalte anlegen“, gelingt genau eine Handlung; nie liegt eine Karte in einer entfernten Spalte
- der Name einer entfernten Spalte wird frei: unter den aktiven Spalten ist ein Name eindeutig, entfernte zählen weder dort noch zur Obergrenze von 50
- in der Oberfläche nicht zurückholbar; eine neue Spalte mit gleichem Namen ist eine andere Spalte mit neuer Id und erbt die Historie nicht

## Vorkommen in Anforderungen

- [R00117 Spalten einrichten](../../Anforderungen/R00117-spalten-einrichten.md) (US „Leere Spalten entfernen“, F0080)

## Notizen / Quellen

- Quelle: [ADR-0078](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md), Entscheidungen 2 und 5; [A00127 Spalten einrichten](../Architektur/A00127-spalten-einrichten.md); [A00128](../Architektur/A00128-spalten-seite-der-oberflaeche.md); Spalte `EntferntAm` und Teilindex `UX_Spalte_AktivePosition` belegt aus `Source/KanbanE.BL/Migrationen/0003_boards.sql` (nach ADR-0078, nicht neu gelesen). Herkunft: belegt (ADR, Anforderung); Code-Bezeichner `SpalteEntfernen` und Ereignis `spalte.entfernt` stammen aus dem Entwurf A00127, gebaut ist noch nichts.
- Abgrenzung zu **archiviert**: archiviert ist der einzige Zustand einer Aufgabe und gilt für alle ihre Boards; entfernt ist ein Zustand einer Spalte und gilt für ein Board. Eine archivierte Karte hält ihre Spalte trotzdem besetzt.
- Abgrenzung zu **gelöscht (Board)**: gelöscht trifft das ganze Board (Karte #86, noch ohne Eintrag); entfernt trifft eine Spalte, das Board und seine Karten bleiben.
- Nicht verwenden: „gelöscht“ für eine Spalte — die Zeile wird nie gelöscht; „archiviert“ für eine Spalte — Zustand der Aufgabe; „deaktiviert“, „ausgeblendet“ — es gibt keinen Weg zurück; „Status“ — siehe [Spalte](D00003-spalte.md).
- Oberfläche (de): Handlung „Entfernen“ im Reiter „Spalten“ unter „Einrichten“; Rückfrage und Hinweis bei Karten „3 Karten (auch archivierte)“ — Wortlaut bis zur Freigabe von [Dialog D0008](../Wireframes/D0008.dc.html) ein Vorschlag. Der Begriff „entfernt“ steht in der Oberfläche nur als Verb der Handlung, nicht als Anzeige in Listen.
- Offen: zurückholen — bewusst nicht Umfang von I0075 (R00117); wird es später gewünscht, ist es eine neue Anforderung, kein Glossarpunkt.
