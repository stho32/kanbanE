---
id: D00019
name: API-Key
status: Aktiv
sprache: de
verwandt: [D00013, D00018, D00010]
gebiet: Zugang und Rechte
---

# API-Key

## Definition

Ein API-Key ist ein von einem Benutzer angelegtes, nur gehasht abgelegtes Geheimnis, mit dem sich eine Automatisierung an der API ausweist; er erbt alle Rechte seines Benutzers auf jedem Board, auf dem dieser Rechte hat.

## ELI14

Ein API-Key ist ein Schlüssel, den ein Mensch für ein Programm ausstellt, damit es in seinem Namen mitarbeiten darf.

## Bestandteile

- Name, Hash, `BenutzerId`, Zeitpunkt der letzten Benutzung
- der Klartext, der nur einmal beim Anlegen gezeigt wird

## Beziehungen

- gehört zu genau einem Benutzer (0–n je Benutzer)
- wird von einem [Agenten](D00018-agent.md) benutzt
- ist keine [Sitzung](D00013-sitzung.md) und kein Benutzer

## Wechselwirkungen

- der Benutzer ist der Meister des Keys: er hat die Automatisierung erlaubt
- ein Widerruf macht ihn sofort ungültig; ein gelöschter Benutzer entwertet seine Keys
- `X-KanbanE-Wer` nennt bei jedem schreibenden Aufruf die handelnde Person; ohne Kopf handelt der Benutzer des Keys
- ein Agent darf damit nie mehr als sein Benutzer, an einigen Stellen weniger

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md) (der Key eines Agenten; Kriterium bei I0046)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „Anmeldung → API-Keys“ und „Identität“; Code entsteht mit I0028 — heute kein Bezeichner.
- Oberfläche (de): „API-Keys“ (Verwaltung der eigenen Keys).
- Abgrenzung: [Sitzung](D00013-sitzung.md) ist das Anmelden eines Menschen im Browser; [Agent](D00018-agent.md) ist die handelnde Person, der Key ihr Ausweis.
- Nicht verwenden: „Token“ — das ist die Sitzung; „Passwort“ — das ist das Geheimnis des Benutzers beim Anmelden.
