---
id: A00001
name: kanbanE
code: kanbanE
ebene: System
eltern:
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/
  - Dokumentation/ADRs/
verwandt: []
domaene: []
---

# kanbanE

## Verantwortung

kanbanE gibt einem Team mit seinen Agenten ein gemeinsames Kanban als langlaufende Instanz im LAN, dessen gesamter Bestand — Boards, Rechte, Historie — in einer SQL-Server-Datenbank liegt.

## Schnittstellen

- eingehend: Browser der Menschen (Oberfläche, Ereignisstrom) und Agenten (REST/JSON-API, handelnde Person über Kopf `X-KanbanE-Wer`), beide auf derselben Adresse und demselben Port
- eingehend: Start von Hand als CLI-Programm mit Konfiguration aus Datei, Umgebungsvariablen oder Argumenten
- ausgehend: Microsoft SQL Server (eine Instanz je Datenbank)
- ausgehend: Ablageordner für Anhänge und Transkripte; Log-Ordner für die Protokolldateien
- ausgehend: selbstständige Programme für Windows und Linux, die ohne installiertes .NET starten, als GitHub-Release zu einem Tag (geplant, I0011, [A00058 Auslieferung](A00058-auslieferung.md))

## Abhaengigkeiten

- [A00002 kanbanE-Programm](A00002-kanbane-programm.md) (geplant)
- [A00007 Test-Suite](A00007-test-suite.md) (geplant)
- [A00020 Werkzeuge](A00020-werkzeuge.md) (geplant)
- [A00058 Auslieferung](A00058-auslieferung.md) (geplant)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — Akzeptiert, 2026-11-28
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0003: Oberfläche eingebettet, nur REST und Ereignisstrom](../ADRs/0003-oberflaeche-eingebettet.md) — Akzeptiert, 2026-11-28
- [ADR-0004: Konfiguration aus Datei, Umgebungsvariablen und Argumenten](../ADRs/0004-konfiguration.md) — Akzeptiert, 2026-11-28
- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](../ADRs/0005-https-mit-eigener-ca.md) — Akzeptiert, 2026-11-28
- [ADR-0006: Logging mit Serilog](../ADRs/0006-logging-mit-serilog.md) — Akzeptiert, 2026-11-28
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0008: Zertifikatsablage, SAN-Liste und TLS-Prüfung der Treiber](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md) — Akzeptiert, 2026-11-28 (ergänzt ADR-0005)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28 (ersetzt den Projekt-Schnitt aus ADR-0001)
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0017: Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md) — Akzeptiert, 2026-11-28 (konkretisiert ADR-0006)
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28
- [ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28
- [ADR-0026: Gate höchstens 30 Minuten — Testauswahl nach Diff](../ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md) — Akzeptiert, 2026-11-30
- [ADR-0023: Release ausliefern](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md) — Akzeptiert, 2026-11-30
- [ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02 (Makro: Verweise im Schema und in Ereigniswerten)

## Offene Fragen

- Welche Anmeldeform gilt (Sitzung im Browser, Keys für Agenten)? — Aspekt [X00003 Authentifizierung und Sitzung](Aspekte/X00003-authentifizierung-und-sitzung.md); entschieden wird mit I0014/I0028.

## Notizen / Quellen

**Herkunft:** Alle Bausteine sind `Geplant`; die `quellen`-Pfade sind Zielpfade der Ablage nach [ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md), nicht vorhandener Code. Belege der Entscheidungen sind Vision, Auftrag und ADRs.

**Qualitätsziele mit Szenario** (sie treiben den Schnitt):

1. **Antwortzeit** — Bei 20 Menschen und 30 Agenten mit Spitze 50 Anfragen/s bleiben einzelne Lese- und Schreibaufrufe im 95. Perzentil unter 300 ms, das Board ist in unter 1 s bedienbar (Vision Leitplanke 12).
2. **Live** — Bewegt ein Agent eine Karte, zeigen zwei offene Sichten und ein API-Abonnent die Änderung ohne Neuladen in unter 1 s, eine Sicht auf ein anderes Board bekommt nichts (I0070).
3. **Integrität** — Scheitert in einer Sammeländerung über drei Aufgaben die dritte, ist keine geändert, und die Historie trägt keinen Eintrag der gescheiterten Aktion (Leitplanke 7, I0036).
4. **Start** — Auf leerer Datenbank spielt kanbanE alle Migrationen ein, bevor die erste Anfrage angenommen wird; scheitert eine, endet der Start mit Exit-Code ungleich 0 und nennt sie (I0001, I0002).
5. **Nachvollziehbarkeit** — Eine mit 401 abgewiesene Anfrage steht als JSON-Zeile mit Kennung und Ursache in Konsole und Datei, ohne Rumpf und ohne Key (Leitplanke 11, I0006).

**Lizenz:** MIT wie kanbanD (Leitplanke 14). `LICENSE` und `LIZENZEN.md` für übernommene Oberflächenteile kommen mit dem Gerüst; die ausgelieferte Anwendung nennt sie ([A00064 Lizenzhinweise](A00064-lizenzhinweise.md), [ADR-0025](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md), I0165).
