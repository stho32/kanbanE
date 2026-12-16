---
id: A00179
name: Aufgabe Abhängigkeiten
code: KanbanE.BL/Aufgaben/Abhaengigkeiten
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Abhaengigkeiten/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00098
  - A00139
  - A00143
  - A00144
  - A00154
  - A00028
domaene: []
---

# Aufgabe Abhängigkeiten

## Verantwortung

Der Baustein hält die Beziehungen zwischen Aufgaben (gerichtet „braucht“ mit der Gegenrichtung „gebraucht von“ als zweiter Sicht derselben Zeile, ungerichtet „verwandt“), weist jede Kante ab, die einen Kreis schließt, und leitet beim Lesen ab, ob eine Aufgabe noch auf einen offenen Vorgänger wartet.

## Schnittstellen

- Datenhoheit: einziger Schreiber von `dbo.AufgabeBraucht (AufgabeId, VorgaengerId)`, `dbo.AufgabeVerwandt (NiedrigId, HochId)` und der Wächterzeile `dbo.AbhaengigkeitSperre`; Lesen greift nur lesend zu (Architekturtest).
- eingehend (Interactor): `BrauchtSetzen`, `BrauchtEntfernen`, `VerwandtSetzen`, `VerwandtEntfernen` `.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung wartend, Aufgabenkennung gegenstueck, ct)` → `Gesetzt | Entfernt | Unveraendert(Aufgabenbild) | NichtGefunden | OhneBearbeitungsrecht | SelbstVerweis | Kreis | ZuVerzweigt | ZuViele | ZielVoll | Archiviert` aus `PUT`/`DELETE /api/aufgaben/{guid}/braucht/{vorgaenger}` und `…/verwandt/{andere}` (dünner Adapter, `.AuchMitKey()`, `.Wirkung(Wirkungen.AufgabeBearbeiten)`, ohne Körper über `Leerkoerper`). Codes: `200` mit der Leseantwort der Aufgabe (auch bei Wiederholung), `400 aufgabe.ungueltig | abhaengigkeit.selbst` (bei `braucht` **und** `verwandt`, Nachzug 2026-12-16 N3), `403 recht.fehlt`, `404 aufgabe.nicht-gefunden` (A oder Gegenstück nicht sichtbar, byte-gleich), `409 abhaengigkeit.kreis | abhaengigkeit.zu-verzweigt | abhaengigkeit.zu-viele | abhaengigkeit.ziel-voll | aufgabe.archiviert` (ab I0111), `408`, `413 anfrage.zu-gross`, `503 abhaengigkeit.beschaeftigt` mit `Retry-After: 1` (Nachzug N2).
- eingehend (rein): `Kreispruefung.Suche(kantenholer, start = B, ziel = A)` → `Frei | Kreis | Deckel`, ebenenweise mit Besucht-Menge; Deckel `HoechsteBesuchte = 2000`, `HoechsteEbenen = 100` (**ab Nachzug 2026-12-16 Testorakel**: produktiv läuft die Prüfung als ein T-SQL-Stapel unter dem Schloss, die Deckel gehen als Parameter hinein; Abgleichtest Stapel ↔ Orakel); `Obergrenzen` (`braucht` 20, `gebrauchtVon` 200, `verwandt` 50 je Seite); `Kante.Ordne(a, b)` nur als Spiegel der SQL-Ordnung für Tests, die Reihenfolge bestimmt die Anweisung selbst.
- eingehend (Warteschlange, Nachzug N2): `Schreibplatz.BetretenAsync(ct)` → `Platz | Beschaeftigt` — `SemaphoreSlim(1,1)` und höchstens `HoechsteWartende = 32` Wartende, Wartefrist 5 s; wartet asynchron **ohne Datenbankverbindung**; die vier Interactors rufen ihn nach der Leseprüfung und vor dem Öffnen der Schreibverbindung. Gleiches Muster wie `Pruefplatz` (ADR-0019), eigener Baustein (keine Querverbindung zu `Benutzer`).
- eingehend (Ressourcenzugriff, auch für Löschen I0112): `Abhaengigkeitsablage.LoeseAlleAsync(tx, aufgabeId)` → betroffene Gegenstücke (für Meldungen), löscht beide Richtungen beider Tabellen in der Transaktion des Aufrufers.
- eingehend (Lesen): `Abhaengigkeitensicht.LiesAsync(benutzer, aufgabeId)` → `braucht`, `gebrauchtVon`, `verwandt`, je Eintrag `{aufgabe, kreis, nummer, titel, wartet}` nur für sichtbare Gegenstücke ([A00098](A00098-aufgabe-lesen.md) hängt es additiv an die Leseantwort); `Kartenwartet.LiesAsync(aufgabeIds)` → je Karte `{anzahl, erste ≤ 3 Nummern}` in **einer** Anweisung je Kartenseite, ohne Titel ([A00028](A00028-board-ansehen.md) füllt `Karte.Wartet`).
- ausgehend: Fragment `Wartesicht.Offen` ruft `Erledigtsicht` aus `Boards/Berichtsbasis` ([A00139](A00139-board-berichtsbasis.md); Erledigt = alle aktiven Plätze in der wirksamen Erledigt-Spalte, mindestens ein Platz) und ab I0111 `Aufgabenzustand.Offen`; `Aufgabensichtbarkeit` und `Bearbeitungsrecht` ([A00015](A00015-rechte.md)); `EreignisRepository` für `aufgabe.braucht`/`braucht-entfernt`/`verwandt`/`verwandt-entfernt` (Werte `vorgaengerId` bzw. `andereId`, handelnde Person); nach dem Commit je Board `aufgabe.geaendert` für beide Aufgaben an [A00080](A00080-ereignisverteiler.md).
- Kein Versionssprung, kein `GeaendertAm` an keiner der beiden Aufgaben (ADR-0048 Festlegung 4), kein `UPDLOCK` auf `dbo.Aufgabe` (Nachzug N6; Gegenbeispiel nicht nachbauen: `Aufgabensignalendpunkt` erhöht den Stand).

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00139 Berichtsbasis](A00139-board-berichtsbasis.md), [A00032 Platzierung](A00032-platzierung.md)
- Nutzer (geplant): Aufgabenfenster (Abschnitt „Abhängigkeiten“ in `details`), Karte „wartet auf“ (D0007), I0092 Verdeckte Verweise, I0111 Archivieren (Fragment, Schreibsperre), I0112 Endgültig löschen (`LoeseAlleAsync`), I0035 Filter `wartet`, I0038 Nächste Karte ziehen, I0070/Weckruf (Abonnent)

