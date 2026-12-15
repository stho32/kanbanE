---
id: A00003
name: Host und API
code: KanbanE.Web
ebene: Komponente
eltern: A00002
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.Web/
  - Source/KanbanE.Web/Jsonanfrage.cs
  - Source/KanbanE.Web/ApiBeschreibung.cs
  - Source/KanbanE.Web/ApiWege.cs
verwandt: []
domaene: []
---

# Host und API

## Verantwortung

Die Host-Komponente bildet die Systemgrenze nach außen, an der jede HTTP-Anfrage aufgelöst, protokolliert, in die einheitliche Fehlerform übersetzt, an genau eine Integration der Fachlogik übergeben wird.

## Schnittstellen

- eingehend: HTTP(S) je Endpunkt unter `/api/`; eingebettete Dateien für alles andere
- eingehend: `GET /api/instanz` liefert Adresse und Version (I0001), später den Zustand von Datenbank und Ablageordner (I0009)
- eingehend: `POST /api/boards` `{titel}` → 201 mit `Location: /api/boards/<slug>` und `{slug, titel, spalten, nummernkreis, recht}`, 400/409 mit `{fehler}`; Ressource ist das Board unter seinem Slug, Lesen später `GET /api/boards/{slug}` und `GET /api/boards?q=&seite=` ([ADR-0013](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), I0049)
- eingehend: `GET /api/boards?q=<text>&seite=&proSeite=` → 200 `{boards: [{slug, titel}], weiter}`, Treffer in Titel oder Slug unter den sichtbaren Boards; `q` zusammen mit `sortierung` oder über 100 Codepunkte ist 400 `{fehler}`; ein `GET` ohne Körper, der Suchtext steht nie im Protokoll ([A00053](A00053-boardsuche.md), [ADR-0021](../ADRs/0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md), I0051)
- eingehend: `POST /api/benutzer` `{anmeldename, kuerzel, name, passwort}` → 201 `{anmeldename, kuerzel, name, art}` ohne `Location`; nur der Superadmin (403 vor dem Lesen des Körpers), 400/409 mit `{fehler}` ([A00051](A00051-benutzer-anlegen.md), [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md))
- eingehend (geplant, [ADR-0046](../ADRs/0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md)): `GET /api/boards/{slug}/rechte`, `PUT`/`DELETE /api/boards/{slug}/rechte/{kuerzel}` — nur Sitzung, nur Administrator des Boards und Superadmin ([A00096](A00096-rechte-verwalten.md))
- eingehend (geplant, [ADR-0043](../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md)): `GET /api/benutzer` (Superadmin), `PUT /api/benutzer/{kuerzel}/passwort`, `DELETE /api/benutzer/{kuerzel}`, `GET /api/benutzer/{kuerzel}/verlauf` — nur Sitzung, nur Superadmin ([A00092](A00092-benutzerverwaltung.md)); `GET /api/benutzer-suche?q=` für jeden Angemeldeten mit Sitzung oder Key (nicht unter `/api/benutzer/suche`: `suche` ist ein gültiges Kürzel)
- eingehend: `GET /api/boards?sortierung=zuletzt&proSeite=`, `GET /api/boards/{slug}?kartenProSpalte=`, `GET /api/boards/{slug}/spalten/{id}/karten?nach=&limit=` und `POST /api/boards/{slug}/benutzt` (204, ohne Körper, `MaxRequestBodySize = 0`) ([A00028](A00028-board-ansehen.md), [A00029](A00029-boardnutzung.md), [ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), I0050); nicht sichtbar oder nicht vorhanden: gleiche 404 `board.nicht-gefunden`
- eingehend: `POST /api/aufgaben` `{titel, board, zustaendige?, spalte?}` → 201 `{id, nummer, titel, board, spalte, zustaendige}` (kein `Location` bis I0035), 400 `titel.ungueltig | board.fehlt | spalte.ungueltig | zustaendige.unbekannt | zustaendige.ungueltig`, 401, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 413 `anfrage.zu-gross` (Körper höchstens 16 KiB, `Jsonanfrage`); Ressource ist die Aufgabe, das Board ein Feld ([A00031](A00031-aufgaben.md), [ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), I0094)
- eingehend (geplant, [ADR-0110](../ADRs/0110-naechste-karte-ziehen-board-sperre-zuerst-lock-freier-vorfilter-versuch-je-kandidat-aus-adr-0099-zustaendig-ist-der-aufrufer-204-wenn-nichts-frei-ist-ein-weg-im-topic-aufgaben.md)): `POST /api/boards/{slug}/ziehen` `{von, nach?}` mit Kopf `X-KanbanE-Instanz` → 200 `{aufgabe, von, nach, reservierung}`, `204` ohne Körper (nichts frei), 400 `anfrage.ungueltig | spalte.ungueltig | spalte.keine-folge | instanz.ungueltig | instanz.fehlt`, 401, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 413 `anfrage.zu-gross`, 415 `anfrage.kein-json`; nur mit Key oder Sitzung, Wirkung `board`/`bearbeiten` ([A00166](A00166-aufgabe-ziehen.md))
- eingehend: `POST /api/boards/{slug}/bewegen` `{aufgabe, spalte, index?}` → 200 `{bewegt, aufgabe, von, nach}` (ohne Position), 400 `aufgabe.ungueltig | spalte.ungueltig | index.ungueltig`, 401, 403 `recht.fehlt`, 404 `board.nicht-gefunden | aufgabe.nicht-gefunden`, 413 `anfrage.zu-gross` (Körper höchstens 16 KiB, `Jsonanfrage`; Grenzprobe `Content-Length: 16385` und chunked 1 MiB), kein 409 bis I0044; `index` 0-basiert ohne die bewegte Karte, fehlend = oben ([A00055](A00055-karte-bewegen.md), [ADR-0022](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), I0062)
- eingehend: `GET /api/openapi.json` (OpenAPI 3.1), `GET /api/endpunkte` (knappe Liste `{endpunkte: [{methode, pfad, anonym, zusammenfassung}]}`) und `GET /api` (lesbare Seite) ohne Anmeldung, aus einem Dokument, einmal gebaut ([A00062](A00062-api-beschreibung.md), [ADR-0024](../ADRs/0024-api-beschreibung-lesen-openapi-aus-der-routentabelle-eigenes-metadatum-einmal-gebaut-und-seite-ohne-fremdcode.md), I0033)
- eingehend (I0013, ADR-0036): `POST /api/einrichtung/ablage` `{pfad}` → 200 `{pfad}`, 400/401/403/409 mit `{fehler}` — nur der Superadmin mit Cookie-Sitzung; `GET /api/instanz` nennt im Feld `einrichtung` `offen | ablage | abgeschlossen` ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md), [A00086](A00086-ablageordner.md))
- eingehend: `POST`/`DELETE /api/sitzung` und `POST /api/einrichtung/superadmin` — Endpunkte in [A00022](A00022-einrichtungssperre-und-sitzung-im-host.md); die Anmeldepflicht gilt für jeden Weg unter `/api/`, anonym ist nur Gekennzeichnetes ([ADR-0012](../ADRs/0012-anmelden-und-abmelden.md))
- eingehend (geplant, ADR-0030): `GET /api/ereignisse?board=<slug>` als `text/event-stream` (Weckrufe ohne Inhalt, Herzschlag alle 20 s, höchstens 10 Ströme je Benutzer, 503 mit `Retry-After`, 404 für nicht sichtbare Boards) — [A00081](A00081-ereignisstrom-endpunkt.md), Verteiler [A00080](A00080-ereignisverteiler.md); Richtung nach [ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md)
- eingehend (geplant, ADR-0030): `GET /api/boards/{slug}/info` → 200 `{text, version, geaendertAm, geaendertVon}`, `PUT /api/boards/{slug}/info` `{text, version?}` → 200 wie `GET`, 400 `info.text-ungueltig | info.text-zu-lang | info.version-ungueltig`, 401, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 409 `info.veraltet`, 413 `anfrage.zu-gross` (Körper über 128 KiB), 415 `anfrage.kein-json`, 503 `info.zu-schnell` mit `Retry-After: 1` — [A00079](A00079-board-info.md)
- eingehend (geplant, [ADR-0044](../ADRs/0044-personen-im-browser-liste-und-suche-fuer-jeden-angemeldeten-als-zwei-wege-im-topic-personen-maske-plus-person-auf-der-seite-personen.md)): `GET /api/personen?q=&art=&seite=&proSeite=` → 200 `{eintraege: [{kuerzel, name, art, mitBenutzer}], seite, proSeite, gesamt}` und `GET /api/personen-suche?q=` → 200 `{treffer: [{kuerzel, name, art, mitBenutzer}], mehr}` (höchstens 20) für jeden Angemeldeten mit Sitzung oder Key, 400 `lesen.*`, kein 403 ([A00094](A00094-personen-lesen.md)); die Suche liegt nicht unter `/api/personen/suche`, weil `suche` ein gültiges Kürzel ist
- ausgehend: je Anfrage genau eine Integration in [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md); Authentifizierung an [A00015 Rechte](A00015-rechte.md) delegiert
- ausgehend: Protokollzeilen über den Aspekt [X00001 Logging und Diagnose](Aspekte/X00001-logging-und-diagnose.md)

