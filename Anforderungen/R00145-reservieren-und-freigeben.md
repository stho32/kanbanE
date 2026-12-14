---
id: R00145
status: Neu
datum: 2026-12-14
---

# R00145: Reservieren und freigeben — ein Schloss je Aufgabe für eine Agenten-Instanz, 24 Stunden, lösbar durch die eigene Instanz oder einen Menschen

## Beschreibung

Eine laufende Agenten-Instanz nennt im Kopf `X-KanbanE-Instanz` eine selbst gewählte Kennung und reserviert damit eine Aufgabe: die Aufgabe trägt dann ein Schloss mit Person, Instanz und Beginn, und eine zweite Instanz bekommt dieselbe Aufgabe nicht (Auftrag „Reservierungen und Ziehen“, „Factory-Instanz“). Das Schloss läuft nach 24 Stunden ab, die eigene Instanz kann es jederzeit verlängern, und die eigene Instanz, jeder Mensch mit `bearbeiten` und der Superadmin können es lösen. Das Schloss ist kooperativ: es sperrt nur Reservieren (und später Ziehen, I0038), nie Bewegen, Ändern oder Kommentieren.

Diese Anforderung deckt Karte #37 (I0037) mit den Slices F0116 und F0117 ab. Nicht Teil (Zielknoten in der WBS): Ziehen der nächsten Karte (I0038), Schloss und Liste der Reservierungen in der Oberfläche (I0074), Filter `reserviert=ja|nein` (F0114 auf `karte/35`, braucht diese Anforderung), Entfernen beim Archivieren (I0111).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Kanban für Menschen und Agenten, gleichberechtigt), Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer), 7 (jede Aktion eine Transaktion, Historie unveränderlich) und 11 (nie Eingaben im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) (Kopf `X-KanbanE-Instanz`), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

„Reservierung“ und „Instanz-Kennung“ haben noch keinen eigenen Glossareintrag (D00018 nennt den Kopf); siehe Missing-Docs.

## User Stories

Gegeben für alle Stories: die eingerichtete Instanz mit Superadmin `sa`. `st` („Stefan Tanner“) und `tk` („Tina Kurz“) sind Menschen mit `bearbeiten` auf „Entwicklung“, `mi` („Mira Imhof“) ebenso, `jb` („Jonas Bauer“) ist auf „Entwicklung“ eingeladen. `st` hat den Key „factory“ und die Agenten-Personen `entw` und `reviewer`, `tk` den Key „nacht“ und die Agenten-Person `rev`. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ und ist nicht reserviert, „Gehalt prüfen“ liegt nur auf „Personal“, wo niemand von ihnen ein Recht hat. Alles Gegebene entsteht über die API.

### US-1

**Eine Karte für die eigene Instanz reservieren**

Als Rolle `entw` der Factory von `st` möchte ich `entwicklung#1` mit meiner Instanz-Kennung reservieren und die Reservierung bei Bedarf verlängern, damit keine zweite Instanz dieselbe Karte bearbeitet, solange mein Auftrag läuft.

**Szenario: Reservieren**
- **Gegeben** `entwicklung#1` ist nicht reserviert
- **Wenn** `entw` mit „factory“ und `X-KanbanE-Instanz: lauf-7` die Aufgabe reserviert
- **Dann** antwortet die API 200, und die Aufgabe nennt die Reservierung mit Person `entw`, Instanz `lauf-7`, Beginn und Ablauf 24 Stunden nach dem Beginn
- **Und** der Verlauf der Aufgabe hat einen Eintrag „reserviert“ mit `entw`, und ihr Stand (`version`) ist unverändert

**Szenario: Eine zweite Instanz bekommt die Karte nicht**
- **Gegeben** `entwicklung#1` ist von `st` mit `lauf-7` reserviert
- **Wenn** `rev` mit „nacht“ und `X-KanbanE-Instanz: lauf-8` die Aufgabe reserviert
- **Dann** antwortet die API 409 `reservierung.vergeben`, und die Aufgabe nennt weiter `entw` und `lauf-7`

