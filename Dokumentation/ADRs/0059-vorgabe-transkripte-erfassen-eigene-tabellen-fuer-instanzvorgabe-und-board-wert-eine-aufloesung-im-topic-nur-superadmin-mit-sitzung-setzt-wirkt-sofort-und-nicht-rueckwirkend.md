# ADR-0059: Vorgabe „Transkripte erfassen“ — eigene Tabellen für Instanzvorgabe und Board-Wert, eine Auflösung im Topic, nur Superadmin mit Sitzung setzt, wirkt sofort und nicht rückwirkend

**Status**: Akzeptiert
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #26 I0026; Fragen an den PO unten mit Empfehlung)
**Kontext-Anforderung**: — (WBS D0004 I0026, aus Vision/Auftrag „Vorgabe ‚Transkripte erfassen‘“; Abschnitt „Transkripte“: abgelegt wird nur, wenn „Transkripte erfassen“ für alle Boards der Karte an ist; die Vorgabe der Instanz setzt der Superadmin, den Wert je Board ein Administrator)
**Erprobt durch**: — (Mechanik am Bau prüfbar; die Wirkung auf Transkripte erst mit I0125)
**Ergänzt**: ADR-0047 (Muster „Superadmin mit Sitzung, ohne Key“), ADR-0017 (Protokollzeilen)

## Kontext

**Bestand (Code, geprüft 2026-12-08)**: Transkripte gibt es im Code nicht — keine Tabelle, keinen Weg, keinen Interactor; nur Texte in `index.html` („Hier legt kanbanE Anhänge und Transkripte ab“) und der nicht verlinkte Eintrag „Transkripte erfassen“ in der Navigation „Instanz“. Die WBS liefert Transkripte mit I0125 „Transkript ablegen“ (Braucht I0031, **I0082**, I0194, I0099); I0082 „‚Transkripte erfassen‘ je Board“ Braucht I0026. I0026 steht also **vor** den Transkripten und ist baubar: Vorgabe speichern, anzeigen, Auflösung bereitstellen; die Wirkung (abweisen) kommt mit I0125.

**Kräfte**: (1) Das Kriterium von I0026 verlangt „Board ohne eigenen Wert → aus; Board mit eigenem Wert behält ihn“ — das muss **vor** den Transkripten prüfbar sein. (2) Dasselbe Wissen („welcher Wert gilt für Board X“) darf nur an einer Stelle stehen; I0082 (Schreiben je Board) und I0125 (Prüfen beim Ablegen) lesen es. (3) Betreiber-Regel 2026-12-02: Verweise per Primärschlüssel.

## Optionen

### Frage 1 — wo liegen Vorgabe und Board-Wert?

**A: zwei eigene Tabellen im neuen Topic `Transkripterfassung`. Gewählt.** `dbo.Transkriptvorgabe` (eine Zeile, `Id = 1`): `Erfassen BIT`, `GesetztAm`, `GesetztVonBenutzerId`. `dbo.BoardTranskriptwert` (`BoardId` PK, FK auf `dbo.Board` mit `ON DELETE CASCADE`, `Erfassen BIT NOT NULL`, `GesetztAm`, `GesetztVonBenutzerId`): **Zeile fehlt = ungesetzt**, Zeile da = an oder aus; „zurück auf Vorgabe“ löscht die Zeile.
- Stärke: dreiwertig ohne `NULL`-Auslegung; ein Topic besitzt beide Tabellen und die Regel; das Topic `Boards` bekommt keine Spalte, die es nicht schreibt; Board löschen nimmt die Zeile mit.
- Schwäche: eine Tabelle (Board-Wert) bleibt bis I0082 ohne Schreibweg; sie ist nötig, damit I0026 sein Kriterium ohne Attrappe belegt (Integrationstest legt die Zeile direkt an).

**B: eine allgemeine Tabelle `Instanzeinstellung (Schluessel, Wert)`.** Stärke: weitere Vorgaben (I0025 Standard-Nummernkreis) ohne Migration. Schwäche: ungetypt, Fremdschlüssel unmöglich, jedes Topic liest und schreibt Texte, Datenhoheit verwischt; I0025 hat bereits `dbo.Nummernkreis`. Verworfen.

**C: Spalte `Board.TranskripteErfassen BIT NULL` plus Instanztabelle.** Stärke: eine Tabelle weniger. Schwäche: `Boards` besitzt Spalten, die ein anderes Topic schreibt und deren Auflösung ein drittes braucht; „einmal NULL, einmal Wert“ ist die zweideutigste Form von „ungesetzt“. Verworfen.

**D: Konfigurationsdatei.** Neustart nötig, nicht über die Oberfläche pflegbar, Wert ist Betriebsdatum der Datenbank-Instanz (Sicherung). Verworfen.

### Frage 2 — Anfangswert

Die Migration legt die Zeile `Id = 1` mit `Erfassen = 1` (**an**), `GesetztAm` und `GesetztVonBenutzerId` `NULL` an. Begründung: Agenten legen sonst in einer frischen Instanz nichts ab, bis jemand zufällig schaltet; das Artboard `Instanz.html` zeigt „an“, I0082 geht von „Vorgabe an“ aus. Frage an den PO unten.

### Frage 3 — wo wird aufgelöst?