## Abhaengigkeiten

- [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md)
- [A00005 Datenzugriff](A00005-datenzugriff.md) — nur mittelbar, über die Integrationen der Fachlogik
- [A00015 Rechte](A00015-rechte.md)
- [A00022 Einrichtungssperre und Sitzung im Host](A00022-einrichtungssperre-und-sitzung-im-host.md)
- [A00080 Ereignisverteiler](A00080-ereignisverteiler.md) (geplant) und [A00081 Ereignisstrom-Endpunkt](A00081-ereignisstrom-endpunkt.md) (geplant) — der Strom aus ADR-0007, mit ADR-0030 gebaut
- [A00062 API-Beschreibung](A00062-api-beschreibung.md) (geplant) — die drei Beschreibungswege und das Metadatum an jedem Endpunkt
- [A00019 Zertifikate](A00019-zertifikate.md) (geplant) — das Serverzertifikat für den Kestrel-Endpunkt
- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00023 Start](A00023-start.md) (geplant) — Exit-Codes und Port-Vorprobe
- [A00036 Protokollzeile](A00036-protokollzeile.md) (geplant) und [A00037 Abweisungsprotokoll](A00037-abweisungsprotokoll.md) (geplant)
- [A00173 Flutgrenzen](A00173-flutgrenzen.md) (geplant) — Takt je Key in der Anmeldepflicht, Stromplätze je Benutzer

