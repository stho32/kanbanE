---
id: A00004
name: Anwendung und Domäne
code: KanbanE.BL
ebene: Komponente
eltern: A00002
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.BL/
verwandt: []
domaene: []
---

# Anwendung und Domäne

## Verantwortung

Die Fachlogik trägt je Interaction genau eine Integration, die Rechte prüft, die Fachregel anwendet, den Schreibweg in genau einer Transaktion abschließt.

## Schnittstellen

- eingehend: je Endpunkt ein Interactor — Anfrage rein, Ergebnis (`Result`) raus; keine Ausnahme über die Grenze
- eingehend: die Konfiguration der Instanz einmal beim Start ([A00017 Konfiguration](A00017-konfiguration.md))
- ausgehend: Datenzugriff über [A00005 Datenzugriff](A00005-datenzugriff.md), Rechte über [A00015 Rechte](A00015-rechte.md), Zeit und Zufall über eigene Provider
- ausgehend: nach erfolgreichem Commit ein Ereignis an den Verteiler im Host ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md))

## Abhaengigkeiten

- [A00016 Instanz](A00016-instanz.md) (geplant)
- [A00017 Konfiguration](A00017-konfiguration.md) (geplant)
- [A00018 Migrationen](A00018-migrationen.md) (geplant)
- [A00019 Zertifikate](A00019-zertifikate.md) (geplant)
- [A00023 Start](A00023-start.md) (geplant)
- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00015 Rechte](A00015-rechte.md) (geplant)
- [A00021 Benutzer](A00021-benutzer.md) (Kinder: [A00046 Fehlversuchsbremse](A00046-fehlversuchsbremse.md), [A00047 Prüfplatz](A00047-pruefplatz.md), [A00091 API-Keys](A00091-api-keys.md))
- [A00024 Boards](A00024-boards.md) (geplant)
- [A00025 Nummernkreise](A00025-nummernkreise.md) (geplant)
- [A00026 Ereignisse](A00026-ereignisse.md) (geplant)
- [A00027 Herkunft](A00027-herkunft.md)
- [A00051 Benutzer anlegen](A00051-benutzer-anlegen.md) (geplant)
- [A00052 Personen](A00052-personen.md) (geplant), [A00090 Person anlegen](A00090-person-anlegen.md) (geplant), [A00094 Personen lesen](A00094-personen-lesen.md) (geplant)
- [A00041 Passwort ändern](A00041-passwort-aendern.md)
- [A00092 Benutzerverwaltung](A00092-benutzerverwaltung.md) (geplant)
- [A00096 Rechte verwalten](A00096-rechte-verwalten.md) (geplant)
- [A00102 Abfragen](A00102-abfragen.md) (geplant; Blatt-Topic für die Leseform der Abfrageparameter, ADR-0053)
- [A00055 Karte bewegen](A00055-karte-bewegen.md) (mit [A00056 Platzvergabe](A00056-platzvergabe.md), Kind von [A00032 Platzierung](A00032-platzierung.md))

## Entscheidungen

- [ADR-0052: Texteingaben härten — JSON-Tür vor jedem Feldzugriff, eine Einzeilerregel im Topic Fremdtext, Abtastung über jeden Weg mit Körper](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md) — Akzeptiert, 2026-12-03
- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29
- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28
- [ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md) — Akzeptiert, 2026-11-28
- [ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md) — Akzeptiert, 2026-11-28
- [ADR-0053: Leseform der Abfrageparameter — neutrales Topic `Abfragen`, Suchtext nach der Einzeilerregel, Zahlen ohne führende Null, Zyklenprobe transitiv](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) — Akzeptiert, 2026-12-03

## Offene Fragen

- Keine für I0001; die erste Integration (`GET /api/instanz`) braucht keine Datenbank und keine Rechte.

## Notizen / Quellen

