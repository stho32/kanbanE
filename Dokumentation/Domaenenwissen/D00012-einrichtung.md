---
id: D00012
name: Einrichtung
status: Aktiv
sprache: de
verwandt: [D00008, D00013, D00014, D00053]
gebiet: Zugang und Rechte
synonyme: [Erster Start, Einrichtungsmodus]
code: [Einrichtung, Einrichtung.Zustand, Einrichtungssperre, Einrichtungsergebnis, einrichtung.offen, einrichtung.abgeschlossen]
---

# Einrichtung

## Definition

Die Einrichtung ist der Zustand und der Vorgang beim ersten Start, solange die Instanz keinen Superadmin hat: Nur Instanz, [API-Beschreibung](D00053-api-beschreibung.md) und der Einrichtungsendpunkt antworten, alles andere unter `/api/` erhält 409 `einrichtung.offen`.

## ELI14

Die Einrichtung ist das eine Formular beim allerersten Start, in dem das Passwort des Superadmins festgelegt wird.

## Bestandteile

- Zustand `offen` | `abgeschlossen`, abgeleitet aus „kein Benutzer mit `IstSuperadmin = 1`“
- Einrichtungsseite mit festem [Anmeldenamen](D00014-anmeldename.md) `superadmin` und zwei Passwortfeldern
- Sperre im Host vor Anmeldepflicht und Rechten
- der entstehende [Superadmin](D00008-superadmin.md) und seine erste [Sitzung](D00013-sitzung.md)

## Beziehungen

- endet, sobald genau ein Superadmin besteht
- ihr Zustand steht als Feld `einrichtung` in `GET /api/instanz`

## Wechselwirkungen

- sperrt alle Wege außer `GET /api/instanz`, der [API-Beschreibung](D00053-api-beschreibung.md), `POST /api/einrichtung/superadmin` und den Oberflächendateien
- ein zweites Festlegen antwortet 409 `einrichtung.abgeschlossen`
- ein abgewiesenes Passwort und ein gescheitertes Festlegen lassen sie offen
- sie fragt danach den Ablageordner (I0013); Boards und Benutzer entstehen im normalen Betrieb, nicht in einem Einrichtungsdialog

## Vorkommen in Anforderungen

- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md)
- [R00005 Anmelden und abmelden](../../Anforderungen/R00005-anmelden-und-abmelden.md) (409 `einrichtung.offen` in der Abtastung)
- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md) („eingerichtete Instanz“)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Einrichten → Erster Start“; [ADR-0010](../../Dokumentation/ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md); [A00021](../../Dokumentation/Architektur/A00021-benutzer.md).
- Oberfläche (de): „Einrichtung“.
- Nicht verwenden: „Installation“ — nichts wird installiert; die Migrationen spielt das Programm beim Start selbst ein.