## Entscheidungen

- [ADR-0073: Einheitliche Fehlerform — ein Körper `{fehler}`, ein Erzeugungsort, keine Framework-Bindung an Wegen, ein Allquantor-Test über alle Wege](../ADRs/0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md) — Akzeptiert, 2026-12-11
- [ADR-0079: Punkt-Segmente im Pfad — eine Sperre am Rand auf dem Rohziel, 400 `pfad.ungueltig`](../ADRs/0079-punktsegmente-im-pfad-eine-sperre-am-rand-auf-dem-rohziel-vor-jeder-anderen-pruefung-400-pfad-ungueltig-fuer-jede-adresse-ein-allquantor-test-ueber-alle-wege.md) — Akzeptiert, 2026-12-11 ([A00129](A00129-punktsegmentsperre.md))
- [ADR-0052: Texteingaben härten — JSON-Tür vor jedem Feldzugriff, eine Einzeilerregel im Topic Fremdtext, Abtastung über jeden Weg mit Körper](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md) — Akzeptiert, 2026-12-03
- [ADR-0024: API-Beschreibung lesen — OpenAPI 3.1 aus der Routentabelle mit eigenem Metadatum, einmal gebaut, Seite ohne Fremdcode](../ADRs/0024-api-beschreibung-lesen-openapi-aus-der-routentabelle-eigenes-metadatum-einmal-gebaut-und-seite-ohne-fremdcode.md) — Akzeptiert, 2026-11-30
- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29
- [ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md) — Akzeptiert, 2026-11-28
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0003: Oberfläche eingebettet, nur REST und Ereignisstrom](../ADRs/0003-oberflaeche-eingebettet.md) — Akzeptiert, 2026-11-28
- [ADR-0004: Konfiguration aus Datei, Umgebungsvariablen und Argumenten](../ADRs/0004-konfiguration.md) — Akzeptiert, 2026-11-28
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0008: Zertifikatsablage, SAN-Liste und TLS-Prüfung der Treiber](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md) — Akzeptiert, 2026-11-28 (ergänzt ADR-0005)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28 (Projekt `KanbanE.Web`)

- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) — Akzeptiert, 2026-11-28
- [ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md) — Akzeptiert, 2026-11-28

