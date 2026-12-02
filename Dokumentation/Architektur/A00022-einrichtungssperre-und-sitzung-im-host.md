---
id: A00022
name: Einrichtungssperre und Sitzung im Host
code: KanbanE.Web/Einrichtung
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Einrichtung/
  - Source/KanbanE.Web/Anmeldung/
verwandt:
  - A00021
  - A00027
  - A00086
domaene: []
---

# Einrichtungssperre und Sitzung im Host

## Verantwortung

Die Komponente hält vor dem Routing eine Instanz ohne Superadmin auf den Einrichtungsweg und übersetzt das Cookie einer Sitzung an der Systemgrenze in einen aufgelösten Benutzer.

## Schnittstellen

- eingehend: jede HTTP-Anfrage (Middleware vor Authentifizierung und Rechten)
- eingehend: `POST /api/einrichtung/superadmin` mit dem Passwort; Antwort 200 und Sitzungs-Cookie, oder 409 `einrichtung.abgeschlossen`, oder 400 bei verletzter Passwortregel
- eingehend: `POST /api/sitzung` (anmelden: 200 und Cookie, oder 401 `anmeldung.fehlgeschlagen`, gleich für unbekannten Namen und falsches Passwort) und `DELETE /api/sitzung` (abmelden: 204, Cookie abgelaufen) ([ADR-0012](../ADRs/0012-anmelden-und-abmelden.md))
- eingehend: `PUT /api/wer/passwort` (Passwort ändern, nur mit Cookie-Sitzung; [A00041](A00041-passwort-aendern.md), [ADR-0018](../ADRs/0018-eigenes-passwort-aendern.md))
- eingehend, Fehlerwege der Anmeldung: gesperrt → 429 `anmeldung.warten` mit `wartezeitSekunden` und `Retry-After`, ohne Platz → 503 `anmeldung.ueberlastet` mit `Retry-After: 1` ([ADR-0019](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md)); gleich für bekannte und unbekannte Namen
- eingehend (I0013, ADR-0036): `POST /api/einrichtung/ablage` mit `{pfad}` — 200 `{pfad}` (aufgelöster Pfad), 400 `anfrage.ungueltig | ablage.pfad-ungueltig | ablage.nicht-vorhanden | ablage.kein-ordner | ablage.nicht-erlaubt | ablage.nicht-schreibbar`, 401, 403 `recht.fehlt` (nur Superadmin mit Cookie-Sitzung), 409 `einrichtung.offen | ablage.bereits-festgelegt`, 413, 415; Fachlogik in [A00086](A00086-ablageordner.md)
- eingehend (I0018, ADR-0037): `GET /api/zertifikat` ist in jedem Einrichtungsschritt frei und anonym (Eintrag in `FreigegebeneWege`); die Fachlogik liegt in [A00019](A00019-zertifikate.md)
- Soll (I0017, ADR-0045, Status Geplant): die Sperre der Passwortpflicht liegt in `Anmeldepflicht` nach Auflösung und Key-Test: trägt der aufgelöste Benutzer `MussPasswortAendern` und der Weg nicht `.AuchBeiPasswortpflicht()` (frei: nur `GET /api/wer`, `PUT /api/wer/passwort`; anonyme Wege erreichen die Prüfung nicht), antwortet der Host 403 `passwort.wechsel-erforderlich` vor dem Lesen eines Körpers; `GET /api/wer` nennt `mussPasswortAendern`; Ist: die Sitzungsauflösung liest das Merkmal nicht, kein Weg prüft es
- ausgehend: `Einrichtung.Zustand()`, `SuperadminFestlegen`, `Sitzung.Aufloesen` aus [A00021 Benutzer](A00021-benutzer.md); `Einrichtungsstand.LiesAsync()` aus [A00016 Instanz](A00016-instanz.md) für die Sperre

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md)
- [A00027 Herkunft](A00027-herkunft.md) — die Regel hinter `Herkunftspruefung`
- [A00003 Host und API](A00003-host-und-api.md)

## Entscheidungen

