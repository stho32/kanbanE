---
id: D00040
name: Person
status: Aktiv
sprache: de
verwandt: [D00008, D00018, D00041, D00042]
gebiet: Zugang und Rechte
code: [Person, dbo.Person, Personenart, Personen]
---

# Person

## Definition

Eine Person ist die instanzweite Identität eines Menschen oder Agenten, der in kanbanE handelt oder dem Arbeit zugeordnet wird. Sie bleibt auch nach dem Stilllegen erhalten.

## ELI14

Eine Person sagt, wer mitarbeitet oder wem eine Aufgabe zugeordnet ist, auch wenn sich dieser Mensch nie anmeldet.

## Bestandteile

- ein aktuelles, nach Bestätigung änderbares [Kürzel](D00041-kuerzel.md) und ein Name zur Anzeige
- Art: Mensch oder Agent; im Entwurf `Personenart.Mensch` bzw. `Personenart.Agent`, in der API `human` bzw. `agent`

## Beziehungen

- Jeder [Benutzer](D00042-benutzer.md) ist mit genau einer Person der Art Mensch verknüpft. Eine Person ist mit höchstens einem Benutzer verknüpft; abgebildete Menschen und [Agenten](D00018-agent.md) haben keinen eigenen Benutzer.
- Zum [Superadmin](D00008-superadmin.md) gehört eine Person der Art Mensch; `sa` ist nur ihr anfängliches Kürzel.

## Wechselwirkungen

- Beim Anlegen eines Benutzers entstehen Benutzer und Person der Art Mensch gemeinsam.
- Die Historie kann die handelnde Person getrennt vom Benutzer nennen, dessen API-Key verwendet wurde. Auch nach dem Stilllegen bleibt die Zuordnung lesbar.

## Vorkommen in Anforderungen

- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)
- [R00052 Kürzel ändern mit Folgenwarnung](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md) (Änderbarkeit und K6)

## Notizen / Quellen

- Abgrenzung: „Person“ bezeichnet die Identität für Zuständigkeiten und Historie, „Benutzer“ den Anmeldezugang. Mensch und Agent sind zwei Arten einer Person, keine Rechte oder Anmeldeverfahren.
- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), „Einrichten → Personen“ und „Identität“.
- Zielbezeichner und Kardinalität: [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 1 und 7; [A00052 Personen](../Architektur/A00052-personen.md), „Verantwortung“ und „Schnittstellen“. `Person` benennt die Entität bzw. Tabelle; `Personen` ist das zuständige Topic.
