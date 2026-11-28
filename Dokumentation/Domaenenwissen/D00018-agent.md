---
id: D00018
name: Agent
status: Aktiv
sprache: de
verwandt: [D00008, D00010, D00019, D00040, D00042]
gebiet: Zugang und Rechte
code: [Personenart.Agent, agent, X-KanbanE-Wer, X-KanbanE-Instanz, Zusatzregeln]
---

# Agent

## Definition

Ein Agent ist eine Person der Art `agent`, die über die API mit dem API-Key eines Benutzers arbeitet und dabei nie mehr darf als dieser Benutzer, an einigen Stellen aber weniger.

## ELI14

Ein Agent ist eine Maschine, die wie ein Mitarbeiter über die Schnittstelle mitarbeitet — mit den Rechten ihres Menschen, aber nicht mehr.

## Bestandteile

- [Person](D00040-person.md) mit eigenem [Kürzel](D00041-kuerzel.md), Name und Art Agent (API-Wert `agent`)
- die handelnde Person im Kopf `X-KanbanE-Wer`
- optional eine selbst gewählte Kennung im Kopf `X-KanbanE-Instanz` (z. B. für Reservierungen)

## Beziehungen

- ist eine Person, kein [Benutzer](D00042-benutzer.md) und kein [API-Key](D00019-api-key.md)
- arbeitet mit dem Key eines Benutzers und erbt dessen [Rechte auf Boards](D00010-recht.md)
- die Software Factory ist ein Agent wie jeder andere

## Wechselwirkungen

- die Agentenregeln gelten zusätzlich zu den Rechten des Keys: WIP-Grenze (409), Spalten mit Eigentümer `human` (403), Board-Einstellungen (403)
- ein Agent darf ein Board anlegen, ändert aber dessen Einstellungen nie
- jeder Benutzer legt Agenten an und legt sie still; einen Menschen legt nur der Superadmin still
- „Ziehen“ reserviert eine Karte 24 Stunden für die Instanzkennung

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md) (der Key eines Agenten; Kriterium bei I0046)
- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md) (Abgrenzung zur Person der Art Mensch)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „Personen“, „Identität“, „Board → Regeln für Agenten“ und „Agenten“; [ADR-0007](../../Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md); [A00015](../../Dokumentation/Architektur/A00015-rechte.md).
- Zielbezeichner `Personenart.Agent`: R00012, „Grobentwurf“.
- Abgrenzung: Der Agent ist die handelnde Person; der [API-Key](D00019-api-key.md) ist das Geheimnis, mit dem er sich ausweist, und gehört dem Benutzer.
- Nicht verwenden: „Bot“, „Roboter“.
