---
id: X00006
name: Konfiguration und Geheimnisse
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: "Konfigurationszugriff über `Microsoft.Extensions.Configuration`; Zugangsdaten nie im Repository (ADR-0004)"
betrifft:
  - A00002
  - A00003
  - A00005
  - A00017
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Konfiguration/
  - Dokumentation/ADRs/0004-konfiguration.md
---

# Konfiguration und Geheimnisse

## Hausantwort

Eine Konfiguration aus Datei, Umgebungsvariablen und Argumenten, beim Start einmal gelesen und geprüft, mit klarem Vorrang; Geheimnisse (Datenbank-Passwort) stehen nie im Repository ([ADR-0004](../../ADRs/0004-konfiguration.md)).

## Systemantwort

- Ein Bindungstyp `Konfiguration` mit `datenbank`, `adresse`, `port`, `log-ordner`, `log-stufe` und den späteren Grenzwerten.
- Vorrang: Argumente > Umgebungsvariablen (`KANBANE_*`) > Datei > Vorgabe.
- Prüfung beim Start mit Exit-Code 2 und einer Zeile je Verstoß; keine halb angenommene Konfiguration.
- Geheimnisse: nur in `kanbanE.json` (Dateirechte des Eigentümers) oder Umgebungsvariablen; nie im Repository, nie im Protokoll, nie in einer Fehlermeldung.
- Kryptomaterial: `zertifikate/ca.key` und `zertifikate/server.key` sind Geheimnisse desselben Ranges — Dateirechte `0600`, Ordner `0700`, nie im Protokoll, nie in einer Antwort; ausgeliefert wird nur `ca.pem` ([ADR-0008](../../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md)).
- Der Ablageordner steht **nicht** in der Konfiguration: der Superadmin vermerkt ihn in der Datenbank (I0013, [ADR-0036](../../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md)); die Konfiguration nennt nur die Orte, die er nie sein darf (Zertifikats-, Log-Ordner, Konfigurationsdatei).

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Test „gleicher Schlüssel in drei Quellen — Argument gewinnt"; Test „ungültiger Port — Exit 2"; Review-Punkt „keine Verbindungszeichenkette in Log oder Antwort"; Review-Punkt „`ca.key`/`server.key` mit `0600`, Ordner `0700`, kein Schlüssel in Log oder Antwort".

Soll nach [ADR-0050](../../ADRs/0050-git-remotes-register-mit-id-zuordnungen-je-anwendung-klon-adresse-aus-basis-und-pfad-beim-lesen-keine-zugangsdaten-lesen-mit-key.md) (#203): Adressen im Register der Git-Remotes tragen nie Zugangsdaten — eine Basis mit Userinfo bei `https://` oder `…:…@` wird mit 400 `remote.basis-zugangsdaten` abgewiesen, Basis und Pfad stehen nie im Protokoll; der Zugang zum Remote liegt bei den Schlüsseln des Agenten, nicht in kanbanE. Durchsetzung: Grammatik-Tabelle als Einheitstest, Review-Punkt des security-reviewer.
