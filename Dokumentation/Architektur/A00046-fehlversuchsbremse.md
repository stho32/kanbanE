---
id: A00046
name: Fehlversuchsbremse
code: KanbanE.BL/Benutzer/Bremse
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Bremse/
verwandt:
  - A00022
  - A00047
domaene: []
---

# Fehlversuchsbremse

## Verantwortung

Die Fehlversuchsbremse zählt geprüfte Passwortversuche je Benutzer im Prozessspeicher und entscheidet, ob ein neuer Versuch gesperrt ist und wie lange.

## Schnittstellen

- eingehend: `Buche(schluessel)` aus `Anmeldung.AnmeldenAsync` ([A00021](A00021-benutzer.md)) und aus der Passwortänderung (I0016, [ADR-0018](../ADRs/0018-eigenes-passwort-aendern.md)); Antwort: gesperrt mit Wartezeit (ganze Sekunden, mindestens 1) oder eine `Buchung` mit `Erfolg()` (Eintrag löschen) und `Zuruecknehmen()` (Anzahl − 1, wenn der Versuch gar nicht geprüft wurde)
- ausgehend: Zeit über `TimeProvider`; nichts sonst — keine Datenbank, kein Zufall
- Schlüssel: Id des aufgelösten Benutzers, sonst der normalisierte Name (am Ende ohne Leerzeichen, Großbuchstaben)

## Abhaengigkeiten

- Keine; der Aufrufer ([A00021](A00021-benutzer.md), Host über [A00022](A00022-einrichtungssperre-und-sitzung-im-host.md)) bildet den Schlüssel und übersetzt „gesperrt“ in 429.

## Entscheidungen

- [ADR-0019: Fehlversuche bremsen](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Datenhoheit: der Zähler gehört allein diesem Baustein; er liegt nur im Prozessspeicher (Neustart hebt alle Sperren auf, gewollt). Wartezeit ab der 5. Buchung `min(900 s, 30 s · 2^(n−5))`; gezählt werden nur geprüfte Versuche (eine Abweisung wegen Sperre bucht nicht); Verfall `Wartezeit(n)` + 15 min nach der letzten Buchung, kein Verdrängen nach Größe; eine Sperre (`lock`), O(1) je Aufruf. Erster Test: feste Uhr, 5× `Buche` für `mi` → 5. mit Sperre 30 s, Anfrage innerhalb → gesperrt ohne Buchung, nach 30 s die 6. mit 60 s. Das Protokoll nennt nie den Namen (ADR-0012).
