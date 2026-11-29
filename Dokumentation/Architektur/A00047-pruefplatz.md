---
id: A00047
name: Prüfplatz
code: KanbanE.BL/Benutzer/Pruefplatz
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Pruefplatz/
verwandt:
  - A00046
  - A00022
domaene: []
---

# Prüfplatz

## Verantwortung

Der Prüfplatz begrenzt die gleichzeitigen Passwortprüfungen (Hash-Rechnungen) auf die Hälfte der Kerne, damit eine Flut falscher Versuche die Antwortzeit der Angemeldeten nicht über die Schranke treibt.

## Schnittstellen

- eingehend: `BelegeAsync()` und die Erweiterung `BelegeOderNimmZurueckAsync(buchung)` (nimmt den Versuch zurück, wenn kein Platz frei wird oder der Aufrufer abbricht) aus `Anmeldung` und der Passwortänderung ([A00021](A00021-benutzer.md)); Antwort: ein Platz (freigeben nach dem Hash) oder keiner nach der Belegfrist von 1 s — der Aufrufer meldet dann 503 mit `Retry-After: 1`
- ausgehend: Kernzahl beim Start, Belegfrist über `TimeProvider`

## Abhaengigkeiten

- [A00046 Fehlversuchsbremse](A00046-fehlversuchsbremse.md): nur der Typ `Buchung` in der Erweiterung `BelegeOderNimmZurueckAsync`; der Platz selbst (`BelegeAsync`) kennt die Bremse nicht. Die Gegenrichtung gibt es nicht.

## Entscheidungen

- [ADR-0019: Fehlversuche bremsen](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

`SemaphoreSlim` mit `max(1, Kernzahl / 2)` Plätzen, asynchron wartend (kein Pool-Faden gehalten); die Belegfrist über `CancellationTokenSource(TimeSpan, TimeProvider)`, damit ein Test sie mit fester Uhr treibt. Ein Platz umfasst bei der Anmeldung `Stimmt` und, bei veralteten Runden, `Hashe`, bei der Passwortänderung `Stimmt` und `Hashe` des neuen Passworts. Eine Abweisung wegen Sperre braucht keinen Platz. Erster Test: `N` Plätze belegt, der `N+1`. erhält nach 1 s (feste Uhr) `null`, nach Freigabe gibt es wieder einen Platz. Betrieb: kein Wert in der Konfiguration; bei Überlast Zeilen `anfrage.abgewiesen` mit Grund `anmeldung.ueberlastet` bzw. `passwort.ueberlastet`.