- [ADR-0021: Board wechseln — Suche über sichtbare Boards, Sichtbarkeit als Quelle der Abfrage, Combobox im Popover](../ADRs/0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md) — Akzeptiert, 2026-11-29
- [ADR-0012: Anmelden und Abmelden](../ADRs/0012-anmelden-und-abmelden.md) — Akzeptiert, 2026-11-28 (Anmeldepflicht und Herkunftsprüfung als Middleware des Hosts)
- [ADR-0017: Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28
- [ADR-0030: Info-Bereich am Board — ein Text je Board ohne Historie, Version statt Sperre, eigener Markdown-Renderer, live über den gemeinsamen Ereignisstrom, Lage je Betrachter](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30 (Weg `…/info`, Strom-Kern im Host)
- [ADR-0115: Flut begrenzen — gleitendes Fenster je Key nach dem Ausweis, ein 503 ohne Orakel](../ADRs/0115-flut-begrenzen-gleitendes-fenster-je-key-nach-dem-ausweis-vor-wer-kopf-und-koerper-ein-503-ohne-orakel-grenzen-als-startkonfiguration-stromgrenze-wird-einstellung-sitzungen-ungezaehlt.md) — Akzeptiert, 2026-12-15 ([A00173](A00173-flutgrenzen.md))

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Dünner Adapter (IOSP, Grenzregel aus `~/.claude/commands/architektur/_aspekte.md`): hier steht **keine** Fachregel und **kein** SQL. Ablauf beim Start: Konfiguration lesen und prüfen ([ADR-0004](../ADRs/0004-konfiguration.md)) → Zertifikate sicherstellen (`zertifikate/`, eigene CA, [ADR-0008](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md)) → Port-Vorprobe ([A00023 Start](A00023-start.md)) → Migrationen vorprüfen und einspielen ([ADR-0002](../ADRs/0002-datenzugriff-und-migrationen.md)) → Port öffnen → eine Zeile `start.bereit` mit Adresse und Port. Scheitert ein Schritt, endet `Program.cs` mit dem Exit-Code des Schritts und einer Zeile auf stderr ([ADR-0011](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md)); `Program.cs` hält dafür ein `try` mit zwei `catch` und filtert beim Binden die `AddressInUseException`. Der Port wird nur mit HTTPS geöffnet; es gibt keinen HTTP-Endpunkt.

Im Root des Hosts liegen drei Helfer, die allen Endpunkten gehören und keinem Topic: `Jsonanfrage.cs` (Inhaltstyp prüfen, Körper begrenzt lesen — Grenze 16 KiB, Feldzugriff; von Einrichtung und Sitzung genutzt; ab [ADR-0052](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md) die einzige Tür für JSON-Körper: eine Zeichenkette oder ein Feldname ohne gültiges Unicode ist 400 `anfrage.ungueltig` vor jedem Feldzugriff, Aspekt [X00014](Aspekte/X00014-texteingaben-an-der-grenze.md)), `ApiBeschreibung.cs` (heute die anonymen Wege `/api`, `/api/endpunkte`, `/api/openapi.json` mit 404; ab I0033 der Baustein [A00062](A00062-api-beschreibung.md)) und `ApiWege.cs` (Protokollzeile `api.endpunkt` je Weg und Methode mit Anonymität, Quelle des Abtasttests). Sie sind Teil dieses Bausteins. Jeder neue Endpunkt trägt ab I0033 seine Beschreibung (`.Beschreibe`, `Accepts<T>`, `Produces<T>`, `.Fehler`); ohne sie bricht der Test [A00063](A00063-beschreibungspruefung.md).

Fehlerform (ADR-0073, I0034): jeder Fehler unter `/api` ist `{fehler}` (Code `<thema>.<grund>`, Zusatzfelder nur aus fester Liste in X00004) mit Status aus `400 401 403 404 405 408 409 413 415 429 503`, gebaut nur über `Abweisung.Merke`; kein Handler hat einen anderen Parameter als `HttpContext` und `string` (Start-Wächter, Architekturregel R12), Pfadwerte werden als Text in der Fachlogik geprüft; Kestrel weist manches vor der Anwendung mit leerem Körper ab (nicht erreichbar, belegt in A00121); außerhalb `/api` bleibt 404 ohne Körper. Punkt-Segmente (`.`, `..`, auch `%2e`) im Rohziel weist die Middleware [A00129](A00129-punktsegmentsperre.md) vor allem anderen mit 400 `pfad.ungueltig` ab, für jedes Ziel (ADR-0079) — Kestrel löst sie sonst vor dem Routing auf und lenkt `…/spalten/%2e%2e` auf den Elternweg.

Ordner im Host folgen den Topics der Fachlogik: `Zertifikate/` hält nur die Kestrel-Anbindung mit dem geladenen Serverzertifikat (host-spezifischer Adapter, C05), die Ausstellung liegt in [A00019](A00019-zertifikate.md). Die erste Endpunktdatei ist `Instanz/`; mit den Fach-Slices kommen `Boards/`, `Aufgaben/` … dazu. `wwwroot/` bleibt an seinem Ort.
