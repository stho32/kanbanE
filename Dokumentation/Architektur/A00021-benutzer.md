---
id: A00021
name: Benutzer
code: KanbanE.BL/Benutzer
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/
verwandt:
  - A00015
  - A00022
  - A00027
  - A00051
  - A00052
  - A00041
  - A00046
  - A00047
  - A00085
  - A00086
  - A00087
  - A00088
  - A00089
  - A00091
  - A00092
  - A00120
domaene: []
---

# Benutzer

## Verantwortung

Das Topic Benutzer besitzt Benutzer, Passwörter und Sitzungen samt dem Zustand „Instanz ohne Superadmin“; kein anderes Topic schreibt in seine Tabellen.

## Schnittstellen

- eingehend: `Einrichtung.Zustand()` und `Einrichtung.SuperadminFestlegen(passwort)` aus dem Host ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md)); `Sitzung.Aufloesen(wert)` je Anfrage; `Anmeldung.Anmelden(anmeldename, passwort)` und `Sitzung.Beenden(wert)` (I0014, [ADR-0012](../ADRs/0012-anmelden-und-abmelden.md))
- eingehend: `SuperadminNotweg` ([A00085](A00085-superadmin-notweg.md), I0010, [ADR-0035](../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md)) setzt auf dem Server das Passwort des Superadmins neu, beendet seine Sitzungen und vermerkt den Notweg in `BenutzerEreignis`
- eingehend (I0028): `ApiKeyAnlegen` und `Schluesselaufloesung` ([A00091](A00091-api-keys.md), [ADR-0042](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md)): Keys ausstellen und aus `Authorization: Bearer` zum Benutzer auflösen; Pflege der Keys und alle Instanzwege nur mit Sitzung
- eingehend: `Passwortaenderung` ([A00041](A00041-passwort-aendern.md), I0016, [ADR-0018](../ADRs/0018-eigenes-passwort-aendern.md))
- ausgehend: Tabellen `dbo.Benutzer` und `dbo.Sitzung` über [A00005 Datenzugriff](A00005-datenzugriff.md); Zeit und Zufall über Provider
- eingehend: `BenutzerAnlegen` ([A00051](A00051-benutzer-anlegen.md)) schreibt `dbo.Benutzer` in der Transaktion mit der Person ([A00052](A00052-personen.md))
- ausgehend (I0013): `Instanzrecht.DarfAblageFestlegen(benutzer)` (rein, `IstSuperadmin`) für [A00086 Ablageordner](A00086-ablageordner.md); `Einrichtung.Zustand()` bleibt der Zustand des Superadmin-Schritts
- ausgehend (I0022): `Instanzrecht.DarfSignalePflegen(benutzer)` (rein, `IstSuperadmin`) für [A00087 Signale](A00087-signale.md)
- ausgehend (I0023): `Instanzrecht.DarfKlassenvorgabePflegen(benutzer)` (rein, `IstSuperadmin`) für [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md)
- ausgehend (I0024): `Instanzrecht.DarfAnwendungsregisterPflegen(benutzer)` (rein, `IstSuperadmin`) für [A00089 Anwendungsregister](A00089-anwendungsregister.md)
- eingehend (I0020, I0021, ADR-0043): `Benutzer.SetzePasswort`, `Benutzer.MarkiereGeloescht`, `Sitzungen.BeendeAlle` für [A00092 Benutzerverwaltung](A00092-benutzerverwaltung.md) mit der Transaktion des Aufrufers; `dbo.Benutzer.GeloeschtAm` (Stilllegen, Zeile bleibt); Auflösung, Anmeldung und Sitzungssperre prüfen `GeloeschtAm IS NULL`, ein Gelöschter ist „unbekannt“ (Scheinhash)
- ausgehend: der aufgelöste Benutzer an [A00015 Rechte](A00015-rechte.md)
- Soll (I0032, [ADR-0072](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md)): `AngemeldeterBenutzer.Handelnde` (Person der Handlung neben dem Eigentümer; `PersonId` heißt dann `EigenePersonId`) aus [A00120 Handelnde Person](A00120-handelnde-person.md); Rechte lesen den Wert nie
- Soll (I0017, ADR-0045, Status Geplant): `Sitzung.Aufloesen` liest `Benutzer.MussPasswortAendern` mit (`GespeicherteSitzung`, `AngemeldeterBenutzer`, nie zwischengespeichert), wie die Key-Auflösung es schon tut; das Merkmal wird nur beim Anlegen und beim Neusetzen gesetzt (Neusetzen löscht in derselben Transaktion alle Sitzungen) und nur vom Wechsel unter der Pflicht ([A00041](A00041-passwort-aendern.md)) zurückgesetzt; Ist: Sitzungen tragen das Merkmal nie
- ausgehend: `GET /api/wer` liefert mit I0094 zusätzlich `kuerzel` (nur neue Felder); eine Frage „gibt es dieses Kürzel?“ für `Aufgaben` ([ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), Punkt 2); `AngemeldeterBenutzer` trägt `Id` (I0049) und `Kuerzel`
- ausgehend: je Anmeldeversuch `Fehlversuchsbremse.Buche` ([A00046](A00046-fehlversuchsbremse.md)) mit dem Schlüssel aus `Anmeldeschluessel.Aus` vor dem Hash und `Pruefplatz.BelegeAsync` ([A00047](A00047-pruefplatz.md)) um den Hash; Ergebnisse „gesperrt“ (Wartezeit) und „überlastet“ ([ADR-0019](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md))

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00052 Personen](A00052-personen.md) (Kürzel und Name leben dort, `Benutzer.PersonId`)
- [A00085 Superadmin-Notweg](A00085-superadmin-notweg.md) (Kind, geplant)
- [A00046 Fehlversuchsbremse](A00046-fehlversuchsbremse.md) (Kind)
- [A00047 Prüfplatz](A00047-pruefplatz.md) (Kind)
- [A00017 Konfiguration](A00017-konfiguration.md) (geplant)