**Szenario: Die eigene Instanz verlängert**
- **Gegeben** `entwicklung#1` ist seit 23 Stunden von `st` mit `lauf-7` reserviert
- **Wenn** `reviewer` mit „factory“ und `X-KanbanE-Instanz: lauf-7` die Aufgabe reserviert
- **Dann** antwortet die API 200, die Reservierung nennt `reviewer`, einen neuen Beginn und einen Ablauf 24 Stunden danach
- **Und** der Verlauf hat keinen weiteren Eintrag

**Szenario: Nach 24 Stunden ist die Karte frei**
- **Gegeben** `entwicklung#1` ist seit genau 24 Stunden von `st` mit `lauf-7` reserviert
- **Wenn** `mi` die Aufgabe liest und danach `rev` mit `lauf-8` sie reserviert
- **Dann** nennt die Aufgabe beim Lesen keine Reservierung, genau wie eine nie reservierte Aufgabe
- **Und** `rev` bekommt 200, die Aufgabe nennt `rev` und `lauf-8`, und der Verlauf hat einen Eintrag „reserviert“, der den abgelaufenen Halter `entw` mit `lauf-7` nennt

### US-2

**Nur wer bearbeiten darf, und nur mit Kennung**

Als `mi` möchte ich, dass nur Personen mit `bearbeiten` Aufgaben reservieren, die sie sehen, und dass eine Reservierung ohne Instanz-Kennung abgewiesen wird, damit Eingeladene nichts sperren und jedes Schloss einer Instanz gehört.

**Szenario: Ohne Kennung**
- **Gegeben** `entwicklung#1` ist nicht reserviert
- **Wenn** `entw` mit „factory“ ohne `X-KanbanE-Instanz` die Aufgabe reserviert
- **Dann** antwortet die API 400 `instanz.fehlt`, und die Aufgabe ist nicht reserviert

**Szenario: Eingeladen oder unsichtbar**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` mit Sitzung `entwicklung#1` reserviert, und wenn `st` „Gehalt prüfen“ reserviert — jeweils mit und ohne Instanz-Kopf
- **Dann** bekommt `jb` 403 `recht.fehlt` und `st` 404 `aufgabe.nicht-gefunden`, dieselbe Antwort wie für eine Aufgabe, die es nicht gibt; nichts ist reserviert

### US-3

**Eine Reservierung freigeben**

Als `mi` möchte ich eine Reservierung lösen können, die eine abgestürzte Instanz zurückgelassen hat, und als Factory von `st` möchte ich meine eigene Reservierung nach Ergebnis, Abbruch oder Timeout freigeben, auch wenn ich nicht weiß, ob sie noch besteht, damit keine Karte bis zum Ablauf blockiert bleibt.

**Szenario: Die eigene Instanz gibt frei, zweimal**
- **Gegeben** `entwicklung#1` ist von `st` mit `lauf-7` reserviert
- **Wenn** `entw` mit „factory“ und `lauf-7` die Reservierung zweimal freigibt
- **Dann** antworten beide Aufrufe 204, die Aufgabe nennt keine Reservierung, und der Verlauf hat genau einen Eintrag „freigegeben“

**Szenario: Ein fremder Agent darf nicht, ein Mensch darf**
- **Gegeben** `entwicklung#1` ist von `st` mit `lauf-7` reserviert
- **Wenn** `rev` mit „nacht“ und `lauf-9` sie freigibt, danach `mi` mit Sitzung
- **Dann** bekommt `rev` 409 `reservierung.vergeben` und die Reservierung bleibt; `mi` bekommt 204, die Aufgabe ist frei, und der Verlaufseintrag „freigegeben“ nennt `mi`

