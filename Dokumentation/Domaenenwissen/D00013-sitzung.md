---
id: D00013
name: Sitzung
status: Aktiv
sprache: de
verwandt: [D00008, D00012, D00014, D00019, D00029, D00030, D00052]
gebiet: Zugang und Rechte
code: [Sitzung, dbo.Sitzung, Sitzung.Aufloesen, Sitzung.Beenden, NeueSitzung, IdHash]
---

# Sitzung

## Definition

Eine Sitzung ist die serverseitige Anmeldung eines Benutzers, die der Server über ein zufälliges Cookie erkennt; in der Datenbank liegt nur der SHA-256 des Cookie-Werts.

## ELI14

Eine Sitzung ist das „Angemeldet-Sein“ in einem Browser, das der Server kennt und wieder beenden kann.

## Bestandteile

- `dbo.Sitzung` mit `IdHash` (`CHAR(64)`, Primärschlüssel), `BenutzerId`, `Beginn`, `ZuletztGesehen`, `Ablauf`
- Cookie `__Host-kanbanE-sitzung` mit `Secure`, `HttpOnly`, `SameSite=Lax`, `Path=/`, ohne `Domain`

## Beziehungen

- gehört zu genau einem Benutzer
- entsteht durch die [Einrichtung](D00012-einrichtung.md) oder das Anmelden
- ist kein [API-Key](D00019-api-key.md); der Key ist eine eigene Form

## Wechselwirkungen

- jede Anmeldung stellt eine neue Sitzung aus und beendet die alte desselben Browsers; Sitzungen anderer Geräte bleiben
- 12 Stunden Leerlauf (gleitend), höchstens 7 Tage
- Abmelden löscht die Zeile auf dem Server; Passwortwechsel, Löschen und Neusetzen beenden die Sitzungen in derselben Transaktion
- fehlt sie an einem nicht anonymen [Weg](D00052-weg-api.md), antwortet die API 401 `anmeldung.erforderlich`
- ein [Fehlversuch](D00029-fehlversuch.md) und ein Versuch in der [Wartezeit](D00030-wartezeit.md) stellen keine Sitzung aus und senden kein `Set-Cookie`

## Vorkommen in Anforderungen

- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md)
- [R00005 Anmelden und abmelden](../../Anforderungen/R00005-anmelden-und-abmelden.md)
- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)
- [R00011 Fehlversuche bremsen](../../Anforderungen/R00011-fehlversuche-bremsen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Anmeldung → Benutzer“; [ADR-0010](../../Dokumentation/ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md), [ADR-0012](../../Dokumentation/ADRs/0012-anmelden-und-abmelden.md); [A00021](../../Dokumentation/Architektur/A00021-benutzer.md).
- Oberfläche (de): „angemeldet“, Aktion „Abmelden“.
- Nicht verwenden: „Token“ — der Cookie-Wert ist kein Bearer-Token; Abgrenzung [API-Key](D00019-api-key.md); „Login“ — die Quellen sagen Anmelden.
