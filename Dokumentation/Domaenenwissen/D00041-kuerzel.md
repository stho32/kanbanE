---
id: D00041
name: Kürzel
status: Aktiv
sprache: de
verwandt: [D00014, D00040, D00042]
gebiet: Zugang und Rechte
code: [Kuerzel, dbo.Person.Kuerzel, Kuerzelregel]
---

# Kürzel

## Definition

Das Kürzel ist die kurze, instanzweit eindeutige Kennung einer Person, unabhängig davon, ob sie Mensch oder Agent ist. Ein einmal vergebenes Kürzel bleibt unverändert und wird nie einer anderen Person zugeteilt, auch nicht nach dem Stilllegen oder dem Löschen des zugehörigen Benutzers.

## ELI14

An einem Kürzel wie `jb` erkennt man immer dieselbe Person, auch wenn sich ihr Name ändert oder sie nicht mehr mitarbeitet.

## Bestandteile

- 1 bis 8 Zeichen aus `a–z` und `0–9`
- Zielbezeichner: `Kuerzel` an `dbo.Person`; in der API `kuerzel`

## Beziehungen

- gehört zu genau einer [Person](D00040-person.md), nicht zum [Benutzer](D00042-benutzer.md)
- ist unabhängig vom [Anmeldenamen](D00014-anmeldename.md), auch wenn beide denselben Text haben

## Wechselwirkungen

- Die Auswahl der Zuständigen und Angaben wie `@jb` beziehen sich auf die Person mit diesem Kürzel.
- Beim Stilllegen bleibt die Person mit ihrem Kürzel erhalten; damit bleibt auch die bisherige Zuordnung eindeutig.

## Vorkommen in Anforderungen

- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)

## Notizen / Quellen

- Abgrenzung: Hier geht es um das Kürzel einer Person, nicht um ein Anwendungskürzel aus dem Anwendungsregister (z. B. `kd` in `kd:I0007`) und nicht um den Namen zur Anzeige.
- Bestätigt: R00012, „Funktionale Anforderungen“; [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Qualitätsszenario „Identitätsstabilität“ und Entscheidung 2; [Q03 Betreiberantwort F07](../Vorgaenger/kanband/offene-fragen.md) (Form und Trennung vom Anmeldenamen).
- Keine Wiedervergabe: PO-Entscheidung zu Karte #94 „Aufgabe im Dialog anlegen“ laut Auftrag zu Karte #19; [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), „Personen“ und „Benutzer löschen“ (Personen bleiben auch nach Stilllegung erhalten).
- Oberfläche (de): „Kürzel“. Für die spätere Maske im Dialog „Benutzer“ gilt der sichtbare Hinweis „nicht änderbar“ vor dem Absenden ([PO-Entscheidung zu Karte #19](../../AI-Team/po-entscheidungen.md)).
