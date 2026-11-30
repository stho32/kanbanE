---
id: D00053
name: API-Beschreibung
status: Aktiv
sprache: de
verwandt: [D00012, D00013, D00019, D00052]
gebiet: API
code: [ApiBeschreibung, Endpunktliste, api.beschreibung-gebaut]
---

# API-Beschreibung

## Definition

Die API-Beschreibung ist die eine Beschreibung aller [Wege](D00052-weg-api.md) einer Instanz mit drei Sichten: dem OpenAPI-3.1-Dokument, der knappen JSON-Liste und der lesbaren HTML-Seite. Alle drei entstehen aus derselben Dokumentinstanz, werden beim ersten Aufruf einmal gebaut und sind ohne Anmeldung lesbar.

## ELI14

Die API-Beschreibung ist die Gebrauchsanweisung der Instanz für Programme: Sie sagt an einer Stelle, welche Aufrufe es gibt und was sie erwarten.

## Bestandteile

- erste Sicht: `GET /api/openapi.json`, das OpenAPI-3.1-Dokument mit Pfaden, Parametern, Körpern, Antworten samt Fehlercodes, `security` und `x-anonym` je Operation, ohne `servers`; höchstens 256 KiB
- zweite Sicht: `GET /api/endpunkte`, `{endpunkte: [{methode, pfad, anonym, zusammenfassung}]}`, ordinal nach Pfad und dann Methode geordnet, nicht seitenweise; höchstens 32 KiB
- dritte Sicht: `GET /api`, die lesbare Seite mit einer Tabelle je Pfad (Methode, Anonymität, Zusammenfassung, Parameter, Körper, Antworten), ohne Skript und ohne Adresse außerhalb der Instanz, mit `Content-Security-Policy`
- je Weg eine Zusammenfassung, die Abfrageparameter, der gelesene Körper mit Schema und die Fehlercodes; sie kommen aus dem Metadatum an der Registrierung des Wegs

## Beziehungen

- beschreibt die [Wege](D00052-weg-api.md) der Instanz: jeder steht in allen drei Sichten, keiner mehr (der Fangweg ausgenommen)
- entsteht aus der Routentabelle des Programms und dem Metadatum an jeder Registrierung; ein Weg ohne Metadatum erscheint in der Liste, seine Beschreibung bleibt aber leer
- ist anonym und auch bei offener [Einrichtung](D00012-einrichtung.md) lesbar; sie verlangt weder [Sitzung](D00013-sitzung.md) noch [API-Key](D00019-api-key.md)
- ihre freien Pfade stehen einmal als Konstante in ihr; die Einrichtungssperre liest sie von dort statt aus einer zweiten Abschrift

## Wechselwirkungen

- ein Weg ohne Beschreibung macht die Pflichtprüfung der Beschreibungsprüfung rot, bevor er den Stand erreicht
- sie wird beim ersten Aufruf einmal gebaut und danach als Bytes ausgeliefert; genau eine Zeile `api.beschreibung-gebaut` belegt das Bauen, ein Fehler wird nicht gemerkt
- sie nennt keinen Host (`servers` fehlt) und ist deshalb für jeden Aufrufer byte-gleich
- ein neuer, geänderter oder anonym gewordener Weg ändert sie mit, ohne Eingriff an einer Liste von Hand

## Vorkommen in Anforderungen

- [R00016 API-Beschreibung lesen](../../Anforderungen/R00016-api-beschreibung-lesen.md), Beschreibung, „Hinweis zum Domänenwissen“, funktionale und nicht-funktionale Anforderungen

## Notizen / Quellen

- Bestätigt: R00016, Beschreibung und „Hinweis zum Domänenwissen“ — die API-Beschreibung ist das eine Dokument mit seinen drei Sichten; WBS I0033, B0213–B0226.
- Belegt: [ADR-0024](../ADRs/0024-api-beschreibung-lesen-openapi-aus-der-routentabelle-eigenes-metadatum-einmal-gebaut-und-seite-ohne-fremdcode.md), Entscheidungen 1 bis 4 und 6; [A00062](../Architektur/A00062-api-beschreibung.md), [A00063](../Architektur/A00063-beschreibungspruefung.md).
- Beobachtet: im Stand 301365c mappt `ApiBeschreibung.cs` die drei Pfade mit 404; `ApiWege.cs` ist der unabhängige Leser der Routentabelle, dessen Zeilen das Orakel des Vollständigkeitstests sind.
- „Endpunktliste“ (zweite Sicht, Code `Endpunktliste`, Antwortfeld `endpunkte`) und „lesbare Seite“ (dritte Sicht) sind Sichten derselben API-Beschreibung, keine eigenen Fachbegriffe; ein Zettel je Sicht würde eine Idee dreiteilen.
- Abgrenzung: „Dokument“ meint hier das OpenAPI-Dokument (die erste Sicht), nicht ein Dokument unter `Dokumentation/`. Die API-Beschreibung ist keine Projekt-Dokumentation, sondern ein ausgelieferter Bestandteil der Instanz.
- Nicht verwenden: „API-Dokumentation“ — verwechselbar mit den Planungsdokumenten unter `Dokumentation/`; „Seite“ allein für die dritte Sicht — Startseite und Anmeldeseite sind etwas anderes, nur „lesbare Seite“ meint die HTML-Sicht.
- Oberfläche (de): Seitentitel „kanbanE API“ (aus `info.title`, ADR-0024 Entscheidung 2); je Pfad eine Überschrift mit Methode und Pfad, Wortlaut nicht festgelegt.
- Offen: die Namen des Metadatums (`.Beschreibe`, `.Abfrage`, `.Fehler`) sind Entwurf; die Namen entscheidet der entwickler (WBS B0214).
