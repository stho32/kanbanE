---
id: D00043
name: Erstpasswort
status: Aktiv
sprache: de
verwandt: [D00008, D00042]
gebiet: Zugang und Rechte
code: [MussPasswortAendern, dbo.Benutzer.MussPasswortAendern]
---

# Erstpasswort

## Definition

Das Erstpasswort ist das Passwort, das der Superadmin beim Anlegen eines Benutzers vergibt. Der Benutzer muss es bei der nächsten Anmeldung durch ein selbst gewähltes Passwort ersetzen.

## ELI14

Du bekommst zur ersten Anmeldung ein Passwort vom Superadmin und sollst es dann durch dein eigenes ersetzen.

## Bestandteile

- vergebenes Anmeldegeheimnis; gespeichert wird nur der Hash
- Pflicht zum Ersetzen: `MussPasswortAendern` bezeichnet diese Pflicht, nicht das Passwort selbst

## Beziehungen

- wird vom [Superadmin](D00008-superadmin.md) beim Anlegen vergeben und dem [Benutzer](D00042-benutzer.md) mitgeteilt

## Wechselwirkungen

- I0019 „Benutzer anlegen“ speichert die Pflicht (`MussPasswortAendern = 1`), setzt sie bei der Anmeldung aber noch nicht durch.
- Erst I0017 „Vergebenes Passwort bei der Anmeldung ersetzen“ erzwingt den Wechsel, bevor weitere Seiten oder API-Aufrufe zugelassen werden; nach dem Wechsel gilt nur das neue Passwort.

## Vorkommen in Anforderungen

- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)

## Notizen / Quellen

- Abgrenzung: Kein Einmalpasswort, das schon durch die Anmeldung verbraucht ist; bis I0017 bleibt das vergebene Passwort trotz gespeicherter Pflicht gültig. Das spätere Neusetzen eines bestehenden Passworts ist I0020 „Passwort eines Benutzers neu setzen“, nicht die Erstvergabe.
- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), „Anmeldung → Benutzer“ und „Superadmin“; [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 5; R00012, „Funktionale Anforderungen“ und „Offene Fragen“; [Planung](../Planung/kanbane.md), Fertig-Kriterium zu I0017.
- Oberfläche (de): Für I0019 keine Maske; der Dialog zum Ersetzen folgt mit I0017 („Neues Passwort festlegen“ laut Planung).