## Funktionale Anforderungen
- Eine Aufgabe hat höchstens eine Reservierung; sie gehört dem Paar (Benutzer des Keys oder der Sitzung, Instanz-Kennung) und nennt die handelnde Person des letzten Reservierens.
- Die Instanz-Kennung ist 1 bis 64 Zeichen aus `A–Z a–z 0–9 . _ -`, genau einmal gesendet, nie gefaltet oder gekürzt; jede andere Form ist 400 `instanz.ungueltig`.
- Eine Reservierung lebt, solange seit ihrem Beginn weniger als 24 Stunden vergangen sind; eine abgelaufene ist für Lesen und Reservieren frei.
- Reservieren durch den Halter verlängert (neuer Beginn), durch einen anderen Halter bei lebender Reservierung ist es 409 `reservierung.vergeben`.
- Freigeben darf der Halter, jeder Mensch mit `bearbeiten` und der Superadmin; ein Agent einer anderen Instanz oder eines anderen Benutzers bekommt 409; ohne lebende Reservierung ist Freigeben 204 ohne Wirkung.
- Reservieren und Freigeben ändern weder den Stand (`version`) der Aufgabe noch sperren sie Bewegen, Ändern oder Kommentieren.
- Ein Wechsel des Halters (neu, übernommen, freigegeben) schreibt einen Verlaufseintrag und meldet die Änderung je Board; Verlängern und Freigeben ohne Schloss schreiben nichts.

## Nicht-funktionale Anforderungen
- Wettlauf: zwei Instanzen, die gleichzeitig dieselbe freie oder abgelaufene Aufgabe reservieren — genau eine gewinnt, die andere bekommt 409, nie 500; die Entscheidung trifft die Datenbank, auch mit zwei Programmen auf derselben Datenbank.
- Performance: die Zahl der Datenbankaufrufe je Reservieren ist in den Fällen neu, verlängert, übernommen und vergeben gleich und hängt nicht von der Zahl der Reservierungen ab; das Lesen einer Aufgabe braucht mit und ohne Reservierung gleich viele Abfragen (Zähler, keine Wanduhr).
- Sicherheit: beide Wege lesen keinen Körper (höchstens 16 KiB vor dem Puffern, darüber 413); Sichtbarkeit vor Recht vor „Kennung fehlt“; die Kennung ist kein Ausweis und gibt keine Rechte.
- Protokoll: die Kennung steht nie im Wortlaut im Protokoll, nur ihre Länge (Leitplanke 11).
- Beschreibung: die Kurzform der Endpunktliste bleibt ≤ 24 576 Byte und wird nicht angehoben.

## Akzeptanzkriterien

### Reservieren (F0116)
- [ ] Gegeben `entwicklung#1` ist nicht reserviert, wenn `entw` mit „factory“ und `lauf-7` reserviert, dann antwortet die API 200, die Aufgabe nennt beim Lesen Person `entw`, Instanz `lauf-7`, Beginn und Ablauf = Beginn + 24 h (Rechnung: Beginn 2026-12-14T08:00:00Z → Ablauf 2026-12-15T08:00:00Z), ihr Stand bleibt gleich, und der Verlauf hat einen Eintrag „reserviert“ mit `entw`.
- [ ] Gegeben `entwicklung#1` ist von `st` mit `lauf-7` reserviert, wenn `rev` mit „nacht“ und `lauf-8` reserviert, dann 409 `reservierung.vergeben`, und die Reservierung nennt weiter `entw` und `lauf-7`; reserviert ein Agent von `tk` mit derselben Kennung `lauf-7`, gilt dasselbe (die Kennung gehört dem Benutzer).
- [ ] Gegeben `entwicklung#1` ist von `st` mit `lauf-7` reserviert, wenn `reviewer` mit „factory“ und `lauf-7` reserviert, dann 200 mit neuem Beginn und Person `reviewer`, ohne weiteren Verlaufseintrag.
- [ ] Gegeben `entwicklung#1` ist seit 23 Stunden, 59 Minuten und 59 Sekunden von `lauf-7` reserviert, wenn `rev` mit `lauf-8` reserviert, dann 409; ist sie seit genau 24 Stunden reserviert, dann nennt das Lesen keine Reservierung (dieselbe Antwort wie für eine nie reservierte Aufgabe), `rev` reserviert mit 200, und der Verlaufseintrag nennt den abgelaufenen Halter `entw` mit `lauf-7`.
- [ ] Gegeben zwei Instanzen `lauf-7` (`st`) und `lauf-8` (`tk`) reservieren `entwicklung#1` je 20-mal gleichzeitig, dann hält genau eine von beiden die Aufgabe, jeder Aufruf der anderen bekommt 409, keiner 500, und der Verlauf hat genau einen Eintrag „reserviert“.
- [ ] Gegeben `entwicklung#1` ist nicht reserviert, wenn `entw` ohne Instanz-Kopf reserviert, dann 400 `instanz.fehlt`; mit `lauf 7`, 65 Zeichen oder zweimal gesendetem Kopf 400 `instanz.ungueltig`; `jb` bekommt mit und ohne Kopf 403 `recht.fehlt`, `st` an „Gehalt prüfen“ mit und ohne Kopf 404 `aufgabe.nicht-gefunden`; in keinem Fall ist danach etwas reserviert.
- [ ] Gegeben `mi` hat `entwicklung#1` in Stand 1 im Fenster offen, wenn `entw` sie reserviert und `mi` danach den Titel ändert, dann wird der Titel gespeichert, ohne Abweisung als veraltet.

