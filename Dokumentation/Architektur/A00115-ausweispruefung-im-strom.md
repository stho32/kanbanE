---
id: A00115
name: Ausweisprüfung im Ereignisstrom
code: KanbanE.BL/Benutzer/Ausweispruefung
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Sitzung.cs
  - Source/KanbanE.BL/Benutzer/Keys/Schluesselaufloesung.cs
  - Source/KanbanE.BL/Benutzer/Keys/ApiKeyRepository.cs
  - Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs
verwandt:
  - A00081
  - A00091
  - A00110
  - A00111
domaene:
  - D00019
  - D00018
---

# Ausweisprüfung im Ereignisstrom

## Verantwortung

Der Baustein beantwortet für einen offenen Strom, ob der Ausweis des Halters noch gilt — Sitzung oder Key an einem Ort, ohne Vermerk und ohne Zwischenspeicher —, damit ein Widerruf, ein gelöschter Benutzer oder eine neue Passwortpflicht die einzige Verbindung beenden, die einen Ausweis überlebt.

## Schnittstellen

- eingehend: `Ausweispruefung.PruefeOhneVermerkAsync(benutzer, ct)` aus dem Strom ([A00081](A00081-ereignisstrom-endpunkt.md)), bei jedem Herzschlag und bei jedem Weckruf `recht.*`; Ergebnis: der frische `AngemeldeterBenutzer` oder der Grund `sitzung` | `key`
- ausgehend: `Sitzung.PruefeOhneVermerkAsync(idHash)` (Bestand) für `Zugang.Sitzung`; neu `Schluesselaufloesung.PruefeAsync(keyId, ct)` für `Zugang.Key`: eine Abfrage über `KeyId` (`UQ_ApiKey_KeyId`) mit derselben Spaltenliste wie die Auflösung, Benutzer nicht gelöscht, Widerruf im Code entschieden; **kein** Nutzungsvermerk ([A00110](A00110-letzte-nutzung-der-api-keys.md)), **kein** Zwischenspeicher (Invariante ADR-0062, [A00091](A00091-api-keys.md))
- unbekannter `Zugang` ⇒ `ArgumentOutOfRangeException` (fail-closed)
- Reihenfolge der Prüfung im Strom und Teil der Zusage: Ausweis → `MussPasswortAendern` (Grund `passwortpflicht`) → Sichtbarkeit (Grund `recht`); ein Schlussrahmen `zugriff.beendet` nur für `recht`, also nur bei lebendem Ausweis

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Eltern), [A00091 API-Keys](A00091-api-keys.md), [A00081 Ereignisstrom-Endpunkt](A00081-ereignisstrom-endpunkt.md), [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0068: Ereignisstrom mit Key](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md) — Akzeptiert, 2026-12-08 (I0238)

## Offene Fragen

- Keine. Entschieden (PO, 2026-12-08, `AI-Team/po-entscheidungen.md` #264 I0238 (1)–(3)): nur das Öffnen zählt als Nutzung; Weckrufe ohne Inhalt bis zum nächsten Herzschlag hingenommen; neue Passwortpflicht beendet auch Key-Ströme.

## Notizen / Quellen

**Ist** (main 90f3551d): der Herzschlag prüft nur die Sitzung über `IdHash`; ein Key (`IdHash` leer) würde sofort mit Grund `sitzung` enden. **Soll**: ein Ort, zwei Zugänge; `.AuchMitKey()` am Strom folgt erst nach dieser Prüfung (Reihenfolge im Bau: Prüfung, Umbau des Endpunkts mit unverändertem Sitzungsverhalten, Freigabe).

Erster Test (Einheit mit Naht, ohne Datenbank): Sitzungsnaht liefert Benutzer ⇒ Ergebnis Benutzer, Key-Naht unberührt; Zugang Key, Naht liefert `null` (widerrufen oder Benutzer gelöscht) ⇒ Grund `key`; Zugang Key mit `MussPasswortAendern` ⇒ Benutzer mit gesetztem Merkmal (der Endpunkt beendet); unbekannter Zugang ⇒ Ausnahme; Zähler: genau eine Abfrage je Aufruf, null Vermerke. Integration gegen SQL Server: `PruefeAsync` für aktiven, widerrufenen, gelöschten Eigentümer. Ersetzte Provider: Sitzungs- und Key-Naht, Uhr. Betrieb: ein Konfigurationsfeld `Herzschlag` (Sekunden, Standard 20, Spanne 1–60, Prüfung beim Start, Quellen Datei, `KANBANE_HERZSCHLAG`, Befehlszeile; Zeile #264 I0238 (4), ADR-0068 Entscheidung; in der Betriebsdoku nicht beworben), gelesen von [A00017 Konfiguration](A00017-konfiguration.md), sonst kein Start- oder Gesundheitsschritt; Fehlerpfad Datenbank nicht erreichbar im Herzschlag ⇒ Ausnahme beendet den Strom (Bestand der Sitzungsprüfung), Grund `abgebrochen` bzw. Fehlerzeile des Hosts.
