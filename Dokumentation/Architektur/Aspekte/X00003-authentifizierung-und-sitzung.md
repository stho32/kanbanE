---
id: X00003
name: Authentifizierung und Sitzung
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00003
  - A00015
  - A00021
  - A00022
  - A00051
  - A00027
  - A00041
  - A00046
  - A00047
  - A00085
  - A00091
  - A00092
  - A00150
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/
  - Source/KanbanE.Web/Anmeldung/
---

# Authentifizierung und Sitzung

## Hausantwort

Keine — die .NET-Vorlagen des Hauses decken CLI-Werkzeuge und Dienste ab, nicht eine Weboberfläche mit Anmeldung im LAN.

## Systemantwort

Entschieden in [ADR-0010](../../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) und [ADR-0012](../../ADRs/0012-anmelden-und-abmelden.md) (mit I0012, weil dort schon die erste Sitzung entsteht):

- Passwörter: PBKDF2-HMAC-SHA512, 210 000 Runden, Salz je Passwort, Format mit Parametern im Wert; Länge 12–128 Zeichen.
- Sitzung im Browser: serverseitig in `dbo.Sitzung`, Cookie `__Host-kanbanE-sitzung` mit 32 zufälligen Byte (nur der SHA-256 liegt in der Datenbank), `HttpOnly`, `SameSite=Lax`, `Secure`; 12 Stunden Leerlauf, höchstens 7 Tage; bei schreibenden Anfragen `Origin`-Prüfung.
- Neusetzen oder Ändern des Passworts und Löschen des Benutzers beenden dessen Sitzungen in derselben Transaktion; beim eigenen Ändern ([ADR-0018](../../ADRs/0018-eigenes-passwort-aendern.md)) bleibt nur die aufrufende Sitzung, ein falsches bisheriges Passwort ist 400 (nie 401), und der Weg gilt nur mit Cookie-Sitzung, nicht mit Key.
- Anmelden und Abmelden ([ADR-0012](../../ADRs/0012-anmelden-und-abmelden.md)): `POST`/`DELETE /api/sitzung`; ein Hash je Versuch, bei unbekanntem Namen gegen einen Scheinhash (gleiche Zeit, gleiche 401-Antwort); neue Sitzung je Anmeldung; Abmelden löscht die Sitzung serverseitig; Anmeldepflicht als Vorgabe unter `/api/` mit gekennzeichneten anonymen Wegen; `Origin`-Prüfung für jede schreibende Anfrage ohne Key.
- Fehlversuche bremst I0015 ([ADR-0019](../../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md)): ab dem 5. Fehlversuch je Benutzer (Schlüssel: Id, bei unbekanntem Namen der normalisierte Name) Sperre 30 s, verdoppelt bis 15 min, 429 `anmeldung.warten` ohne Hash; der Versuch wird vor dem Hash gebucht; Obergrenze gleichzeitiger Prüfungen halbe Kernzahl, sonst 503 mit `Retry-After`; Zähler im Prozessspeicher, auch für die Passwortänderung (I0016); API-Keys (I0028) sind eine eigene Form, erben die Rechte ihres Benutzers; `X-KanbanE-Wer` nennt die handelnde Person.
- API-Keys ([ADR-0042](../../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md), I0028): `Authorization: Bearer kbe_…` (256 Bit, nur SHA-256 in `dbo.ApiKey`, Klartext einmal in der Antwort des Anlegens); der Kopf ist der einzige Ausweis, kein Rückfall auf das Cookie, ein Key setzt nie ein Cookie; jede Falschheit (Form, unbekannt, widerrufen, Benutzer weg) ist **ein** 401; ein Weg ist für Keys zu, bis er `.AuchMitKey()` trägt (sonst 403 `anmeldung.sitzung-erforderlich`) — damit sind Passwort, `benutzt`, die Pflege der Keys und alle Instanzwege des Superadmin nur mit Sitzung; nie im Protokoll, auch kein Teil; Herkunftsprüfung und fehlendes CORS unverändert
- Widerruf eines Keys ([ADR-0062](../../ADRs/0062-api-key-widerrufen-eine-markierung-statt-loeschen-delete-an-api-wer-keys-id-nur-mit-sitzung-und-nur-eigene-keys-ein-404-fuer-fremd-und-unbekannt-sofort-wirksam-ohne-zwischenspeicher-bestaetigung-in-der-oberflaeche.md), I0029, Soll): `DELETE /api/wer/keys/{id}` nur mit Sitzung und nur eigene Keys, ein byte-gleiches 404 für fremd und unbekannt; die Key-Auflösung hat keinen Zwischenspeicher, der Widerruf wirkt mit dem Commit
- Nach abgeschlossener Einrichtung ist `POST /api/einrichtung/superadmin` nicht mehr anonym (401 ohne Sitzung, 409 mit Sitzung); `DELETE /api/sitzung` ist anonym und idempotent (ohne Sitzung 204).
- Benutzer anlegen ([ADR-0020](../../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md)): ein vom Superadmin vergebenes Passwort setzt `MussPasswortAendern` (Durchsetzung I0017); Anmeldename nur ASCII-Buchstaben, Ziffern, `.`, `_`, `-` (die Kollation setzt `ß` = `ss`); ein Hash je Anlegen, nie vor dem Recht.
- Notweg auf dem Server ([ADR-0035](../../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md)): `kanbanE --superadmin-passwort` fragt das Passwort zweimal ohne Echo (Terminal) oder liest zwei Zeilen von der Standardeingabe, nie als Argument oder Umgebungswert; Regel 12–128 wie überall; bedingungsloser Hash-Austausch, alle Sitzungen des Superadmins enden, Zeile `benutzer.passwort-notweg` in `BenutzerEreignis`, alles in einer Transaktion; kein HTTP-Weg, keine Protokolldatei, läuft neben der Instanz; die Zugriffsgrenze ist der Zugang zu Konfiguration und Datenbank.
- Zugangsentzug ([ADR-0043](../../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md), I0020, I0021): Passwort neu setzen durch den Superadmin beendet **alle** Sitzungen des Benutzers und setzt `MussPasswortAendern` (Keys bleiben); Löschen ist Stilllegen (`GeloeschtAm`), beendet Sitzungen, widerruft Keys, entzieht Rechte, legt die Person still — alles in einer Transaktion; ein Gelöschter ist für Auflösung, Anmeldung (Scheinhash, gleiche Antwort) und Sitzungsanlage „unbekannt"; der Superadmin ist weder löschbar noch über die Verwaltung setzbar (409), sein Weg bleibt Notweg oder eigenes Ändern; offene Ströme enden am nächsten Herzschlag.
- Anmeldung einrichten und entziehen ([ADR-0051](../../ADRs/0051-anmeldung-einrichten-und-entziehen-gleiche-benutzerzeile-an-der-person-ein-zugangstor-mit-grund-rechte-und-keys-enden-person-bleibt-aktiv.md), #199, #200): Zugang ist an **einem** Tor zu — `GeloeschtAm` wird `ZugangEndeteAm` mit Grund `Zugangsende` (1 gelöscht, 2 entzogen); Entziehen beendet Sitzungen, widerruft Keys, entzieht Rechte, lässt die Person aktiv; Einrichten legt die Benutzerzeile an der bestehenden Person an (oder öffnet das Tor eines Entzogenen) mit `MussPasswortAendern`; alte Keys, Sitzungen und Rechte leben nie wieder auf. Durchsetzung: Abtasttest „jede SQL über `dbo.Benutzer` filtert `ZugangEndeteAm IS NULL` oder steht mit Grund in der Ausnahmeliste“.
- Passwortpflicht ([ADR-0045](../../ADRs/0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md), I0017, Soll): solange `MussPasswortAendern` gilt, ist jeder nicht anonyme Weg außer `GET /api/wer` und `PUT /api/wer/passwort` mit Sitzung wie mit Key 403 `passwort.wechsel-erforderlich` (Freigabe als Metadatum `.AuchBeiPasswortpflicht()`, zu, bis gekennzeichnet; geprüft in `Anmeldepflicht` nach dem Key-Test, vor jedem Körper); das Merkmal wird bei jeder Auflösung gelesen; der Wechsel setzt es zusammen mit dem Hash zurück, verlangt ein neues Passwort ungleich dem vergebenen (400 `passwort.unveraendert`) und beendet die anderen Sitzungen; die Oberfläche zeigt eine Pflichtseite statt jeder Route.
- Eine Instanz ohne Superadmin sperrt alles außer Instanz, API-Beschreibung, Einrichtung und Oberflächendateien (409 `einrichtung.offen`).
- Sitzungsende in der Oberfläche ([ADR-0095](../../ADRs/0095-sitzungsende-der-oberflaeche-ein-tor-mit-anmeldung-der-verwirf-funktionen-und-speicherpraefixe-statt-neuladen-ein-abtasttest-liest-das-ganze-dom-und-den-speicher-mit-fremden-markern.md), [A00150](../A00150-sitzungsende-der-oberflaeche.md), #301, Vorgeschlagen): Abmelden, Ablauf und jedes 401 gehen durch **ein** Tor, das vor dem Anmeldeformular allen Zustand des Browsers verwirft (DOM auch versteckt, Modulvariablen, boardbezogene Speicherschlüssel); Durchsetzung: Abtasttest mit fremden Markern über das ganze DOM und den Speicher.

## Abweichungen

Keine. Die Durchsetzung (Makro) trägt `AnmeldenUndAbmeldenTests` (Acceptance, `Source/KanbanE.AcceptanceTests/Testfaelle/Benutzer/`) mit Abtastung aller Wege ohne Sitzung, fremdem Origin, totem Cookie nach dem Abmelden und gleicher Antwort für unbekannten Namen und falsches Passwort; die Einrichtung deckt `SuperadminFestlegenTests`, die Herkunftsregel `HerkunftsregelTests` (`Source/KanbanE.BL.Tests/Benutzer/Herkunft/`). Keys (I0028): Abtasttest über die Routentabelle (jeder Weg ist anonym, nur Sitzung oder auch Key; die Liste der Key-Wege ist ein Diff), Marke-Test im Protokoll, Test mit Cookie plus ungültigem Key (401). Durchsetzung der Bremse (Makro: kein Passwortweg ohne Buchung): Abtasttest über alle Wege, die ein Passwort prüfen (`POST /api/sitzung` und `PUT /api/wer/passwort`), gesperrt → 0 Hash-Aufrufe. Durchsetzung der Passwortpflicht (Makro: unter der Pflicht ist alles zu): Abtasttest über die Routentabelle mit Benutzer unter Pflicht (freie Menge fest = {`GET /api/wer`, `PUT /api/wer/passwort`}, sonst 403 `passwort.wechsel-erforderlich` mit Sitzung und Key, Körper ungelesen, Positivkontrolle ≥ 20 Wege), Test über die SQL-Texte (`MussPasswortAendern = 1` nur mit `DELETE FROM dbo.Sitzung` in derselben Transaktion bzw. beim Anlegen, `= 0` nur im Wechsel), Mutantenprobe „Sperre aus → Abtasttest rot“.

## Offene Fragen

- Keine.

## Notizen / Quellen

WBS I0014–I0018, I0028–I0032; Leitplanke 15 (nur HTTPS, `Secure`-Cookie). Durchsetzung (Makro): Test „Cookie ohne `Secure`/`HttpOnly` wird nie gesetzt“; Test „abgemeldete oder abgelaufene Sitzung → 401“; Test „Passwort in keiner Protokollzeile“; Review-Punkt „kein Passwort im Klartext in Antwort oder Fehler“.
