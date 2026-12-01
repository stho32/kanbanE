---
id: A00017
name: Konfiguration
code: KanbanE.BL/Konfiguration
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Konfiguration/
verwandt: []
domaene: []
---

# Konfiguration

## Verantwortung

Das Topic Konfiguration stellt die geprüfte Konfiguration der Instanz aus Datei, Umgebungsvariablen, Argumenten bereit.

## Schnittstellen

- eingehend: `KonfigurationLeser.Lies(string[] argumente)` einmal beim Start aus `Program.cs` ([A00003](A00003-host-und-api.md))
- ausgehend: die Datei `kanbanE.json` bzw. `--konfiguration <pfad>` über die API-Klasse `Konfigurationsdatei` (Interface plus Implementierung)
- ausgehend: Umgebungsvariablen `KANBANE_*` und die Kommandozeile, je über eine eigene API-Klasse
- Ergebnis: der Bindungstyp `Konfiguration` oder ein Startfehler mit Schlüssel und Grund (`StartVerweigertException` mit Code 2, [A00023 Start](A00023-start.md))

## Abhaengigkeiten

- [A00023 Start](A00023-start.md) (geplant) — Exit-Code 2 und Meldungszeile
- Extern: Dateisystem (Konfigurationsdatei), Prozessumgebung, Kommandozeile

## Entscheidungen

- [ADR-0004: Konfiguration aus Datei, Umgebungsvariablen und Argumenten](../ADRs/0004-konfiguration.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001. Der Schlüssel `ablage` aus ADR-0004 wird **nicht gebaut**: der Ablageordner steht in der Datenbank ([ADR-0036](../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md), [A00086](A00086-ablageordner.md)); die Startprüfung „Ablageordner beschreibbar“ entfällt, ein Wegfall wird gemeldet (I0009), nicht verweigert.

## Notizen / Quellen

Der Host reicht `args` nur durch; gelesen, gebunden und geprüft wird in diesem Topic (`Direkter Runtime-Zugriff` gibt es nicht, C03: Datei, Umgebung und Kommandozeile sind API-Klassen mit Interface). `KanbanE.BL` referenziert dafür `Microsoft.Extensions.Configuration.*` und `.Binder` selbst — .NET-Extensions, kein ASP.NET Core ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md)). Der Bindungstyp bleibt ein bibliotheksgebundenes Adaptermodell an der Grenze (C04) und wird vor dem Verlassen in das eigene unveränderliche Modell abgebildet, falls die Bibliothek das nicht zulässt. Unit-Tests in `KanbanE.BL.Tests/Konfiguration/`: Vorrang Argument > Umgebungsvariable > Datei > Vorgabe, ungültiger Port → Exit 2.
