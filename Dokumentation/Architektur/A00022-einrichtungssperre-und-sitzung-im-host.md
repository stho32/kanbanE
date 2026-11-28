---
id: A00022
name: Einrichtungssperre und Sitzung im Host
code: KanbanE.Web/Einrichtung
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Einrichtung/
  - Source/KanbanE.Web/Anmeldung/
verwandt:
  - A00021
domaene: []
---

# Einrichtungssperre und Sitzung im Host

## Verantwortung

Die Komponente hält vor dem Routing eine Instanz ohne Superadmin auf den Einrichtungsweg und übersetzt das Cookie einer Sitzung an der Systemgrenze in einen aufgelösten Benutzer.

## Schnittstellen

- eingehend: jede HTTP-Anfrage (Middleware vor Authentifizierung und Rechten)
- eingehend: `POST /api/einrichtung/superadmin` mit dem Passwort; Antwort 200 und Sitzungs-Cookie, oder 409 `einrichtung.abgeschlossen`, oder 400 bei verletzter Passwortregel
- ausgehend: `Einrichtung.Zustand()`, `SuperadminFestlegen`, `Sitzung.Aufloesen` aus [A00021 Benutzer](A00021-benutzer.md)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (geplant)
- [A00003 Host und API](A00003-host-und-api.md)

## Entscheidungen

- [ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Im Modus „offen“ passieren nur `GET /api/instanz`, die API-Beschreibung, der Einrichtungsendpunkt und die eingebetteten Dateien der Oberfläche; alles andere unter `/api/` erhält 409 `einrichtung.offen`. Cookie `__Host-kanbanE-sitzung`, `HttpOnly`, `SameSite=Lax`, `Secure`; `Origin`-Prüfung bei schreibenden Anfragen. Keine Fachregel und kein SQL im Host (Grenzregel). Durchsetzung: Test „leere Datenbank → `GET /api/boards` 409, `GET /api/instanz` 200 mit `einrichtung: offen`“; Test „nach der Einrichtung zweiter Aufruf 409“.