## Entscheidungen

- [ADR-0120: Abhängigkeiten zwischen Aufgaben](../ADRs/0120-abhaengigkeiten-zwei-tabellen-braucht-und-verwandt-kreispruefung-ebenenweise-mit-deckel-unter-einem-schloss-wartet-auf-beim-lesen-abgeleitet.md) — Akzeptiert, 2026-12-15; Nachzug 2026-12-16 (PO-Antworten, Schreibplatz `Vorgeschlagen` bis zur Messprobe, hingenommene Bits)
- [ADR-0048: Aufgabenfenster](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Elementwege, ohne Versionssprung)
- [ADR-0089: Nur Sichtbares, überall](../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md) — Akzeptiert, 2026-12-12

## Offene Fragen

Stand 2026-12-15: die drei Fragen unten sind vom PO entschieden (Nachzug 2026-12-16 N0); neu offen sind die drei Fragen am Ende von „Nachzug 2026-12-16“. Die ursprünglichen Zeilen bleiben stehen:

- Erledigt bei mehreren Boards: auf jedem aktiven Board (Empfehlung) oder auf mindestens einem; Vorgänger ohne Platz gilt als nicht erledigt (Empfehlung). Entscheidet der product-owner (ADR-0120 Frage 1).
- Kreisabweisung als Ein-Bit-Orakel über Unsichtbares und Zeile 9 der Ausnahmen für I0092 (ADR-0120 Frage 2).
- „Nächste Karte ziehen“ überspringt wartende Karten (ADR-0120 Frage 3, Folgeknoten).
- Obergrenzen 20/200/50 und Deckel 2 000/100 sind begründete Schätzungen, nicht gemessene; die Probe des Pre-Mortems 2 bestätigt oder ändert sie.

## Notizen / Quellen

**Ist** (`main` a4308541): keine Tabelle, kein Weg, kein Lesefeld; `Karte` und `Aufgabenbild` kennen keine Beziehung. **Soll**: eine Migration (zwei Tabellen, Wächterzeile, vier Fremdschlüssel, zwei Indizes zur Gegenrichtung), ein Baustein mit vier Interactors, einer Ablage und zwei Lesern, vier Wege, zwei Leseänderungen (Fenster additiv, Karte eine Anweisung je Seite), vier Historienarten, vier Zeilen der Wegliste (Wirkung `aufgabe`, Stufe `bearbeiten`).

Datenhoheit: `Aufgabe` gehört A00031, `Platz` A00032, die Erledigt-Spalte A00139; der Baustein liest sie, schreibt sie nie. **Invarianten**: (1) `AufgabeBraucht` ist kreisfrei (Schloss + Kreisprüfung, Volldurchlauf im Test); (2) höchstens eine Zeile je Kante (Primärschlüssel); `AufgabeVerwandt` kanonisch `NiedrigId < HochId`, geordnet von SQL; (3) kein anderer Baustein schreibt die Tabellen (Architekturtest), jede Löschung von `dbo.Aufgabe` nennt beide; (4) „Vorgänger offen“ steht an genau einer Stelle; (5) kein Lesepfad nennt ein unsichtbares Gegenstück; (6) die Kreisabweisung nennt keinen Pfad.