Ein Projekt, innen fachliche Topics ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md)). Topic = Ordner mit genau einem Einstiegspunkt (Integration) im Root; Datentypen und reine Operationen des Themas liegen darin, `Data/` und `Operations/` erst ab etwa sieben Dateien. Repository und SQL eines Fachthemas liegen im Topic-Ordner des Themas. Auf oberster Ebene gibt es **keine** Ordner `Operations/`, `Integrations/`, `Models/`, `Interfaces/`, `Common/` (Skill `csharp-stil`, C21; `_modell.md`, „Ordnersorten"). IOSP bleibt Regel an der Klasse, nicht am Ordner.

Gefüllt mit dem Gerüst (I0001): [A00016 Instanz](A00016-instanz.md), [A00017 Konfiguration](A00017-konfiguration.md), [A00018 Migrationen](A00018-migrationen.md), [A00005 Datenzugriff](A00005-datenzugriff.md); geplant aus R00002: [A00019 Zertifikate](A00019-zertifikate.md); geplant aus I0013: [A00086 Ablageordner](A00086-ablageordner.md) (Topic `Ablage`); geplant aus I0022: [A00087 Signale](A00087-signale.md) (Topic `Signale`, [ADR-0038](../ADRs/0038-signale-der-instanz-pflegen-eigene-tabelle-schluessel-fest-farbe-aus-der-palette-entfernen-laesst-karten-unberuehrt-und-pflege-nur-mit-sitzung.md)); geplant aus I0023: [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md) (Topic `Klassenvorgabe`, [ADR-0039](../ADRs/0039-klassen-vorgabe-der-instanz-pflegen-eigene-tabelle-freie-farbe-als-hex-mit-kontrastprobe-gegen-die-abgeleitete-kartenflaeche-vorgabe-gilt-live-fuer-boards-ohne-eigene-klassen-und-entfernen-laesst-karten-unberuehrt.md)); geplant aus I0024: [A00089 Anwendungsregister](A00089-anwendungsregister.md) (Topic `Anwendungsregister`, [ADR-0040](../ADRs/0040-register-der-anwendungen-pflegen-eigene-tabelle-kuerzel-fest-repository-text-nie-aufgerufen-lesen-fuer-jeden-pflegen-nur-superadmin-und-entfernen-nur-ohne-gebundene-boards.md)); geplant aus I0002: [A00023 Start](A00023-start.md). Geplant aus I0163: [A00107 Vorlieben](A00107-vorlieben.md) (Topic `Vorlieben`, [ADR-0060](../ADRs/0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md)). Vorgesehene Topics der Fachlichkeit (aus D0001–D0018, der Slice entscheidet Reihenfolge und Schnitt): `Benutzer`, `Schluessel`, `Boards` (mit `Boards/Rechte/`), `Nummernkreise`, `Aufgaben`, `Zeiten`, `Berichte`, `Ereignisse`. Mit I0049 entschieden und modelliert: [A00024 Boards](A00024-boards.md), [A00025 Nummernkreise](A00025-nummernkreise.md), [A00026 Ereignisse](A00026-ereignisse.md); mit I0050 [A00028 Board ansehen](A00028-board-ansehen.md) und [A00029 Boardnutzung](A00029-boardnutzung.md) ([ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md)); mit I0094 [A00031 Aufgaben](A00031-aufgaben.md) und [A00032 Platzierung](A00032-platzierung.md) ([ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md)); **eine Integration öffnet die Transaktion und reicht sie als `SqlTransaktion` an die Topics weiter, die ihre eigenen Tabellen schreiben — nie SQL in einem fremden Topic** ([ADR-0013](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md)). Sie werden erst als Ordner und Baustein angelegt, wenn der erste Slice sie füllt — leere Topics gibt es nicht.

Durchsetzung der Ordnung, die der Compiler nicht mehr trägt: Architekturtest R1–R5 in [A00008 Einheitstests](A00008-einheitstests.md) (Projektliste, Abhängigkeitsrichtung, Ordnerordnung, SQL nur im Provider, Testspiegel).

Geplant aus [ADR-0052](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md): [A00101 Fremdtext](A00101-fremdtext.md) (Topic `Fremdtext`, rein) — die eine Zeichenregel für einzeilige Fremdtexte; die Topics der Felder hängen davon ab, nie umgekehrt.