### Freigeben (F0117)
- [ ] Gegeben `entwicklung#1` ist von `st` mit `lauf-7` reserviert, wenn `entw` mit „factory“ und `lauf-7` zweimal freigibt, dann antworten beide 204, die Aufgabe nennt keine Reservierung, und der Verlauf hat genau einen Eintrag „freigegeben“.
- [ ] Gegeben `entwicklung#1` ist von `st` mit `lauf-7` reserviert, wenn `rev` mit „nacht“ und `lauf-9` oder `entw` mit „factory“ und `lauf-9` freigibt, dann 409 `reservierung.vergeben` und die Reservierung bleibt; gibt `mi` mit Sitzung oder `sa` (ohne Recht auf „Entwicklung“) frei, dann 204, die Aufgabe ist frei, und der Eintrag „freigegeben“ nennt die handelnde Person; `jb` bekommt 403 `recht.fehlt`.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Aufgaben/Reservierung/` (Baustein A00154: Frist, Kennung, Ablage, zwei Interactors), Lesen in `Source/KanbanE.BL/Aufgaben/Lesen/`; Endpunkte in `Source/KanbanE.Web/Aufgaben/`; Migration `0048_aufgabe_reservierung.sql` (Nummer beim Bau neu prüfen) bei den übrigen Migrationen; Tests spiegeln die Themenordner, Akzeptanztests im Akzeptanztest-Projekt unter `Testfaelle/Reservierung/`.

## Technische Überlegungen

Entscheidungen: [ADR-0099](../Dokumentation/ADRs/0099-reservieren-und-freigeben-eigene-tabelle-je-aufgabe-besitzer-ist-benutzer-und-instanz-ein-bedingtes-update-mit-insert-entscheidet-den-wettlauf-frist-24-stunden-kooperatives-schloss-ohne-versionssprung.md) (Festlegungen 1–15, Pre-Mortem, Durchsetzung), Baustein [A00154](../Dokumentation/Architektur/A00154-aufgabe-reservierung.md) mit Invarianten und dem ersten Test unter „Notizen“; Ergänzungen A00031, A00098 (Soll `reservierung`), X00007 (Schlösser mit Frist); PO-Entscheidungen #37 (`AI-Team/po-entscheidungen.md`, Zeilen 542–546).

### Ablauf
1. **Adapter** `POST` bzw. `DELETE /api/aufgaben/{guid}/reservierung`: Kennung der Aufgabe, `Leerkoerper` (16 KiB), Instanz-Kopf lesen (`Instanzkennung.Lies`) — ungültige Form 400 vor der Datenbank.
2. **Eine Transaktion**: sichtbar (404) → Recht `Bearbeitungsrecht.Gilt` (403) → beim Reservieren Kopf fehlt (400) → Versuch bzw. Freigabe.
   - 2.1 Versuch: bedingtes `UPDATE` (eigene oder abgelaufene Zeile), sonst `INSERT … WHERE NOT EXISTS (… WITH (UPDLOCK, HOLDLOCK))`; Ergebnis `Neu`, `Verlaengert`, `Uebernommen`, `Vergeben`.
   - 2.2 Freigabe: Zeile mit `UPDLOCK` und Art der handelnden Person lesen → `Loesen`, `OhneSchloss`, `Vergeben`.
   - 2.3 Bei Halterwechsel Historienzeile `aufgabe.reserviert` bzw. `aufgabe.freigegeben`.
3. **Nach dem Commit**: je Board eine Meldung `aufgabe.geaendert` (nur bei Halterwechsel); Antwort 200 mit Reservierungsbild, 204 oder 409.
4. **Lesen**: `AufgabeLesen` mit `TimeProvider`, `reservierung` über `LEFT JOIN` im Kopf-Lesen, abgelaufen ⇒ `null`.

### Grobentwurf

Vorplanung aus der WBS (F0116: B1481–B1489, F0117: B1490–B1494) — welche Bubbles es am Ende werden, entscheidet der entwickler:

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B1481 Migration 0048 `AufgabeReservierung` | Stand 0047 → Stand 0048 | 2 |
| B1482 `Reservierungsfrist.Gilt` | Beginn + jetzt → lebend, `laeuftAb` | 2 |
| B1483 `Instanzkennung.Lies` | Kopfwerte → `KeinKopf` / `Kennung` / `Ungueltig` | 2 |
| B1484 `Reservierungsablage.VersucheAsync`, `Reservierungssicht.Lebend` | Transaktion, Aufgabe, Halter, Person, jetzt → Fall | 2-4 |
| B1485 `AufgabeReservieren` (Interactor) | Benutzer, Handelnder, Aufgabe, Kennung → Reserviert / Abweisung | 2-4 |
| B1486 Historie, Meldung, Protokoll beim Reservieren | Fall, Halter, Boards → Ereignis, Meldungen, Protokollzeile | 2 |
| B1487 Leseantwort mit `reservierung` | AufgabeId + jetzt → Aufgabenbild | 2-4 |
| B1488 Endpunkt `POST …/reservierung` | HTTP → Antwort | 2-4 |
| B1489 Testfälle „Reservieren“ | Bausteine → API-Treiber | 2 |
| B1490 `Reservierungsentscheidung` (wer darf lösen) | Zeile, jetzt, Halter, Personenart → Loesen / OhneSchloss / Vergeben | 2 |
| B1491 `LiesGesperrtAsync`, `LoeseAsync` | Transaktion, Aufgabe → Zeile, Art; gelöscht | 2 |
| B1492 `AufgabeFreigeben` (Interactor) | Benutzer, Handelnder, Aufgabe, Kennung? → Freigegeben / OhneSchloss / Abweisung | 2-4 |
| B1493 Endpunkt `DELETE …/reservierung` | HTTP → Antwort | 2 |
| B1494 Testfälle „Freigeben“ | Bausteine → API-Treiber | 2 |

Kein Artboard: I0037 ist reine API; Schloss und Liste zeigt I0074 (braucht ein Artboard für D0007).

**Verträge an Nachbarn** (in der WBS an I0037, I0038, I0111 vermerkt): F0114 nimmt `Reservierungssicht.Lebend` mit `@Jetzt` aus dem Provider; I0038 ruft `VersucheAsync` je Kandidat; I0111 löscht die Zeile über `LoeseAsync` in seiner Transaktion.

### Änderungen an bestehenden Klassen
- `AufgabeLesen` — Konstruktorparameter `TimeProvider`; Start und Tests ziehen mit.
- `AufgabenleseRepository` / Leseantwort — `LEFT JOIN` und Feld `reservierung`.
- Wegliste und Endpunktbeschreibung — zwei Wege mit Wirkung `AufgabeBearbeiten`, Kopfparameter `X-KanbanE-Instanz`.

## Tests
Ebenen je Kriterium (Vorschlag): alle Kriterien als Integrationstest gegen die Interactors mit gestellter Uhr (`GestellteUhr`); der Wettlauf deterministisch mit Haken zwischen den beiden Schritten des Versuchs, dazu der 20×20-Lauf als Akzeptanztest; Ablauf im Akzeptanztest über einen in der Test-Datenbank zurückgeschobenen Beginn (kein Uhrschalter im Programm, ADR-0099 Frage 4 D); Kopfformen, 413 und die Abweisungsfolge über den API-Treiber (der Adapter trägt sie). Kein Browser-E2E: kein Hot Path der Oberfläche, keine Bedienung. Reine Unit-Tests: `Reservierungsfrist`, `Instanzkennung`, Freigabe-Entscheidung.

## Abhängigkeiten
- Abhängig von: I0032 Als Agent handeln (gruen), I0094 Aufgabe im Dialog anlegen (gruen).
- Blockiert: I0038 Nächste Karte ziehen, I0074 Reservierungen sehen und freigeben, F0114 Filter Reservierung (`karte/35`); I0111 Archivieren und zurückholen nutzt `LoeseAsync`.

## Offene Fragen
- keine, die diese Anforderung aufhalten; die fünf Fragen des architekt hat der product-owner am 2026-12-14 nach Empfehlung entschieden (Lösen, Besitz, 204, kooperativ, ohne Obergrenze).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- Migrationsnummer unmittelbar vor dem Commit gegen `main` und alle `karte/*` prüfen (geplant 0048).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann eine Agenten-Instanz eine Karte nicht für sich beanspruchen; zwei Instanzen der Factory können dieselbe Karte gleichzeitig bearbeiten, und ein Mensch sieht nicht, dass gerade ein Agent daran arbeitet. Mit einem Schloss, das die Datenbank in einer Anweisung vergibt, bekommt genau eine Instanz die Karte, auch wenn zwei gleichzeitig zugreifen oder zwei Programme auf derselben Datenbank laufen. Weil das Schloss nach 24 Stunden von selbst frei wird, ohne Fehler freigegeben werden kann und von jedem Menschen mit `bearbeiten` lösbar ist, bleibt keine Karte nach einem Absturz liegen, und die Factory kann jeden Schritt nach einem Abbruch wiederholen. Der Hebel liegt hier und nicht beim Ziehen (I0038), weil Ziehen, Filter und Anzeige alle auf Tabelle, Frist und Versuch dieser Anforderung aufbauen und keine Entscheidung wiederholen sollen.

## Missing-Docs
- Glossareinträge „Reservierung“ und „Instanz-Kennung“ fehlen (D00018 nennt nur den Kopf).

## Notizen
- Verworfene Alternativen: siehe ADR-0099, Optionen zu Ablage (Spalten an der Aufgabe, aus der Historie, im Prozessspeicher), Wettlauf (Aufgabenzeile sperren, C#-Sperre, optimistisch), Besitz (Kennung allein, KeyId), Frist (Aufräumlauf, Datenbankzeit, Uhrschalter), Freigabe (jeder Bearbeiter, nur Administrator) und Historie (keine, je Aufruf).
- Nicht eingeplant: ein Filter „Reservierungen meiner Kennung“ für Agenten nach einem Absturz (Vorschlag 5 des architekt) — offene Frage an den product-owner im Bericht 37-planer-1; bis dahin findet ein Agent seine Karten über `reserviert=ja` (F0114) und die Leseantwort.
- Das Kriterium „über `GET /api/aufgaben?reserviert=` auffindbar“ (PO #35 (1)) wird mit F0114 abgenommen, das diese Anforderung braucht.
- Grenzfälle, Kontrollpaare, Mutanten und Zähler stehen in den Fertig-Kriterien der Bubbles B1481–B1494 und in A00154 „Notizen“, nicht hier (Projektregel „Schlank planen“: höchstens etwa zehn Kriterien).
- Umfang (`/planung zaehlen I0037`): 14 Bubbles, 9 Standardmuster (2h) und 5 unklar (2–4h), gezählt 28–38h (Richtwerte, ungemessen) — F0116: 9 Bubbles (5 klar, 4 unklar, 18–26h), F0117: 5 Bubbles (4 klar, 1 unklar, 10–12h).
