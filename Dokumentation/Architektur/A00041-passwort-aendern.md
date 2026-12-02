---
id: A00041
name: Passwort ändern
code: KanbanE.BL/Benutzer/Aendern
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Aendern/
  - Source/KanbanE.Web/Anmeldung/
verwandt:
  - A00022
  - A00027
domaene: []
---

# Passwort ändern

## Verantwortung

Die Komponente ändert das Passwort des angemeldeten Benutzers nach Prüfung des bisherigen und beendet dessen andere Sitzungen in derselben Transaktion.

## Schnittstellen

- eingehend: `Passwortaenderung.AendernAsync(benutzerId, aktuellerIdHash, bisheriges, neues)` aus dem Host; `PUT /api/wer/passwort` `{bisheriges, neues}` → 204, 400 `passwort.zu-kurz` | `passwort.zu-lang` | `passwort.bisheriges-falsch`, 413 `anfrage.zu-gross`, 415, 403 `anmeldung.sitzung-erforderlich` (Key)
- Soll (I0017, ADR-0045, Status Geplant): `AendernAsync` bekommt die Pflicht aus der aufgelösten Sitzung (`mussWechseln`); unter der Pflicht ist `neues` gleich `bisheriges` 400 `passwort.unveraendert` (vor Bremse und Hash), das `UPDATE` setzt `MussPasswortAendern = 0` in derselben Anweisung wie den Hash, und die Transaktion schreibt `benutzer.passwort-ersetzt` in `BenutzerEreignis`; der Weg ist unter der Pflicht frei (`.AuchBeiPasswortpflicht()`); Ist: das Merkmal bleibt nach dem Ändern gesetzt
- ausgehend: `IBenutzerRepository.AendereHashUndBeendeAndereSitzungenAsync` über [A00005](A00005-datenzugriff.md); `IPasswortverfahren` (ein Hash je Änderung)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (`Passwort`, `Passwortregel`, `Sitzung`)
- [A00022](A00022-einrichtungssperre-und-sitzung-im-host.md) — Authentifizierung liefert Benutzer-Id und Sitzungs-IdHash
- [A00046 Fehlversuchsbremse](A00046-fehlversuchsbremse.md) und [A00047 Prüfplatz](A00047-pruefplatz.md) (I0015): `AendernAsync` bucht vor dem Hash (Schlüssel: Id des Benutzers, derselbe Zähler wie die Anmeldung), belegt einen Prüfplatz um beide Hashes; Ausgänge „gesperrt“ (429 `passwort.warten`) und „überlastet“ (503 `passwort.ueberlastet`)

## Entscheidungen

- [ADR-0045: Vergebenes Passwort ersetzen](../ADRs/0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md) — Akzeptiert, 2026-12-02
- [ADR-0018: Eigenes Passwort ändern](../ADRs/0018-eigenes-passwort-aendern.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Umgesetzt mit Karte #16; mit I0015 zählt ein falsches bisheriges Passwort im Zähler der Fehlversuchsbremse mit ([A00046](A00046-fehlversuchsbremse.md), [A00047](A00047-pruefplatz.md)). Durchsetzung: Test „nach der Änderung gilt bei Anmeldung nur das neue“; „falsches bisheriges → 400, altes gilt weiter, Sitzungen unverändert“; „andere Sitzung desselben Benutzers tot, eigene lebt, Sitzung eines zweiten Benutzers lebt“; Haken zwischen Prüfung und Schreiben (Hash geändert → `bisheriges-falsch`, nichts gelöscht); `THROW` nach dem `UPDATE` → Rollback beider; genau ein Hash je Änderung, keiner bei verletzter Regel; Körper 16 KiB + 1 mit Content-Length und chunked → 413; Passwort in keiner Protokollzeile.
