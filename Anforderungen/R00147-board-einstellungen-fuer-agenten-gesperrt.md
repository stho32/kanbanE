---
id: R00147
status: Neu
datum: 2026-12-15
---

# R00147: Board-Einstellungen für Agenten gesperrt — ein Agent ändert Spalten, Klassen, Termine und Rechte nie, derselbe Key als sein Benutzer schon

## Beschreibung

Ein Agent, der mit dem API-Key eines Board-Administrators arbeitet, bekommt an jedem Weg, der Einstellungen eines Boards ändert, 403 `agent.einstellung-gesperrt` — bevor kanbanE den Körper liest und gleich, ob es das Board gibt, ob er es sieht oder ob es archiviert ist. Handelt derselbe Key als sein Benutzer selbst (ohne Kopf `X-KanbanE-Wer` oder mit dem eigenen Kürzel), richtet er Spalten, Klassen, Termine und Rechte so ein, wie es der Benutzer mit Sitzung dürfte. Die übrigen Einstellungswege (Titel, Archivieren, Löschen, Duplizieren, Fever, Berichtsbasis, Transkripte, Anwendungen) bleiben für jeden Key zu.

Diese Anforderung deckt Karte #46 (I0046) ab; sie nimmt das Kriterium aus PO #49 auf (ein Agent legt ein Board an, ändert danach aber dessen Einstellungen nicht).

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 2 (Agenten unterliegen dem Verbot, Board-Einstellungen zu ändern), Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer; ein Benutzer mit eigenem Key ist kein Agent), Zielbild 2 (Board-Administratoren richten ihre Boards selbst ein).

### Domänenbezug
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

### US-1

**Ein Agent ändert keine Einstellung eines Boards**

Als Administratorin `mi` von „Entwicklung“, deren Key der Agent `entw` benutzt, möchte ich, dass `entw` weder Spalten noch Klassen, Termine oder Rechte ändern kann, damit ein Programm mein Board nicht umbaut, auch wenn es meinen Key hat.

**Szenario: Agent ändert Spalten, Klassen, Termine, Rechte**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“, der Agent `entw` arbeitet mit dem Key von `mi` (Kopf `X-KanbanE-Wer: entw`)
- **Wenn** `entw` eine Spalte „Review“ anlegt, die Klasse `bug` umbenennt, den Termin „Release“ verschiebt und `jb` das Recht „bearbeiten“ gibt
- **Dann** antwortet kanbanE jedes Mal 403 `{"fehler":"agent.einstellung-gesperrt"}`
- **Und** das Board hat danach dieselben Spalten, Klassen, Termine und Rechte wie vorher, die Historie kein neues Ereignis

