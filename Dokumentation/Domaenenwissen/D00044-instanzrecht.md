---
id: D00044
name: Instanzrecht
status: Aktiv
sprache: de
verwandt: [D00008, D00010, D00042]
gebiet: Zugang und Rechte
code: [Instanzrecht, Instanzrecht.DarfBenutzerVerwalten]
---

# Instanzrecht

## Definition

Ein Instanzrecht ist die Erlaubnis für eine Handlung, die die gesamte Installation statt eines einzelnen Boards betrifft. Das Instanzrecht „Benutzer verwalten“ steht allein dem Superadmin zu.

## ELI14

Ein Instanzrecht sagt, wer etwas für die ganze Installation tun darf, zum Beispiel einen Benutzer anlegen.

## Bestandteile

- Handlung: „Benutzer verwalten“, in I0019 geprüft beim Anlegen eines Benutzers
- Berechtigter: der [Superadmin](D00008-superadmin.md); im Entwurf prüft `Instanzrecht.DarfBenutzerVerwalten` dafür `IstSuperadmin`

## Beziehungen

- gilt für die Verwaltung von [Benutzern](D00042-benutzer.md), nicht für ein einzelnes Board
- ist unabhängig von einem [Recht auf einem Board](D00010-recht.md) und seinen drei Stufen

## Wechselwirkungen

- Beim Anlegen eines Benutzers wird das Instanzrecht nach der Anmeldung und vor dem Lesen der Anfrage geprüft; fehlt es, wird das Anlegen abgewiesen.

## Vorkommen in Anforderungen

- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)

## Notizen / Quellen

- Abgrenzung: „Benutzer verwalten“ ist weder eine Board-Stufe noch ein zusätzlich vergebener `BoardRecht`-Eintrag. Die Stufe „Administrator“ auf einem Board berechtigt nicht zum Anlegen von Benutzern.
- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), „Anmeldung → Superadmin“ und „Rechte auf einem Board“; R00012, „Funktionale Anforderungen“; [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 4.
- Handlungsbezeichnung (de): „Benutzer verwalten“; I0019 führt dafür keinen neuen Oberflächentext ein.