**Reihenfolge der Abweisungen**: 401 → Form (400) → `A = B` (400 `abhaengigkeit.selbst`) → Körper (413) → Transaktion: A sichtbar (404) → Recht an A (403) → Gegenstück sichtbar (404) → A archiviert (409) → Schloss `UPDLOCK` auf der Wächterzeile → Obergrenzen (409) → Kreis (409) → Einfügen, Historienzeile, Commit → Meldung je Board. Der Eingeladene sieht auf jedem Weg 403 (Allquantor-Test ADR-0088, Sitzung und Key).

**Erster Test** (Integration gegen SQL Server, Verteiler ersetzt, Uhr gestellt; `mi` mit `bearbeiten` auf „Entwicklung“, `jb` eingeladen, Aufgaben `entwicklung#1` bis `#4`): (1) `#1 braucht #2` → `Gesetzt`, Zeile in `AufgabeBraucht`, Historie `aufgabe.braucht` mit `vorgaengerId`, eine Meldung je Board für beide Aufgaben, Version beider unverändert; Lesen von `#1` zeigt `braucht: [#2]` mit `wartet: true`, Lesen von `#2` zeigt `gebrauchtVon: [#1]`; (2) dasselbe `PUT` erneut → `Unveraendert`, 200, Zeilen, Historie und Meldungen +0; (3) `#2 braucht #3`, dann `#3 braucht #1` → `Kreis`, 409, nichts geändert, Text ohne Nummer; `#1 braucht #1` → 400 vor der Datenbank; (4) `#2` in die Abschlussspalte bewegt → Lesen von `#1` zeigt `wartet: false`, die Kante bleibt; zurück bewegt → `true`; (5) `jb` auf allen vier Wegen mit Sitzung und Key → 403, ohne Wirkung; ein Benutzer ohne Sicht auf `#2` liest `#1` byte-gleich zu einer Welt ohne die Kante (Marker im Titel von `#2` fehlt in der Ausgabe); (6) Haken zwischen Kreisprüfung und Einfügen: ein zweiter Aufruf mit der schließenden Gegenkante läuft in der Lücke → genau einer gewinnt, kein Kreis; (7) Raute-Kette 30 Stufen: Prüfung ≤ Deckel besuchte Aufgaben, unter 1 s; (8) 21. Vorgänger → 409 `zu-viele`, genau 20 erlaubt. Ersetzte Provider: Verteiler, Uhr. Ebene: Integration gegen den Interactor (Zustand, Schloss, Kreis, Sicht), ein Akzeptanztest über das echte Programm für Statuscodes, Rechte und Beschreibung; Browser nur für den Abschnitt im Fenster und die Karte (Folgekarte), kein E2E für die Kreisprüfung.

Betrieb: kein Start, keine Konfiguration; Migration beim Start, idempotent. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile `aufgabe.abhaengigkeit aufgabeId gegenstueckId art richtung ergebnis besucht`, nie Titel oder Nummer im Wortlaut ([X00001](Aspekte/X00001-logging-und-diagnose.md), [X00004](Aspekte/X00004-fehlerbehandlung.md)). Last: ein Aufruf hält das Schloss für eine Kreisprüfung (≤ Deckel); Lesen nimmt keine Sperre. Body-Grenze: kein Körper, `Leerkoerper` 16 KiB vor dem Puffern; Grenzprobe fürs Gate `Content-Length: 16385` und chunked mit 1 MiB, je Weg. Beschreibung: vier Wege, Kurzform +≈ 400 B, Vollform +≈ 1 200 B (Messung 13 029 und 37 472 B); keine Grenze wird angehoben.

Angriffsmatrix: nötig (Label `sicherheit`, security-reviewer vor dem Bau): Sichtbarkeit und Recht an neuen Schreibwegen, Orakel der Kreisabweisung, Wettlauf (Schloss), GUID im Pfad (ein Dekodieren), Meldungen an fremde Boards, Obergrenzen als Speichergrenze, Eingeladener, Agent mit Key ohne `Wer`.

## Nachzug 2026-12-16 (Lauf 109-architekt-2)

Quelle: ADR-0120 „Nachzug 2026-12-16“ (N0–N6), PO-Antworten (1)–(11), Angriffsmatrix I0109. Ergänzung, nichts oben still umgeschrieben; Soll, nichts davon ist gebaut (Ist: `main` a4308541, keine Tabelle, kein Weg).

