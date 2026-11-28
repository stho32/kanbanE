---
id: D00042
name: Benutzer
status: Aktiv
sprache: de
verwandt: [D00008, D00013, D00014, D00040, D00043, D00044]
gebiet: Zugang und Rechte
code: [Benutzer, dbo.Benutzer, dbo.Benutzer.PersonId, AngemeldeterBenutzer]
---

# Benutzer

## Definition

Ein Benutzer ist der Anmeldezugang mit Anmeldename und Passwort für genau eine Person der Art Mensch.

## ELI14

Mit einem Benutzerzugang meldet sich ein Mensch an, um als seine Person mitzuarbeiten.

## Bestandteile

- ein [Anmeldename](D00014-anmeldename.md) und ein Passwort, von dem nur der Hash gespeichert wird
- eine eindeutige Zuordnung zur [Person](D00040-person.md); im Zielmodell über `dbo.Benutzer.PersonId`

## Beziehungen

- gehört zu genau einer Person der Art Mensch; Name und [Kürzel](D00041-kuerzel.md) gehören dieser Person
- wird im normalen Betrieb vom [Superadmin](D00008-superadmin.md) mit einem [Erstpasswort](D00043-erstpasswort.md) angelegt; der Superadmin selbst entsteht beim ersten Start
- erhält bei erfolgreicher Anmeldung eine [Sitzung](D00013-sitzung.md)

## Wechselwirkungen

- Einen Benutzer anzulegen erfordert das [Instanzrecht „Benutzer verwalten“](D00044-instanzrecht.md).
- Einen Benutzer zu löschen beendet seinen Anmeldezugang und macht seine API-Keys ungültig; die Person bleibt stillgelegt erhalten.

## Vorkommen in Anforderungen

- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)

## Notizen / Quellen

- Abgrenzung: Nicht jede Person ist ein Benutzer. Ein [Agent](D00018-agent.md) handelt als eigene Person über den API-Key eines Benutzers und hat keinen eigenen Benutzerzugang.
- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), „Anmeldung → Benutzer“, „Benutzer löschen“ und „Einrichten → Personen“.
- Zielmodell: [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 1 und 7. `AngemeldeterBenutzer.Kuerzel` gibt das Kürzel der verknüpften Person wieder; es ist kein eigenes Merkmal des Benutzers.
