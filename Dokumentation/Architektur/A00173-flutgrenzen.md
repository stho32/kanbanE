---
id: A00173
name: Flutgrenzen
code: KanbanE.BL/Flut
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Ereignisse/Stromplaetze.cs
  - Source/KanbanE.BL/Boards/Info/Infotakt.cs
  - Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs
  - Source/KanbanE.Web/Anmeldung/Bremsantwort.cs
verwandt:
  - A00003
  - A00047
  - A00081
  - A00037
domaene: []
---

# Flutgrenzen

## Verantwortung

Die Flutgrenzen halten einen einzelnen Key (höchstens N Anfragen in jedem Zeitraum von 1 s) und einen einzelnen Benutzer (höchstens M offene Ereignisströme, davon höchstens K über Keys) unter ihrer Grenze, damit die übrigen Keys weiter bedient werden und ein Agent dem Menschen desselben Benutzers nicht alle Live-Ströme nehmen kann; darüber antwortet kanbanE 503 mit `Retry-After`.

## Schnittstellen

- eingehend: `Taktgrenze<TSchluessel>.Pruefe(schluessel) → bool` aus der Anmeldepflicht ([A00003](A00003-host-und-api.md)) mit der `KeyId` des aufgelösten Ausweises, nach dem Ausweis und vor Wer-Kopf, Körper und Handler; Prüfen und Eintragen atomar; eine abgewiesene Anfrage trägt nichts ein (kein Strafkasten)
- eingehend: `Stromplaetze.Belege(benutzerId, zugang, out offen)` und `Gib(benutzerId, zugang)` aus dem Ereignisstrom-Endpunkt ([A00081](A00081-ereignisstrom-endpunkt.md)); `Stromplaetze` zählt je Benutzer **nach Zugang** (Sitzung/Key, aus `AngemeldeterBenutzer.Zugang`, nicht aus dem Wer-Kopf): gesamt höchstens M, davon alle Keys zusammen höchstens K (Reserve für Sitzungen M − K); beide Grenzen kommen als Parameter statt als Konstante; Entscheiden und Eintragen unter einer Sperre
- eingehend: die Einstellungen `key-anfragen-je-sekunde` (Standard 20, 1–1000), `benutzer-stroeme` (Standard 10, 1–100) und `benutzer-key-stroeme` (Standard 7, 1 bis `benutzer-stroeme`) aus der Startkonfiguration; ungültig, auch Key-Grenze über Gesamtgrenze → Start verweigert (Exit-Code Konfiguration), kein „aus“
- ausgehend: die Antwort 503, `Retry-After: 1`, `{"fehler":"anfrage.zu-viele"}` über dieselbe Funktion wie `Bremsantwort.Ueberlastet`; die Zeile `anfrage.abgewiesen status=503 grund=…` über `Abweisung.Merke` ([A00037](A00037-abweisungsprotokoll.md)); die Gründe stehen in **einer** Liste `Flutgruende` (`anfrage.zu-viele`, `strom.zu-viele`), die I0008 liest
- ausgehend: Zeit nur über `TimeProvider.GetTimestamp()` und `GetElapsedTime` (monoton)

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md) — die Stelle (Anmeldepflicht) und die Antwortform; keine Rückrichtung: die Grenze kennt weder HTTP noch Keys, nur einen Schlüssel
- [A00081 Ereignisstrom-Endpunkt](A00081-ereignisstrom-endpunkt.md) — nutzt die Stromplätze

## Entscheidungen

- [ADR-0115: Flut begrenzen — gleitendes Fenster je Key nach dem Ausweis, ein 503 ohne Orakel, Grenzen als Startkonfiguration](../ADRs/0115-flut-begrenzen-gleitendes-fenster-je-key-nach-dem-ausweis-vor-wer-kopf-und-koerper-ein-503-ohne-orakel-grenzen-als-startkonfiguration-stromgrenze-wird-einstellung-sitzungen-ungezaehlt.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- PO 2026-12-15: Sitzungen ungezählt, keine Summe je Benutzer, keine Grenze für ungültige Keys (Fragen 1–3: nein, Schwächen (a)–(c) getragen); Strom-Reserve ja (Frage 4). Die Zahlen 20, 10 und 7 sind Hypothese bis zur Messreihe.
- `Infotakt` (je Board eine Setzung je Sekunde) ist derselbe Mechanismus mit N = 1; Umzug bei Berührung, nicht in I0047. Die Plätze der Textlesung aus Karte #66 (2 je Benutzer, 4 gesamt) und `Stromplaetze` sind dasselbe Muster „Platzgrenze je Schlüssel“; zusammenführen, sobald beide auf `main` stehen.

## Notizen / Quellen

**Erster Test Strom:** `Stromplaetze` mit (10, 7): 7 Key-Belegungen → wahr, die 8. falsch; Sitzung → wahr (8 von 10); 2 weitere Sitzungen → wahr, die 11. gesamt falsch; `Gib` mit Key, dann Key → wahr, wieder die 8. falsch. Ersetzt: nichts (reine Zählung). **Erster Test:** `Taktgrenze` mit N = 20 und gestellter Uhr: 20 Aufrufe für Schlüssel A → wahr, der 21. → falsch; Schlüssel B → wahr; Uhr +999 ms → A falsch, +1000 ms → A wahr; 1000 abgewiesene Aufrufe verlängern nichts. Ersetzt: nur die Uhr (`TimeProvider`). **Betrieb:** Start — ungültiger Wert verweigert den Start, die Zeile `flut.grenzen` nennt die gültigen Werte; Gesundheit — keine eigene (kein Zustand außerhalb des Prozesses); Fehlerpfad — 503 und eine Zeile je Abweisung (I0008 verdichtet); Wachstum — nur Keys mit gültigem Ausweis, Aufräumen je Minute; Zeit — monoton, kein Zeitzonen- oder Zeitumstellungsproblem. **Herkunft:** `dialog` für die Wahl (Betreiber-Entscheidung 2026-11-28 zu den Zahlen); die Zahlen sind Hypothese bis zur Messreihe.

## Änderung

| Datum | Änderung | Grund |
|---|---|---|
| 2026-12-15 | `Stromplaetze` zählt nach Zugang (gesamt, davon Keys); dritte Einstellung `benutzer-key-stroeme`; Verantwortung und offene Fragen nachgezogen | PO-Entscheidung #47 I0047 (4), ADR-0115 Festlegung 9 |
