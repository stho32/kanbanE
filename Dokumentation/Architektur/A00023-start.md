---
id: A00023
name: Start
code: KanbanE.BL/Start
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Start/
verwandt: []
domaene: []
---

# Start

## Verantwortung

Das Topic Start verweigert den Start mit festem Exit-Code samt einer Meldungszeile, sobald eine Voraussetzung fehlt.

## Schnittstellen

- eingehend: `Startvoraussetzungen.Pruefe(konfiguration)` aus `Program.cs`, nach der Konfiguration und den Zertifikaten, **vor** den Migrationen — heute die Port-Vorprobe (Exit 4), später weitere Vorprüfungen
- eingehend: `Startausgang.Abbilden(ausnahme)` aus dem `catch` in `Program.cs`; liefert Exit-Code und die eine Zeile für stderr, jede unbekannte Ausnahme wird Code 1
- ausgehend: die Port-Vorprobe über eine API-Klasse mit Interface (bindet den konfigurierten Endpunkt und gibt ihn sofort frei)
- Datentypen des Themas: `Startcode` (feste Liste 0–5), `StartVerweigertException` (Code, Zeile); sie werden von [A00017 Konfiguration](A00017-konfiguration.md), [A00018 Migrationen](A00018-migrationen.md) und [A00019 Zertifikate](A00019-zertifikate.md) geworfen

- eingehend (I0010, ADR-0035): der Einstieg `Sonderlauf` (mit I0005 für `--stammzertifikat`) erkennt auch `--superadmin-passwort` (ohne Wert; nie das Argument in der Meldung wiederholen), liefert die Argumente ohne den Sonderlauf-Schalter und verweigert zwei Sonderläufe zugleich mit Exit 2; die Ausführung ist [A00085 Superadmin-Notweg](A00085-superadmin-notweg.md)

## Abhaengigkeiten

- [A00017 Konfiguration](A00017-konfiguration.md) (geplant) — der Bindungstyp mit Adresse und Port
- Extern: Sockets des Betriebssystems für die Vorprobe

## Entscheidungen

- [ADR-0035: Superadmin-Passwort per Befehl neu setzen](../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md) — Akzeptiert, 2026-12-01 (Sonderlauf `--superadmin-passwort`: Schalter ohne Wert, Exit 2 bei Eingabe- und Zustandsfehlern, 5 bei unerreichbarer Datenbank)
- [ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md) — Akzeptiert, 2026-11-28
- [ADR-0004: Konfiguration aus Datei, Umgebungsvariablen und Argumenten](../ADRs/0004-konfiguration.md) — Akzeptiert, 2026-11-28 (Exit 2 und 4)
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28 (Exit 3)

## Offene Fragen

- Keine. Die Exit-Codes 6 und höher sind frei; neue Ursachen kommen am Ende dazu.

## Notizen / Quellen

Eigener Topic, weil die Liste der Exit-Codes quer zu Konfiguration, Zertifikaten und Migrationen liegt und an einem Ort stehen muss, den Tests und Skripte lesen (I0002). Der Kestrel-Fehler beim Binden (`IOException` mit `AddressInUseException`, die Webkenntnis) wird im Host gefiltert und über `StartVerweigertException` mit Code 4 weitergegeben. Tests in `KanbanE.BL.Tests/Start/` (Abbildung je Code und Zeile) und am Programm in `KanbanE.AcceptanceTests` (belegter Port auf leerer Datenbank: Exit 4, Journal leer).

**Befund Karte #235 (2026-12-05, Port-Vorprobe und TIME-WAIT):** Die Vermutung „Vorprobe bindet ohne `ReuseAddress`“ ist am Code und per Probe widerlegt. `Portprobe.BindeEchtKurz` (`Source/KanbanE.BL/Start/Portprobe.cs:94-104`) legt einen `Socket` an und ruft `Bind`; .NET setzt unter Linux vor jedem `Bind` selbst `SO_REUSEADDR` (strace: `setsockopt(SO_REUSEADDR,1)` vor `bind`, auch bei `SetSocketOption(ReuseAddress,false)`). Probe auf eigenem Port (.NET 10.0.100, Linux 6.14): Vorprobe für `127.0.0.1`, `localhost`, `0.0.0.0`, `::` und ein Kestrel-`Listen` binden einen Port mit TIME-WAIT auf der Serverseite (IPv4, IPv4-mapped, nach `kill -9` mit FIN-WAIT-2) ohne Fehler; ein echter Listener wird weiter mit Code 4 abgewiesen. Die Meldung `Port <p> auf <adresse> ist belegt.` entsteht an zwei Stellen (`Portprobe.cs:53`, `Webanwendung.cs:205-207`) und nennt weder Quelle noch Fehlernummer; die Ursache des beobachteten Falls ist daher offen.