- **Kreismeldung** (ersetzt Invariante 6 „nennt keinen Pfad“ nur in einem Punkt): sie nennt die zwei vom Aufrufer selbst angegebenen Aufgaben (PO (8)), nie Pfad, Länge, dritte Nummer oder Titel; byte-gleich über Sichtbares und Unsichtbares (N1). Pfad bleibt ungenannt.
- **Schreibplatz und Stapel** (N2, `Vorgeschlagen` bis die Messprobe grün ist): Reihenfolge der Abweisungen neu: 401 → Form beider GUIDs → Selbstbezug (400, beide Arten) → Körper (413) → kurze Leseprüfung ohne Schloss (A sichtbar 404 → Recht 403 → Gegenstück 404 → archiviert 409), Verbindung zurück → **Schreibplatz** (Überlast 503 `abhaengigkeit.beschaeftigt`) → **ein Stapel** unter der Wächterzeile (`LOCK_TIMEOUT` 5 s; Existenz, Obergrenzen, Kreis, Schreiben, Historie, Commit) → Meldungen. Wartende halten keine Verbindung; Abweisungen vor dem Platz nehmen weder Platz noch Wächterzeile. Konstanten: 32 Wartende, Wartefrist 5 s, `LOCK_TIMEOUT` 5 s, Befehlsfrist 10 s. **Erster Test**: Fremdhalter an der Wächterzeile, Schreibplatz mit Grenze 2, vier gleichzeitige `PUT` ⇒ 2 warten, 2 sofort 503, nach Freigabe 200 (ersetzt: Konstanten, Uhr).
- **Hingenommene Bits** (N4): 1 Kreis (PO), **1b `zu-verzweigt`**, **2 `ziel-voll`/`zu-viele`** (PO für `ziel-voll`), 3 Wartezustand (PO), **4 Weckruf-Zeitbit** (E-D gilt, bis der PO anders entscheidet); jede weitere Aussage über Fremdes ist ein Befund.
- **Folgeknoten (nur benannt):** „eingehende Kante entfernen“ (Recht an B, E-E); Weckruf-Abonnent (F0156); Filter `wartet` (F0159) und Überspringen im Ziehen (F0158), beide nach PO (3) und (11) nur über Sichtbares; I0112 nimmt dieselbe Wächterzeile (Z53); I0092 ergänzt die Nummer unsichtbarer Vorgänger (PO (2b)) und macht `DELETE` bei unsichtbarem Gegenstück tolerant (E-F).
- **Bausteinänderung:** `Schreibplatz` neu; `Kreispruefung` als Testorakel statt Produktivcode (Zuschnitt B1785/B1786 beim planer, ADR-0120 N2).

## Nachzug 2026-12-17 (Lauf 109-architekt-3)

Quelle: ADR-0120 „Nachzug 2026-12-17“ (N2a, N2b), PO-Entscheidung (16), Baubericht 109-entwickler-1. Ergänzung, nichts oben still umgeschrieben.

- **Ablage heißt `AbhaengigkeitRepository`** (ersetzt `Abhaengigkeitsablage` in „Schnittstellen“, Architekturregel R4 in [A00008](A00008-einheitstests.md)); `LoeseAlleAsync(tx, aufgabeId)` unverändert. Quelle: `Source/KanbanE.BL/Aufgaben/Abhaengigkeiten/AbhaengigkeitRepository.cs`.
- **Erster Test des Schreibplatzes** (ersetzt „Grenze 2, vier gleichzeitige `PUT` ⇒ 2 warten, 2 sofort 503“): ein Halter, `HoechsteWartende` = 32 Wartende, der Rest sofort 503; der Test mit Grenze 2 setzt die Grenze im Konstruktor (`Schreibplatz(uhr, hoechsteWartende: 2)`): ein Halter, zwei Wartende, ein Abgewiesener. Der Fremdhalter an der Wächterzeile prüft den Stapel (Kreis nach dem Schloss, Obergrenze, `LOCK_TIMEOUT`), nicht die Grenze.
- **„wartet auf“**: `Kartenwartet.LiesWartende` trägt `OPTION (FORCE ORDER, LOOP JOIN)` als Teil der Abfrage (Probe B1783: 10 731 gelesene Zeilen ohne, 1 020 mit Hinweis bei 10 000 Karten).
- **Fehlerkörper** (ersetzt jede Lesart „Meldung mit Satz“ in „eingehend“ und Tabelle): jeder Fehler dieser Wege ist `{"fehler":"<code>"}`, kein Satz, kein Zusatzfeld (PO (16)); die Sätze zeigt die Oberfläche aus festen Texten (F0155, R00167, B1797). Die „Kreismeldung“ des Nachzugs 2026-12-16 ist damit Anzeige des Fensters, nicht Antwortkörper.
