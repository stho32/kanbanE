---
id: A00091
name: API-Keys
code: KanbanE.BL/Benutzer/Keys
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Keys/
  - Source/KanbanE.Web/Benutzer/
  - Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs
verwandt:
  - A00022
  - A00041
  - A00046
  - A00062
  - A00092
  - A00115
  - A00120
domaene:
  - D00019
  - D00018
---

# API-Keys

## Verantwortung

Die Komponente stellt API-Keys aus, speichert nur ihren Hash und löst einen Schlüssel aus dem Kopf einer Anfrage zum angemeldeten Benutzer auf; kein anderer Baustein sieht Klartext oder Hash.

## Schnittstellen

- eingehend: `ApiKeyAnlegen.AnlegenAsync(aufrufer, rohangaben, ct)` → `Angelegt(schluessel, …) | Ungueltig(code) | NameVergeben | ZuViele`; `POST /api/wer/keys` und `GET /api/wer/keys` aus dem Host (A00003), nur mit Sitzung ([ADR-0042](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md))
- eingehend: `Schluesselaufloesung.AufloesenAsync(wert, ct)` → `AngemeldeterBenutzer` (Art `Key`, `KeyId`) oder nichts, aus `Anmeldepflicht` ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md)); Formprüfung (47 Zeichen, Präfix `kbe_`) vor jeder Abfrage
- ausgehend: Tabelle `dbo.ApiKey` und der Lesezugriff auf `dbo.Benutzer` im Topic über [A00005 Datenzugriff](A00005-datenzugriff.md); Zufall über `IZufall`, Zeit über `TimeProvider`; kein Aufruf in andere Topics
- Soll (I0017, ADR-0045): ein Key, dessen Benutzer `MussPasswortAendern` trägt, löst auf (das Merkmal steht in `Keybenutzer`), wird aber von der Sperre in `Anmeldepflicht` an jedem Weg außer `GET /api/wer` mit 403 `passwort.wechsel-erforderlich` abgewiesen; ein Key entsteht nie unter der Pflicht (Anlegen ist nur mit Sitzung und gesperrt); nach dem Wechsel gelten dieselben Keys wieder
- `ZuletztBenutztAm`: siehe A00110
- später: Löschen mit dem Benutzer (I0021, gleiche Transaktion)