Genau ein reiner Baustein: `Transkripterfassung.Wirksam(vorgabe, boardwert)` → `(Erfasst, Quelle)` mit `Quelle ∈ {board, vorgabe}`; `boardwert ?? vorgabe`. Er allein beantwortet die Frage; Lesen aus der Datenbank steht in `TranskriptAuskunft.WirksamFuerBoardsAsync(boardIds)` (Mengenabfrage, zwei Lesezugriffe). Für I0125 liefert `TranskriptAuskunft.ErfasstFuerAlleAsync(boardIds)` „an“ nur, wenn **jedes** Board erfasst und die Menge nicht leer ist, sonst die Liste der Boards mit „aus“ (für die 409-Antwort). Kein anderes Topic wertet die Tabellen aus.

## Entscheidung

**Gewählt: 1 A, 2 an, 3 eine reine Auflösung im Topic.**

### Schnittstelle

- `GET /api/transkripte/vorgabe` (jeder angemeldete Aufrufer, auch Key): `{ "erfassen": true, "gesetztAm": null | "…", "gesetztVon": null | { "id": 1, "kuerzel": "sa" } }`, `Cache-Control: no-store`.
- `PUT /api/transkripte/vorgabe` mit `{ "erfassen": true|false }`, nur Superadmin mit Cookie-Sitzung, Körper höchstens 16 KiB vor dem Puffern.

| Antwort | wann |
|---|---|
| 200 | wie GET (neuer Zustand); gleicher Wert wie vorher → 200 ohne Schreiben, `gesetztAm` bleibt |
| 400 `anfrage.ungueltig` | kein Objekt, `erfassen` fehlt oder kein JSON-Boolean (kein `"true"`, kein `1`) |
| 401 / 403 `recht.fehlt` | keine Sitzung / kein Superadmin, Key oder fremder `Origin` |
| 413 / 415 | wie bei den anderen Pflegewegen |

- `GET /api/boards/{slug}/transkripte` (Leserecht auf dem Board, Key mit Board-Recht): `{ "erfassen": false, "quelle": "vorgabe" }`. Das ist der Leseweg, an dem I0026 sein Kriterium zeigt; I0082 ergänzt `PUT`/`DELETE` an derselben Adresse (Administrator des Boards). Liegt der Weg nach I0082-Entwurf anders, zieht I0082 ihn um — die Auflösung bleibt dieselbe.
- Setzen ist ein einzelnes `UPDATE` (absoluter Wert, kein Umschalten): zwei gleichzeitige Setzer — der letzte gewinnt, ohne Zwischenzustand; kein `bisher`-Feld nötig, da Tabs nur dasselbe Bit zeigen.

### Wirkung

Live für Boards ohne eigenen Wert; **nicht rückwirkend**: bereits abgelegte Transkripte bleiben, Löschen ist I0127. Kein Ereignis je Board beim Ändern der Vorgabe (zu viele Zeilen, nicht boardbezogen); I0082 schreibt sein Board-Ereignis beim Ändern des Board-Werts.

### Historie und Protokoll

Letzter Setzer und Zeitpunkt stehen in der Zeile (`GesetztAm`, `GesetztVonBenutzerId`), wie `dbo.Ablage` (ADR-0047 „Historie“): kein Ereignisstrom, keine Historientabelle für Instanzvorgaben. Protokollzeile `transkripte.vorgabe-gesetzt von={an|aus} nach={an|aus} benutzer={Id}` (Information), `transkripte.vorgabe-abgewiesen grund={…}` (Information); nie Texte aus der Anfrage.

### Rechte

`Instanzrecht.DarfTranskriptvorgabeSetzen(benutzer)` im Topic `Benutzer`, rein, gleich `IstSuperadmin`; wie ADR-0047 ohne Key (Instanzgrenze). Lesen für jeden Angemeldeten: ein Bit, kein Geheimnis, und Agenten brauchen es vor dem Ablegen nicht (sie fragen den Board-Weg), die Oberfläche braucht es für jeden Superadmin.

### Oberfläche (D0004)

Neuer Bereich „Transkripte erfassen“ unter `#/instanz/transkripte`, bisher nicht verlinkt (`index.html`, Navigation „Instanz“); der Eintrag wird Link, damit greift der Abtasttest B0527 (Rückweg auf jeder Seite) von selbst. Inhalt: erklärender Text (gilt für Boards ohne eigenen Wert; abgelegte Transkripte bleiben), Segment „an | aus“ nach `Instanz.html`, letzter Setzer und Zeitpunkt; Sendesperre nach A00105. Artboard fehlt in `D0004.dc.html` (dort nur die Navigationseinträge) — Bedarf an den gestalter.

## Konsequenzen

**Positiv:** I0026 ist vor jedem Transkript baubar und prüfbar; I0082 hat nur noch den Schreibweg zu bauen, I0125 nur noch die Auskunft zu fragen; „ungesetzt“ ist eine fehlende Zeile, nie ein vieldeutiges `NULL`.

**Negativ / Inkauf:** eine Tabelle ohne Schreibweg bis I0082; Instanzvorgaben haben keine Änderungshistorie über den letzten Setzer hinaus (nur Protokoll).

## Fragen an den PO (mit Empfehlung)

1. Anfangswert einer neuen Instanz **an**? Empfehlung: ja (Agenten müssen nichts einrichten; Auftrag nennt keinen Wert).
2. Soll die Seite die Zahl der Boards mit eigenem Wert nennen? Empfehlung: erst mit I0082, nicht in I0026.
3. Genügt als Historie der letzte Setzer samt Zeitpunkt? Empfehlung: ja.
4. Umschalten ohne Bestätigungsdialog? Empfehlung: ja, mit Hinweistext (jederzeit umkehrbar, nichts wird gelöscht).