## Entscheidungen

- [ADR-0072: Als Agent handeln — Wer-Kopf, handelnde Person neben dem Benutzer](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md) — Akzeptiert, 2026-12-11
- [ADR-0051: Anmeldung einrichten und entziehen — dieselbe Benutzerzeile an der Person, ein Zugangstor mit Grund, Rechte und Keys enden beim Entzug, Person bleibt aktiv](../ADRs/0051-anmeldung-einrichten-und-entziehen-gleiche-benutzerzeile-an-der-person-ein-zugangstor-mit-grund-rechte-und-keys-enden-person-bleibt-aktiv.md) — Akzeptiert, 2026-12-03
- [ADR-0045: Vergebenes Passwort ersetzen — Sperre für jeden Weg in der Anmeldepflicht, 403 `passwort.wechsel-erforderlich`, Pflichtseite, Keys gesperrt](../ADRs/0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md) — Akzeptiert, 2026-12-02
- [ADR-0043: Benutzerverwaltung im Browser — Liste und Suche getrennt, Passwort neu setzen, Löschen als Stilllegen, eigenes Topic](../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md) — Akzeptiert, 2026-12-01
- [ADR-0042: API-Key anlegen — Bearer-Schlüssel `kbe_`, nur SHA-256, einmalige Anzeige, Keys nur an gekennzeichneten Wegen](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md) — Akzeptiert, 2026-12-01
- [ADR-0035: Superadmin-Passwort per Befehl neu setzen](../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md) — Akzeptiert, 2026-12-01
- [ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md) — Akzeptiert, 2026-11-28
- [ADR-0018: Eigenes Passwort ändern — Weg, andere Sitzungen enden, nur Cookie-Sitzung](../ADRs/0018-eigenes-passwort-aendern.md) — Akzeptiert, 2026-11-28
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0019: Fehlversuche bremsen — Zähler je Benutzer im Prozessspeicher, vor dem Hash gebucht, Obergrenze gleichzeitiger Passwortprüfungen](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md) — Akzeptiert, 2026-11-28
- [ADR-0012: Anmelden und Abmelden — Scheinhash, neue Sitzung je Anmeldung, Anmeldepflicht als Vorgabe, Herkunftsprüfung für jede schreibende Anfrage](../ADRs/0012-anmelden-und-abmelden.md) — Akzeptiert, 2026-11-28
- [ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine; der Superadmin ist die Person `sa` der Art Mensch ([ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md)).

## Notizen / Quellen

Bausteine im Ordner: `Passwort` (PBKDF2-HMAC-SHA512, 210 000 Runden, Format `pbkdf2-sha512$runden$salz$hash`, Prüfung in konstanter Zeit, Neu-Hash-Bedarf), `Passwortregel` (12–128 Zeichen), `Einrichtung`, `Sitzung`, `Anmeldung` im Ordner `Anmelden/` (mit `Anmeldekandidat`, `Anmeldeergebnis`, `IPasswortverfahren`; I0014: ein Hash je Versuch, bei unbekanntem Namen gegen den beim Start erzeugten Scheinhash; neue Sitzung je Anmeldung, eine mitgesendete alte wird in derselben Transaktion gelöscht). Mit I0019: `Kuerzel` und `Name` wandern in `dbo.Person` ([A00052](A00052-personen.md)), `Benutzer` trägt `PersonId` und `AngelegtVonBenutzerId`; `MussPasswortAendern` wird beim Anlegen gesetzt (Durchsetzung I0017); `Instanzrecht.DarfBenutzerVerwalten` (rein, `IstSuperadmin`) liegt im Topic. Die Herkunftsregel liegt noch im Ordner `Benutzer/Herkunft/`, gehört aber nicht zu diesem Topic: sie ist der eigene Baustein [A00027 Herkunft](A00027-herkunft.md). Der Superadmin entsteht nur durch `Einrichtung` oder den Notweg I0010; „genau einer“ sichert ein gefilterter Unique-Index. Durchsetzung: Integrationstest „zwei parallele Einrichtungen → 200 und 409, eine Zeile“; Test „Passwort in keiner Protokollzeile“; Test „unbekannter Name und falsches Passwort → genau eine Hash-Prüfung, gleiche Antwort“; Unit-Test des Hash-Formats mit festem Salz.