**Szenario: Agent legt ein Board an und richtet es nicht ein (PO #49)**
- **Gegeben** der Agent `entw` mit dem Key von `mi`
- **Wenn** `entw` das Board „Agentenboard“ anlegt und danach dessen Spalte „In Arbeit“ umbenennt
- **Dann** gelingt das Anlegen (201, `mi` ist Administratorin), das Umbenennen bekommt 403 `agent.einstellung-gesperrt`

**Szenario: Die Antwort verrät kein Board**
- **Gegeben** der Agent `entw` mit dem Key von `mi`, das sichtbare Board „Entwicklung“, das für `mi` unsichtbare Board „Personal“, das archivierte Board „Altsystem“ und der Slug `gibtesnicht`
- **Wenn** `entw` an jedem der vier Boards eine Spalte anlegt, einmal mit einem gültigen Körper, einmal mit Müll, einmal mit einem Körper, der mit 5 Byte je Sekunde tröpfelt
- **Dann** ist jede Antwort dieselbe 403 `agent.einstellung-gesperrt`, Byte für Byte, sofort und ohne den Körper zu lesen — nie 404, nie 408

### US-2

**Derselbe Key als sein Benutzer richtet ein**

Als Administratorin `mi` möchte ich mit meinem eigenen Key (ohne Agentenkopf) Spalten, Klassen, Termine und Rechte meines Boards einrichten, damit ich Skripte für meine eigene Arbeit schreiben kann, ohne mich im Browser anzumelden.

**Szenario: Key ohne Kopf**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“ und hat einen Key
- **Wenn** `mi` mit dem Key ohne Kopf `X-KanbanE-Wer` die Spalte „Review“ anlegt, die Klasse `bug` umbenennt, den Termin „Release“ anlegt und `jb` „bearbeiten“ gibt
- **Dann** gelingt jedes (201 bzw. 200), und die Historie nennt `mi` als handelnde Person, wie mit Sitzung

**Szenario: Key mit dem eigenen Kürzel**
- **Gegeben** dasselbe, Kopf `X-KanbanE-Wer: mi`
- **Wenn** `mi` die Spalte „Review“ wieder entfernt und `jb` das Recht entzieht
- **Dann** gelingt beides (204)

**Szenario: Key eines Benutzers ohne Administratorrecht**
- **Gegeben** `tk` hat auf „Entwicklung“ die Stufe „bearbeiten“ und einen Key, `fr` sieht „Entwicklung“ nicht und hat einen Key
- **Wenn** beide mit ihrem Key ohne Kopf eine Spalte anlegen
- **Dann** bekommt `tk` 403 `recht.fehlt` und `fr` dieselbe 404-Antwort wie für ein Board, das es nicht gibt

**Szenario: Was weiter nur mit Sitzung geht**
- **Gegeben** `mi` mit ihrem Key ohne Kopf
- **Wenn** sie den Titel von „Entwicklung“ ändert, das Board archiviert oder die Rechteliste liest
- **Dann** bekommt sie jedes Mal 403 `anmeldung.sitzung-erforderlich`

## Funktionale Anforderungen

- Ein Key „handelt als Agent“, wenn er mit dem Kopf `X-KanbanE-Wer` einen Agenten nennt; ohne Kopf oder mit dem eigenen Kürzel handelt der Benutzer des Keys selbst (ADR-0072, PO #46 (3)).
- Jeder schreibende Weg mit der Wirkung „Board, Mindeststufe administrator“ ist eine Einstellung; ein Agent bekommt dort 403 `agent.einstellung-gesperrt` — an Wegen, die keinen Key annehmen, bleibt es 403 `anmeldung.sitzung-erforderlich`.
- Reihenfolge der Abweisungen: 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` (Weg nimmt keinen Key) → 403 Passwortpflicht → 400/403 `wer.*` (Kopf) → 403 `agent.einstellung-gesperrt` → erst dann der Weg (Pfad 400, Sicht 404, Recht 403, 415, 413, 400 und die Fachfehler des Wegs).
- Für den Key als eigene Person geöffnet sind genau 13 Wege: Spalten (anlegen, umbenennen, ordnen, entfernen), Klassen (anlegen, ändern, entfernen, Quelle wählen), Termine (anlegen, ändern, entfernen), Rechte (setzen, entziehen); alle anderen Einstellungswege und das Lesen der Rechte bleiben nur mit Sitzung (PO #46 (2)).
- Die Regeln der geöffneten Wege bleiben unverändert (Sicht, Recht, Körpergrenzen, letzter Administrator, Superadmin als Ziel, Ereignisse); der Key legt keine Benutzer an.
- Die API-Beschreibung nennt an den 13 Wegen den Zugang „auch mit Key“ und die Abweisung 403 `agent.einstellung-gesperrt`; die Regel steht einmal in der Beschreibung des Kopfes `X-KanbanE-Wer`.

## Nicht-funktionale Anforderungen

- Sicherheit: Die Sperre antwortet vor dem ersten gelesenen Körperbyte (`Connection: close`, wie 403 Sitzung); sie hängt nie am Board (kein Existenz-Orakel). Ein Agent sieht nie 408 `anfrage.zu-langsam`; der Key als eigene Person bekommt an den 13 Wegen 408 wie die Sitzung.
- Sicherheit: Zwei Schlösser — die Sperre am Eingang und eine zweite Prüfung im gemeinsamen Einstellungszugang und im Rechte-Schreiben; fällt eine aus, bleibt der Agent abgewiesen (dann mit dem Code der zweiten).
- Sicherheit: Angriffsmatrix vor dem Bau (Label `sicherheit`, security-reviewer); Abweisungen schreiben eine Protokollzeile `anfrage.abgewiesen` mit Grund und Key-Kennung, nie den Kopfwert im Wortlaut.
- Körpergrenzen: Spalten, Klassen, Termine 2048 Byte, Rechte 1024 Byte, 413 `anfrage.zu-gross` mit Content-Length und chunked — jetzt auch mit Key als eigene Person.
- Größe der API-Beschreibung: Kurzform ≤ 24 576 Byte, Vollform ≤ 49 152 Byte, gemessen vor und nach dem Bau; über 22 118 Byte (90 %) wird der neue Satz gekürzt, die Grenze wird nie angehoben.

## Akzeptanzkriterien

Ebene je Kriterium in Klammern (Vorschlag des planer; der entwickler nennt die gewählte im Bericht).

### Agent gesperrt

- [x] Gegeben `mi` Administratorin von „Entwicklung“ und der Agent `entw` mit ihrem Key, wenn `entw` je einen der 13 Wege aufruft (Spalte anlegen, umbenennen, ordnen, entfernen; Klasse anlegen, ändern, entfernen, Quelle wählen; Termin anlegen, ändern, entfernen; Recht setzen, entziehen), dann antwortet kanbanE 403 `{"fehler":"agent.einstellung-gesperrt"}` und Spalten, Klassen, Termine, Rechte und Historie sind unverändert. (Akzeptanz, API-Treiber)
- [x] Gegeben derselbe Agent, wenn er an den übrigen Einstellungswegen (Titel, Archivieren, Zurückholen, Löschen, Duplizieren, Fever, Berichtsbasis, Transkripte, Anwendungen) schreibt, dann antwortet kanbanE 403 `anmeldung.sitzung-erforderlich` wie heute. (Akzeptanz)
- [x] Gegeben der Agent `entw` mit dem Key von `mi` und die Boards „Entwicklung“ (sichtbar), „Personal“ (unsichtbar), „Altsystem“ (archiviert) und `gibtesnicht`, wenn er je Board und Weg einen gültigen Körper, einen Müllrumpf und einen Körper mit 5 Byte je Sekunde sendet, dann ist die Antwort je Weg über alle vier Boards byte-gleich, kommt vor dem ersten gelesenen Körperbyte, ist nie 404 und nie 408. Abgenommen über die Routentabelle (alle Wege mit Wirkung Board/administrator, schreibend), nicht über Beispiele. (Akzeptanz gegen das echte Programm; Allquantor)
- [x] Gegeben `entw` legt mit dem Key von `mi` das Board „Agentenboard“ an, wenn er danach dessen Spalte „In Arbeit“ umbenennt, dann ist das Anlegen 201 mit `mi` als Administratorin und das Umbenennen 403 `agent.einstellung-gesperrt` (PO #49). (Akzeptanz)
- [x] Gegeben der Agent `entw` und ein Kopf `X-KanbanE-Wer: xx` (keine Agentenperson von `mi`), wenn der Kopf ungültig ist, dann gilt die bestehende Antwort `wer.*` — sie kommt vor der Sperre. (Integration, Wegwerf-Host)
- [x] Gegeben die Sperre am Eingang ist abgeschaltet (Mutant), wenn der Agent einen der 13 Wege ruft, dann bekommt er weiterhin 403 — mit `anmeldung.sitzung-erforderlich` aus dem zweiten Schloss —, und der Allquantor-Test ist rot, weil er den Code der Sperre verlangt. Gegeben das Rechte-Schreiben wird ohne Eingang mit einem Agenten gerufen, dann wirft es, ohne eine Zeile zu schreiben. (Einheit/Integration)

### Key als eigene Person

- [x] Gegeben `mi` mit ihrem Key ohne Kopf, wenn sie an „Entwicklung“ die Spalte „Review“ anlegt, die Klasse `bug` in „Fehler“ umbenennt, den Termin „Release“ am 2027-01-15 anlegt und `jb` „bearbeiten“ gibt, dann antwortet kanbanE 201/200/201/200, und jedes Ereignis nennt `mi` als Person — wie mit Sitzung. Mit Kopf `X-KanbanE-Wer: mi` gilt dasselbe. (Akzeptanz)
- [x] Gegeben `tk` (bearbeiten) und `fr` (sieht „Entwicklung“ nicht) mit eigenem Key ohne Kopf, wenn sie einen der 13 Wege rufen, dann bekommt `tk` 403 `recht.fehlt` und `fr` 404 `board.nicht-gefunden` mit demselben Rumpf wie für `gibtesnicht` (Sicht vor Recht). (Akzeptanz)
- [x] Gegeben `mi` mit Key ohne Kopf ist einzige Administratorin, wenn sie sich selbst das Recht entzieht, dann 409 `recht.letzter-administrator`; `sa` als Ziel 409 `recht.superadmin`; ein unbekanntes Kürzel 404 `benutzer.unbekannt`, und kein Benutzer entsteht. (Akzeptanz)
- [x] Gegeben `mi` mit Key ohne Kopf, wenn sie einer Spalte, Klasse oder einem Termin 2049 Byte bzw. einem Recht 1025 Byte sendet (je mit Content-Length und chunked), dann 413 `anfrage.zu-gross` und nichts geschrieben; 2048 bzw. 1024 Byte gelten. (Akzeptanz; Grenzprobe als Test zuerst)
- [x] Gegeben `mi` mit Key ohne Kopf, wenn sie den Titel ändert, archiviert oder `GET …/rechte` ruft, dann 403 `anmeldung.sitzung-erforderlich`. (Akzeptanz)

### Beschreibung

- [x] Gegeben `GET /api/endpunkte`, wenn die Wege gezählt werden, die „auch mit Key“ und die Abweisung `agent.einstellung-gesperrt` führen, dann sind es genau die 13 Wege; der Satz zur Regel in der Beschreibung des Kopfes `X-KanbanE-Wer` ist höchstens 120 Byte lang; die Kurzform ist ≤ 24 576 Byte, die Vollform ≤ 49 152 Byte (Messwerte vor/nach im Bericht). (Akzeptanz)

## Betroffene Verzeichnisstruktur

Prädikat an `KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs`, Einstellungserkennung an `KanbanE.BL/Wege/Wegwirkung.cs`; Sperre in `KanbanE.Web/Anmeldung/` (Anmeldepflicht); zweites Schloss in `KanbanE.BL/Boards/Einstellungen/` und `KanbanE.BL/Boards/Rechte/Verwaltung/`; Wege in `KanbanE.Web/Boards/` (Spalten-, Boardklassen-, Termine-, Rechteendpunkt); Beschreibung in `KanbanE.Web/Api/`; Tests spiegeln die Themenordner (`KanbanE.BL.Tests`, `KanbanE.AcceptanceTests/Testsprache` und `Testfaelle`).

## Technische Überlegungen

Grundlage: [ADR-0101](../Dokumentation/ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md) Variante B, [A00156](../Dokumentation/Architektur/A00156-agentensperre-der-board-einstellungen.md).

### Ablauf

1. **Anmeldepflicht** (je Anfrage, vor dem Körper)
   - 1.1 Ausweis (401), Key-Freigabe (403 Sitzung), Passwortpflicht, Kopf `X-KanbanE-Wer` (`wer.*`) — Bestand
   - 1.2 `Wegwirkung.IstEinstellung` und `benutzer.HandeltAlsAgent` → 403 `agent.einstellung-gesperrt`, Nutzung vermerkt („zuletzt als“ nicht)
2. **Weg** (nur Key als eigene Person oder Sitzung)
   - 2.1 Einstellungszugang: `DarfEinrichten` → Sicht (404) → Recht (403) → Körper → Handlung unter Sperre der Boardzeile
   - 2.2 Rechte: Wächter in `RechtSetzen`/`RechtEntziehen` (wirft bei Agent), dann wie bisher

### Grobentwurf

**Wichtige Einstiegsstellen:** `Anmeldepflicht.PruefeZulassungAsync` (nach der Kopfauflösung); `.AuchMitKey()` an den 13 Wegen und die feste Liste in `FalscheMethode.Keys.cs`; `Wegtransformer.ErgaenzeAbweisungen` und `Werangabe.Regeln`.

**Vorplanung** (Bubbles der WBS, I0046 — welche es am Ende werden, entscheidet der Entwickler):
- B1503 `AngemeldeterBenutzer` → `bool HandeltAlsAgent`
- B1504 `Wegwirkung` → `bool IstEinstellung`
- B1505 `AngemeldeterBenutzer` + `Wegwirkung?` → Abweisung 403 oder keine (pur)
- B1506 Anfrage + Ausweis + Kopf + Wirkung → Zulassung (Integration in der Anmeldepflicht)
- B1507 `AngemeldeterBenutzer` → `DarfEinrichten` → `Einstellungszugriff` (zweites Schloss, `PruefeAsync` und `UnterSperreAsync`)
- B1508 Wächter im Rechte-Schreiben
- B1509–B1512 je Gruppe: Weg öffnen, Liste +4/+4/+3/+2, Bestandstests kippen, Körpergrenze mit Key
- B1513 Beschreibung (Abweisungszeile, Regelsatz, Größe gemessen)
- B1514 Allquantor `Agentensperre` über die Routentabelle
- B1515 Architekturtest zum Prädikat

**Klassen-Entwurf:**
- `AngemeldeterBenutzer` (DTO, Bestand) — neu `bool HandeltAlsAgent { get; }`
- `Wegwirkung` (Wert, Bestand) — neu `bool IstEinstellung { get; }`
- `Agentensperre` (Operation, pur) — `Zulassung? Pruefe(AngemeldeterBenutzer benutzer, Wegwirkung? wirkung)`
- `Boardeinstellungszugang` (Bestand) — `HatSitzung` wird `static bool DarfEinrichten(AngemeldeterBenutzer benutzer)`

### Änderungen an bestehenden Klassen

`Anmeldepflicht` (Sperre nach `LoeseHandelndeAufAsync`), `Boardeinstellungszugang` und die Zugänge mit eigenem `HatSitzung` (`Spaltenzugang`, `Terminzugang`, `Boardklassenzugang`), `RechtSetzen`, `RechtEntziehen`, `Spaltenendpunkt`, `Boardklassenendpunkt`, `Termineendpunkt`, `Rechteendpunkt` (Kommentare und `.Beschreibe` „mit Sitzung“), `Wegtransformer`, `Werangabe`.

## Tests

**Einheit:** Prädikat, `IstEinstellung`, `Agentensperre.Pruefe`, `DarfEinrichten` mit zählender Naht, Wächter im Rechte-Schreiben.
**Integration:** Wegwerf-Host mit Anmeldepflicht, zählendem Handler und Körperleser (Reihenfolge, 0 gelesene Bytes, 5 B/s ohne 408, Vermerk der Nutzung).
**Akzeptanz (API):** je Gruppe Key ohne Kopf, mit eigenem Kürzel, mit Agentenkopf, `tk`, `fr`, Grenzprobe; Allquantor `Agentensperre` mit Mutanten (Host-Sperre aus, Zugang-Sperre aus, Wirkung herabgesetzt, 14. Weg offen, Sperre nach der Sicht); Architekturtest `HandelndePersonTests`.
**E2E (Browser):** keiner — keine Oberfläche.
**Bestandstests kippen, nicht löschen:** `Testsprache/Boards/Spalteneinrichten.cs:163`, `Boardklassen.cs:98`, `:253`, `Boardtermine.cs:116`, `Testfaelle/Boards/Rechte/RechteApiTests.cs:63`, `:65`, `:302`, `Treiber/BoarduebersichtApi.cs:206`, `:213`, `FalscheMethode.Keys.cs` (+13), Abtastungen `EingeladenerSchreibtNie`, `Schreibwegeabtastung`, `Sichtbarkeitsprobe`, `Beschreibungspruefung`.

## Abhängigkeiten

- Abhängig von: I0032 Wer-Kopf (gruen), I0075 Spalten einrichten (gruen); R00040 (Rechte, mit diesem Lauf nachgezogen)
- Blockiert: — (I0044 und I0045 nutzen das Prädikat; wer zuerst baut, legt es nach ADR-0101 Festlegung 1 an)

## Offene Fragen

- Entschieden durch den product-owner am 2026-12-15 (`AI-Team/po-entscheidungen.md`, #46 (1)–(4)): Rechte für den Key als eigene Person öffnen (ja); übrige Einstellungswege nicht in dieser Karte; Kopf vergessen = handelt als Mensch (Variante B); I0253 Stufenraster getrennt.
- Dem Auftraggeber gesammelt gemeldet (nicht blockierend): ein gestohlener Administrator-Key ohne Kopf kann Rechte an bestehende Benutzer vergeben (PO #46 (1), Schwäche).

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix-I0046 vor dem Bau (security-reviewer).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute bekommt jeder Key an den Einstellungswegen 403, weil keiner dieser Wege einen Key annimmt — der Agent ist also nur zufällig gesperrt, und eine Administratorin kann ihr Board nicht mit dem eigenen Key einrichten. Öffnete man die Wege einfach für Keys, könnte jeder Agent mit dem Key seines Administrators das Board umbauen, gegen Leitplanke 2. Wenn die Sperre an der Wirkung des Wegs und am Prädikat „handelt als Agent“ hängt und am Eingang vor dem Körper sitzt, dann wird jeder heutige und künftige Einstellungsweg für Agenten gesperrt, ohne dass sein Autor daran denken muss, und erst danach kann man die 13 Wege für den Key als eigene Person öffnen. So bekommt der Mensch mit eigenem Key, was das Kriterium verspricht, und der Agent bleibt nachweislich (Allquantor, zwei Schlösser) hinter seinem Benutzer. Der Hebel ist der Eingang, nicht jeder einzelne Baustein: dort ist der Kopf schon aufgelöst und der Körper noch ungelesen, also gibt es weder Orakel noch 408.

## Missing-Docs

- Größe der API-Beschreibung (Kurz- und Vollform) auf dem heutigen Stand ist nicht gemessen; der Bau misst vorher und nachher.

## Notizen

**Umfang** (`/planung zaehlen I0046`): 13 Bubbles, 9 mit 2 h und 4 mit 2–4 h: 18 h klar + 8–16 h unklar = 26–34 h (Richtwerte, ungemessen); nicht enthalten: Angriffsmatrix (security-reviewer), I0253 Stufenraster.

**Verworfene Alternativen** (ADR-0101): A Status quo mit Test (verfehlt „derselbe Key gelingt“); C Metadatum je Weg (vergessbar); D Sperre nur im Baustein (Körper und Sicht vor der Sperre, Orakel, 25 Stellen); E Kopf Pflicht für Keys (widerspricht dem Auftrag „Ohne Wer-Header handelt der Benutzer des Keys“, PO #46 (3)).

**Restlücke:** Ein Einstellungsweg, der fälschlich die Mindeststufe „bearbeiten“ trägt, wäre für Agenten offen; das fängt erst I0253 (Stufenraster). Bis dahin trägt das zweite Schloss die Wege im Einstellungszugang und die Rechte.