- eingehend (I0021, ADR-0043): `WiderrufeAlle(tx, benutzerId, zeit)` setzt `WiderrufenAm` an allen aktiven Keys eines gelöschten Benutzers (Zeilen bleiben, Liste „0 gültig“); die Auflösung prüft zusätzlich `Benutzer.GeloeschtAm IS NULL`, ein Key eines Gelöschten ist 401 auch ohne Widerruf; `ZaehleGueltigeJeBenutzer(ids)` für die Spalte der Benutzerliste
- Soll (I0029, [ADR-0062](../ADRs/0062-api-key-widerrufen-eine-markierung-statt-loeschen-delete-an-api-wer-keys-id-nur-mit-sitzung-und-nur-eigene-keys-ein-404-fuer-fremd-und-unbekannt-sofort-wirksam-ohne-zwischenspeicher-bestaetigung-in-der-oberflaeche.md)): `DELETE /api/wer/keys/{id}` nur mit Sitzung (ein Key bekommt 403, auch für sich selbst) und nur für eigene Keys; ein Statement setzt `WiderrufenAm` mit Eigentum und „noch aktiv“ im `WHERE`; 204 (auch erneut), ein byte-gleiches 404 `key.unbekannt` für fremd, unbekannt und keine GUID; Zeile bleibt, Name wird frei, Liste zeigt „widerrufen“; Verweis nur per `KeyId`; Körper wird nie gelesen
- **Invariante (ADR-0062)**: die Auflösung nutzt **keinen** Zwischenspeicher; je Anfrage eine Abfrage, ein Widerruf wirkt mit dem Commit; Grund im Protokoll `key.widerrufen` (Abfrage ohne Filter auf `WiderrufenAm`, Entscheidung im Code), nach außen ein 401. Ereignisstrom: ab I0238 ([ADR-0068](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md)) mit Key; der Herzschlag prüft den Key über `Schluesselaufloesung.PruefeAsync(keyId)` ([A00115](A00115-ausweispruefung-im-strom.md)), ohne Vermerk und ohne Zwischenspeicher

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Eltern; gleiche Datenhoheit wie Sitzung)
- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0062: API-Key widerrufen](../ADRs/0062-api-key-widerrufen-eine-markierung-statt-loeschen-delete-an-api-wer-keys-id-nur-mit-sitzung-und-nur-eigene-keys-ein-404-fuer-fremd-und-unbekannt-sofort-wirksam-ohne-zwischenspeicher-bestaetigung-in-der-oberflaeche.md) — Akzeptiert, 2026-12-08
- [ADR-0068: Ereignisstrom mit Key](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md) — Akzeptiert, 2026-12-08 (I0238: Herzschlag prüft Keys, Schlussgrund `key`, Komponente [A00115](A00115-ausweispruefung-im-strom.md))
- [ADR-0064: Mit API-Key aufrufen](../ADRs/0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md) — Akzeptiert, 2026-12-08 (I0031: Datenwege mit Key, Rechte des Eigentümers, Strom; Komponente [A00111](A00111-key-zugang-an-den-datenwegen.md))
- [ADR-0045: Vergebenes Passwort ersetzen — Sperre für jeden Weg in der Anmeldepflicht, 403 `passwort.wechsel-erforderlich`, Pflichtseite, Keys gesperrt](../ADRs/0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md) — Akzeptiert, 2026-12-02
- [ADR-0042: API-Key anlegen](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md) — Akzeptiert, 2026-12-01

## Offene Fragen

- Ein Key des Superadmin trägt nie die Instanzwege — Empfehlung ja (ADR-0042, Frage 1).
- Obergrenze 20 aktive Keys je Benutzer — Empfehlung ja (Frage 2).
- Keine Keys mit eingeschränktem Umfang — Empfehlung ja (Frage 3).
- Notweg widerruft die Keys des Superadmin — Empfehlung ja, eigene Anforderung nach I0029 (Frage 4).
- Seite nach Artboard D0005, API zuerst — Empfehlung ja (Frage 5).
- I0029 (ADR-0062, PO-Fragen mit Empfehlung): Superadmin widerruft keine fremden Keys einzeln (nein); Widerruf endgültig (ja); widerrufene Keys unbegrenzt in der Liste (ja, bis sie stören); Widerruf unter Passwortpflicht gesperrt (ja); Bestätigungsdialog (ja).

## Notizen / Quellen

Datenhoheit: `dbo.ApiKey` gehört allein dieser Komponente im Topic Benutzer. Schlüssel `kbe_` + 43 Zeichen Base64Url (256 Bit), nur SHA-256 hex in `SchluesselHash`, Klartext nie gespeichert und nur in der Antwort des Anlegens. Alle Fehlschläge der Auflösung sind nach außen **ein** 401; der Grund steht nur im Protokoll. Betriebsfragen: kein neuer Start- oder Gesundheitsschritt; Konfiguration keine (Obergrenze und Längen sind Konstanten); Fehlerpfad Datenbank nicht erreichbar ⇒ 500 `server.fehler` wie an jedem Weg (PO 2026-12-08; 503 bleibt der Flut vorbehalten). Erster Test: `Schluesselwert` (rein: Länge, Präfix, Zeichen, gleicher Zufall ⇒ gleicher Hash), dann `ApiKeyAnlegen` gegen SQL Server (Obergrenze und Name im Wettlauf), dann Akzeptanz über den API-Treiber. Planung: WBS I0028–I0032.