- [ADR-0045: Vergebenes Passwort ersetzen](../ADRs/0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md) — Akzeptiert, 2026-12-02
- [ADR-0037: Stammzertifikat herunterladen](../ADRs/0037-stammzertifikat-herunterladen-anonymer-get-api-zertifikat-ueber-dieselbe-operation-in-jedem-einrichtungsschritt-frei-no-store-und-link-auf-der-anmeldeseite.md) — Akzeptiert, 2026-12-01
- [ADR-0036: Ablageordner festlegen](../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md) — Akzeptiert, 2026-12-01
- [ADR-0018: Eigenes Passwort ändern](../ADRs/0018-eigenes-passwort-aendern.md) — Akzeptiert, 2026-11-28
- [ADR-0019: Fehlversuche bremsen — Zähler je Benutzer im Prozessspeicher, vor dem Hash gebucht, Obergrenze gleichzeitiger Passwortprüfungen](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md) — Akzeptiert, 2026-11-28
- [ADR-0012: Anmelden und Abmelden — Scheinhash, neue Sitzung je Anmeldung, Anmeldepflicht als Vorgabe, Herkunftsprüfung für jede schreibende Anfrage](../ADRs/0012-anmelden-und-abmelden.md) — Akzeptiert, 2026-11-28
- [ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Die Sperre kennt drei Schritte ([ADR-0036](../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md)): `offen` (kein Superadmin, wie unten), `ablage` (Superadmin da, kein Ordner vermerkt: zusätzlich frei `POST`/`DELETE /api/sitzung`, `GET /api/wer` und `POST /api/einrichtung/ablage`, alles andere 409 `einrichtung.ablage-fehlt`), `abgeschlossen` (keine Sperre; der Ordner-Endpunkt antwortet 409 `ablage.bereits-festgelegt`). Ein späterer Wegfall des Ordners schaltet nie in `ablage` zurück. Im Modus „offen“ passieren nur `GET /api/instanz`, die API-Beschreibung, `GET /api/zertifikat`, der Einrichtungsendpunkt und die eingebetteten Dateien der Oberfläche; alles andere unter `/api/` erhält 409 `einrichtung.offen`. Cookie `__Host-kanbanE-sitzung`, `HttpOnly`, `SameSite=Lax`, `Secure`; `Origin`-Prüfung bei schreibenden Anfragen. Anmeldepflicht als Vorgabe: jeder Weg unter `/api/` verlangt Sitzung oder Key (sonst 401 `anmeldung.erforderlich`), anonym ist nur, was am Endpunkt gekennzeichnet ist (`POST`/`DELETE /api/sitzung` — Abmelden ohne Sitzung 204, Instanz, API-Beschreibung, Stammzertifikat, im Modus „offen“ die Einrichtung; nach abgeschlossener Einrichtung ist sie nicht mehr anonym: 401 ohne Sitzung, 409 mit Sitzung); die Oberfläche folgt dem 401, es gibt keine Weiterleitung durch den Server. `Origin`-Prüfung gilt für jede schreibende Anfrage ohne Key, auch Anmeldung und Einrichtung. Der Ordner `Anmeldung/` trägt `Anmeldepflicht`, `Anonymitaet`, `Herkunftspruefung`, `Sitzungscookie`, `Sitzungsendpunkt`, `Anmeldeendpunkt` und `Werantwort`; Die Endpunkte lesen ihren JSON-Körper über `Jsonanfrage` aus dem Root des Hosts ([A00003](A00003-host-und-api.md)). Reihenfolge der Abweisungen im Host: 409 Einrichtung, 403 `herkunft.unzulaessig`, 401, 403 `anmeldung.sitzung-erforderlich`, 403 `passwort.wechsel-erforderlich` (Soll, ADR-0045), dann die Rechte des Weges. `Herkunftspruefung` ruft nur die Regel aus [A00027](A00027-herkunft.md). Keine Fachregel und kein SQL im Host (Grenzregel). Durchsetzung: Test „leere Datenbank → `GET /api/boards` 409, `GET /api/instanz` 200 mit `einrichtung: offen`“; Test „nach der Einrichtung zweiter Aufruf 409“; Test „alle Endpunkte ohne Sitzung abtasten: 401 außer den gekennzeichneten“; Test „Anmeldung mit fremdem Origin → 403 ohne Set-Cookie“; Test „nach dem Abmelden mit dem alten Cookie → 401“ (alle in `AnmeldenUndAbmeldenTests`).
